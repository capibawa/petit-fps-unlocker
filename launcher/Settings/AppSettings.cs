using System.Diagnostics;
using System.Text.Json.Serialization;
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

    // Frame rate. Outside this class, the target and Unlimited change only through SelectFps, so its rule always holds.
    [JsonInclude]
    public int FpsTarget { get; private set; } = 120;
    [JsonInclude]
    public bool Unlimited { get; private set; }
    public bool DisableVSync { get; set; }
    public bool PowerSave { get; set; }

    /// <summary>The frame rate in effect; null is Unlimited.</summary>
    [JsonIgnore]
    public int? SelectedFps => Unlimited ? null : FpsTarget;

    /// <summary>
    /// Picks a frame rate, or Unlimited for null. Picking a number clamps it and turns Unlimited off;
    /// picking Unlimited keeps the last number for when it is turned off again.
    /// </summary>
    public void SelectFps(int? fps)
    {
        Unlimited = fps is null;
        if (fps is { } value)
            FpsTarget = Math.Clamp(value, MinFps, MaxFps);
    }

    /// <summary>What to ask the stub for. Unlimited turns VSync off too, or the game would still cap at the refresh rate.</summary>
    [JsonIgnore]
    public FrameRateRequest FrameRateRequest => new(SelectedFps, DisableVSync || SelectedFps is null, PowerSave);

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
