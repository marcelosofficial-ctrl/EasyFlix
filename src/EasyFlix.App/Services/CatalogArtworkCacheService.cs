using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Media.Imaging;
using EasyFlix.App.Infrastructure;

namespace EasyFlix.App.Services;

/// <summary>Keeps the pictures of the library in the EasyFlix folder, never next to the media files.</summary>
public sealed class CatalogArtworkCacheService(HttpClient httpClient)
{
    private const int MaxArtworkBytes = 10_000_000;

    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EasyFlix", "artwork");

    /// <param name="role">Null for a poster, or what else the picture is for.</param>
    public async Task<string?> SaveAsync(
        string titleId,
        string? role,
        Uri? imageUrl,
        CancellationToken cancellationToken = default)
    {
        if (imageUrl is null) return null;

        var folder = Folder;
        var sourceHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(imageUrl.AbsoluteUri)))[..12];
        var roleSegment = string.IsNullOrWhiteSpace(role) ? string.Empty : role + "-";
        var name = Path.Combine(folder, $"{titleId}-{roleSegment}{sourceHash}");
        if (new[] { ".jpg", ".png" }.Select(type => name + type).FirstOrDefault(File.Exists) is { } saved) return saved;

        using var response = await httpClient.GetAsync(
            imageUrl,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength is > MaxArtworkBytes)
            throw new InvalidDataException("Artwork response exceeded the EasyFlix size limit.");

        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        while (true)
        {
            var read = await input.ReadAsync(chunk.AsMemory(), cancellationToken);
            if (read == 0) break;
            if (buffer.Length + read > MaxArtworkBytes)
                throw new InvalidDataException("Artwork response exceeded the EasyFlix size limit.");
            buffer.Write(chunk, 0, read);
        }

        if (buffer.Length < 1_000)
            throw new InvalidDataException("Artwork response was too small to be a useful poster.");

        // Reading it proves that it is a picture.
        buffer.Position = 0;
        var decoder = BitmapDecoder.Create(
            buffer,
            BitmapCreateOptions.PreservePixelFormat,
            BitmapCacheOption.OnLoad);
        // A photo saved again as PNG would be about ten times as large.
        var destination = name + (decoder is JpegBitmapDecoder ? ".jpg" : ".png");

        Directory.CreateDirectory(folder);
        var temporary = $"{destination}.{Guid.NewGuid():N}.tmp";
        await using (var output = File.Create(temporary))
        {
            if (decoder is JpegBitmapDecoder or PngBitmapDecoder)
            {
                buffer.Position = 0;
                await buffer.CopyToAsync(output, cancellationToken);
            }
            else
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(decoder.Frames[0]));
                encoder.Save(output);
            }
        }
        File.Move(temporary, destination, overwrite: true);
        ArtworkCache.Announce(destination);
        return destination;
    }
}
