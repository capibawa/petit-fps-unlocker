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

    /// <summary>The saved settings, or defaults if there are none or the file is unreadable.</summary>
    public static AppSettings Load()
    {
        AppSettings settings;
        try
        {
            settings = File.Exists(AppPaths.ConfigFile)
                ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.ConfigFile), JsonOptions) ?? new()
                : new();
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            settings = new();
        }

        settings.Normalize();
        return settings;
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataDirectory);
            File.WriteAllText(AppPaths.ConfigFile, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Could not save settings:\n{e.Message}", Application.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
