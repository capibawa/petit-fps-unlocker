using System.Diagnostics;
using Microsoft.Win32;
using PetitFpsUnlocker.Interop;

namespace PetitFpsUnlocker.Game;

internal static class GameLocator
{
    public const string ExecutableName = "PetitPlanet.exe";
    public const string ProcessName = "PetitPlanet";

    private const string DefaultInstallPath = @"C:\HoYoPlay\games\Petit Planet Game\PetitPlanet.exe";

    // HoYoPlay records each installed game as HKCU\SOFTWARE\<publisher>\HYP\<version>\<game>\GameInstallPath.
    private static readonly string[] HoYoPlayRegistryRoots = [@"SOFTWARE\Cognosphere\HYP", @"SOFTWARE\miHoYo\HYP"];

    /// <summary>A real Petit Planet install: the executable next to its Unity data folder.</summary>
    public static bool IsGameExecutable(string? path) =>
        File.Exists(path)
        && Path.GetFileName(path).Equals(ExecutableName, StringComparison.OrdinalIgnoreCase)
        && Directory.Exists(Path.Combine(Path.GetDirectoryName(path)!, "PetitPlanet_Data"));

    /// <summary>The running game's process, or null. The caller disposes it.</summary>
    public static Process? FindRunningGame()
    {
        var processes = Process.GetProcessesByName(ProcessName);
        foreach (var extra in processes.Skip(1))
            extra.Dispose();
        return processes.FirstOrDefault();
    }

    /// <summary>Whether the game is running, from any install.</summary>
    public static bool IsGameRunning()
    {
        using var game = FindRunningGame();
        return game is not null;
    }

    /// <summary>Every install found via HoYoPlay, a running game or the default location.</summary>
    public static IReadOnlyList<string> FindInstallations() =>
        FromHoYoPlay()
            .Concat(FromRunningGame())
            .Append(DefaultInstallPath)
            .Where(IsGameExecutable)
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static IEnumerable<string> FromHoYoPlay()
    {
        foreach (var rootPath in HoYoPlayRegistryRoots)
        {
            using var root = Registry.CurrentUser.OpenSubKey(rootPath);
            foreach (var versionName in root?.GetSubKeyNames() ?? [])
            {
                using var version = root!.OpenSubKey(versionName);
                foreach (var gameName in version?.GetSubKeyNames() ?? [])
                {
                    using var game = version!.OpenSubKey(gameName);
                    if (game?.GetValue("GameInstallPath") is string installPath)
                        yield return Path.Combine(installPath, ExecutableName);
                }
            }
        }
    }

    private static IEnumerable<string> FromRunningGame()
    {
        using var game = FindRunningGame();
        if (game is not null && NativeMethods.GetProcessPath(game.Id) is { } path)
            yield return path;
    }
}
