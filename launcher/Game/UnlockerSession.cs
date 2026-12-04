using System.ComponentModel;
using System.Diagnostics;
using PetitFpsUnlocker.Interop;
using PetitFpsUnlocker.Settings;

namespace PetitFpsUnlocker.Game;

/// <summary>
/// Watches for the game and, for each run of it: injects the stub, then keeps the stub's shared
/// settings in sync with <see cref="AppSettings"/> until the game exits.
/// </summary>
internal sealed class UnlockerSession(AppSettings settings, IProgress<SessionStatus> status)
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);
    // Not tied to how often the stub applies the settings; the two don't need to match.
    private static readonly TimeSpan SyncInterval = TimeSpan.FromMilliseconds(62);
    private static readonly TimeSpan StubTimeout = TimeSpan.FromSeconds(20);

    private SessionStatus? _lastStatus;

    /// <summary>
    /// Raised each time the game closes, on the thread that awaits <see cref="RunAsync"/>: for the
    /// launcher that is the UI thread, which is also the only thread that touches the settings.
    /// </summary>
    public event Action? GameExited;

    public async Task RunAsync(CancellationToken cancellation)
    {
        using var shared = new SharedState();

        // Ends only by cancellation, which every await below observes.
        while (true)
        {
            Report(SessionState.Waiting, "Waiting for the game…");
            using var game = await WaitForGameAsync(cancellation);

            if (await AttachAsync(game, shared, cancellation))
            {
                while (!game.HasExited)
                {
                    Sync(shared);
                    await Task.Delay(SyncInterval, cancellation);
                }
            }
            else
            {
                await game.WaitForExitAsync(cancellation);
            }

            shared.Status = StubStatus.None;
            GameExited?.Invoke();
        }
    }

    private void Sync(SharedState shared)
    {
        // Unlimited turns VSync off too, or the game would still cap at the refresh rate.
        shared.Publish(
            settings.Unlimited ? SharedState.UnlimitedFps : settings.FpsTarget,
            settings.PowerSave,
            settings.DisableVSync || settings.Unlimited);
        Report(SessionState.Active, settings.Unlimited ? "Active: unlimited FPS" : $"Active: {settings.FpsTarget} FPS");
    }

    private static async Task<Process> WaitForGameAsync(CancellationToken cancellation)
    {
        while (true)
        {
            if (GameLocator.FindRunningGame() is { } game)
                return game;

            await Task.Delay(PollInterval, cancellation);
        }
    }

    /// <summary>Gets the stub running in <paramref name="game"/>. Reports why on failure.</summary>
    private async Task<bool> AttachAsync(Process game, SharedState shared, CancellationToken cancellation)
    {
        // Still loaded from an earlier launcher session.
        if (shared.Status == StubStatus.Ready)
            return true;

        Report(SessionState.Waiting, "Waiting for the game window…");
        var window = await WaitForGameWindowAsync(game, cancellation);
        if (window == 0)
            return false;

        shared.Status = StubStatus.None;
        Report(SessionState.Waiting, "Attaching…");

        IDisposable hook;
        try
        {
            hook = StubInjector.Inject(window);
        }
        catch (Exception e) when (e is Win32Exception or DllNotFoundException or EntryPointNotFoundException or IOException or UnauthorizedAccessException)
        {
            Report(SessionState.Error, $"Error: {e.Message}");
            return false;
        }

        using (hook)
        {
            var deadline = Stopwatch.StartNew();
            while (shared.Status == StubStatus.None && deadline.Elapsed < StubTimeout && !game.HasExited)
                await Task.Delay(SyncInterval, cancellation);
        }

        var result = shared.Status;
        if (result != StubStatus.Ready)
            Report(SessionState.Error, $"Error: {Describe(result)}");
        return result == StubStatus.Ready;
    }

    /// <summary>The Unity window once it is visible, or 0 if the game exits first.</summary>
    private static async Task<nint> WaitForGameWindowAsync(Process game, CancellationToken cancellation)
    {
        while (!game.HasExited)
        {
            var window = NativeMethods.FindVisibleWindow(game.Id, "UnityWndClass");
            if (window != 0)
                return window;

            await Task.Delay(PollInterval, cancellation);
        }
        return 0;
    }

    // The sync loop runs 16 times a second; only tell the UI when the text actually changes.
    private void Report(SessionState state, string text)
    {
        var next = new SessionStatus(state, text);
        if (next == _lastStatus)
            return;

        _lastStatus = next;
        status.Report(next);
    }

    private static string Describe(StubStatus status) => status switch
    {
        StubStatus.None => "the stub did not respond (blocked by the game, or the hook didn't load).",
        StubStatus.UnityPlayerNotLoaded => "UnityPlayer.dll is not loaded in the game.",
        StubStatus.PatternOutdated => "outdated pattern. A game update changed UnityPlayer.dll.",
        StubStatus.NotWritable => "the frame rate variable is not writable.",
        _ => $"unexpected stub status {status}.",
    };
}
