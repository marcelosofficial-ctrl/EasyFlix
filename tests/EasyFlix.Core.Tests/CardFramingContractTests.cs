namespace EasyFlix.Core.Tests;

public sealed class CardFramingContractTests
{
    [Fact]
    public void LibraryCardFraming_StaysCenteredUniformToFillWithoutPerTitleOffsets()
    {
        var cards = RepositoryRoot.Read("src", "EasyFlix.App", "Theme", "Cards.xaml");
        var artwork = RepositoryRoot.Read("src", "EasyFlix.App", "Infrastructure", "Artwork.cs");
        var row = RepositoryRoot.Read("src", "EasyFlix.App", "Infrastructure", "PosterRow.cs");

        Assert.Contains("Product invariant: card artwork is center-cropped in one fixed viewport at every window size.", cards);
        Assert.Contains("<ui:PosterLight x:Name=\"Picture\" Width=\"168\" Height=\"252\">", cards);
        Assert.Contains("CardWidth = 168;", row);

        // Fill the slot, keep the middle.
        Assert.Contains("Cover(BitmapSource image, Rect slot) => Centre(image, slot, Math.Max);", artwork);
        Assert.Contains("new Point((slot.Width - size.Width) / 2, (slot.Height - size.Height) / 2)", artwork);

        Assert.DoesNotContain("ArtworkOffset", cards, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("PosterOffset", cards, StringComparison.OrdinalIgnoreCase);
        // A poster card never chooses its own anchor.
        Assert.DoesNotContain("Anchor=", cards);
    }
}
