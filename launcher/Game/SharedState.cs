using System.Diagnostics;
using System.IO.MemoryMappedFiles;

namespace PetitFpsUnlocker.Game;

/// <summary>
/// Shared memory with the stub. Mirrors stub/src/shared_state.h: keep the offsets and values identical.
/// </summary>
internal sealed class SharedState : IDisposable
{
    private const string Name = @"Global\PetitFpsUnlocker.SharedState.v2";

    // Frame rate limits the stub enforces.
    public const int MinFps = 10;
    public const int MaxFps = 1000;

    private const int UnlimitedFps = -1;

    // Field offsets. The stub owns Status; the launcher owns the rest.
    private const int StatusOffset = 0;
    private const int TargetFpsOffset = 4;
    private const int FlagsOffset = 8;
    private const int BackgroundFpsOffset = 12;
    private const int Size = 16;

    private static readonly TimeSpan StubTimeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan HandshakePollInterval = TimeSpan.FromMilliseconds(62);

    [Flags]
    private enum StubFlags
    {
        LimitBackgroundFps = 1 << 0,
        DisableVSync = 1 << 1,
    }

    private readonly MemoryMappedFile _file = MemoryMappedFile.CreateOrOpen(Name, Size, MemoryMappedFileAccess.ReadWrite);
    private readonly MemoryMappedViewAccessor _view;

    public SharedState() => _view = _file.CreateViewAccessor(0, Size);

    /// <summary>A stub is already running, for example from an earlier launcher session.</summary>
    public bool IsStubReady => Status == StubStatus.Ready;

    private StubStatus Status
    {
        get => (StubStatus)_view.ReadInt32(StatusOffset);
        set => _view.Write(StatusOffset, (int)value);
    }

    /// <summary>
    /// Injects the stub and waits for it to report, until <see cref="StubTimeout"/> or the game exits. The hook is
    /// removed afterwards; the stub pins itself.
    /// </summary>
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
        var flags = (request.LimitBackgroundFps ? StubFlags.LimitBackgroundFps : 0) | (request.DisableVSync ? StubFlags.DisableVSync : 0);
        _view.Write(TargetFpsOffset, request.TargetFps ?? UnlimitedFps);
        _view.Write(FlagsOffset, (int)flags);
        _view.Write(BackgroundFpsOffset, request.BackgroundFps);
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
