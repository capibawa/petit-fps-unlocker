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

    /// <summary>Loads the stub into the process that owns <paramref name="gameWindow"/>.</summary>
    /// <returns>The installed hook. Dispose it once the stub reports in: the stub pins itself, so it stays loaded.</returns>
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
    /// Puts the embedded stub on disk, in a file named after its hash: a game that is still running keeps
    /// its copy locked, and a different build gets a different name, so it never needs to overwrite it.
    /// </summary>
    /// <returns>
    /// The file, checked to be identical to the embedded stub and held open so that it can't be changed,
    /// renamed or deleted until the game has loaded it. The stub runs with admin rights in both the launcher
    /// and the game, but any of the user's programs can write to this folder.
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

        // Missing, or not the stub this build embeds: replace it.
        File.WriteAllBytes(path, bytes);
        return OpenIfIdentical(path, bytes)
            ?? throw new IOException($"{name} changed while it was being written.");
    }

    /// <summary>
    /// Opens <paramref name="path"/> sharing only reading, which blocks writes, renames and deletes while it is
    /// open, then compares it with <paramref name="expected"/>. Null if it is missing or different.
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

    /// <summary>Removes the stub files of earlier builds. One a running game still has loaded is left for next time.</summary>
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

/// <summary>Why <see cref="StubInjector.Inject"/> failed. Its message is the underlying error's, ready to show.</summary>
internal sealed class StubInjectionException(Exception inner) : Exception(inner.Message, inner);
