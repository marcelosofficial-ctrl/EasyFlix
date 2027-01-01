using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EasyFlix.Core.Models;

namespace EasyFlix.Core.Services;

public enum LibrarySort { Title, RecentlyAdded, Newest }

public enum LibraryShow { Everything, Ready, NotConnected, Unsure }

/// <summary>Which titles a library page shows, and in what order. Titles come in sorted by name.</summary>
public static class LibraryView
{
    public static CatalogTitleSummary[] Arrange(
        IEnumerable<CatalogTitleSummary> titles,
        MediaKind? kind = null,
        IReadOnlySet<string>? onlyIds = null,
        LibraryShow show = LibraryShow.Everything,
        LibrarySort sort = LibrarySort.Title,
        string? query = null)
    {
        var words = (query ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var shown = titles.Where(title =>
            (kind is null || title.Kind == kind)
            && (onlyIds is null || onlyIds.Contains(title.Id))
            && (show is LibraryShow.Everything or LibraryShow.Unsure
                || (title.Availability == CatalogAvailability.Online) == (show == LibraryShow.Ready))
            && Matches(title, words));

        // OrderBy is stable, so equal titles stay in name order.
        return sort switch
        {
            LibrarySort.RecentlyAdded => shown
                .OrderByDescending(title => title.AddedUtc)
                .ThenByDescending(title => title.NewestFileUtc)
                .ToArray(),
            LibrarySort.Newest => shown
                .OrderByDescending(title => int.TryParse(title.Year, out var year) ? year : 0)
                .ToArray(),
            _ => shown.ToArray()
        };
    }

    /// <summary>
    /// The titles Home shows large: ready to play, not watched yet, with artwork and a description.
    /// Which of the good ones appear changes once a day, not with every folder check.
    /// </summary>
    public static CatalogTitleSummary[] Featured(
        IEnumerable<CatalogTitleSummary> titles, IReadOnlySet<string> watchedIds, DateOnly day, int count)
        => titles
            .Where(title => title.Availability == CatalogAvailability.Online)
            .OrderBy(title => HomeVideo.IsMatch(title.DisplayTitle))
            .ThenBy(title => watchedIds.Contains(title.Id))
            .ThenByDescending(title => (Has(title.BackdropPath) ? 1 : 0) + (Has(title.ArtworkPath) ? 1 : 0) + (Has(title.Description) ? 1 : 0))
            .ThenBy(title => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{day:O}{title.Id}"))), StringComparer.Ordinal)
            .Take(count)
            .ToArray();

    /// <summary>True when nothing a page shows has changed. A folder check touches UpdatedUtc on every title.</summary>
    public static bool SameTitles(IReadOnlyList<CatalogTitleSummary> before, IReadOnlyList<CatalogTitleSummary> after)
        => before.Count == after.Count
            && before.Zip(after).All(pair => pair.First with { UpdatedUtc = pair.Second.UpdatedUtc } == pair.Second);

    public static int CountTitles(IEnumerable<MediaItem> items, MediaKind kind)
        => items
            .Where(item => item.Kind == kind)
            .Select(item => kind == MediaKind.Movie || string.IsNullOrWhiteSpace(item.SeriesTitle)
                ? item.SourcePath
                : item.SeriesTitle)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

    private static bool Has(string? text) => !string.IsNullOrWhiteSpace(text);

    private static bool Matches(CatalogTitleSummary title, string[] words)
    {
        if (words.Length == 0) return true;
        var text = $"{title.DisplayTitle} {title.Year} {title.KindLabel}";
        return words.All(word => CultureInfo.InvariantCulture.CompareInfo.IndexOf(
            text, word, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0);
    }
}
