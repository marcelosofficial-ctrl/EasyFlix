using System.Globalization;

namespace EasyFlix.Core.Services;

/// <summary>Names for audio and subtitle tracks, written the way a menu shows them.</summary>
public static class TrackText
{
    public static IReadOnlyList<string> Audio(IEnumerable<AudioStreamInfo> tracks)
        => Distinct(tracks.Select(track => track.Channels switch
        {
            null or <= 0 => Language(track.Language),
            1 => $"{Language(track.Language)}, mono",
            2 => $"{Language(track.Language)}, stereo",
            6 => $"{Language(track.Language)}, 5.1",
            8 => $"{Language(track.Language)}, 7.1",
            var count => $"{Language(track.Language)}, {count} channels"
        }));

    public static IReadOnlyList<string> Subtitles(IEnumerable<CatalogSubtitleStreamInfo> tracks)
        => Distinct(tracks.Select(track => track.Kind switch
        {
            "embedded" => Language(track.Language),
            "external" => $"{Language(track.Language)}, separate file",
            var kind => $"{Language(track.Language)}, {kind}"
        }));

    public static string Language(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return "Unknown language";
        var wanted = code.Trim().ToLowerInvariant();
        // Video files may use the older library codes, which .NET does not know.
        wanted = wanted switch
        {
            "alb" => "sqi", "arm" => "hye", "baq" => "eus", "bur" => "mya", "chi" => "zho", "cze" => "ces", "dut" => "nld",
            "fre" => "fra", "geo" => "kat", "ger" => "deu", "gre" => "ell", "ice" => "isl", "mac" => "mkd", "may" => "msa",
            "per" => "fas", "rum" => "ron", "slo" => "slk", "wel" => "cym",
            _ => wanted
        };
        return CultureInfo.GetCultures(CultureTypes.NeutralCultures)
            .FirstOrDefault(culture => culture.TwoLetterISOLanguageName == wanted || culture.ThreeLetterISOLanguageName == wanted)
            ?.EnglishName ?? wanted.ToUpperInvariant();
    }

    private static IReadOnlyList<string> Distinct(IEnumerable<string> names)
    {
        var seen = new Dictionary<string, int>();
        return names.Select(name =>
        {
            var count = seen[name] = seen.GetValueOrDefault(name) + 1;
            return count == 1 ? name : $"{name} ({count})";
        }).ToArray();
    }
}
