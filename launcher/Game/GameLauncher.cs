using System.Diagnostics;
using PetitFpsUnlocker.Settings;

namespace PetitFpsUnlocker.Game;

internal static class GameLauncher
{
    public static bool IsRunning()
    {
        using var game = GameLocator.FindRunningGame();
        return game is not null;
    }

    /// <summary>Starts the game with the configured Unity command line and process priority.</summary>
    public static void Start(AppSettings settings)
    {
        var startInfo = new ProcessStartInfo(settings.GamePath)
        {
            WorkingDirectory = Path.GetDirectoryName(settings.GamePath),
            Arguments = string.Join(' ', UnityArguments(settings).Append(settings.ExtraArguments.Trim()).Where(argument => argument.Length > 0)),
            UseShellExecute = false,
        };

        using var game = Process.Start(startInfo) ?? throw new InvalidOperationException("The game did not start.");

        if (settings.Priority != ProcessPriorityClass.Normal)
            game.PriorityClass = settings.Priority;
    }

    // Standard Unity player arguments: https://docs.unity3d.com/Manual/PlayerCommandLineArguments.html
    private static IEnumerable<string> UnityArguments(AppSettings settings)
    {
        string[] display = settings.DisplayMode switch
        {
            DisplayMode.Windowed => ["-screen-fullscreen 0"],
            DisplayMode.BorderlessWindow => ["-popupwindow", "-screen-fullscreen 0"],
            DisplayMode.FullscreenBorderless => ["-screen-fullscreen 1", "-window-mode borderless"],
            DisplayMode.FullscreenExclusive => ["-screen-fullscreen 1", "-window-mode exclusive"],
            _ => [],
        };

        foreach (var argument in display)
            yield return argument;

        if (settings.UseCustomResolution)
            yield return $"-screen-width {settings.ResolutionWidth} -screen-height {settings.ResolutionHeight}";

        if (settings.Monitor > 0)
            yield return $"-monitor {settings.Monitor}";
    }
}
