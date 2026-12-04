using System.IO.MemoryMappedFiles;

namespace PetitFpsUnlocker.Game;

/// <summary>
/// The shared memory block the stub reads its settings from. Mirrors stub/src/shared_state.h:
/// keep the offsets and values identical on both sides.
/// </summary>
internal sealed class SharedState : IDisposable
{
    private const string Name = @"Global\PetitFpsUnlocker.SharedState.v1";

    // Frame rate limits the stub enforces.
    public const int MinFps = 10;
    public const int MaxFps = 1000;
    public const int BackgroundFps = 10;

    /// <summary>The target that means no cap; the stub treats any value of zero or less the same way.</summary>
    public const int UnlimitedFps = -1;

    // Field offsets. The stub owns Status; the launcher owns the rest.
    private const int StatusOffset = 0;
    private const int TargetFpsOffset = 4;
    private const int FlagsOffset = 8;
    private const int Size = 12;

    [Flags]
    private enum StubFlags
    {
        None = 0,
        PowerSave = 1 << 0,
        DisableVSync = 1 << 1,
    }

    private readonly MemoryMappedFile _file = MemoryMappedFile.CreateOrOpen(Name, Size, MemoryMappedFileAccess.ReadWrite);
    private readonly MemoryMappedViewAccessor _view;

    public SharedState() => _view = _file.CreateViewAccessor(0, Size);

    public StubStatus Status
    {
        get => (StubStatus)_view.ReadInt32(StatusOffset);
        set => _view.Write(StatusOffset, (int)value);
    }

    /// <param name="targetFps">Frames per second, or <see cref="UnlimitedFps"/>.</param>
    public void Publish(int targetFps, bool powerSave, bool disableVSync)
    {
        var flags = (powerSave ? StubFlags.PowerSave : 0) | (disableVSync ? StubFlags.DisableVSync : 0);
        _view.Write(TargetFpsOffset, targetFps);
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
