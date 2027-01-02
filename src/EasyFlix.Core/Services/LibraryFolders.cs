using System.Text.RegularExpressions;
using EasyFlix.Core.Models;

namespace EasyFlix.Core.Services;

public sealed record FolderAddResult(
    bool Added,
    string? Problem,
    IReadOnlyList<string> Folders,
    IReadOnlyList<string> Removed);

/// <summary>Rules for the list of library folders and the list of folders the user took out.</summary>
public static partial class LibraryFolders
{
    public static FolderAddResult Add(
        IReadOnlyList<string> folders,
        IReadOnlyList<string> removed,
        string path)
    {
        var folder = PathSafety.Normalize(path);
        string? problem = null;
        if (EasyFlixSafetyPolicy.IsHardExcluded(folder))
            problem = "This folder is on your list of folders to skip.";
        else if (folders.FirstOrDefault(existing => Same(existing, folder)) is { } same)
            problem = $"{same} is already added.";
        else if (folders.FirstOrDefault(existing => PathSafety.IsSameOrDescendant(folder, existing)) is { } parent)
            problem = $"Already covered by {parent}.";
        else if (folders.FirstOrDefault(existing => PathSafety.IsSameOrDescendant(existing, folder)) is { } child)
            problem = $"This includes {child}, which is already added. Remove that one first.";

        if (problem is not null)
            return new(false, problem, folders, removed);

        // The catalog compares stored folder names exactly, so a returning folder keeps its old spelling.
        var spelling = removed.FirstOrDefault(old => Same(old, folder)) ?? folder;
        return new(true, null, [.. folders, spelling], removed.Where(old => !Same(old, folder)).ToArray());
    }

    public static (IReadOnlyList<string> Folders, IReadOnlyList<string> Removed) Remove(
        IReadOnlyList<string> folders,
        IReadOnlyList<string> removed,
        string path)
    {
        var spelling = folders.FirstOrDefault(existing => Same(existing, path)) ?? PathSafety.Normalize(path);
        return (
            folders.Where(existing => !Same(existing, path)).ToArray(),
            [.. removed.Where(old => !Same(old, path)), spelling]);
    }

    /// <summary>Takes folders off the removed list when a prepared list names files inside them.</summary>
    public static IReadOnlyList<string> Restore(IReadOnlyList<string> removed, IReadOnlyCollection<string> files)
        => removed.Where(folder => !files.Any(file => PathSafety.IsSameOrDescendant(file, folder))).ToArray();

    public static string BackAgain(IReadOnlyList<string> folders) => folders.Count switch
    {
        0 => string.Empty,
        1 => $"{Short(folders[0])} is back in EasyFlix.",
        _ => $"{folders.Count} folders are back in EasyFlix."
    };

    /// <summary>Why a folder can't go on the list of folders to skip, or null when it can.</summary>
    public static string? WhyNotSkip(IReadOnlyList<string> folders, IReadOnlyList<string> skipped, string path)
    {
        var folder = PathSafety.Normalize(path);
        if (folders.FirstOrDefault(existing => Same(existing, folder)) is { } same)
            return $"{same} is one of your folders. Remove it from the list instead.";
        if (folders.FirstOrDefault(existing => PathSafety.IsSameOrDescendant(existing, folder)) is { } child)
            return $"This includes {child}, one of your folders. Choose a folder inside it.";
        if (skipped.FirstOrDefault(old => PathSafety.IsSameOrDescendant(folder, old)) is { } parent)
            return $"Already skipped with {parent}.";
        return folders.Any(existing => PathSafety.IsSameOrDescendant(folder, existing))
            ? null
            : $"{folder} is not inside one of your folders, so EasyFlix never looks there anyway.";
    }

    /// <summary>What a folder holds, in one line.</summary>
    public static string Contents(CatalogRootSummary folder)
    {
        var parts = new[] { Count(folder.Movies, "movie", "movies"), Count(folder.TvShows, "show", "shows"), Count(folder.Anime, "anime", "anime") };
        var text = string.Join(", ", parts.OfType<string>());
        if (text.Length == 0) return folder.IsOnline ? "No videos found" : "Connect it to see what is inside";
        return folder.IsOnline ? text : text + ", connect it to play them";

        static string? Count(int number, string one, string many) => number == 0 ? null : $"{number:N0} {(number == 1 ? one : many)}";
    }

    /// <summary>A path that fits a row. The end tells folders apart, so the middle goes.</summary>
    public static string Short(string path)
    {
        const int fits = 48;
        if (path.Length <= fits) return path;
        var root = Path.GetPathRoot(path) ?? string.Empty;
        var parts = path[root.Length..].Split('\\', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return path;
        var start = root.TrimEnd('\\') + @"\…";
        var end = @"\" + parts[^1];
        for (var i = parts.Length - 2; i > 0 && start.Length + end.Length + parts[i].Length + 1 <= fits; i--) end = @"\" + parts[i] + end;
        return start + end;
    }

    public static IReadOnlyList<string> Effective(
        IEnumerable<string> configured,
        IReadOnlyCollection<string> known,
        IReadOnlyCollection<string> removed)
        => configured
            .Select(folder => known.FirstOrDefault(stored => Same(stored, folder)) ?? PathSafety.Normalize(folder))
            .Concat(known)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(folder => !removed.Any(old => Same(old, folder)))
            .ToArray();

    public static string[] Parse(string? value)
        => Separator().Split(value ?? string.Empty)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(PathSafety.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static string Format(IEnumerable<string> folders) => string.Join(Environment.NewLine, folders);

    private static bool Same(string left, string right)
        => PathSafety.Normalize(left).Equals(PathSafety.Normalize(right), StringComparison.OrdinalIgnoreCase);

    // A semicolon is allowed in a folder name, so it only separates when a full path follows.
    [GeneratedRegex(@"[\r\n]+|;(?=\s*(?:[A-Za-z]:[\\/]|\\\\))")]
    private static partial Regex Separator();
}
