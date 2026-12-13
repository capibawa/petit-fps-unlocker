namespace PetitFpsUnlocker.Game;

/// <summary>An int in the game that the unlocker overrides, remembering what the game last set so it can be put back.</summary>
internal sealed class GameValue
{
    private int? _original;
    private int _written;

    public bool Override(ProcessMemory memory, nint address, int value)
    {
        if (!memory.TryRead(address, out int current))
            return false;
        if (current == value)
            return true;

        // Anything but the last value written here is the game's own.
        if (_original is null || current != _written)
            _original = current;
        _written = value;
        return memory.TryWrite(address, value);
    }

    /// <summary>Leaves the value alone if the game has set its own since.</summary>
    public void Restore(ProcessMemory memory, nint address)
    {
        if (_original is { } original && memory.TryRead(address, out int current) && current == _written)
            memory.TryWrite(address, original);
        _original = null;
    }
}
