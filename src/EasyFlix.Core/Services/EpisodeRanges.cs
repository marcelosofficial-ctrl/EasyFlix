namespace EasyFlix.Core.Services;

/// <summary>Shows a very long season in parts of 100, so it opens at once and episode 734 is easy to find.</summary>
public static class EpisodeRanges
{
    private const int Whole = 150;
    private const int Part = 100;

    /// <returns>One part with an empty range for a season of ordinary length.</returns>
    public static IReadOnlyList<(string Range, IReadOnlyList<T> Items)> Split<T>(IReadOnlyList<T> episodes, Func<T, int?> number)
        => episodes.Count <= Whole
            ? [(string.Empty, episodes)]
            : [.. episodes.Chunk(Part).Select((part, index) => (
                $"{number(part[0]) ?? index * Part + 1} to {number(part[^1]) ?? index * Part + part.Length}",
                (IReadOnlyList<T>)part))];
}
