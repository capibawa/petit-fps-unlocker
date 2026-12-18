using System.Text.Json;
using System.Text.Json.Serialization;

namespace PetitFpsUnlocker.Settings;

internal static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>The saved settings, or defaults if there are none or the file isn't valid.</summary>
    /// <param name="setAside">
    /// Where a file that isn't valid was moved, so saving doesn't overwrite it; null if there was none.
    /// </param>
    public static AppSettings Load(out string? setAside) => Load(AppPaths.ConfigFile, out setAside);

    /// <inheritdoc cref="Save(AppSettings)"/>
    public static void Save(AppSettings settings) => Save(settings, AppPaths.ConfigFile);

    /// <inheritdoc cref="Load(out string?)"/>
    internal static AppSettings Load(string path, out string? setAside)
    {
        setAside = null;
        AppSettings settings;
        try
        {
            settings = File.Exists(path) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions) ?? new() : new();
        }
        catch (JsonException)
        {
            // Most likely a hand edit gone wrong, which the user can still fix from the copy.
            setAside = Path.ChangeExtension(path, ".invalid.json");
            File.Move(path, setAside, overwrite: true);
            settings = new();
        }

        settings.Normalize();
        return settings;
    }

    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder or file is not writable.</exception>
    internal static void Save(AppSettings settings, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // Written beside it and swapped in, so a failed write can't leave half a file.
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings, JsonOptions));
        File.Move(temporary, path, overwrite: true);
    }
}
