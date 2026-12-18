using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;

namespace PetitFpsUnlocker.Updates;

/// <summary>Swaps the running exe for a release's and restarts into it.</summary>
internal static class Updater
{
    private const string UpdatedArgument = "--updated";

    private static string? ExePath => Environment.ProcessPath;

    /// <summary>Only a single-file build can; a development build would lose the dll beside its exe.</summary>
    public static bool CanReplaceSelf =>
        ExePath is not null && !File.Exists(Path.Combine(AppContext.BaseDirectory, typeof(Updater).Assembly.GetName().Name + ".dll"));

    /// <summary>Downloads <paramref name="release"/>'s exe over this one and starts it. The caller then exits.</summary>
    /// <exception cref="HttpRequestException">The download failed.</exception>
    /// <exception cref="InvalidDataException">The download didn't match the release's hash.</exception>
    /// <exception cref="IOException">The exe couldn't be replaced.</exception>
    /// <exception cref="UnauthorizedAccessException">The exe's folder isn't writable.</exception>
    /// <exception cref="Win32Exception">The new exe is in place, but couldn't be started.</exception>
    public static async Task InstallAsync(Release release, CancellationToken cancel)
    {
        var download = release.Exe!;
        var exe = ExePath!;
        var next = exe + ".new";
        var old = exe + ".old";

        try
        {
            using (var response = await UpdateChecker.Http.GetAsync(download.Url, HttpCompletionOption.ResponseHeadersRead, cancel))
            {
                response.EnsureSuccessStatusCode();
                await using var file = File.Create(next);
                await response.Content.CopyToAsync(file, cancel);
            }
            // Also catches a download cut short.
            byte[] hash;
            await using (var file = File.OpenRead(next))
                hash = await SHA256.HashDataAsync(file, cancel);
            if (Convert.ToHexStringLower(hash) != download.Sha256)
                throw new InvalidDataException("The download didn't match the release.");

            // Windows lets a running exe be renamed, though not overwritten.
            File.Delete(old);
            File.Move(exe, old);
            try
            {
                File.Move(next, exe);
            }
            catch
            {
                File.Move(old, exe);
                throw;
            }
        }
        finally
        {
            File.Delete(next);
        }

        Process.Start(new ProcessStartInfo(exe) { ArgumentList = { UpdatedArgument, Environment.ProcessId.ToString() } });
    }

    /// <summary>After an update, waits for the old instance to exit so it doesn't count as running, then deletes its exe.</summary>
    public static void FinishUpdate(string[] args)
    {
        if (args is [UpdatedArgument, var id] && int.TryParse(id, out var pid))
        {
            try
            {
                using var previous = Process.GetProcessById(pid);
                previous.WaitForExit(TimeSpan.FromSeconds(10));
            }
            catch (ArgumentException)
            {
                // Already gone.
            }
        }

        try
        {
            if (ExePath is { } exe)
                File.Delete(exe + ".old");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Tried again next launch.
        }
    }
}
