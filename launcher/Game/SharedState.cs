using System.Diagnostics;
using System.IO.MemoryMappedFiles;

namespace PetitFpsUnlocker.Game;

/// <summary>
/// The launcher's side of the stub protocol: the shared memory block the stub reads its settings from and
/// reports its status in, and the handshake that waits for that report. The layout mirrors
/// stub/src/shared_state.h: keep the offsets and values identical on both sides.
/// </summary>
internal sealed class SharedState : IDisposable
{
    private const string Name = @"Global\PetitFpsUnlocker.SharedState.v1";

    // Frame rate limits the stub enforces.
    public const int MinFps = 10;
    public const int MaxFps = 1000;
    public const int BackgroundFps = 10;

    // The target that means no cap; the stub treats any value of zero or less the same way.
    private const int UnlimitedFps = -1;

    // Field offsets. The stub owns Status; the launcher owns the rest.
    private const int StatusOffset = 0;
    private const int TargetFpsOffset = 4;
    private const int FlagsOffset = 8;
    private const int Size = 12;

    private static readonly TimeSpan StubTimeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan HandshakePollInterval = TimeSpan.FromMilliseconds(62);

    [Flags]
    private enum StubFlags
    {
        PowerSave = 1 << 0,
        DisableVSync = 1 << 1,
    }

    private readonly MemoryMappedFile _file = MemoryMappedFile.CreateOrOpen(Name, Size, MemoryMappedFileAccess.ReadWrite);
    private readonly MemoryMappedViewAccessor _view;

    public SharedState() => _view = _file.CreateViewAccessor(0, Size);

    /// <summary>Whether a stub is loaded and running, for example one left over from an earlier launcher session.</summary>
    public bool IsStubReady => Status == StubStatus.Ready;

    private StubStatus Status
    {
        get => (StubStatus)_view.ReadInt32(StatusOffset);
        set => _view.Write(StatusOffset, (int)value);
    }

    /// <summary>
    /// Loads the stub with <paramref name="inject"/> and waits for it to report, for up to <see cref="StubTimeout"/>
    /// or until <paramref name="game"/> exits. The hook <paramref name="inject"/> returns is removed once the wait ends:
    /// the stub pins itself, so it stays loaded. Anything <paramref name="inject"/> throws passes through.
    /// </summary>
    /// <returns><see cref="StubStatus.Ready"/>, or why the stub isn't running.</returns>
    public async Task<StubStatus> AttachAsync(Process game, Func<IDisposable> inject, CancellationToken cancellation)
    {
        Status = StubStatus.None;

        using (inject())
        {
            var deadline = Stopwatch.StartNew();
            while (Status == StubStatus.None && deadline.Elapsed < StubTimeout && !game.HasExited)
                await Task.Delay(HandshakePollInterval, cancellation);
        }

        return Status;
    }

    /// <summary>Forgets the stub once its game has exited, so the next run attaches afresh.</summary>
    public void ForgetStub() => Status = StubStatus.None;

    public void Publish(FrameRateRequest request)
    {
        var flags = (request.PowerSave ? StubFlags.PowerSave : 0) | (request.DisableVSync ? StubFlags.DisableVSync : 0);
        _view.Write(TargetFpsOffset, request.TargetFps ?? UnlimitedFps);
        _view.Write(FlagsOffset, (int)flags);
    }

    public void Dispose()
    {
        _view.Dispose();
        _file.Dispose();
    }
}

internal enum StubStatus
{
    None = 0,
    Ready = 1,
    UnityPlayerNotLoaded = 2,
    PatternOutdated = 3,
    NotWritable = 4,
}

internal static class StubStatusExtensions
{
    /// <summary>Why the stub isn't running, as the end of a sentence starting "Error: ".</summary>
    public static string Describe(this StubStatus status) => status switch
    {
        StubStatus.None => "the stub did not respond (blocked by the game, or the hook didn't load).",
        StubStatus.UnityPlayerNotLoaded => "UnityPlayer.dll is not loaded in the game.",
        StubStatus.PatternOutdated => "outdated pattern. A game update changed UnityPlayer.dll.",
        StubStatus.NotWritable => "the frame rate variable is not writable.",
        _ => $"unexpected stub status {status}.",
    };
}
