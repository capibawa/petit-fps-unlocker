using System.Globalization;

namespace PetitFpsUnlocker.Game;

/// <summary>A byte signature in IDA style, e.g. "48 8B 05 ? ? ? ? C3", where ? matches any byte.</summary>
internal sealed class BytePattern
{
    private readonly byte?[] _bytes;

    // The longest run without wildcards, which is searched for first.
    private readonly byte[] _anchor = [];
    private readonly int _anchorOffset;

    public BytePattern(string signature)
    {
        _bytes = signature.Split(' ')
            .Select(token => token == "?" ? (byte?)null : byte.Parse(token, NumberStyles.HexNumber))
            .ToArray();

        for (var start = 0; start < _bytes.Length; start++)
        {
            var run = _bytes.Skip(start).TakeWhile(b => b is not null).Select(b => b!.Value).ToArray();
            if (run.Length > _anchor.Length)
                (_anchor, _anchorOffset) = (run, start);
        }
    }

    /// <summary>The offset of the first match, or -1.</summary>
    public int FindIn(ReadOnlySpan<byte> data)
    {
        for (var from = _anchorOffset; from < data.Length;)
        {
            var found = data[from..].IndexOf(_anchor);
            if (found < 0)
                return -1;

            var start = from + found - _anchorOffset;
            if (Matches(data[start..]))
                return start;
            from += found + 1;
        }
        return -1;
    }

    private bool Matches(ReadOnlySpan<byte> data)
    {
        if (data.Length < _bytes.Length)
            return false;

        for (var i = 0; i < _bytes.Length; i++)
        {
            if (_bytes[i] is { } expected && data[i] != expected)
                return false;
        }
        return true;
    }
}
