using System.Globalization;
using System.Text;

namespace EasyFlix.Core.Services;

/// <summary>Decides which title of an online source is the one in the library. A wrong picture is worse than a question.</summary>
public static class MetadataMatchPolicy
{
    /// <summary>Anything below was only a guess, as EasyFlix 1.4 and older made them.</summary>
    public const double SureConfidence = .9;

    /// <summary>This many people know a famous title, and a title is the one that is meant if it is this many times better known than the next.</summary>
    private const double Famous = 1000, FarBetterKnown = 20;

    /// <summary>Enough for a name without its subtitle: "Arcane" is "Arcane: League of Legends", not one of the films about it.</summary>
    private const double BetterKnown = 10;

    private static readonly HashSet<string> LowInformationTitles = new(StringComparer.Ordinal)
    {
        "anime", "bonus", "bonusfeatures", "drama", "episode", "episodes",
        "extra", "extras", "featurette", "featurettes", "film", "films",
        "library", "media", "movie", "movies", "sample", "samples", "season",
        "seasons", "show", "shows", "special", "specials", "trailer", "trailers",
        "tv", "tvshow", "tvshows", "video", "videos"
    };

    private static readonly Dictionary<string, string> Numbers = new(StringComparer.Ordinal)
    {
        ["ii"] = "2", ["iii"] = "3", ["iv"] = "4", ["v"] = "5", ["vi"] = "6", ["vii"] = "7", ["viii"] = "8", ["ix"] = "9",
        ["one"] = "1", ["two"] = "2", ["three"] = "3", ["four"] = "4", ["five"] = "5", ["six"] = "6", ["seven"] = "7", ["eight"] = "8", ["nine"] = "9"
    };

    /// <summary>The one that is right, or null if that is not sure.</summary>
    /// <param name="looksLikeAFilm">False if nothing but the name speaks for a film. Then it has to be a famous one.</param>
    public static (OnlineTitle Title, double Confidence)? Pick(
        IReadOnlyList<string> names, string? year, bool looksLikeAFilm, IReadOnlyList<OnlineTitle> found)
    {
        var same = found.Where(title => IsCalled(title, names)).ToArray();
        var longer = found.Where(title => HasSubtitleTo(title, names)).ToArray();
        var isShort = same.Length == 0;
        if (isShort) same = longer;
        var confidence = SureConfidence;
        if (int.TryParse(year, out var wanted))
        {
            // Between a festival and the cinemas a film can turn a year older.
            var distance = same.Select(title => YearsApart(title, wanted)).DefaultIfEmpty(int.MaxValue).Min();
            if (distance > (isShort ? 0 : 1)) return null;
            same = same.Where(title => YearsApart(title, wanted) == distance).ToArray();
            confidence = distance == 0 && !isShort ? 1 : .95;
        }
        else
        {
            if (!looksLikeAFilm || isShort) same = same.Where(title => title.Popularity >= Famous).ToArray();
            // "The Lord of the Rings" without a year is hardly the little known one of 1978.
            else if (longer.Length > 0 && longer.Max(title => title.Popularity) >= FarBetterKnown * Math.Max(1, same.Max(title => title.Popularity))) return null;
        }
        if (same.Length == 0) return null;

        // "Dark" is not "The Dark", unless the other one is the famous one: "Avengers" means "The Avengers".
        var exact = same.Where(title => title.Names.Any(own => names.Any(name => MediaNameParser.SameText(WithoutYear(own, title.Year), name)))).ToArray();
        if (exact.Length > 0 && exact.Max(title => title.Popularity) >= same.Max(title => title.Popularity)) same = exact;

        var known = same.OrderByDescending(title => title.Popularity).Take(2).ToArray();
        return known.Length == 0 || (known.Length == 2 && known[0].Popularity < (isShort ? BetterKnown : FarBetterKnown) * Math.Max(1, known[1].Popularity))
            ? null
            : (known[0], confidence);
    }

    /// <summary>Up to three with a picture that could be meant, the likeliest first.</summary>
    public static IReadOnlyList<OnlineTitle> Choices(
        IReadOnlyList<string> names, string? year, bool looksLikeAFilm, IReadOnlyList<OnlineTitle> found)
        => found.Where(title => title.Poster is not null)
            .Select(title => (Title: title, Same: IsCalled(title, names)))
            .Where(item => looksLikeAFilm
                // A source also finds a title by its name in another language, and then only the year speaks for it.
                ? item.Same || StartsLike(item.Title, names) || (year is not null && item.Title.Year == year)
                : item.Same && item.Title.Popularity >= Famous)
            .OrderByDescending(item => item.Same)
            .ThenByDescending(item => item.Title.Popularity)
            .Select(item => item.Title).Take(3).ToArray();

    public static bool IsCalled(OnlineTitle title, IReadOnlyList<string> names)
        => Wanted(names).Any(name => title.Names.Any(own => Text(WithoutYear(own, title.Year)) == name));

    /// <summary>True if a name of it goes on after the wanted one with a colon or a dash.</summary>
    private static bool HasSubtitleTo(OnlineTitle title, IReadOnlyList<string> names)
        => Wanted(names).Any(name => title.Names.Any(own => Subtitles.Any(mark =>
            own.IndexOf(mark, StringComparison.Ordinal) is > 0 and var end && Text(own[..end]) == name)));

    private static readonly string[] Subtitles = [": ", " - ", " – "];

    /// <summary>The name as the source writes it, if it is the same name: "NCIS" for "Ncis", "Dune: Part Two" for "Dune Part Two".</summary>
    public static string? Spelling(OnlineTitle title, string name)
        => title.Names.FirstOrDefault(own => MediaNameParser.SameText(own, name));

    private static int YearsApart(OnlineTitle title, int year) => int.TryParse(title.Year, out var own) ? Math.Abs(own - year) : int.MaxValue;

    private static bool StartsLike(OnlineTitle title, IReadOnlyList<string> names)
        => names.Select(Words).Where(name => !LowInformationTitles.Contains(string.Concat(name)))
            .Any(name => title.Names.Select(Words).Any(own => own.Length > name.Length && own.Take(name.Length).SequenceEqual(name)));

    private static IEnumerable<string> Wanted(IReadOnlyList<string> names) => names.Select(Text).Where(name => name.Length > 0 && !LowInformationTitles.Contains(name));

    /// <summary>AniList calls the second series "Hunter x Hunter (2011)".</summary>
    private static string WithoutYear(string name, string? year) => year is null ? name : name.Replace($"({year})", string.Empty);

    private static string Text(string value) => string.Concat(Words(value));

    /// <summary>The words without accents, signs and a leading "The". Numbers look the same however they are written: Rocky II, Rocky 2.</summary>
    private static string[] Words(string value)
    {
        var words = PlainWords(value);
        if (words.Length > 1 && words[0] == "the") words = words[1..];
        for (var index = 1; index < words.Length; index++) words[index] = Numbers.GetValueOrDefault(words[index], words[index]);
        return words;
    }

    /// <summary>Small letters without accents and signs.</summary>
    internal static string[] PlainWords(string value)
    {
        var plain = new string(value.Replace("&", " and ").Normalize(NormalizationForm.FormD)
            .Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            .Select(ch => char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ch is '\'' or '’' ? '\0' : ' ')
            .Where(ch => ch != '\0').ToArray()).Normalize(NormalizationForm.FormC);
        return plain.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
