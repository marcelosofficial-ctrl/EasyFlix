namespace EasyFlix.Core.Services;

/// <summary>What the user dropped on the window: folders to add, or one prepared list.</summary>
/// <param name="Video">The name of the video when only one was dropped, so EasyFlix can say why it offers a folder.</param>
public sealed record DroppedMedia(IReadOnlyList<string> Folders, string? Video = null, string? List = null)
{
    public static DroppedMedia Read(IReadOnlyList<string> paths, Func<string, bool>? isFolder = null)
    {
        isFolder ??= Directory.Exists;
        if (paths.Count == 1 && !isFolder(paths[0]) && IsList(paths[0])) return new([], List: paths[0]);

        var folders = paths
            .Select(path => isFolder(path) ? path : MediaNameParser.IsVideo(path) ? Path.GetDirectoryName(path) : null)
            .OfType<string>()
            .Select(PathSafety.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return new(
            folders.Where(folder => !folders.Any(other => other.Length < folder.Length && PathSafety.IsSameOrDescendant(folder, other))).ToArray(),
            paths.Count == 1 && folders.Length == 1 && !isFolder(paths[0]) ? Path.GetFileName(paths[0]) : null);
    }

    private static bool IsList(string path)
        => MediaHandoffLaunchContract.IsDedicatedHandoffPath(path) || Path.GetExtension(path).ToLowerInvariant() is ".txt" or ".json";
}
