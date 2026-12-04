namespace PetitFpsUnlocker;

/// <summary>Where the unlocker keeps its files: one folder in the user's local AppData.</summary>
internal static class AppPaths
{
    public static readonly string DataDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PetitFpsUnlocker");

    public static readonly string ConfigFile = Path.Combine(DataDirectory, "config.json");
}
