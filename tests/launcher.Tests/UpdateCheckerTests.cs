using System.Text.Json;
using PetitFpsUnlocker.Updates;

namespace PetitFpsUnlocker.Tests;

public class UpdateCheckerTests
{
    private const string Url = "https://github.com/capibawa/petit-fps-unlocker/releases/download/v99.0.0/PetitFpsUnlocker.exe";
    private const string Sha256 = "6c718c4de0e857ea430deb79a2b3ac26a8cfb80fe282a9552039e4e8c0721a60";

    [Fact]
    public void ANewerReleaseWithTheExeCanBeInstalled()
    {
        var release = Parse($$"""
            { "tag_name": "v99.0.0", "assets": [
                { "name": "notes.txt", "browser_download_url": "https://example.com/notes.txt", "digest": null },
                { "name": "PetitFpsUnlocker.exe", "browser_download_url": "{{Url}}", "digest": "sha256:{{Sha256.ToUpperInvariant()}}" } ] }
            """);

        Assert.Equal(new Release(new Version(99, 0, 0), "v99.0.0", new ReleaseExe(Url, Sha256)), release);
        Assert.Equal("capibawa/petit-fps-unlocker/releases/tag/v99.0.0", release!.PagePath);
    }

    [Fact]
    public void ANewerReleaseWithoutTheExeHasNoDownload()
    {
        var release = Parse("""{ "tag_name": "v99.0", "assets": [] }""");

        Assert.Equal(new Version(99, 0, 0), release!.Version);
        Assert.Null(release.Exe);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"sha512:" + Sha256 + "\"")]
    [InlineData("\"sha256:abc\"")]
    [InlineData("\"sha256:" + Sha256 + "zz\"")]
    public void AnExeWithoutAUsableSha256CannotBeInstalled(string digest)
    {
        var release = Parse($$"""
            { "tag_name": "v99.0.0", "assets": [
                { "name": "PetitFpsUnlocker.exe", "browser_download_url": "{{Url}}", "digest": {{digest}} } ] }
            """);

        Assert.Null(release!.Exe);
    }

    [Fact]
    public void TheCurrentVersionIsNotNewerEvenWithAFourthPart() =>
        Assert.Null(Parse($$"""{ "tag_name": "v{{UpdateChecker.CurrentVersion.ToString(3)}}.0", "assets": [] }"""));

    [Fact]
    public void AnOlderReleaseIsNotOffered() =>
        Assert.Null(Parse("""{ "tag_name": "v0.9.0", "assets": [] }"""));

    [Fact]
    public void ATagThatIsNotAVersionIsIgnored() =>
        Assert.Null(Parse("""{ "tag_name": "nightly", "assets": [] }"""));

    [Fact]
    public void AnAnswerOfTheWrongShapeIsAJsonError()
    {
        Assert.Throws<JsonException>(() => Parse("""{ "tag_name": "v99.0.0" }"""));
        Assert.Throws<JsonException>(() => Parse("""{ "tag_name": 5, "assets": [] }"""));
    }

    private static Release? Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return UpdateChecker.Parse(document.RootElement);
    }
}
