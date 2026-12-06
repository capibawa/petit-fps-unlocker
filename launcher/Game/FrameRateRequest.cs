namespace PetitFpsUnlocker.Game;

/// <summary>What the launcher asks the stub to apply.</summary>
/// <param name="TargetFps">Frames per second, or null for no cap.</param>
/// <param name="DisableVSync">Keep VSync off, so the frame rate can go above the monitor's refresh rate.</param>
/// <param name="LimitBackgroundFps">Drop to <paramref name="BackgroundFps"/> while the game is not the active window.</param>
internal readonly record struct FrameRateRequest(int? TargetFps, bool DisableVSync, bool LimitBackgroundFps, int BackgroundFps);
