namespace EasyFlix.Core.Tests;

public sealed class SetupBrowseRefreshContractTests
{
    [Fact]
    public void AddingAFolder_SavesItAndThenChecksTheLibrary()
    {
        var source = RepositoryRoot.Read("src", "EasyFlix.App", "ViewModels", "BrowseViewModel.cs");
        var start = source.IndexOf("public async Task<FoldersAdded> AddFoldersAsync", StringComparison.Ordinal);
        Assert.True(start >= 0);

        var method = source[start..source.IndexOf("\n    }", start, StringComparison.Ordinal)];
        var saved = method.IndexOf("_settings.Save(", StringComparison.Ordinal);
        Assert.True(saved >= 0);
        Assert.True(saved < method.IndexOf("await RefreshAsync();", StringComparison.Ordinal));
    }
}
