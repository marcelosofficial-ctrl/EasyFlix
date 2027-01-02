using System.Net;
using System.Security.Cryptography;
using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

/// <summary>A new version is only offered from the project's own release page, and only started when it is the published file.</summary>
public sealed class UpdateCheckTests : IDisposable
{
    private static readonly Version Mine = new(1, 5, 0);
    private static readonly byte[] Installer = [.. Enumerable.Range(0, 300_000).Select(n => (byte)n)];
    private readonly string _folder = Directory.CreateTempSubdirectory("easyflix-update-").FullName;

    [Theory]
    [InlineData("v1.5.1", true)]
    [InlineData("v1.10.0", true)]
    [InlineData("v2.0.0", true)]
    [InlineData("v1.5.0", false)]
    [InlineData("v1.4.0", false)]
    [InlineData("nightly", false)]
    public void OnlyANewerVersionIsOffered(string tag, bool isNew)
        => Assert.Equal(isNew, UpdateCheck.Find(Release(tag), Mine) is not null);

    [Fact]
    public void TheInstallerIsTakenAndNotThePortableFile()
    {
        var found = UpdateCheck.Find(Release("v1.6.0"), Mine)!;
        Assert.Equal(("1.6.0", "EasyFlix-Setup-1.6.0.exe", Installer.Length), (found.Name, Path.GetFileName(found.Installer!.AbsolutePath), (int)found.Size));
        Assert.Equal("https://github.com/marcelosofficial-ctrl/EasyFlix/releases/tag/v1.6.0", found.Page.AbsoluteUri);
    }

    [Theory]
    [InlineData("https://github.com/marcelosofficial-ctrl/EasyFlix/releases/", "https://example.com/")]
    [InlineData("https://github.com/marcelosofficial-ctrl/EasyFlix/releases/", "http://github.com/marcelosofficial-ctrl/EasyFlix/releases/")]
    [InlineData("https://github.com/marcelosofficial-ctrl/EasyFlix/releases/", "https://github.com/marcelosofficial-ctrl/EasyFlix.evil/releases/")]
    [InlineData("\"sha256:", "\"md5:")]
    [InlineData("EasyFlix-Setup-", "Something-")]
    public void AFileFromElsewhereOrWithoutItsFingerprintIsNotDownloaded_TheReleasePageIsShownInstead(string right, string wrong)
    {
        var found = UpdateCheck.Find(Release("v1.6.0").Replace(right, wrong), Mine)!;
        Assert.Null(found.Installer);
        Assert.Equal("https://github.com/marcelosofficial-ctrl/EasyFlix/releases/tag/v1.6.0", found.Page.AbsoluteUri);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html>")]
    [InlineData("[]")]
    [InlineData("""{"message":"Not Found"}""")]
    [InlineData("""{"tag_name":5,"assets":7}""")]
    public void AnAnswerThatIsNoReleaseIsAProblemAndNotUpToDate(string answer)
        => Assert.Throws<InvalidDataException>(() => UpdateCheck.Find(answer, Mine));

    [Fact]
    public async Task ThePublishedFileArrives()
    {
        var steps = new List<double>();
        var file = await UpdateCheck.DownloadAsync(Internet(Installer), UpdateCheck.Find(Release("v1.6.0"), Mine)!, _folder, steps.Add);
        Assert.Equal(Installer, await File.ReadAllBytesAsync(file));
        Assert.Equal("EasyFlix-Setup-1.6.0.exe", Path.GetFileName(file));
        Assert.Equal(1, steps[^1]);
        Assert.Equal(steps.Order(), steps);
        // Twice works as well.
        Assert.Equal(file, await UpdateCheck.DownloadAsync(Internet(Installer), UpdateCheck.Find(Release("v1.6.0"), Mine)!, _folder, steps.Add));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public async Task AnotherOrACutFileIsNotKept(int change)
    {
        byte[] wrong = change > 0 ? [.. Installer, 1] : Installer[..^1];
        await Assert.ThrowsAsync<InvalidDataException>(() => UpdateCheck.DownloadAsync(Internet(wrong), UpdateCheck.Find(Release("v1.6.0"), Mine)!, _folder, _ => { }));
        Assert.Empty(Directory.GetFiles(_folder));
    }

    private static HttpClient Internet(byte[] file) => new(new Answer(file));

    private static string Release(string tag) => $$"""
        {"tag_name":"{{tag}}","assets":[
        {"name":"EasyFlix-{{tag}}-win-x64.exe","size":5,"digest":"sha256:{{new string('a', 64)}}","browser_download_url":"https://github.com/marcelosofficial-ctrl/EasyFlix/releases/download/{{tag}}/EasyFlix-{{tag}}-win-x64.exe"},
        {"name":"EasyFlix-Setup-{{tag.TrimStart('v')}}.exe","size":{{Installer.Length}},"digest":"sha256:{{Convert.ToHexString(SHA256.HashData(Installer)).ToLowerInvariant()}}","browser_download_url":"https://github.com/marcelosofficial-ctrl/EasyFlix/releases/download/{{tag}}/EasyFlix-Setup-{{tag.TrimStart('v')}}.exe"}]}
        """;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private sealed class Answer(byte[] file) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(file) });
    }
}
