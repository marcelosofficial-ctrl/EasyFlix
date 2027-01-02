using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class CatalogIdentityTests
{
    [Fact]
    public void TitleId_IsStableAcrossCaseAndExtraSpaces()
    {
        var left = CatalogIdentity.TitleId(MediaKind.Movie, "Blade Runner 2049", "2017");
        var right = CatalogIdentity.TitleId(MediaKind.Movie, "  blade   runner 2049 ", "2017");

        Assert.Equal(left, right);
    }

    [Theory]
    [InlineData("Cyberpunk: Edgerunners", "Cyberpunk Edgerunners")]
    [InlineData("The Walking Dead: Dead City", "The Walking Dead - Dead City")]
    [InlineData("Law & Order", "Law and Order")]
    [InlineData("Marvel's Daredevil", "Marvels Daredevil")]
    [InlineData("Pokémon", "Pokemon")]
    public void AShowIsOneShowHoweverItsNameIsWritten(string one, string other)
        => Assert.Equal(CatalogIdentity.SeriesTitleId(one), CatalogIdentity.SeriesTitleId(other));

    [Fact]
    public void AnOrdinaryShowKeepsTheIdItAlwaysHad()
    {
        Assert.Equal("e14c639669420cb471060b7f", CatalogIdentity.SeriesTitleId("Breaking Bad"));
        Assert.NotEqual(CatalogIdentity.SeriesTitleId("進撃の巨人"), CatalogIdentity.SeriesTitleId("鬼滅の刃"));
        Assert.NotEqual(CatalogIdentity.SeriesTitleId("???"), CatalogIdentity.SeriesTitleId("!!!"));
    }

    [Fact]
    public void TitleId_DistinguishesKinds()
    {
        var movie = CatalogIdentity.TitleId(MediaKind.Movie, "Monster", null);
        var anime = CatalogIdentity.TitleId(MediaKind.Anime, "Monster", null);

        Assert.NotEqual(movie, anime);
    }
}
