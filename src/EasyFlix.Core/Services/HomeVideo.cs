using System.Globalization;
using System.Text.RegularExpressions;

namespace EasyFlix.Core.Services;

/// <summary>
/// Videos from phones, cameras and screen recorders, known by the names these devices give.
/// They are nobody's movie: they keep their name and are never looked up online.
/// </summary>
public static partial class HomeVideo
{
    /// <summary>How the file name of a picture ends that was taken out of a video.</summary>
    public const string FrameEnding = "-frame.jpg";

    public static bool IsMatch(string name) => DeviceName().IsMatch(Stem(name));

    /// <summary>The day in the name, as in VID_20240715_142530.</summary>
    public static DateTime? TakenOn(string name)
        => DayInName().Match(Stem(name)) is { Success: true } day
            && DateTime.TryParseExact(day.Groups["y"].Value + day.Groups["m"].Value + day.Groups["d"].Value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date
                : null;

    private static string Stem(string name) => MediaNameParser.WithoutExtension(Path.GetFileName(name)).Trim();

    [GeneratedRegex("""
        ^(?:
            (?:IMG|VID|MVI|DSC[NF]?|CIMG|DJI|PXL)[ _-]?E?\d{3,}.*                                         # phones and cameras
          | (?:MOV|SAM|MAH)_?\d{4,}
          | G(?:OPR|[HXP]\d\d)\d{4}                                                                      # GoPro
          | P\d{7}
          | (?:19|20)\d\d[-_.]?[01]\d[-_.]?[0-3]\d(?:[ _T-]+(?:at[ ])?\d{1,2}[-_.:h]?\d\d.*)?             # only a date, or date and time
          | (?:WhatsApp|Signal|Telegram|Snapchat)[ _-]?(?:Video|[0-9]).*
          | (?:Screen[ _-]?Record(?:ing|er)?|Bildschirmaufnahme|RPReplay|Aufzeichnung|画面収録|Screencast).*
        )$
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex DeviceName();

    [GeneratedRegex(@"(?<!\d)(?<y>(?:19|20)\d\d)[-_.]?(?<m>[01]\d)[-_.]?(?<d>[0-3]\d)(?!\d)")]
    private static partial Regex DayInName();
}
