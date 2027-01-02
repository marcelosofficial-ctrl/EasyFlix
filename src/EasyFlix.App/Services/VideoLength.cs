using System.IO;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Services;

/// <summary>How long a video is, in seconds. Windows knows it for most files, FFprobe for the rest if it is installed.</summary>
public static class VideoLength
{
    public static Task<double?> ReadAsync(string path, CancellationToken cancellationToken)
        => Task.Run(async () =>
        {
            if (FromWindows(path) is { } known) return known;
            if (!await CatalogMediaProbeService.IsAvailableAsync(cancellationToken: cancellationToken)) return null;
            try { return (await CatalogMediaProbeService.DurationAsync(path, cancellationToken: cancellationToken))?.TotalSeconds; }
            catch (InvalidOperationException) { return null; }
        }, cancellationToken);

    private static double? FromWindows(string path)
    {
        try
        {
            if (Type.GetTypeFromProgID("Shell.Application") is not { } type || Activator.CreateInstance(type) is not { } explorer) return null;
            dynamic? file = ((dynamic)explorer).NameSpace(Path.GetDirectoryName(path))?.ParseName(Path.GetFileName(path));
            // In steps of 100 nanoseconds.
            return file?.ExtendedProperty("System.Media.Duration") is { } length && Convert.ToDouble(length) is > 0 and var steps ? steps / 10_000_000 : null;
        }
        catch (Exception problem) when (problem is System.Runtime.InteropServices.COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or InvalidCastException or FormatException)
        {
            return null;
        }
    }
}
