using System.Text.RegularExpressions;

namespace EasyFlix.Core.Services;

/// <summary>
/// What the files of one folder are called, read together with the folders above it. It looks no higher than the folder
/// the user added: what lies above ("D:\Japanese lessons\...") says nothing about the files.
/// </summary>
public sealed partial class FolderNames
{
    private readonly string[] _above;          // names, nearest first, the added folder last
    private readonly bool _isAddedFolder;
    private readonly bool _holdsMovies;
    private readonly bool _isMixed;
    private readonly Dictionary<string, FileName> _files;

    /// <summary>A number that may be an episode, with the text before it and what comes after it.</summary>
    private sealed record LooseNumber(int Value, string Before, string Shape, int Digits);

    private sealed record FileName(string Name, EpisodeMark? Mark, LooseNumber? Number, string Series);

    /// <param name="files">All videos in the folder itself.</param>
    public FolderNames(string folder, string addedFolder, IEnumerable<string> files)
    {
        var added = PathSafety.Normalize(addedFolder);
        var names = new List<string>();
        for (var current = PathSafety.Normalize(folder); current is not null; current = Path.GetDirectoryName(current))
        {
            names.Add(Path.GetFileName(current));
            if (current.Equals(added, StringComparison.OrdinalIgnoreCase)) break;
        }
        _above = names.Where(name => name.Length > 0).ToArray();
        _isAddedFolder = names.Count == 1;
        _holdsMovies = _above.FirstOrDefault(name => MoviesFolder().IsMatch(name) || SeriesFolder().IsMatch(name)) is { } kind && MoviesFolder().IsMatch(kind);
        _files = files.Select(Path.GetFileName).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)
            .ToDictionary(name => name, name => Read(name), StringComparer.OrdinalIgnoreCase);
        // "Arcane S02E05 1080p\a8f3c1d9.mkv": the folder is named after its only episode.
        if (_files.Count == 1 && _files.Values.Single() is { Mark: null } only && !HomeVideo.IsMatch(only.Name)
            && _above.Length > 0 && MediaNameParser.FindEpisodeMark(_above[0]) is { IsCertain: true } mark)
            _files[only.Name] = new FileName(only.Name, mark, null, MediaNameParser.FindSeriesTitle(_above[0]));

        var series = _files.Values.Where(file => file.Mark is not null && HasLetters(file.Series)).Select(file => MediaNameParser.TextOnly(file.Series)).Distinct().ToArray();
        _isMixed = series.Any(one => series.Any(other => !one.Contains(other) && !other.Contains(one)));
    }

    /// <summary>True if a folder for movies is among the folders of a file, up to the added one.</summary>
    public static bool IsInMoviesFolder(string path, string addedFolder)
        => Path.GetRelativePath(Path.GetDirectoryName(PathSafety.Normalize(addedFolder)) ?? addedFolder, Path.GetDirectoryName(path) ?? path)
            .Split(Path.DirectorySeparatorChar).Any(name => MoviesFolder().IsMatch(name));

    /// <summary>True if the folder holds episodes of different series, as a download folder does.</summary>
    public bool IsMixed => _isMixed;

    public bool IsEpisode(string fileName)
    {
        var file = Get(fileName);
        if (HomeVideo.IsMatch(file.Name)) return false;
        if (file.Mark is { IsCertain: true }) return true;
        if (_holdsMovies || NumberedMovie().IsMatch(file.Name)) return false;
        if (IsExtra) return true;
        if (file.Mark is null && MediaNameParser.IsWholeSeason(file.Name)) return true;

        var others = _files.Values.Where(other => other != file).ToArray();
        var year = MediaNameParser.FindYear(file.Name);
        if (file.Mark is { } mark)
            return (mark.Digits > 1 && MediaNameParser.FindYear(file.Name[..mark.Index]) == year)
                || others.Any(other => other.Mark is { } next && next.Episode != mark.Episode && MediaNameParser.FindYear(other.Name) == year
                    && MediaNameParser.TextOnly(other.Series) == MediaNameParser.TextOnly(file.Series));
        if (file.Number is not { } number || year is not null) return false;

        // One loose number can be part of a title: 12 Angry Men, Apollo 13. Several that count on are episodes.
        var row = others.Select(other => other.Number).OfType<LooseNumber>()
            .Where(other => other.Value != number.Value && other.Shape == number.Shape && MediaNameParser.TextOnly(other.Before) == MediaNameParser.TextOnly(number.Before))
            .Append(number).ToArray();
        var from = row.Min(item => item.Value);
        var to = row.Max(item => item.Value);
        if (!HasLetters(number.Before))
            return row.Length > 1 && to - from < row.Length * 2 && SeriesFromFolders is not null;
        if (row.Length > 1)
            return row.Any(item => item.Digits > 1) || (from <= 1 && !_files.Values.Any(other => MediaNameParser.SameText(MediaNameParser.CleanTitle(other.Name), number.Before)));
        return number.Digits > 1
            && (_above.Any(name => MediaNameParser.SameText(MediaNameParser.FindFolderTitle(name), number.Before)) || (IsAnime(fileName) && ReleaseGroup().IsMatch(file.Name)));
    }

    /// <summary>Extras, specials and the like belong to the series above them.</summary>
    public bool IsExtra => !_holdsMovies && _above.Any(name => ExtrasFolder().IsMatch(name)) && SeriesFromFolders is not null;

    public bool IsAnime(string? fileName = null)
        => _above.Any(name => AnimeWord().IsMatch(name) || AnimeRelease().IsMatch(name))
            || (fileName is not null && (AnimeRelease().IsMatch(fileName) || AnimeWord().IsMatch(fileName) || AnimeEpisode().IsMatch(fileName)));

    public (int? Season, int? Episode) Number(string fileName)
    {
        var file = Get(fileName);
        return (SeasonInName(file) ?? Sequel(file, SeriesName(file)).Season, file.Mark?.Episode ?? file.Number?.Value);
    }

    public string SeriesTitle(string fileName)
    {
        var file = Get(fileName);
        return Sequel(file, SeriesName(file)).Title;
    }

    private int? SeasonInName(FileName file)
        => file.Mark?.Season ?? MediaNameParser.FindSeason(file.Name) ?? _above.Select(MediaNameParser.FindSeason).FirstOrDefault(season => season is not null);

    /// <summary>"Mob Psycho 100 II - 05" is season 2 of Mob Psycho 100. Other shows are called so too: Planet Earth II S01E01.</summary>
    private (string Title, int? Season) Sequel(FileName file, string title)
    {
        if (SequelName().Match(title) is not { Success: true } match) return (title, null);
        var number = match.Groups["number"].Value;
        var roman = Array.IndexOf(["", "", "II", "III", "IV"], number.ToUpperInvariant());
        var season = roman > 0 ? roman : int.Parse(number);
        return SeasonInName(file) is { } named ? (roman > 0 && named == season ? match.Groups["name"].Value : title, null)
            : IsAnime(file.Name) ? (match.Groups["name"].Value, season) : (title, null);
    }

    private string SeriesName(FileName file)
    {
        if (_above.Select(SeriesName).FirstOrDefault(name => name is not null && Related(name, file.Series)) is { } related) return related;
        var folder = SeriesFromFolders;
        var isName = HasLetters(file.Series) || file is { Mark.IsCertain: true, Series.Length: > 0 };
        if (folder is null) return isName ? KnownAs(file.Series) : "Unsorted series";

        // The folder usually knows the name best ("sgkj 01.mkv"), but not if it is only the place where things are kept.
        var onlyAPlace = _isMixed || _files.Values.Count(other => MediaNameParser.SameText(other.Series, file.Series)) < 2 || _above[..^1].All(name => SeriesName(name) is null);
        return isName && onlyAPlace && !IsExtra && file.Series.Length > 3 ? KnownAs(file.Series) : folder;
    }

    public string SeasonLabel(string fileName) => Number(fileName).Season is { } season ? $"Season {season:00}" : "Episodes";

    /// <summary>Title and year of a movie. The folder helps if the file name says little: Interstellar\movie.mkv.</summary>
    public (string Title, string? Year) Movie(string fileName)
    {
        var (title, year) = MediaNameParser.Read(fileName);
        if (_isAddedFolder || HomeVideo.IsMatch(fileName) || !IsName(_above[0])) return (title, year);

        var (folder, folderYear) = MediaNameParser.Read(_above[0]);
        if (!IsName(folder)) return (title, year);
        if (SaysNothing().IsMatch(title)) return (folder, folderYear ?? year);
        var alone = _files.Keys.Select(MediaNameParser.Read).Distinct().Count() == 1;
        return alone && folderYear is not null && (year == folderYear || (year is null && (Related(folder, title) || _above[0].Contains($"({folderYear})"))))
            ? (folder, folderYear)
            : (title, year);
    }

    private string? SeriesFromFolders => field ??= _above.Select(SeriesName).FirstOrDefault(name => name is not null && HasLetters(name));

    private FileName Get(string fileName)
    {
        var name = Path.GetFileName(fileName);
        return _files.TryGetValue(name, out var file) ? file : Read(name);
    }

    private static FileName Read(string name)
    {
        var mark = MediaNameParser.FindEpisodeMark(name);
        var number = mark is null ? FindNumber(name) : null;
        return new FileName(name, mark, number, mark is not null || (number is null && MediaNameParser.FindSeason(name) is not null) ? MediaNameParser.FindSeriesTitle(name) : MediaNameParser.CleanTitle(number?.Before ?? string.Empty));
    }

    private static LooseNumber? FindNumber(string name)
    {
        var stem = MediaNameParser.WithoutExtension(name);
        if (BrowserDownload().Match(stem) is { Success: true } browser)
            return new LooseNumber(
                browser.Groups["first"].Success ? int.Parse(browser.Groups["first"].Value) : browser.Groups["copy"].Success ? int.Parse(browser.Groups["copy"].Value) + 1 : 1,
                string.Empty, browser.Groups["first"].Success ? "browser" : "copy", 2);

        stem = MediaNameParser.ForLooseNumber(stem);
        var match = NumberBeforeQuality().Match(stem);
        if (!match.Success) match = NumberAtEnd().Match(stem);
        if (!match.Success) match = NumberInside().Match(stem);
        if (!match.Success) return null;
        var digits = match.Groups["episode"];
        var after = stem[(digits.Index + digits.Length)..].TrimStart();
        return new LooseNumber(int.Parse(digits.Value), stem[..digits.Index].Trim(' ', '_', '.', '-'), after.Length == 0 || after[0] is '[' or '(' ? "end" : after[0] is '-' or '.' ? "mark" : "words", digits.Length);
    }

    /// <summary>The name of a series if the folder has one, and null for "Season 1", "TV Shows" or "Downloads".</summary>
    private static string? SeriesName(string folder)
    {
        var title = MediaNameParser.FindFolderTitle(ExtrasTail().Replace(folder, string.Empty));
        return IsName(title) ? title : null;
    }

    private static bool IsName(string folder)
        => folder.Any(char.IsLetterOrDigit) && !PlaceFolder().IsMatch(folder.Trim()) && !BrowserDownload().IsMatch(folder) && !MoviesFolder().IsMatch(folder) && !SeriesFolder().IsMatch(folder);

    private static bool HasLetters(string text) => text.Any(char.IsLetter);

    private static bool Related(string folder, string series)
    {
        var (one, other) = (MediaNameParser.TextOnly(folder), MediaNameParser.TextOnly(series));
        return one.Length > 0 && other.Length > 0 && (one == other || (one.Length > 2 && other.Contains(one)) || (other.Length > 2 && one.Contains(other)) || other == FirstLetters(folder));
    }

    private static string FirstLetters(string title)
        => new(title.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => word[0]).ToArray());

    private static string KnownAs(string series) => GroupPrefix().Replace(series, string.Empty);

    [GeneratedRegex(@"^(?:movie|film)$|(?:^|[ ._-])(?:movies|films)$", RegexOptions.IgnoreCase)]
    private static partial Regex MoviesFolder();

    [GeneratedRegex(@"^(?:(?:tv|web)(?:[ ._-]?(?:shows?|series))?|shows?|(?:anime[ ._-]?)?series|anime|cartoons|(?:season|staffel)[ ._-]*\d+.*|s\d{1,2}(?:p\d+)?)$", RegexOptions.IgnoreCase)]
    private static partial Regex SeriesFolder();

    [GeneratedRegex(@"^(?:videos?|my videos|media|library|episodes?|(?:my )?downloads?|torrents?|completed?|new folder(?: \(\d+\))?|jacvid|seasons?(?:\s+\d+.*)?|s\d{1,2}(?:p\d+)?(?:\s+.*)?|part\s+\d+|cd\s*\d|dis[ck]\s*\d|extras?|specials?|featurettes?|trailers?|drama|bonus(?:\s+features?)?|samples?|[a-z]:?)$", RegexOptions.IgnoreCase)]
    private static partial Regex PlaceFolder();

    [GeneratedRegex(@"^(?:extra|special|bonus|other)$|(?:^|[ ._-])(?:extras|specials|featurettes?|bonus[ ._-]+features?|ovas?|oads?|textless(?:[ ._-]+credits?)?|ncop|nced)(?:$|[ ._-])", RegexOptions.IgnoreCase)]
    private static partial Regex ExtrasFolder();

    [GeneratedRegex(@"(?<![\p{L}\d])(?:extras|specials|featurettes?|trailers|bonus[ ._-]+features?|textless|ncop|nced|ovas?|oads?)(?![\p{L}\d]).*$", RegexOptions.IgnoreCase)]
    private static partial Regex ExtrasTail();

    [GeneratedRegex(@"(?<!\p{L})movies?[ ._-]*\d{1,2}(?!\d)", RegexOptions.IgnoreCase)]
    private static partial Regex NumberedMovie();

    [GeneratedRegex(@"(?<!\p{L})(?:anime|ovas?)(?!\p{L})", RegexOptions.IgnoreCase)]
    private static partial Regex AnimeWord();

    /// <summary>Groups that only release anime, where a name carries its group.</summary>
    [GeneratedRegex(@"^(?:horriblesubs|subsplease)|[\[-](?:horriblesubs|subsplease|animerg|anime ?time|judas|ember|tenrai[^\]]*|erai-raws)(?:\]|\.|$)|\[ah\d*\]", RegexOptions.IgnoreCase)]
    private static partial Regex AnimeRelease();

    /// <summary>Not "Ranma 1 2".</summary>
    [GeneratedRegex(@"^(?<name>.*?\p{L}.*?)(?<!(?<!\d)\d) (?<number>II|III|IV|[2-4])$", RegexOptions.IgnoreCase)]
    private static partial Regex SequelName();

    [GeneratedRegex(@"^\[[^\]]+\]")]
    private static partial Regex ReleaseGroup();

    /// <summary>"[Group] One Punch Man S2 - 03 [1080p]" is how anime is named, and nothing else.</summary>
    [GeneratedRegex(@"^\[[^\].]+\].*\p{L}.*[ _]-[ _](?:S\d{1,2}E)?(?!(?:19|20)\d\d(?!\d))\d{2,4}(?:v\d)?(?![\p{L}\d])", RegexOptions.IgnoreCase)]
    private static partial Regex AnimeEpisode();

    [GeneratedRegex(@"^(?:horriblesubs|subsplease)[ ._-]*", RegexOptions.IgnoreCase)]
    private static partial Regex GroupPrefix();

    [GeneratedRegex(@"^(?:movie|film|video|main|feature|title|untitled|index|default|(?:title|vts)[ _]?[t\d]\w*|cd ?\d|dis[ck] ?\d)$", RegexOptions.IgnoreCase)]
    private static partial Regex SaysNothing();

    [GeneratedRegex(@"^[a-z]?(?<first>\d+)?videoplayback(?:\s*\((?<copy>\d+)\))?$", RegexOptions.IgnoreCase)]
    private static partial Regex BrowserDownload();

    [GeneratedRegex(@"(?<!\d)(?<episode>\d{1,3})(?=(?:720|1080|2160)p)", RegexOptions.IgnoreCase)]
    private static partial Regex NumberBeforeQuality();

    [GeneratedRegex(@"(?:^|[ ._-])(?!(?:19|20)\d\d(?!\d))(?<episode>\d{1,4})(?=\s*(?:\[[^\]]*\]|\([^)]*\)|(?:720|1080|2160)p|4k|uhd|$))", RegexOptions.IgnoreCase)]
    private static partial Regex NumberAtEnd();

    [GeneratedRegex(@"(?:^|[ ._-])(?<episode>\d{1,3})(?=[ ._\-\(\[])")]
    private static partial Regex NumberInside();
}
