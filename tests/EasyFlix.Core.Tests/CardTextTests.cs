using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class CardTextTests
{
    private static readonly string[] Drives = [@"C:\", @"D:\"];

    [Theory]
    [InlineData(MediaKind.Movie, "2021", 0, "2021")]
    [InlineData(MediaKind.Movie, null, 0, "Movie")]
    [InlineData(MediaKind.TvShow, null, 1, "1 season")]
    [InlineData(MediaKind.Anime, "2019", 3, "3 seasons")]
    [InlineData(MediaKind.TvShow, null, 0, "TV Show")]
    public void Caption_SaysOneUsefulFact(MediaKind kind, string? year, int seasons, string expected)
        => Assert.Equal(expected, CardText.Caption(Title(kind, year, seasons), Drives));

    [Theory]
    [InlineData(CatalogAvailability.Offline, @"E:\Movies", "Drive E: not connected")]
    [InlineData(CatalogAvailability.Offline, @"C:\Old films", "Folder not found")]
    [InlineData(CatalogAvailability.Offline, @"\\nas\films\kids", @"\\nas\films not connected")]
    [InlineData(CatalogAvailability.Offline, null, "Drive not connected")]
    [InlineData(CatalogAvailability.Missing, @"C:\Films", "File not found")]
    public void Caption_NamesTheProblemInstead(CatalogAvailability availability, string? root, string expected)
        => Assert.Equal(expected, CardText.Caption(Title(MediaKind.Movie, "2021", 0, availability, root), Drives));

    [Fact]
    public void Problem_IsEmptyForAFileThatCanPlay()
    {
        Assert.Null(CardText.Problem(CatalogAvailability.Online, @"E:\Movies", Drives));
        Assert.Equal("Drive E: not connected", CardText.Problem(CatalogAvailability.Offline, @"E:\Movies", Drives));
    }

    [Fact]
    public void Spoken_ReadsLikeASentence()
    {
        Assert.Equal("Harbor Lights, TV show, 3 seasons", CardText.Spoken(Title(MediaKind.TvShow, null, 3), Drives));
        Assert.Equal("Harbor Lights, movie, 2021", CardText.Spoken(Title(MediaKind.Movie, "2021", 0), Drives));
        Assert.Equal("Harbor Lights, movie", CardText.Spoken(Title(MediaKind.Movie, null, 0), Drives));
        Assert.Equal("Home video", CardText.Caption(Title(MediaKind.Movie, null, 0) with { DisplayTitle = "IMG_2034" }, Drives));
        Assert.Equal("Harbor Lights, movie, 2021, Drive E: not connected",
            CardText.Spoken(Title(MediaKind.Movie, "2021", 0, CatalogAvailability.Offline, @"E:\"), Drives));
    }

    private static CatalogTitleSummary Title(MediaKind kind, string? year, int seasons,
        CatalogAvailability availability = CatalogAvailability.Online, string? root = null)
        => new("id", kind, "Harbor Lights", year, "", "1080p", null, null, availability, seasons, 0, default, root);
}
