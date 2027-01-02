using EasyFlix.Core.Models;

namespace EasyFlix.Core.Services;

/// <summary>The line under a poster, and what a screen reader says for the whole card.</summary>
public static class CardText
{
    public static string Caption(CatalogTitleSummary title, IReadOnlyCollection<string>? drives = null)
        => Problem(title, drives) ?? Fact(title) ?? title.KindLabel;

    public static string Spoken(CatalogTitleSummary title, IReadOnlyCollection<string>? drives = null)
    {
        var kind = title.Kind switch { MediaKind.TvShow => "TV show", MediaKind.Anime => "anime", _ => "movie" };
        return string.Join(", ", new[] { title.DisplayTitle, kind, Fact(title), Problem(title, drives) }.Where(part => part is not null));
    }

    private static string? Fact(CatalogTitleSummary title) => title switch
    {
        { Kind: MediaKind.Movie } => string.IsNullOrWhiteSpace(title.Year) ? null : title.Year,
        { SeasonCount: 1 } => "1 season",
        { SeasonCount: > 1 } => $"{title.SeasonCount} seasons",
        _ => null
    };

    private static string? Problem(CatalogTitleSummary title, IReadOnlyCollection<string>? drives)
        => Problem(title.Availability, title.RequiredRootPath, drives);

    /// <summary>Why something cannot play right now, or null when it can.</summary>
    public static string? Problem(CatalogAvailability availability, string? rootPath, IReadOnlyCollection<string>? drives = null)
    {
        if (availability == CatalogAvailability.Online) return null;
        if (availability == CatalogAvailability.Missing) return "File not found";

        var root = Path.GetPathRoot(rootPath);
        if (string.IsNullOrEmpty(root)) return "Drive not connected";
        if (root.StartsWith(@"\\", StringComparison.Ordinal)) return $"{root} not connected";
        // The drive is there, so only the folder is gone.
        return (drives ?? Environment.GetLogicalDrives()).Contains(root, StringComparer.OrdinalIgnoreCase)
            ? "Folder not found"
            : $"Drive {root.TrimEnd('\\')} not connected";
    }
}
