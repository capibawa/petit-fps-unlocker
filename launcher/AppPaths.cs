namespace PetitFpsUnlocker;

internal static class AppPaths
{
    public static readonly string DataDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PetitFpsUnlocker");

    public static readonly string ConfigFile = Path.Combine(DataDirectory, "config.json");
}
