using System.Text.RegularExpressions;

namespace EasyFlix.Core.Services;

/// <summary>Times and episode names the way a person would say them.</summary>
public static partial class PlaybackText
{
    public static string TimeLeft(double positionSeconds, double? durationSeconds)
    {
        if (durationSeconds is not { } duration)
            return $"Resume at {Position(positionSeconds)}";

        var left = duration - positionSeconds;
        return left < 60 ? "Less than a minute left" : $"{Duration(left)} left";
    }

    public static string Duration(double seconds)
    {
        var minutes = Math.Max(1, (int)Math.Round(seconds / 60, MidpointRounding.AwayFromZero));
        return (minutes / 60, minutes % 60) switch
        {
            (0, var rest) => $"{rest} min",
            (var hours, 0) => $"{hours} h",
            var (hours, rest) => $"{hours} h {rest} min"
        };
    }

    public static string Position(double seconds)
    {
        var time = TimeSpan.FromSeconds(double.IsFinite(seconds) && seconds > 0 ? Math.Floor(seconds) : 0);
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes}:{time.Seconds:00}";
    }

    public static string Context(string? label)
        => Spaces().Replace((label ?? string.Empty).Replace(" | ", ", "), " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
