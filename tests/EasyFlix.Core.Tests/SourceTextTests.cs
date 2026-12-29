using System.Text.RegularExpressions;

namespace EasyFlix.Core.Tests;

public sealed class SourceTextTests
{
    [Fact]
    public void SourceAndDocs_ContainNoGarbledText()
    {
        // Box-drawing letters and a stray Greek capital are what "·", "…" and dashes turn into when saved in the wrong encoding.
        var garbled = new Regex("[\u0393\u251C\u252C\u256C\uFFFD]");

        Assert.Equal([], TextFiles().Where(file => garbled.IsMatch(File.ReadAllText(file))));
    }

    [Fact]
    public void Screens_UseTheCurrentProductName()
    {
        Assert.Equal([], TextFiles().Where(file => file.EndsWith(".xaml") && File.ReadAllText(file).Contains("ReelShelf")));
    }

    private static IEnumerable<string> TextFiles()
    {
        var root = RepositoryRoot.Find();
        return new[] { "src", "tests", "docs" }
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(root, folder), "*", SearchOption.AllDirectories))
            .Where(file => Path.GetExtension(file) is ".cs" or ".xaml" or ".md")
            .Where(file => !Regex.IsMatch(file, @"[\\/](bin|obj)[\\/]"));
    }
}

internal static class RepositoryRoot
{
    public static string Find()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EasyFlix.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("EasyFlix repository root not found.");
    }

    public static string Read(params string[] path) => File.ReadAllText(Path.Combine([Find(), .. path]));
}
