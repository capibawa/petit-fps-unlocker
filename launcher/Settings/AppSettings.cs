using System.Diagnostics;
using PetitFpsUnlocker.Game;

namespace PetitFpsUnlocker.Settings;

/// <summary>Everything the user can configure. Saved as JSON in <see cref="AppPaths.ConfigFile"/>.</summary>
internal sealed class AppSettings
{
    public const int MinFps = SharedState.MinFps;
    public const int MaxFps = SharedState.MaxFps;
    public const int MinResolution = 200;
    public const int MaxResolutionWidth = 7680;
    public const int MaxResolutionHeight = 4320;
    public const int MaxMonitor = 16;

    public string GamePath { get; set; } = "";

    // Frame rate
    public int FpsTarget { get; set; } = 120;
    public bool Unlimited { get; set; }
    public bool DisableVSync { get; set; }
    public bool PowerSave { get; set; }

    // Unlocker behaviour
    public bool AutoStart { get; set; }
    public bool AutoClose { get; set; }
    public bool StartMinimized { get; set; }

    // Game launch options (only used when the unlocker starts the game)
    public ProcessPriorityClass Priority { get; set; } = ProcessPriorityClass.Normal;
    public DisplayMode DisplayMode { get; set; } = DisplayMode.GameDefault;
    public bool UseCustomResolution { get; set; }
    public int ResolutionWidth { get; set; } = 1920;
    public int ResolutionHeight { get; set; } = 1080;
    public int Monitor { get; set; } // 0 = game default
    public string ExtraArguments { get; set; } = "";

    /// <summary>Pulls hand-edited or outdated values back into range.</summary>
    public void Normalize()
    {
        FpsTarget = Math.Clamp(FpsTarget, MinFps, MaxFps);
        ResolutionWidth = Math.Clamp(ResolutionWidth, MinResolution, MaxResolutionWidth);
        ResolutionHeight = Math.Clamp(ResolutionHeight, MinResolution, MaxResolutionHeight);
        Monitor = Math.Clamp(Monitor, 0, MaxMonitor);
        ExtraArguments ??= "";
        GamePath ??= "";

        // Realtime can starve Windows itself, so it is not offered.
        if (!Enum.IsDefined(Priority) || Priority == ProcessPriorityClass.RealTime)
            Priority = ProcessPriorityClass.Normal;
        if (!Enum.IsDefined(DisplayMode))
            DisplayMode = DisplayMode.GameDefault;
    }
}

internal enum DisplayMode
{
    GameDefault,
    Windowed,
    BorderlessWindow,
    FullscreenBorderless,
    FullscreenExclusive,
}
