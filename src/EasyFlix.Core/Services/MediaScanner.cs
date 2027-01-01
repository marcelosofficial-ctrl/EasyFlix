using System.Text.RegularExpressions;
using EasyFlix.Core.Models;
using EasyFlix.Core;

namespace EasyFlix.Core.Services;

/// <summary>Finds the videos in the added folders. Every folder is read once; files are never opened.</summary>
public sealed class MediaScanner
{
    private static readonly Regex CameraClipName = new(
        @"^MVI(?:[_ -]?\d{3,})$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Stops at the first video, so it is quick unless there is none.</summary>
    public static bool HasVideos(string folder)
        => Folders(folder, EasyFlixSafetyPolicy.MergeExclusions([]).Select(PathSafety.Normalize).ToArray()).Any(found => found.Videos.Count > 0);

    public async Task<IReadOnlyList<MediaItem>> ScanAsync(
        ScanOptions options,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        return await Task.Run(() => Scan(options, progress, cancellationToken), cancellationToken);
    }

    private static IReadOnlyList<MediaItem> Scan(
        ScanOptions options,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var exclusions = EasyFlixSafetyPolicy.MergeExclusions(options.ExcludedPaths)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(PathSafety.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var results = new List<MediaItem>();
        var candidateRoots = options.SourceRoots
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(PathSafety.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path.Length)
            .ToArray();
        var roots = candidateRoots
            .Where(candidate => !candidateRoots.Any(parent =>
                parent.Length < candidate.Length && PathSafety.IsSameOrDescendant(candidate, parent)))
            .ToArray();

        foreach (var root in roots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!Directory.Exists(root) || PathSafety.IsExcluded(root, exclusions)) continue;
            progress?.Report($"Scanning {root}");

            var removable = IsRemovable(root);
            foreach (var (folder, videos) in Folders(root, exclusions))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (videos.Count > 0) results.AddRange(ReadFolder(folder, root, videos, removable));
            }
        }

        return results
            .OrderBy(item => item.Kind)
            .ThenBy(item => item.SuggestedName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static IEnumerable<MediaItem> ReadFolder(string folder, string root, IReadOnlyList<FoundVideo> videos, bool removable)
    {
        var names = new FolderNames(folder, root, videos.Select(video => video.Path));
        var episodes = videos.Where(video => names.IsEpisode(video.Path)).ToArray();
        // A clip without a number between the episodes of one series belongs to it. A movie has a year.
        if (episodes.Length > 1 && !names.IsMixed)
            episodes = videos.Where(video => episodes.Contains(video) || (MediaNameParser.FindYear(video.Path) is null && !HomeVideo.IsMatch(video.Path))).ToArray();

        foreach (var video in videos.Except(episodes))
        {
            var (title, year) = names.Movie(video.Path);
            yield return new MediaItem
            {
                SourcePath = video.Path,
                SourceRoot = root,
                OriginalName = Path.GetFileName(video.Path),
                Title = title,
                Year = year,
                Quality = MediaNameParser.FindQuality(Path.GetFileName(video.Path)),
                Kind = MediaKind.Movie,
                IsRemovable = removable,
                VideoCount = 1,
                Videos = [video],
                SuggestedName = year is null
                    ? MediaNameParser.BuildDisplayName(title, MediaKind.Movie, removable, Path.GetFileName(folder))
                    : MediaNameParser.DisplayName(title, year, MediaNameParser.FindQuality(Path.GetFileName(video.Path)), removable)
            };
        }

        foreach (var group in episodes.Length > 1 && !names.IsMixed ? [episodes] : episodes.Select(video => new[] { video }))
        {
            var isFolder = group.Length > 1;
            var first = group[0].Path;
            var name = Path.GetFileName(isFolder ? folder : first);
            yield return new MediaItem
            {
                SourcePath = isFolder ? folder : first,
                SourceRoot = root,
                OriginalName = name,
                Year = MediaNameParser.FindYear(name),
                Quality = MediaNameParser.FindQuality(name),
                Kind = group.Any(video => names.IsAnime(Path.GetFileName(video.Path))) ? MediaKind.Anime : MediaKind.TvShow,
                IsFolder = isFolder,
                IsRemovable = removable,
                VideoCount = group.Length,
                Videos = group.Select(video => names.Number(video.Path) is var number ? video with { Season = number.Season ?? (number.Episode is null ? null : 1), Episode = number.Episode } : video).ToArray(),
                SeriesTitle = names.SeriesTitle(first),
                SeasonLabel = names.SeasonLabel(first),
                SuggestedName = MediaNameParser.BuildDisplayName(name, MediaKind.TvShow, removable, isFolder ? null : Path.GetFileName(folder))
            };
        }
    }

    public static bool IsIgnoredCameraClip(string path)
        => CameraClipName.IsMatch(Path.GetFileNameWithoutExtension(path));

    /// <summary>Folders that cannot be read, and links to other folders, are left out.</summary>
    private static IEnumerable<(string Folder, IReadOnlyList<FoundVideo> Videos)> Folders(string root, IReadOnlyCollection<string> exclusions)
    {
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (PathSafety.IsExcluded(current, exclusions)) continue;
            var videos = new List<FoundVideo>();
            try
            {
                foreach (var entry in new DirectoryInfo(current).EnumerateFileSystemInfos())
                {
                    if (entry is FileInfo file)
                    {
                        if (MediaNameParser.IsVideo(file.Name) && !IsIgnoredCameraClip(file.Name) && !PathSafety.IsExcluded(file.FullName, exclusions))
                            videos.Add(new FoundVideo(file.FullName, file.Length, file.LastWriteTimeUtc));
                    }
                    else if ((entry.Attributes & FileAttributes.ReparsePoint) == 0)
                    {
                        pending.Push(entry.FullName);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
            videos.Sort((one, other) => StringComparer.OrdinalIgnoreCase.Compare(one.Path, other.Path));
            yield return (current, videos);
        }
    }

    private static bool IsRemovable(string path)
    {
        try
        {
            var root = Path.GetPathRoot(path);
            return root is not null && new DriveInfo(root).DriveType == DriveType.Removable;
        }
        catch { return false; }
    }
}
