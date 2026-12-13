using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using PetitFpsUnlocker.Interop;

namespace PetitFpsUnlocker.Game;

/// <summary>Reads and writes another process's memory.</summary>
internal sealed class ProcessMemory : IDisposable
{
    private readonly SafeProcessHandle _process;

    /// <exception cref="Win32Exception">The process could not be opened.</exception>
    public ProcessMemory(int processId)
    {
        _process = NativeMethods.OpenProcessMemory(processId);
        if (_process.IsInvalid)
            throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    public bool TryRead(nint address, Span<byte> buffer) =>
        NativeMethods.ReadProcessMemory(_process, address, buffer, (nuint)buffer.Length, out var read) && read == (nuint)buffer.Length;

    public bool TryRead<T>(nint address, out T value) where T : unmanaged
    {
        value = default;
        return TryRead(address, MemoryMarshal.AsBytes(new Span<T>(ref value)));
    }

    public bool TryWrite(nint address, int value) =>
        NativeMethods.WriteProcessMemory(_process, address, in value, sizeof(int), out var written) && written == sizeof(int);

    public void Dispose() => _process.Dispose();
}
