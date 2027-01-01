using System.Globalization;
using System.Text;

namespace EasyFlix.Core.Services;

public static class MetadataMatchPolicy
{
    public const double MinimumConfidence = .80;

    private static readonly HashSet<string> LowInformationTitles = new(StringComparer.OrdinalIgnoreCase)
    {
        "anime", "bonus", "bonus features", "drama", "episode", "episodes",
        "extra", "extras", "featurette", "featurettes", "film", "films",
        "library", "media", "movie", "movies", "sample", "samples", "season",
        "seasons", "show", "shows", "special", "specials", "trailer", "trailers",
        "tv", "tv show", "tv shows", "video", "videos"
    };

    public static double Score(
        string wanted,
        string candidate,
        string? wantedYear = null,
        string? candidateYear = null)
    {
        var wantedNormalized = Normalize(wanted);
        var candidateNormalized = Normalize(candidate);
        if (wantedNormalized.Length == 0 || candidateNormalized.Length == 0)
            return 0;

        var wantedTokens = Tokens(wantedNormalized);
        var candidateTokens = Tokens(candidateNormalized);
        if (wantedTokens.Count == 0 || candidateTokens.Count == 0)
            return 0;

        var shared = wantedTokens.Intersect(candidateTokens).Count();
        var precision = (double)shared / candidateTokens.Count;
        var recall = (double)shared / wantedTokens.Count;
        var score = precision + recall > 0
            ? 2 * precision * recall / (precision + recall)
            : 0;

        if (wantedNormalized == candidateNormalized)
            score = .95;

        if (!string.IsNullOrWhiteSpace(wantedYear)
            && !string.IsNullOrWhiteSpace(candidateYear))
        {
            score += string.Equals(wantedYear, candidateYear, StringComparison.OrdinalIgnoreCase)
                ? .05
                : -.10;
        }

        return Math.Clamp(score, 0, 1);
    }

    public static bool IsAcceptable(
        string wanted,
        string candidate,
        string? wantedYear = null,
        string? candidateYear = null)
    {
        var wantedNormalized = Normalize(wanted);
        var candidateNormalized = Normalize(candidate);
        if (wantedNormalized.Length == 0 || candidateNormalized.Length == 0)
            return false;
        if (LowInformationTitles.Contains(wantedNormalized))
            return false;

        var wantedTokens = Tokens(wantedNormalized);
        var candidateTokens = Tokens(candidateNormalized);
        if (wantedTokens.Count == 0 || candidateTokens.Count == 0)
            return false;

        if (HasNumericIdentityMismatch(wantedTokens, candidateTokens))
            return false;

        if (wantedTokens.Count <= 3
            && wantedNormalized != candidateNormalized
            && !wantedTokens.SetEquals(candidateTokens))
            return false;

        return Score(wanted, candidate, wantedYear, candidateYear) >= MinimumConfidence;
    }

    /// <summary>This many people know a famous title, and a title is the one that is meant if it is this many times better known than the next.</summary>
    private const double Famous = 1000, FarBetterKnown = 20;

    /// <summary>The one that is right, or null if that is not sure. A wrong picture is worse than a question.</summary>
    /// <param name="looksLikeAFilm">False if nothing but the name speaks for a film. Then it has to be a famous one.</param>
    public static (OnlineTitle Title, double Confidence)? Pick(
        IReadOnlyList<string> names, string? year, bool looksLikeAFilm, IReadOnlyList<OnlineTitle> found)
    {
        var same = found.Where(title => IsCalled(title, names)).ToArray();
        var confidence = .9;
        if (int.TryParse(year, out var wanted))
        {
            // Between a festival and the cinemas a film can turn a year older.
            var distance = same.Select(title => YearsApart(title, wanted)).DefaultIfEmpty(int.MaxValue).Min();
            if (distance > 1) return null;
            same = same.Where(title => YearsApart(title, wanted) == distance).ToArray();
            confidence = distance == 0 ? 1 : .95;
        }
        else if (!looksLikeAFilm)
        {
            same = same.Where(title => title.Popularity >= Famous).ToArray();
        }

        var known = same.OrderByDescending(title => title.Popularity).Take(2).ToArray();
        return known.Length == 0 || (known.Length == 2 && known[0].Popularity < FarBetterKnown * Math.Max(1, known[1].Popularity))
            ? null
            : (known[0], confidence);
    }

    /// <summary>Up to three with a picture that could be meant, the likeliest first.</summary>
    public static IReadOnlyList<OnlineTitle> Choices(
        IReadOnlyList<string> names, string? year, bool looksLikeAFilm, IReadOnlyList<OnlineTitle> found)
        => found.Where(title => title.Poster is not null)
            .Select(title => (Title: title, Same: IsCalled(title, names)))
            .Where(item => looksLikeAFilm ? item.Same || StartsLike(item.Title, names) : item.Same && item.Title.Popularity >= Famous)
            .OrderByDescending(item => item.Same)
            .ThenByDescending(item => item.Title.Popularity)
            .Select(item => item.Title).Take(3).ToArray();

    private static int YearsApart(OnlineTitle title, int year) => int.TryParse(title.Year, out var own) ? Math.Abs(own - year) : int.MaxValue;

    private static bool IsCalled(OnlineTitle title, IReadOnlyList<string> names)
        => Wanted(names).Any(name => title.Names.Any(own => MediaNameParser.SameText(WithoutYear(own, title.Year), name)));

    private static bool StartsLike(OnlineTitle title, IReadOnlyList<string> names)
        => Wanted(names).Any(name => title.Names.Any(own => Normalize(own).StartsWith(Normalize(name) + " ", StringComparison.Ordinal)));

    private static IEnumerable<string> Wanted(IReadOnlyList<string> names) => names.Where(name => !LowInformationTitles.Contains(Normalize(name)));

    /// <summary>AniList calls the second series "Hunter x Hunter (2011)".</summary>
    private static string WithoutYear(string name, string? year) => year is null ? name : name.Replace($"({year})", string.Empty).TrimEnd();

    private static bool HasNumericIdentityMismatch(
        HashSet<string> wantedTokens,
        HashSet<string> candidateTokens)
    {
        var wantedNumbers = wantedTokens.Where(IsNumericToken)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var candidateNumbers = candidateTokens.Where(IsNumericToken)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return (wantedNumbers.Count > 0 || candidateNumbers.Count > 0)
            && !wantedNumbers.SetEquals(candidateNumbers);
    }

    private static bool IsNumericToken(string token)
        => token.Length > 0 && token.All(char.IsDigit);

    private static HashSet<string> Tokens(string normalized)
        => normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(token => token is not ("the" or "a" or "an" or "and"))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static string Normalize(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var chars = decomposed
            .Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            .Select(ch => char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ' ')
            .ToArray();

        return string.Join(' ', new string(chars)
            .Normalize(NormalizationForm.FormC)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
