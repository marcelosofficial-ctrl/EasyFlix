namespace EasyFlix.Core.Tests;

public sealed class HistoryFavoritesRefreshContractTests
{
    // Home used to be refreshed when the history window closed. Now history is a page, and Home follows every saved change.
    [Fact]
    public void HomeFollowsEveryChangeToTheHistory()
    {
        var library = RepositoryRoot.Read("src", "EasyFlix.App", "ViewModels", "BrowseViewModel.cs");
        Assert.Contains("_store.ProgressChanged += Store_ProgressChanged;", library);

        var start = library.IndexOf("private void Store_ProgressChanged()", StringComparison.Ordinal);
        var handler = library[start..library.IndexOf("\n    }", start, StringComparison.Ordinal)];
        Assert.Contains("RefreshContinueWatchingAsync", handler);
        Assert.Contains("RefreshUpNextAsync", handler);
    }

    [Fact]
    public void HistoryPage_ClearsThroughTheStore_AndCanUndoOneItem()
    {
        var page = RepositoryRoot.Read("src", "EasyFlix.App", "Views", "HistoryPage.xaml.cs");

        Assert.Contains("_store.DeletePlaybackProgressAsync(", page);
        Assert.Contains("_store.RestorePlaybackProgressAsync(", page);
        Assert.True(page.IndexOf("AppDialog.Ask(", StringComparison.Ordinal) is > 0 and var asked
            && asked < page.IndexOf("_store.DeleteAllPlaybackProgressAsync(", StringComparison.Ordinal));
    }
}
