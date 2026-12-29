namespace EasyFlix.Core.Tests;

public sealed class SearchEmptyStateContractTests
{
    [Fact]
    public void SearchProvidesNoResultsFeedbackAndClearAction()
    {
        var viewModel = RepositoryRoot.Read("src", "EasyFlix.App", "ViewModels", "BrowseViewModel.cs");
        var page = RepositoryRoot.Read("src", "EasyFlix.App", "Views", "LibraryPage.xaml.cs");
        var window = RepositoryRoot.Read("src", "EasyFlix.App", "BrowseWindow.xaml");
        var code = RepositoryRoot.Read("src", "EasyFlix.App", "BrowseWindow.xaml.cs");

        Assert.Contains("public bool ShowSearchEmptyState => IsSearchActive && BrowseTitles.Count == 0;", viewModel);
        Assert.Contains("OnPropertyChanged(nameof(ShowSearchEmptyState));", viewModel);
        Assert.Contains("{ ShowSearchEmptyState: true } => (\"No titles match your search.\"", page);
        Assert.Contains("if (_library.ShowSearchEmptyState) _shell.ClearSearch();", page);
        Assert.Contains("Click=\"ClearSearch_Click\"", window);

        // Both ways to clear the search empty the field and leave the cursor in it.
        var start = code.IndexOf("private void ClearSearch_Click", StringComparison.Ordinal);
        var end = code.IndexOf("// ---- Going back", start, StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start);
        var handlers = code[start..end];
        Assert.Equal(2, handlers.Split("SearchBox.Text = string.Empty;").Length - 1);
        Assert.Equal(2, handlers.Split("SearchBox.Focus();").Length - 1);
    }
}
