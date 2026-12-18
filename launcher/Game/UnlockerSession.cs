using System.Diagnostics;
using PetitFpsUnlocker.Interop;
using PetitFpsUnlocker.Settings;

namespace PetitFpsUnlocker.Game;

/// <summary>
/// Watches for the game and keeps <see cref="AppSettings"/> applied to each run of it until it exits.
/// </summary>
internal sealed class UnlockerSession(AppSettings settings)
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan SyncInterval = TimeSpan.FromMilliseconds(62);

    private SessionStatus? _lastStatus;
    private UnityFrameControl? _control;

    /// <summary>Raised when the status line should change.</summary>
    public event Action<SessionStatus>? StatusChanged;

    /// <summary>Raised when the game is found running, however it was started.</summary>
    public event Action? GameFound;

    public event Action? GameExited;

    /// <summary>Runs until cancelled. Events are raised on the thread that awaits this.</summary>
    public async Task RunAsync(CancellationToken cancellation)
    {
        while (true)
        {
            Report(SessionState.Waiting, "Waiting for the game…");
            using var game = await WaitForGameAsync(cancellation);
            GameFound?.Invoke();

            _control = await AttachAsync(game, cancellation);
            if (_control is not null)
            {
                while (!game.HasExited)
                {
                    Sync(game, _control);
                    await Task.Delay(SyncInterval, cancellation);
                }
                _control.Dispose();
                _control = null;
            }
            else
            {
                await game.WaitForExitAsync(cancellation);
            }

            GameExited?.Invoke();
        }
    }

    /// <summary>Gives the game its own frame rate and VSync back. Call after cancelling <see cref="RunAsync"/>.</summary>
    public void RestoreGame()
    {
        _control?.Restore();
        _control?.Dispose();
        _control = null;
    }

    private void Sync(Process game, UnityFrameControl control)
    {
        var request = settings.FrameRateRequest;
        var inBackground = request.LimitBackgroundFps && !NativeMethods.IsInForeground(game.Id);

        if (control.Apply(inBackground ? request.BackgroundFps : request.TargetFps, request.DisableVSync))
            Report(SessionState.Active, request.TargetFps is { } fps ? $"Active: {fps} FPS" : "Active: unlimited FPS");
        else if (!game.HasExited)
            Report(SessionState.Error, "Error: the frame rate could not be written.");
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

    /// <summary>Null, having reported why, if it can't attach.</summary>
    private async Task<UnityFrameControl?> AttachAsync(Process game, CancellationToken cancellation)
    {
        if (LegacyStub.IsLoaded())
        {
            Report(SessionState.Error, "Restart the game to finish updating the unlocker.");
            return null;
        }

        Report(SessionState.Waiting, "Waiting for the game window…");
        if (!await WaitForGameWindowAsync(game, cancellation))
            return null;

        Report(SessionState.Waiting, "Attaching…");
        try
        {
            return await Task.Run(() => UnityFrameControl.Attach(game), cancellation);
        }
        catch (GameAttachException e)
        {
            Report(SessionState.Error, $"Error: {e.Message}");
            return null;
        }
    }

    /// <summary>False if the game exits before its window is visible.</summary>
    private static async Task<bool> WaitForGameWindowAsync(Process game, CancellationToken cancellation)
    {
        while (!game.HasExited)
        {
            if (NativeMethods.FindVisibleWindow(game.Id, "UnityWndClass") != 0)
                return true;

            await Task.Delay(PollInterval, cancellation);
        }
        return false;
    }

    // The sync loop runs 16 times a second; only tell the UI about changes.
    private void Report(SessionState state, string text)
    {
        var next = new SessionStatus(state, text);
        if (next == _lastStatus)
            return;

        _lastStatus = next;
        StatusChanged?.Invoke(next);
    }
}
