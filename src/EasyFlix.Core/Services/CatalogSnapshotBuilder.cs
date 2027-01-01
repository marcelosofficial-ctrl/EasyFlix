using EasyFlix.Core.Models;

namespace EasyFlix.Core.Services;

public sealed class CatalogSnapshotBuilder
{
    public CatalogRootSnapshot BuildRoot(string rootPath, IReadOnlyCollection<MediaItem> items)
    {
        var root = PathSafety.Normalize(rootPath);
        var titles = new Dictionary<string, CatalogTitleRecord>(StringComparer.OrdinalIgnoreCase);
        var seasons = new Dictionary<string, CatalogSeasonRecord>(StringComparer.OrdinalIgnoreCase);
        var episodes = new Dictionary<string, CatalogEpisodeRecord>(StringComparer.OrdinalIgnoreCase);
        var files = new Dictionary<string, CatalogFileRecord>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in items.OrderBy(item => item.SourcePath, StringComparer.OrdinalIgnoreCase))
        {
            if (EasyFlixSafetyPolicy.IsHardExcluded(item.SourcePath)) continue;

            if (item.Kind == MediaKind.Movie)
            {
                AddMovie(root, item, titles, files);
                continue;
            }

            AddSeries(root, item, titles, seasons, episodes, files);
        }

        return new CatalogRootSnapshot(
            root,
            titles.Values.OrderBy(title => title.SortTitle, StringComparer.OrdinalIgnoreCase).ToArray(),
            seasons.Values.OrderBy(season => season.SeasonNumber ?? int.MaxValue).ThenBy(season => season.Label, StringComparer.OrdinalIgnoreCase).ToArray(),
            episodes.Values.OrderBy(episode => episode.SortKey, StringComparer.OrdinalIgnoreCase).ToArray(),
            files.Values.OrderBy(file => file.Path, StringComparer.OrdinalIgnoreCase).ToArray());
    }

    private static void AddMovie(
        string root,
        MediaItem item,
        IDictionary<string, CatalogTitleRecord> titles,
        IDictionary<string, CatalogFileRecord> files)
    {
        if (item.IsFolder) return;
        var display = string.IsNullOrWhiteSpace(item.Title) ? item.SuggestedName : item.Title;
        // Every phone has an IMG_0001, so a home video is known by its place in the folder.
        var titleId = CatalogIdentity.TitleId(MediaKind.Movie, HomeVideo.IsMatch(display) ? Path.GetRelativePath(root, item.SourcePath) : display, item.Year);
        titles[titleId] = new CatalogTitleRecord(
            titleId,
            MediaKind.Movie,
            display,
            display,
            item.Year,
            string.Empty,
            item.Quality,
            item.ArtworkPath,
            null);

        foreach (var video in Videos(item))
            AddFile(root, video, titleId, null, null, item.Quality, files);
    }

    private static void AddSeries(
        string root,
        MediaItem item,
        IDictionary<string, CatalogTitleRecord> titles,
        IDictionary<string, CatalogSeasonRecord> seasons,
        IDictionary<string, CatalogEpisodeRecord> episodes,
        IDictionary<string, CatalogFileRecord> files)
    {
        var display = string.IsNullOrWhiteSpace(item.SeriesTitle)
            ? MediaNameParser.FindSeriesTitle(item.OriginalName)
            : item.SeriesTitle;
        if (string.IsNullOrWhiteSpace(display)) display = MediaNameParser.CleanTitle(item.OriginalName);
        if (string.IsNullOrWhiteSpace(display)) display = "Unsorted series";

        var titleId = CatalogIdentity.SeriesTitleId(display);
        if (!titles.TryGetValue(titleId, out var existing))
        {
            titles[titleId] = new CatalogTitleRecord(
                titleId,
                item.Kind,
                display,
                display,
                null,
                string.Empty,
                item.Quality,
                item.ArtworkPath,
                null);
        }
        else if (existing.Kind != MediaKind.Anime && item.Kind == MediaKind.Anime)
        {
            titles[titleId] = new CatalogTitleRecord(
                titleId,
                MediaKind.Anime,
                display,
                display,
                null,
                string.Empty,
                item.Quality,
                item.ArtworkPath,
                null);
        }

        var videos = Videos(item);
        for (var index = 0; index < videos.Count; index++)
            AddEpisodeFile(root, item, titleId, videos[index], index, seasons, episodes, files);
    }

    /// <summary>Items made by hand name only a file or a folder.</summary>
    private static IReadOnlyList<FoundVideo> Videos(MediaItem item)
    {
        if (item.Videos.Count > 0) return item.Videos;
        var folder = item.IsFolder ? item.SourcePath : Path.GetDirectoryName(item.SourcePath)!;
        var files = item.IsFolder
            ? Directory.Exists(folder) ? Directory.EnumerateFiles(folder).Where(MediaNameParser.IsVideo).Order(StringComparer.OrdinalIgnoreCase).ToArray() : []
            : new[] { item.SourcePath };
        var names = new FolderNames(folder, item.SourceRoot, files);
        return files.Select(path =>
        {
            var info = new FileInfo(path);
            var (season, episode) = names.Number(path);
            return new FoundVideo(path, info.Exists ? info.Length : 0, info.Exists ? info.LastWriteTimeUtc : default, season ?? (episode is null ? ParseSeasonNumber(item.SeasonLabel) : 1), episode);
        }).ToArray();
    }

    private static void AddEpisodeFile(
        string root,
        MediaItem item,
        string titleId,
        FoundVideo video,
        int fallbackIndex,
        IDictionary<string, CatalogSeasonRecord> seasons,
        IDictionary<string, CatalogEpisodeRecord> episodes,
        IDictionary<string, CatalogFileRecord> files)
    {
        var (path, _, _, seasonNumber, episodeNumber) = video;
        if (EasyFlixSafetyPolicy.IsHardExcluded(path)) return;

        var seasonLabel = seasonNumber switch
        {
            0 => "Specials",
            int number when number > 0 => $"Season {number}",
            _ => string.IsNullOrWhiteSpace(item.SeasonLabel) || item.SeasonLabel.Equals("Episodes", StringComparison.OrdinalIgnoreCase)
                ? "Unassigned"
                : item.SeasonLabel
        };

        var seasonId = CatalogIdentity.SeasonId(titleId, seasonNumber, seasonLabel);
        seasons[seasonId] = new CatalogSeasonRecord(seasonId, titleId, seasonNumber, seasonLabel);

        var fileName = Path.GetFileName(path);
        var episodeId = CatalogIdentity.EpisodeId(seasonId, episodeNumber, fileName);
        var clean = MediaNameParser.CleanTitle(fileName);
        var display = episodeNumber is null
            ? (string.IsNullOrWhiteSpace(clean) ? $"Episode {fallbackIndex + 1}" : clean)
            : $"Episode {episodeNumber}";
        var sortKey = $"{seasonNumber ?? 9999:D4}|{episodeNumber ?? 9999:D4}|{fileName}";

        episodes[episodeId] = new CatalogEpisodeRecord(episodeId, titleId, seasonId, episodeNumber, display, sortKey);
        AddFile(root, video, titleId, seasonId, episodeId, MediaNameParser.FindQuality(fileName), files);
    }

    private static void AddFile(
        string root,
        FoundVideo video,
        string titleId,
        string? seasonId,
        string? episodeId,
        string quality,
        IDictionary<string, CatalogFileRecord> files)
    {
        if (EasyFlixSafetyPolicy.IsHardExcluded(video.Path)) return;
        var id = CatalogIdentity.FileId(video.Path);
        files[id] = new CatalogFileRecord(id, titleId, seasonId, episodeId, root, PathSafety.Normalize(video.Path), quality, video.Size, video.LastWrite);
    }

    private static int? ParseSeasonNumber(string? label)
    {
        if (string.IsNullOrWhiteSpace(label)) return null;
        if (label.Equals("Specials", StringComparison.OrdinalIgnoreCase)) return 0;
        var digits = new string(label.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out var number) ? number : null;
    }
}
