using PetitFpsUnlocker.Settings;

namespace PetitFpsUnlocker.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("PetitFpsUnlocker.Tests.");

    private string ConfigFile => Path.Combine(_folder.FullName, "config.json");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void SavedSettingsLoadBack()
    {
        var saved = new AppSettings { Theme = ColorTheme.Mint, DisableVSync = true, GamePath = @"D:\Games\PetitPlanet.exe" };
        saved.SelectFps(165);

        SettingsStore.Save(saved, ConfigFile);
        var loaded = SettingsStore.Load(ConfigFile, out var setAside);

        Assert.Null(setAside);
        Assert.Equal((ColorTheme.Mint, true, @"D:\Games\PetitPlanet.exe", (int?)165),
            (loaded.Theme, loaded.DisableVSync, loaded.GamePath, loaded.SelectedFps));
    }

    [Fact]
    public void SavingLeavesNoTemporaryFileBehind()
    {
        SettingsStore.Save(new AppSettings(), ConfigFile);
        SettingsStore.Save(new AppSettings(), ConfigFile);

        Assert.Equal(["config.json"], _folder.GetFiles().Select(file => file.Name));
    }

    [Fact]
    public void NoFileMeansDefaults()
    {
        var loaded = SettingsStore.Load(ConfigFile, out var setAside);

        Assert.Null(setAside);
        Assert.Equal(120, loaded.SelectedFps);
    }

    [Fact]
    public void AnInvalidFileIsSetAsideRatherThanOverwritten()
    {
        const string broken = """{ "FpsTarget": 144, oops }""";
        File.WriteAllText(ConfigFile, broken);

        var loaded = SettingsStore.Load(ConfigFile, out var setAside);
        SettingsStore.Save(loaded, ConfigFile);

        Assert.Equal(120, loaded.SelectedFps);
        Assert.Equal(Path.Combine(_folder.FullName, "config.invalid.json"), setAside);
        Assert.Equal(broken, File.ReadAllText(setAside!));
    }

    [Fact]
    public void TheLegacyPowerSaveNameIsReadButNotWritten()
    {
        File.WriteAllText(ConfigFile, """{ "PowerSave": true }""");

        var loaded = SettingsStore.Load(ConfigFile, out _);
        SettingsStore.Save(loaded, ConfigFile);

        Assert.True(loaded.LimitBackgroundFps);
        Assert.DoesNotContain("PowerSave", File.ReadAllText(ConfigFile));
    }

    [Fact]
    public void OutOfRangeValuesAreNormalizedOnLoad()
    {
        File.WriteAllText(ConfigFile, """{ "FpsTarget": 99999 }""");

        var loaded = SettingsStore.Load(ConfigFile, out var setAside);

        Assert.Null(setAside);
        Assert.Equal(AppSettings.MaxFps, loaded.FpsTarget);
    }

    [Fact]
    public void AnUnknownChoiceSetsTheFileAside()
    {
        File.WriteAllText(ConfigFile, """{ "Theme": "NoSuchTheme" }""");

        SettingsStore.Load(ConfigFile, out var setAside);

        Assert.NotNull(setAside);
    }
}
