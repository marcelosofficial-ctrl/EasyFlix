using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class LibraryPlannerTests
{
    [Theory]
    [InlineData(MediaKind.Movie, "")]
    [InlineData(MediaKind.TvShow, "TV Shows")]
    [InlineData(MediaKind.Anime, "Anime Series")]
    public void RoutesItemsToTheirLibraryCategory(MediaKind kind, string expectedFolder)
    {
        var item = new MediaItem
        {
            SourcePath = @"D:\Media\Example.mkv",
            SourceRoot = @"D:\Media",
            OriginalName = "Example.mkv",
            Quality = "1080p",
            Kind = kind,
            SuggestedName = "Example [1080p]",
            VideoCount = 1
        };
        var planner = new LibraryPlanner();

        var action = Assert.Single(planner.BuildPlan([item], @"C:\Library"));

        Assert.Equal(Path.Combine(@"C:\Library", expectedFolder, "Example [1080p].lnk"), action.ShortcutPath);
    }

    [Fact]
    public void SeasonsOfDifferentShows_GetTheirOwnShortcut()
    {
        MediaItem Season(string show, string name) => new()
        {
            SourcePath = $@"D:\TV\{show}\{name}", SourceRoot = @"D:\TV", OriginalName = name, Quality = "1080p", IsFolder = true,
            Kind = MediaKind.TvShow, SeriesTitle = show, SeasonLabel = name, SuggestedName = name, VideoCount = 8
        };

        var plan = new LibraryPlanner().BuildPlan(
            [Season("Harbor Lights", "Season 01"), Season("Undertow", "Season 01"), Season("Undertow", "Undertow Season 02")], @"C:\Library");

        Assert.Equal(
            ["Harbor Lights Season 01.lnk", "Undertow Season 01.lnk", "Undertow Season 02.lnk"],
            plan.Select(action => Path.GetFileName(action.ShortcutPath)));
    }

    [Fact]
    public void TwoFilesWithTheSameName_DoNotShareAShortcut()
    {
        MediaItem Movie(string folder) => new()
        {
            SourcePath = $@"D:\{folder}\Vesper.mkv", SourceRoot = @"D:\", OriginalName = "Vesper.mkv", Quality = "1080p",
            Kind = MediaKind.Movie, SuggestedName = folder == "C" ? "" : "Vesper (2022)", VideoCount = 1
        };

        var plan = new LibraryPlanner().BuildPlan([Movie("A"), Movie("B"), Movie("C")], @"C:\Library");

        Assert.Equal(["Vesper (2022).lnk", "Vesper (2022) (2).lnk", "Vesper.mkv.lnk"], plan.Select(action => Path.GetFileName(action.ShortcutPath)));
    }

    [Fact]
    public void OmitsUnselectedItems()
    {
        var item = new MediaItem
        {
            SourcePath = @"D:\Media\Example.mkv",
            SourceRoot = @"D:\Media",
            OriginalName = "Example.mkv",
            Quality = "1080p",
            Kind = MediaKind.Movie,
            SuggestedName = "Example [1080p]",
            VideoCount = 1,
            IsSelected = false
        };

        Assert.Empty(new LibraryPlanner().BuildPlan([item], @"C:\Library"));
    }
}
