using System.Text.RegularExpressions;

namespace EasyFlix.Core.Tests;

public sealed class ThemeTests
{
    [Fact]
    public void App_HasOneWindowAndOneDialog()
    {
        Assert.Equal(["AppDialog.xaml", "BrowseWindow.xaml"],
            Screens().Where(file => File.ReadAllText(file).TrimStart('\uFEFF').StartsWith("<Window ")).Select(Path.GetFileName).Order());
        Assert.Equal([], Directory.EnumerateFiles(Path.Combine(RepositoryRoot.Find(), "src", "EasyFlix.App"), "*.cs", SearchOption.AllDirectories)
            .Where(file => File.ReadAllText(file).Contains("MessageBox.Show")).Select(Path.GetFileName));
    }

    // WPF starts an animation from the value below the "current" one, so with SetCurrentValue nothing would move.
    [Fact]
    public void MotionStartValues_AreRealValues()
        => Assert.DoesNotContain("SetCurrentValue(", RepositoryRoot.Read("src", "EasyFlix.App", "Infrastructure", "Motion.cs"));

    [Fact]
    public void Colors_LiveInOneFile()
    {
        var hexColor = new Regex("\"#[0-9A-Fa-f]{3,8}\"");

        Assert.Equal(["Colors.xaml"], Screens().Where(file => hexColor.IsMatch(File.ReadAllText(file))).Select(Path.GetFileName));
    }

    [Fact]
    public void HighContrast_ReplacesEveryColor()
    {
        Assert.Equal(Keys("Colors.xaml"), Keys("HighContrast.xaml"));

        static IEnumerable<string> Keys(string file) => Regex
            .Matches(RepositoryRoot.Read("src", "EasyFlix.App", "Theme", file), "x:Key=\"(\\w+)\"")
            .Select(match => match.Groups[1].Value).Order();
    }

    [Fact]
    public void Text_IsNeverSmallerThanElevenAndAHalf()
    {
        var size = new Regex("FontSize(?:\"\\s+Value)?=\"([0-9.]+)\"");
        var tooSmall = Screens().SelectMany(file => size.Matches(File.ReadAllText(file))
            .Where(match => double.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) < 11.5)
            .Select(match => $"{Path.GetFileName(file)}: {match.Value}"));

        Assert.Equal([], tooSmall);
    }

    [Fact]
    public void DropDowns_ShowTheChosenItemsNameInAReadableColor()
    {
        var theme = RepositoryRoot.Read("src", "EasyFlix.App", "Theme", "Controls.xaml");

        Assert.Contains("ContentTemplateSelector=\"{TemplateBinding ItemTemplateSelector}\"", theme);
        Assert.Contains("TextElement.Foreground=\"{TemplateBinding Foreground}\"", theme);
    }

    private static IEnumerable<string> Screens() => Directory
        .EnumerateFiles(Path.Combine(RepositoryRoot.Find(), "src", "EasyFlix.App"), "*.xaml", SearchOption.AllDirectories)
        .Where(file => !Regex.IsMatch(file, @"[\\/](bin|obj)[\\/]"));
}
