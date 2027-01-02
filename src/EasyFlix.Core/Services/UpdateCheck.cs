using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace EasyFlix.Core.Services;

/// <param name="Installer">Null if there is nothing safe to download. Then the page is for the user.</param>
public sealed record NewVersion(string Name, Uri Page, Uri? Installer, string Sha256, long Size);

/// <summary>Reads the public release page. Nothing is sent, and nothing starts by itself.</summary>
public static class UpdateCheck
{
    private const string Project = "https://github.com/marcelosofficial-ctrl/EasyFlix/releases/";
    private static readonly Uri Newest = new("https://api.github.com/repos/marcelosofficial-ctrl/EasyFlix/releases/latest");

    /// <returns>The newer version, or null if this is the newest.</returns>
    public static async Task<NewVersion?> AskAsync(HttpClient http, Version mine, CancellationToken cancellationToken = default)
    {
        using var question = new HttpRequestMessage(HttpMethod.Get, Newest);
        question.Headers.UserAgent.Add(new ProductInfoHeaderValue("EasyFlix", mine.ToString()));
        using var answer = await http.SendAsync(question, cancellationToken);
        answer.EnsureSuccessStatusCode();
        return Find(await answer.Content.ReadAsStringAsync(cancellationToken), mine);
    }

    /// <exception cref="InvalidDataException">The answer is not a release.</exception>
    public static NewVersion? Find(string release, Version mine)
    {
        try
        {
            using var json = JsonDocument.Parse(release);
            var tag = json.RootElement.GetProperty("tag_name").GetString() ?? string.Empty;
            if (!Version.TryParse(tag.TrimStart('v'), out var version) || version <= mine) return null;

            var page = new Uri($"{Project}tag/{tag}");
            foreach (var file in json.RootElement.GetProperty("assets").EnumerateArray())
            {
                var address = file.GetProperty("browser_download_url").GetString()!;
                var print = file.TryGetProperty("digest", out var digest) && digest.GetString() is { } text && text.StartsWith("sha256:", StringComparison.Ordinal) ? text[7..] : string.Empty;
                if (print.Length == 64 && address == $"{Project}download/{tag}/EasyFlix-Setup-{version}.exe")
                    return new(version.ToString(), page, new Uri(address), print, file.GetProperty("size").GetInt64());
            }
            return new(version.ToString(), page, null, string.Empty, 0);
        }
        catch (Exception problem) when (problem is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            throw new InvalidDataException("GitHub gave an answer EasyFlix does not understand.", problem);
        }
    }

    /// <summary>Downloads the installer and keeps it only if it is exactly the published file.</summary>
    /// <param name="progress">From 0 to 1.</param>
    public static async Task<string> DownloadAsync(HttpClient http, NewVersion version, string folder, Action<double> progress, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, $"EasyFlix-Setup-{version.Name}.exe");
        try
        {
            using var answer = await http.GetAsync(version.Installer, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            answer.EnsureSuccessStatusCode();
            await using var from = await answer.Content.ReadAsStreamAsync(cancellationToken);
            await using var to = File.Create(file);
            using var print = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var part = new byte[128 * 1024];
            for (long done = 0; await from.ReadAsync(part, cancellationToken) is > 0 and var read;)
            {
                await to.WriteAsync(part.AsMemory(0, read), cancellationToken);
                print.AppendData(part, 0, read);
                done += read;
                // A file that never ends must not fill the disk.
                if (done > version.Size) break;
                progress((double)done / version.Size);
            }
            if (!Convert.ToHexString(print.GetHashAndReset()).Equals(version.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The download is not the published file, so EasyFlix did not keep it.");
            return file;
        }
        catch
        {
            File.Delete(file);
            throw;
        }
    }
}
