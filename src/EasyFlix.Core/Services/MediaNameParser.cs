using System.Globalization;
using System.Text.RegularExpressions;
using EasyFlix.Core.Models;

namespace EasyFlix.Core.Services;

/// <summary>Where a file name says which episode it is. A mark that is not certain is also in movie names: Star Wars Episode 1.</summary>
public sealed record EpisodeMark(int? Season, int Episode, int Digits, int Index, bool IsCertain);

/// <summary>Reads single names. What the folders around a file add to it is in <see cref="FolderNames"/>.</summary>
public static partial class MediaNameParser
{
    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mkv", ".mp4", ".m4v", ".avi", ".mov", ".wmv", ".ts", ".m2ts"
    };

    public static bool IsVideo(string path) => VideoExtensions.Contains(Path.GetExtension(path));

    /// <summary>Also takes off the second one of "Episode 01.mkv.mp4".</summary>
    public static string WithoutExtension(string name)
    {
        while (IsVideo(name)) name = Path.GetFileNameWithoutExtension(name);
        return name;
    }

    public static string CleanTitle(string rawName) => Read(rawName).Title;

    public static string? FindYear(string value) => Read(value).Year;

    /// <summary>"Blade.Runner.2049.2017.2160p.mkv" is "Blade Runner 2049" from 2017.</summary>
    public static (string Title, string? Year) Read(string rawName)
    {
        var name = Stem(rawName);
        if (HomeVideo.IsMatch(name)) return (name, null);

        name = EpisodeAndAfter().Replace(name, string.Empty);
        var data = PictureData().Matches(name).FirstOrDefault(match => HasText(name[..match.Index]));
        var title = data is null ? name : name[..data.Index];
        var year = FindYearToken(title);
        if (year is not null)
        {
            var before = Edition().Replace(title[..year.Index], "$1");
            title = HasText(before) ? before : title[(year.Index + year.Length)..];
        }
        else
        {
            title = (data is null ? TrailingNotes() : TrailingNotesBeforeData()).Replace(title, "$1");
            year = data is null ? null : FindYearToken(name, data.Index);
        }
        return (Polish(title), year?.Value);
    }

    /// <summary>
    /// A year in brackets, otherwise the last one. A number the name starts with is the title: 2012, or 2001 A Space Odyssey.
    /// </summary>
    private static Match? FindYearToken(string text, int from = 0)
    {
        var years = YearToken().Matches(text, from).Where(match => int.Parse(match.Value, CultureInfo.InvariantCulture) <= DateTime.UtcNow.Year + 1).ToArray();
        return years.LastOrDefault(match => match.Index > 0 && text[match.Index - 1] is '(' or '[')
            ?? years.LastOrDefault(match => HasText(text[..match.Index]));
    }

    private static bool HasText(string value) => value.Any(char.IsLetterOrDigit);

    /// <summary>File name without extension, release group and web address.</summary>
    private static string Stem(string rawName)
    {
        var name = WithoutExtension(Path.GetFileName(rawName));
        name = StripLeadingReleaseGroup(name);
        name = StripLeadingSitePrefix(name);
        return BracketNoise().Replace(name, " ").Trim();
    }

    private static string Polish(string title)
    {
        title = Abbreviation().Replace(title, match => match.Groups["abbr"].Value + "\uE000 ");
        title = Initials().Replace(title, match => match.Value.Replace('.', '\uE000') + " ");
        title = title.Replace('.', ' ').Replace('_', ' ');
        title = EmptyBrackets().Replace(title, " ");
        title = Whitespace().Replace(title, " ").TrimStart(' ', '-', '\u2013').TrimEnd(' ', '-', '\u2013', '[', '(', '{');
        // WandaVision, FBI and McDonald know how they are written. A name all in small or all in capital letters does not.
        title = title.Any(char.IsLower) && title.Any(char.IsUpper)
            ? SmallWord().Replace(title, match => match.Value.ToUpperInvariant())
            : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(title.ToLowerInvariant());
        return CasedInitials().Replace(title, match => match.Value.ToUpperInvariant())
            .Replace('\uE000', '.')
            .Replace(" And ", " and ")
            .Replace(" Of ", " of ")
            .Replace(" The ", " the ");
    }

    public static string FindQuality(string value)
    {
        if (Regex.IsMatch(value, "2160p|4k|uhd", RegexOptions.IgnoreCase))
        {
            if (Regex.IsMatch(value, @"hdr|dolby.?vision|\bdv\b", RegexOptions.IgnoreCase)) return "4K HDR";
            return "4K";
        }
        if (Regex.IsMatch(value, "1080p", RegexOptions.IgnoreCase)) return "1080p";
        if (Regex.IsMatch(value, "720p", RegexOptions.IgnoreCase)) return "720p";
        return "Video";
    }

    /// <summary>Certain: S01E02, 1x02, S1 - 02, 第2話. Not certain: Episode 2 and " - 02".</summary>
    public static EpisodeMark? FindEpisodeMark(string fileName)
    {
        var name = WithoutExtension(Path.GetFileName(fileName));
        if (CertainMark().Match(name) is { Success: true } certain)
            return new EpisodeMark(
                certain.Groups["season"].Success ? Number(certain.Groups["season"]) : null,
                Number(certain.Groups["episode"]),
                certain.Groups["episode"].Length,
                certain.Index,
                true);
        return PossibleMark().Match(name) is { Success: true } possible ? new EpisodeMark(null, Number(possible.Groups["episode"]), possible.Groups["episode"].Length, possible.Index, false) : null;
    }

    private static int Number(Group group) => int.Parse(group.Value, CultureInfo.InvariantCulture);

    /// <param name="parentContext">The folder of the file, or its name.</param>
    public static bool LooksLikeEpisode(string value, string? parentContext = null) => FindSeasonEpisode(value, parentContext) is not null;

    /// <summary>For one file on its own, as the subtitle search has it.</summary>
    public static (int Season, int Episode)? FindSeasonEpisode(string filename, string? parentContext = null)
    {
        var name = Path.GetFileName(filename);
        var folders = (parentContext ?? string.Empty).Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries).Reverse().ToArray();
        var mark = FindEpisodeMark(name);
        if (mark is { IsCertain: false } && FindYear(name) is not null) mark = null;
        var episode = mark?.Episode;
        if (episode is null && TrailingNumber().Match(WithoutExtension(name)) is { Success: true } number
            && folders.Any(folder => SameText(CleanTitle(WithoutExtension(name)[..number.Index]), FindFolderTitle(folder))))
            episode = Number(number.Groups["episode"]);
        return episode is null ? null : (mark?.Season ?? FindSeason(name) ?? folders.Select(FindSeason).FirstOrDefault(season => season is not null) ?? 1, episode.Value);
    }

    /// <summary>What can hold a loose episode number: neither "Season 2" nor the sound after the name, AAC5.1.</summary>
    public static string ForLooseNumber(string stem)
    {
        var data = PictureData().Matches(stem).FirstOrDefault(match => HasText(stem[..match.Index]));
        if (data is not null) stem = stem[..data.Index].TrimEnd(' ', '.', '_', '-', '[', '(');
        return SeasonToken().Replace(stem, match => new string(' ', match.Length));
    }

    /// <summary>The series a file name speaks of: the text before the episode.</summary>
    public static string FindSeriesTitle(string value)
    {
        var name = WithoutExtension(Path.GetFileName(value));
        var end = new[] { FindEpisodeMark(name)?.Index, SeasonToken().Match(name) is { Success: true } season ? season.Index : null }.Min()
            ?? (TrailingNumber().Match(name) is { Success: true } number ? number.Index : name.Length);
        return CleanTitle(name[..end]);
    }

    /// <summary>A folder is named after the series itself, so a number at its end stays: Babylon 5, Area 51.</summary>
    public static string FindFolderTitle(string folder)
        => CleanTitle(SeasonToken().Match(folder) is { Success: true } season ? folder[..season.Index] : folder);

    public static int? FindSeason(string value)
        => SeasonToken().Match(value) is { Success: true } match ? Number(match.Groups["season"]) : null;

    /// <summary>"Dark S02 1080p.mkv" holds all of a season. Open Season 2 (2008) is a movie.</summary>
    public static bool IsWholeSeason(string name)
        => SeasonToken().Match(name) is { Success: true } season && name[..season.Index].Any(char.IsLetter)
            && (char.IsDigit(season.Value[1]) || !YearToken().IsMatch(name, season.Index));

    public static string FindSeasonLabel(string value) => FindSeason(value) is { } season ? $"Season {season:00}" : string.Empty;

    public static bool SameText(string one, string other) => TextOnly(one) is { Length: > 0 } text && text == TextOnly(other);

    public static string TextOnly(string value) => new(value.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    private static string StripLeadingReleaseGroup(string value)
    {
        if (LeadingGroup().Match(value) is not { Success: true } group || YearToken().IsMatch(group.Value)) return value;
        var rest = value[group.Length..];
        return HasText(YearToken().Replace(rest, string.Empty)) ? rest : value;
    }

    private static string StripLeadingSitePrefix(string value)
    {
        var separator = value.IndexOf(" - ", StringComparison.Ordinal);
        if (separator <= 0)
            return value;
        var prefix = value[..separator].Trim();
        var normalized = prefix.StartsWith("www.", StringComparison.OrdinalIgnoreCase)
            ? prefix[4..]
            : prefix;
        var dot = normalized.LastIndexOf('.');
        if (dot <= 0 || dot == normalized.Length - 1)
            return value;
        var suffix = normalized[(dot + 1)..];
        if (!suffix.Equals("com", StringComparison.OrdinalIgnoreCase)
            && !suffix.Equals("net", StringComparison.OrdinalIgnoreCase)
            && !suffix.Equals("org", StringComparison.OrdinalIgnoreCase))
            return value;
        return value[(separator + 3)..].TrimStart();
    }

    public static string BuildDisplayName(string rawName, MediaKind kind, bool removable, string? parentContext = null)
    {
        var (title, year) = Read(rawName);
        if (year is null && AmbiguousTitle().IsMatch(title))
        {
            var context = string.IsNullOrWhiteSpace(parentContext) ? string.Empty : CleanTitle(parentContext);
            var genericContext = context.Equals("Movies", StringComparison.OrdinalIgnoreCase)
                || context.Equals("Movie", StringComparison.OrdinalIgnoreCase)
                || context.Equals("Videos", StringComparison.OrdinalIgnoreCase)
                || context.Equals("Video", StringComparison.OrdinalIgnoreCase);
            var original = Path.GetFileNameWithoutExtension(rawName);
            title = !genericContext && context.Any(char.IsLetter)
                ? $"{context} \u2014 {original}"
                : $"Unidentified video \u2014 {original}";
        }
        return DisplayName(title, year, FindQuality(rawName), removable);
    }

    public static string DisplayName(string title, string? year, string quality, bool removable)
    {
        var prefix = removable ? "[EXT] " : string.Empty;
        var yearText = year is null ? string.Empty : $" ({year})";
        var qualityText = quality == "Video" ? string.Empty : $" [{quality}]";
        return $"{prefix}{title}{yearText}{qualityText}";
    }

    // Names use "_" and "." as spaces, so \b does not help: to it "_" is a letter.

    [GeneratedRegex(@"^\[[^\]]+\]\s*")]
    private static partial Regex LeadingGroup();

    [GeneratedRegex(@"[\[{(](?:tt\d{6,}|(?:imdb|tmdb|tvdb|anidb)(?:id)?[-= ]?\w+)[\]})]|\[(?=[^\]]*(?:group|tgx|yts|rartv|codec|audio|sub|1080|2160|720))[^\]]*\]", RegexOptions.IgnoreCase)]
    private static partial Regex BracketNoise();

    [GeneratedRegex(@"(?<![\p{L}\d])(?:S\d{1,2}[ ._-]*E\d{1,4}|\d{1,2}x\d{2,3}(?![\p{L}\d])).*$", RegexOptions.IgnoreCase)]
    private static partial Regex EpisodeAndAfter();

    /// <summary>"Avatar Extended Collectors Edition 2009". A word of these alone can be a title: The Darjeeling Limited.</summary>
    [GeneratedRegex(@"([\p{L}\d].*?)(?<!^(?:the|an?))[ ._\-\[\(]+(?:(?:extended|special|ultimate|final|theatrical|unrated|director'?s|collector'?s|anniversary|\d+th)[ ._-]+)+(?:cut|edition)[\]\)]?[ ._\-\[\(]*$", RegexOptions.IgnoreCase)]
    private static partial Regex Edition();

    /// <summary>How the picture or sound was made. No title goes on after one of these.</summary>
    [GeneratedRegex(@"(?<![\p{L}\d])(?:(?:2160|1440|1080|720|576|480)[pi]|\d{3,4}x\d{3,4}|4k|uhd|blu-?ray|(?:bd|br|web|dvd|hd)-?rip|web-?dl|hdtv|remux|[xh]\.?26[45]|hevc|xvid|divx|av1|aac|e?ac3|ddp(?:\d\.\d)?|dts|atmos|truehd|hdr10\+?|10-?bit|yts|tgx|rartv)(?![\p{L}\d])", RegexOptions.IgnoreCase)]
    private static partial Regex PictureData();

    /// <summary>Notes that are no title, wherever they end a name.</summary>
    [GeneratedRegex(@"([\p{L}\d].*?)(?<!^(?:the|an?))(?:[ ._\-\[\(]+(?:dual[ ._-]?audio|multi[ ._-]?subs?|hdr|dolby[ ._-]?vision|repack|bd|complete(?:[ ._-](?:series|season|collection))?)[\]\)]?)+[ ._-]*$", RegexOptions.IgnoreCase)]
    private static partial Regex TrailingNotes();

    /// <summary>Words that are also titles. They are notes only between the title and the picture data.</summary>
    [GeneratedRegex(@"([\p{L}\d].*?)(?<!^(?:the|an?))(?:[ ._\-\[\(]+(?:dual[ ._-]?audio|multi[ ._-]?subs?|hdr|dv|dolby[ ._-]?vision|repack|proper|rerip|bd|dvd|web|internal|limited|uncut|unrated|imax|extended|remastered|(?:directors|director's|final|theatrical|extended|ultimate)[ ._-](?:cut|edition)|complete(?:[ ._-](?:series|season|collection))?|(?-i:KOREAN|JAPANESE|CHINESE|ENGLISH|FRENCH|GERMAN|ITALIAN|SPANISH|PORTUGUESE|RUSSIAN|HINDI|MULTI|MULTi|VOSTFR|DUBBED|SUBBED))[\]\)]?)+[ ._\-\[\(]*$", RegexOptions.IgnoreCase)]
    private static partial Regex TrailingNotesBeforeData();

    [GeneratedRegex(@"(?<!\d)(?:19|20)\d{2}(?!\d|x\d{3})", RegexOptions.IgnoreCase)]
    private static partial Regex YearToken();

    [GeneratedRegex(@"(?<![\p{L}\d])(?:S(?<season>\d{1,2})[ ._-]*E(?<episode>\d{1,4})(?!\d)|(?<season>\d{1,2})x(?<episode>\d{2,3})(?![\p{L}\d])|S(?<season>\d{1,2})[-._ ]+(?!(?:19|20)\d\d(?!\d))(?<episode>\d{1,4})(?![\p{L}\d]))|第\s*(?<episode>[0-9]{1,4})\s*[話话集回]", RegexOptions.IgnoreCase)]
    private static partial Regex CertainMark();

    [GeneratedRegex(@"[ _.]-[ _.](?!(?:19|20)\d\d(?!\d))(?<episode>\d{1,4})(?:v\d)?(?![\p{L}\d])|(?<![\p{L}\d])(?:(?:Episode|Ep|Phase)[ ._-]*(?<episode>\d{1,4})(?!\d)|E(?<episode>\d{2,3})(?![\p{L}\d]))", RegexOptions.IgnoreCase)]
    private static partial Regex PossibleMark();

    [GeneratedRegex(@"[ ._-](?!(?:19|20)\d\d(?!\d))(?<episode>\d{1,4})(?=\s*(?:\[[^\]]*\]|\([^)]*\)|(?:720|1080|2160)p|4k|uhd|$))", RegexOptions.IgnoreCase)]
    private static partial Regex TrailingNumber();

    [GeneratedRegex(@"(?<![\p{L}\d])(?:S(?<season>\d{1,2})(?:E\d{1,4}|P\d+)?(?![\p{L}\d])|Season[ ._-]*(?<season>\d{1,2})(?!\d)|(?<season>\d{1,2})(?:st|nd|rd|th)[ ._-]+Season(?!\p{L}))", RegexOptions.IgnoreCase)]
    private static partial Regex SeasonToken();

    [GeneratedRegex(@"(?<![\p{L}\d])(?<abbr>Dr|Mr|Mrs|Ms|St|Vol)\. ?", RegexOptions.IgnoreCase)]
    private static partial Regex Abbreviation();

    [GeneratedRegex(@"(?<![\p{L}\d])(?:\p{L}\.){2,}")]
    private static partial Regex Initials();

    [GeneratedRegex(@"(?<![\p{L}\d])(?:\p{L}\uE000){2,}")]
    private static partial Regex CasedInitials();

    [GeneratedRegex(@"(?<![\p{L}\p{M}\d'\u2019\uE000])\p{Ll}(?![\p{L}']*\p{Lu})")]
    private static partial Regex SmallWord();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"[\(\[\{]\s*[\)\]\}]")]
    private static partial Regex EmptyBrackets();

    [GeneratedRegex(@"^\d+(?:(?:video)?playback|video)?$", RegexOptions.IgnoreCase)]
    private static partial Regex AmbiguousTitle();
}
