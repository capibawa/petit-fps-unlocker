using System.Net.Http.Headers;
using System.Text.Json;

namespace PetitFpsUnlocker.Updates;

/// <summary>A published release, and its exe if it has one.</summary>
internal sealed record Release(Version Version, string Tag, string? DownloadUrl, long DownloadSize)
{
    /// <summary>The release's page, relative to github.com.</summary>
    public string PagePath => $"{UpdateChecker.Repository}/releases/tag/{Tag}";

    public string PageUrl => $"https://github.com/{PagePath}";
}

/// <summary>Asks GitHub for the latest release.</summary>
internal static class UpdateChecker
{
    public const string Repository = "capibawa/petit-fps-unlocker";
    private const string AssetName = "PetitFpsUnlocker.exe";

    public static Version CurrentVersion { get; } = Normalize(typeof(UpdateChecker).Assembly.GetName().Version!);

    public static HttpClient Http { get; } = CreateClient();

    /// <summary>The latest release, if it is newer than this one.</summary>
    /// <exception cref="HttpRequestException">GitHub couldn't be reached or refused.</exception>
    /// <exception cref="JsonException">GitHub's answer wasn't the expected shape.</exception>
    public static async Task<Release?> FindNewerAsync(CancellationToken cancel)
    {
        using var response = await Http.GetAsync($"https://api.github.com/repos/{Repository}/releases/latest", cancel);
        response.EnsureSuccessStatusCode();
        await using var body = await response.Content.ReadAsStreamAsync(cancel);
        using var json = await JsonDocument.ParseAsync(body, cancellationToken: cancel);
        return Parse(json.RootElement);
    }

    /// <summary>The release GitHub describes, if it is newer than this one.</summary>
    /// <exception cref="JsonException"><paramref name="root"/> isn't the expected shape.</exception>
    internal static Release? Parse(JsonElement root)
    {
        try
        {
            return ParseUnchecked(root);
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException)
        {
            throw new JsonException("GitHub's answer wasn't the expected shape.", e);
        }
    }

    private static Release? ParseUnchecked(JsonElement root)
    {
        var tag = root.GetProperty("tag_name").GetString() ?? "";
        if (!Version.TryParse(tag.TrimStart('v', 'V'), out var version) || Normalize(version) <= CurrentVersion)
            return null;

        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            if (asset.GetProperty("name").GetString() == AssetName)
                return new Release(Normalize(version), tag, asset.GetProperty("browser_download_url").GetString(), asset.GetProperty("size").GetInt64());
        }
        return new Release(Normalize(version), tag, null, 0);
    }

    // Otherwise 1.1.0 and 1.1.0.0 compare as different versions.
    private static Version Normalize(Version version) => new(version.Major, version.Minor, Math.Max(version.Build, 0));

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        // GitHub's API refuses requests without one.
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("PetitFpsUnlocker", CurrentVersion.ToString(3)));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }
}
