using System.Diagnostics;
using System.Text.Json.Serialization;
using PetitFpsUnlocker.Game;

namespace PetitFpsUnlocker.Settings;

internal sealed class AppSettings
{
    public const int MinFps = SharedState.MinFps;
    public const int MaxFps = SharedState.MaxFps;
    public const int MinResolution = 200;
    public const int MaxResolutionWidth = 7680;
    public const int MaxResolutionHeight = 4320;
    public const int MaxMonitor = 16;

    public string GamePath { get; set; } = "";

    // Changed through SelectFps.
    [JsonInclude]
    public int FpsTarget { get; private set; } = 120;
    [JsonInclude]
    public bool Unlimited { get; private set; }
    public bool DisableVSync { get; set; }
    public bool LimitBackgroundFps { get; set; }
    public int BackgroundFps { get; set; } = 10;

    // LimitBackgroundFps's name up to 1.1.0. Read, never written.
    [JsonInclude, JsonPropertyName("PowerSave"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    private bool? LegacyPowerSave
    {
        get => null;
        set => LimitBackgroundFps = value ?? LimitBackgroundFps;
    }

    /// <summary>The frame rate in effect; null is Unlimited.</summary>
    [JsonIgnore]
    public int? SelectedFps => Unlimited ? null : FpsTarget;

    /// <summary>Picks a frame rate, or Unlimited for null, which keeps the last number to return to.</summary>
    public void SelectFps(int? fps)
    {
        Unlimited = fps is null;
        if (fps is { } value)
            FpsTarget = Math.Clamp(value, MinFps, MaxFps);
    }

    /// <summary>Unlimited turns VSync off too, or the game would still cap at the refresh rate.</summary>
    [JsonIgnore]
    public FrameRateRequest FrameRateRequest => new(SelectedFps, DisableVSync || SelectedFps is null, LimitBackgroundFps, BackgroundFps);

    // Unlocker behaviour
    public bool AutoStart { get; set; }
    public bool AutoClose { get; set; }
    public bool StartMinimized { get; set; }
    public ColorTheme Theme { get; set; }
    public bool CheckForUpdates { get; set; } = true;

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
        BackgroundFps = Math.Clamp(BackgroundFps, MinFps, MaxFps);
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
        if (!Enum.IsDefined(Theme))
            Theme = ColorTheme.Cream;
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

internal enum ColorTheme
{
    Cream,
    Sky,
    Lavender,
    Strawberry,
    Peach,
    Mint,
}
