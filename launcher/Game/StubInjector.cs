using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using PetitFpsUnlocker.Interop;

namespace PetitFpsUnlocker.Game;

/// <summary>
/// Gets the stub DLL loaded into the game by installing it as a <c>WH_GETMESSAGE</c> hook on the
/// game's UI thread. Windows loads the stub into the game the next time that thread handles a message.
/// </summary>
internal static class StubInjector
{
    private const string ResourceName = "petit_fps_unlocker.dll";
    private const string FilePrefix = "petit_fps_unlocker-";
    private const string HookExport = "hook_proc";

    /// <returns>The installed hook. Dispose it once the stub reports in.</returns>
    /// <exception cref="StubInjectionException">The stub could not be written to disk, loaded or hooked in.</exception>
    public static IDisposable Inject(nint gameWindow)
    {
        try
        {
            return InstallHook(gameWindow);
        }
        catch (Exception e) when (e is Win32Exception or DllNotFoundException or EntryPointNotFoundException or IOException or UnauthorizedAccessException)
        {
            throw new StubInjectionException(e);
        }
    }

    private static HookHandle InstallHook(nint gameWindow)
    {
        var stub = ExtractStub();
        nint library = 0;
        try
        {
            library = NativeLibrary.Load(stub.Name);
            var hookProc = NativeLibrary.GetExport(library, HookExport);
            var threadId = NativeMethods.GetWindowThreadProcessId(gameWindow, out _);

            var hook = NativeMethods.SetWindowsHookExW(NativeMethods.WH_GETMESSAGE, hookProc, library, threadId);
            if (hook == 0)
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not install the window hook.");

            // Wake the game's UI thread so it processes a message and loads the hook now.
            NativeMethods.PostThreadMessageW(threadId, NativeMethods.WM_NULL, 0, 0);
            return new HookHandle(hook, library, stub);
        }
        catch
        {
            if (library != 0)
                NativeLibrary.Free(library);
            stub.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Writes the embedded stub to a file named after its hash, so a copy a running game holds locked never needs
    /// overwriting.
    /// </summary>
    /// <returns>
    /// The file, verified and held open so it can't be swapped before the game loads it: the folder is writable
    /// by any of the user's programs, but the stub runs elevated.
    /// </returns>
    private static FileStream ExtractStub()
    {
        using var resource = typeof(StubInjector).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"{ResourceName} is not embedded in the launcher.");

        var bytes = new byte[resource.Length];
        resource.ReadExactly(bytes);

        var name = $"{FilePrefix}{Convert.ToHexString(SHA256.HashData(bytes))[..12]}.dll";
        var path = Path.Combine(AppPaths.DataDirectory, name);

        Directory.CreateDirectory(AppPaths.DataDirectory);
        DeleteOldCopies(keep: name);

        if (OpenIfIdentical(path, bytes) is { } existing)
            return existing;

        File.WriteAllBytes(path, bytes);
        return OpenIfIdentical(path, bytes)
            ?? throw new IOException($"{name} changed while it was being written.");
    }

    /// <summary>
    /// Opens <paramref name="path"/> with read-only sharing, which blocks writes, renames and deletes. Null if it is
    /// missing or differs from <paramref name="expected"/>.
    /// </summary>
    private static FileStream? OpenIfIdentical(string path, byte[] expected)
    {
        FileStream file;
        try
        {
            file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        }
        catch (FileNotFoundException)
        {
            return null;
        }

        if (file.Length == expected.Length)
        {
            var actual = new byte[file.Length];
            file.ReadExactly(actual);
            if (actual.AsSpan().SequenceEqual(expected))
                return file;
        }

        file.Dispose();
        return null;
    }

    /// <summary>Removes the stubs of earlier builds, except any a running game still has loaded.</summary>
    private static void DeleteOldCopies(string keep)
    {
        foreach (var old in Directory.EnumerateFiles(AppPaths.DataDirectory, $"{FilePrefix}*.dll"))
        {
            if (Path.GetFileName(old).Equals(keep, StringComparison.OrdinalIgnoreCase))
                continue;

            try
            {
                File.Delete(old);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // In use.
            }
        }
    }

    private sealed class HookHandle(nint hook, nint library, FileStream stub) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            NativeMethods.UnhookWindowsHookEx(hook);
            NativeLibrary.Free(library);
            stub.Dispose();
        }
    }
}

internal sealed class StubInjectionException(Exception inner) : Exception(inner.Message, inner);
