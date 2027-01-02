using System.Text.RegularExpressions;

namespace EasyFlix.Core.Tests;

/// <summary>Everything that moves is drawn by the window's thread, so nothing slow may run there.</summary>
public sealed class SmoothWindowContractTests
{
    [Theory]
    [InlineData("EasyFlix.Core", "CatalogMediaProbeService.cs", 3)]
    [InlineData("EasyFlix.Core", "MediaProbeService.cs", 3)]
    [InlineData("EasyFlix.App", "LocalSubtitleService.cs", 2)]
    [InlineData("EasyFlix.App", "PlaybackLauncher.cs", 2)]
    public void AHelperProgramIsNotStartedByTheWindowsThread(string project, string file, int starts)
    {
        // Windows checks a program before it runs, which can take longer than a second.
        var code = RepositoryRoot.Read("src", project, "Services", file);
        Assert.Equal(starts, Regex.Count(code, @"Task\.Run\((\(\) => Process\.Start\(|process\.Start,)"));
        Assert.Equal(starts, Regex.Count(code, @"[Pp]rocess\.Start\b"));
    }

    [Fact]
    public void TheLibraryIsNotReadByTheWindowsThread()
    {
        // SQLite has no real async reads: without Task.Run they all happen between two frames.
        var code = RepositoryRoot.Read("src", "EasyFlix.App", "ViewModels", "BrowseViewModel.cs");
        foreach (var slow in new[] { "_store.InitializeAsync(", "_store.LoadTitleSummariesAsync(", "Finder.UnsureTitlesAsync(", "_localRefresh.RefreshAsync(",
            "_store.LoadFavoriteTitleIdsAsync(", "_store.LoadContinueWatchingAsync(", "_store.LoadUpNextAsync(", "_store.LoadPlaybackHistoryAsync(" })
            Assert.Contains("Task.Run(() => " + slow, code);
    }

    [Fact]
    public void TheTracksOfAFileAreNotReadByTheWindowsThread()
    {
        var code = RepositoryRoot.Read("src", "EasyFlix.App", "ViewModels", "TitleDetailsViewModel.cs");
        var start = code.IndexOf("var (found, length, audio, subtitles) = await Task.Run(async () =>", StringComparison.Ordinal);
        Assert.True(start > 0);
        // The folder of the film may be on a slow drive, and the first language name makes Windows load hundreds of them.
        var reading = code[start..code.IndexOf("}, reading.Token);", start, StringComparison.Ordinal)];
        foreach (var slow in new[] { "_probe.InspectAsync(", "CatalogMediaProbeService.DurationAsync(", "TrackText.Audio(", "TrackText.Subtitles(" })
            Assert.Contains(slow, reading);
        Assert.Contains("Task.Run(() => store.LoadTitleDetailsAsync(", code);
    }

    [Fact]
    public void TheOpeningMovesWhileTheLibraryIsBeingOpened()
    {
        var window = RepositoryRoot.Read("src", "EasyFlix.App", "BrowseWindow.xaml.cs");

        Assert.Contains("new OwnThread { Content = () => new Opening(_opening) }", window);
        // The opening is on the screen before the rest of the window is built.
        var constructor = window[window.IndexOf("public BrowseWindow()", StringComparison.Ordinal)..window.IndexOf("private void Build()", StringComparison.Ordinal)];
        Assert.Contains("Content = _cover;", constructor);
        Assert.DoesNotContain("InitializeComponent();", constructor);
    }

    [Fact]
    public void TheLibraryNeverStaysBehindTheOpening()
    {
        var window = RepositoryRoot.Read("src", "EasyFlix.App", "BrowseWindow.xaml.cs");

        Assert.Contains("await Task.WhenAny(_openingEnded.Task, Task.Delay(3000));\n        EndOpening();", window.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void TheNameStandsOverHome_AndItsColoursMeetOnceTheOpeningIsGone()
    {
        var code = RepositoryRoot.Read("src", "EasyFlix.App", "BrowseWindow.xaml.cs");
        var window = RepositoryRoot.Read("src", "EasyFlix.App", "BrowseWindow.xaml");
        var end = code[code.IndexOf("private void EndOpening()", StringComparison.Ordinal)..];

        Assert.InRange(window.IndexOf("<local:NameInLight x:Name=\"Brand\"", StringComparison.Ordinal), 0, window.IndexOf("x:Name=\"NavHome\"", StringComparison.Ordinal));
        // While the opening is in front, everything behind it is in its place at once and nothing moves.
        Assert.InRange(end.IndexOf("Brand.Join();", StringComparison.Ordinal), end.IndexOf("Motion.Covered = false;", StringComparison.Ordinal), 600);
        // A narrow sidebar has no room for the name, and shows the play sign instead.
        Assert.Contains("BrandSign.Visibility = rail ? Visibility.Visible : Visibility.Collapsed;", code);
    }

    [Fact]
    public void TheEmptyShelf_LightsUpOnceTheOpeningIsGone_AndMoviesAreLookedForOnlyWhenThePageIsSeen()
    {
        var window = RepositoryRoot.Read("src", "EasyFlix.App", "BrowseWindow.xaml.cs");
        var end = window[window.IndexOf("private void EndOpening()", StringComparison.Ordinal)..];
        var page = RepositoryRoot.Read("src", "EasyFlix.App", "Views", "AddMediaPage.xaml.cs");

        Assert.InRange(end.IndexOf("_addMedia.LightUp();", StringComparison.Ordinal), end.IndexOf("Motion.Covered = false;", StringComparison.Ordinal), 600);
        var search = page.IndexOf("Task.Run(LookForMovies)", StringComparison.Ordinal);
        Assert.InRange(search, page.IndexOf("if (IsVisible)", StringComparison.Ordinal), page.IndexOf("private async Task PrepareAsync()", StringComparison.Ordinal));
        Assert.Equal(search, page.LastIndexOf("Task.Run(LookForMovies)", StringComparison.Ordinal));
    }

    [Fact]
    public void TheShelfIsOnePicture_ReadOnlyWhileTheLibraryIsEmpty()
    {
        // Its light is worked out beforehand. Nothing of it is computed in the app, and a full library never reads it.
        var page = RepositoryRoot.Read("src", "EasyFlix.App", "Views", "AddMediaPage.xaml");
        var code = RepositoryRoot.Read("src", "EasyFlix.App", "Views", "AddMediaPage.xaml.cs");

        Assert.True(File.Exists(Path.Combine(RepositoryRoot.Find(), "src", "EasyFlix.App", "Assets", "Shelf.jpg")));
        Assert.Contains("<Image x:Name=\"Shelf\"", page);
        Assert.DoesNotContain("Shelf.jpg", page);
        Assert.Contains("if (first && Shelf.Source is null)", code);
    }

    [Fact]
    public void TheWindowIsBlackBeforeItsFirstPicture()
    {
        // Without this, Windows shows a grey window until the opening has drawn itself.
        var window = RepositoryRoot.Read("src", "EasyFlix.App", "BrowseWindow.xaml.cs");

        Assert.Contains("SourceInitialized += (_, _) => WindowChromeService.PaintBlackFirst(this);", window);
    }

    [Fact]
    public void TheOpeningIsThePlayButtonOfGlass()
    {
        var assets = Path.Combine(RepositoryRoot.Find(), "src", "EasyFlix.App", "Assets");
        var opening = RepositoryRoot.Read("src", "EasyFlix.App", "Views", "OpeningPicture.cs");

        Assert.All(new[] { "Play", "PlayLit" }, name =>
        {
            Assert.True(File.Exists(Path.Combine(assets, name + ".png")));
            Assert.Contains($"Read(\"{name}\")", opening);
        });
        Assert.Contains("<Resource Include=\"Assets\\Play*.png\" />", RepositoryRoot.Read("src", "EasyFlix.App", "EasyFlix.App.csproj"));
    }
}
