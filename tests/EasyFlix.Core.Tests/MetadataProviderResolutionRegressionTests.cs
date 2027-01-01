using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class MetadataProviderResolutionRegressionTests
{
    [Fact]
    public void AliasBuilder_SkipsGenericNestedFolderAndKeepsSeriesContext()
    {
        var title = new CatalogTitleSummary(
            "title-1",
            MediaKind.Anime,
            "Trailers",
            null,
            string.Empty,
            "1080p",
            null,
            null,
            CatalogAvailability.Online,
            0,
            0,
            DateTimeOffset.UtcNow);
        var file = new CatalogMediaFileSummary(
            "file-1",
            @"M:\Anime\Samurai Champloo\Trailers\Samurai Champloo - S00E01 - Trailer.mkv",
            @"M:\Anime",
            "1080p",
            CatalogAvailability.Online,
            null,
            null);
        var episode = new CatalogEpisodeSummary("episode-1", 1, "Trailer", file);
        var season = new CatalogSeasonSummary("season-1", 0, "Specials", [episode]);
        var details = new CatalogTitleDetails(title, [season], []);

        var aliases = MetadataSearchAliasBuilder.Build(title, details);

        Assert.DoesNotContain(aliases, alias => alias.Equals("Trailers", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(aliases, alias => alias.Equals("Samurai Champloo", StringComparison.OrdinalIgnoreCase));
    }
}
