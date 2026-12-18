using System.Diagnostics;
using PetitFpsUnlocker.Settings;

namespace PetitFpsUnlocker.Tests;

public class AppSettingsTests
{
    [Fact]
    public void SelectingAFrameRateClampsItToTheAllowedRange()
    {
        var settings = new AppSettings();

        settings.SelectFps(5);
        Assert.Equal(AppSettings.MinFps, settings.SelectedFps);

        settings.SelectFps(5000);
        Assert.Equal(AppSettings.MaxFps, settings.SelectedFps);
    }

    [Fact]
    public void UnlimitedKeepsTheLastFrameRateToReturnTo()
    {
        var settings = new AppSettings();
        settings.SelectFps(144);

        settings.SelectFps(null);

        Assert.Null(settings.SelectedFps);
        Assert.Equal(144, settings.FpsTarget);
    }

    [Fact]
    public void UnlimitedTurnsVSyncOff()
    {
        var settings = new AppSettings { DisableVSync = false };
        settings.SelectFps(null);

        Assert.Equal(new Game.FrameRateRequest(null, true, false, settings.BackgroundFps), settings.FrameRateRequest);
    }

    [Fact]
    public void ACappedFrameRateLeavesVSyncAsSet()
    {
        var settings = new AppSettings { DisableVSync = false, LimitBackgroundFps = true, BackgroundFps = 15 };
        settings.SelectFps(90);

        Assert.Equal(new Game.FrameRateRequest(90, false, true, 15), settings.FrameRateRequest);
    }

    [Fact]
    public void NormalizePullsValuesBackIntoRange()
    {
        var settings = new AppSettings
        {
            BackgroundFps = 0,
            ResolutionWidth = 100_000,
            ResolutionHeight = 1,
            Monitor = -3,
            Priority = ProcessPriorityClass.RealTime,
            DisplayMode = (DisplayMode)42,
            Theme = (ColorTheme)42,
            ExtraArguments = null!,
        };

        settings.Normalize();

        Assert.Equal(AppSettings.MinFps, settings.BackgroundFps);
        Assert.Equal(AppSettings.MaxResolutionWidth, settings.ResolutionWidth);
        Assert.Equal(AppSettings.MinResolution, settings.ResolutionHeight);
        Assert.Equal(0, settings.Monitor);
        Assert.Equal(ProcessPriorityClass.Normal, settings.Priority);
        Assert.Equal(DisplayMode.GameDefault, settings.DisplayMode);
        Assert.Equal(ColorTheme.Cream, settings.Theme);
        Assert.Equal("", settings.ExtraArguments);
    }
}
