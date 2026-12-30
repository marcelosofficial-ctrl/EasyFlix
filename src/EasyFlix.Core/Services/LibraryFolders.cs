using System.Text.RegularExpressions;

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
