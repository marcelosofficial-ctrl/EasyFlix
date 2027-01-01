using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class MetadataMatchPolicyTests
{
    [Theory]
    [InlineData("To Love-Ru", "To Love Ru")]
    [InlineData("Dr. Stone", "Dr Stone")]
    [InlineData("Attack on Titan", "Attack on Titan")]
    [InlineData("Nausicaa of the Valley of the Wind", "Nausica\u00E4 of the Valley of the Wind")]
    [InlineData("Amelie", "Am\u00E9lie")]
    [InlineData("Fast and Furious", "Fast & Furious")]
    [InlineData("Rocky 2", "Rocky II")]
    [InlineData("Dune Part 2", "Dune: Part Two")]
    [InlineData("Avengers", "The Avengers")]
    [InlineData("Oceans Eleven", "Ocean's Eleven")]
    [InlineData("Arcane", "Arcane")]
    [InlineData("Blade Runner 2049", "Blade Runner 2049")]
    [InlineData("Samurai Champloo", "Samurai Champloo")]
    [InlineData("Hunter x Hunter", "Hunter X Hunter")]
    public void TheSameTitleIsAccepted(string wanted, string candidate) => Assert.True(IsAccepted(wanted, candidate));

    [Theory]
    [InlineData("To Love-Ru", "To Love")]
    [InlineData("To Love-Ru", "Love O2O")]
    [InlineData("Dr. Stone", "Stone House")]
    [InlineData("Hunter x Hunter", "Winter X Games")]
    [InlineData("Arcane", "Cane")]
    [InlineData("Trailers", "Travelers")]
    [InlineData("Blade Runner", "Blade Runner 2099")]
    [InlineData("Blade Runner 2049", "Blade Runner 2099")]
    [InlineData("Rocky", "Rocky II")]
    [InlineData("The Lord of the Rings The Two Towers", "The Lord of the Rings The Return of the King")]
    public void AnotherTitleIsRejected(string wanted, string candidate) => Assert.False(IsAccepted(wanted, candidate));

    [Fact]
    public void TheExactNameGoesBeforeTheSameNameWithThe()
    {
        Assert.Equal("Dark", MetadataMatchPolicy.Pick(["Dark"], null, true, [Found("The Dark", 4900), Found("Dark")])?.Title.Title);
        // A film that hardly anybody knows does not stand in for the famous one.
        Assert.Null(MetadataMatchPolicy.Pick(["Avengers"], null, true, [Found("The Avengers", 30000), Found("Avengers", 2000)]));
        Assert.Equal("The Avengers", MetadataMatchPolicy.Pick(["Avengers"], null, true, [Found("The Avengers", 30000), Found("Avengers", 20)])?.Title.Title);
    }

    [Theory]
    [InlineData("Drama")]
    [InlineData("Specials")]
    [InlineData("Trailers")]
    [InlineData("Extras")]
    [InlineData("Featurettes")]
    [InlineData("TV Shows")]
    public void NamesThatSayNothingAreNeverAccepted(string value) => Assert.False(IsAccepted(value, value));

    private static bool IsAccepted(string wanted, string candidate)
        => MetadataMatchPolicy.Pick([wanted], null, true, [Found(candidate)]) is not null;

    private static OnlineTitle Found(string name, double known = 5000) => new("Test", "1", name, "2001", "", new("https://example.invalid"), null, null, known, [name]);
}
