namespace EasyFlix.Core.Tests;

public sealed class LibraryMaintenanceBrowseRefreshContractTests
{
    // The library used to be checked when the maintenance window closed. Now it is checked when a step ends.
    [Fact]
    public void LibraryIsCheckedAgainAfterAToolRan()
    {
        var tools = RepositoryRoot.Read("src", "EasyFlix.App", "ViewModels", "LibraryToolsViewModel.cs");
        var start = tools.IndexOf("private async Task RunAsync(", StringComparison.Ordinal);
        Assert.True(start >= 0);

        var run = tools[start..tools.IndexOf("\n    }", start, StringComparison.Ordinal)];
        Assert.True(run.IndexOf("await step(", StringComparison.Ordinal) is > 0 and var step
            && step < run.IndexOf("await _library.RefreshAsync();", StringComparison.Ordinal));
    }

    [Fact]
    public void ToolsNeverSaveTheFolderList()
        => Assert.DoesNotContain("SourceRoots =", RepositoryRoot.Read("src", "EasyFlix.App", "ViewModels", "LibraryToolsViewModel.cs"));
}
