using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

/// <summary>Where the movies probably are, so a new owner only has to say yes. It only reads names and sizes.</summary>
public sealed class MoviePlacesTests : IDisposable
{
    private readonly string _temp = Directory.CreateTempSubdirectory("easyflix-places-").FullName;

    public void Dispose() => Directory.Delete(_temp, recursive: true);

    [Fact]
    public void TheFoldersOfADriveWithFilmsInThem_AreFound_TheFullestFirst()
    {
        Film("D", "Movies", "Vesper (2022)", "Vesper.mkv");
        Film("D", "Movies", "Iron Orchard (2019).mp4");
        Film("D", "Shows", "Copper Sun", "Season 1", "Copper Sun S01E01.mkv");
        Film("D", "Papers", "tax.pdf");

        Assert.Equal([new(At("D", "Movies"), 2), new(At("D", "Shows"), 1)], Find(drives: ["D"]));
    }

    [Fact]
    public void ADriveThatIsAllFilms_IsOnePlace()
    {
        foreach (var name in new[] { "Vesper", "Iron Orchard", "Copper Sun", "Paper Lanterns" }) Film("E", name, name + ".mkv");
        Film("F", "Vesper.mkv");

        Assert.Equal([new(At("E"), 4), new(At("F"), 1)], Find(drives: ["E", "F"]));
    }

    [Fact]
    public void TheDriveOfWindows_IsNeverOnePlace()
    {
        Directory.CreateDirectory(At("C", "Windows"));
        Film("C", "stray.mkv");
        foreach (var name in new[] { "One", "Two", "Three", "Four" }) Film("C", name, name + ".mkv");

        Assert.DoesNotContain(Find(drives: ["C"]), place => place.Folder == At("C"));
    }

    [Fact]
    public void AFolderOfWindows_IsAPlaceItself_AndNotFoundTwice()
    {
        Film("D", "Videos", "Vesper.mkv");
        Film("D", "Videos", "Trips", "Iron Orchard.mkv");

        Assert.Equal([new(At("D", "Videos"), 2)], Find(folders: [Path.Combine("D", "Videos")], drives: ["D"]));
    }

    [Theory]
    [InlineData("Windows")]
    [InlineData("Program Files")]
    [InlineData("Users")]
    [InlineData("SteamLibrary")]
    [InlineData("$Recycle.Bin")]
    [InlineData(".cache")]
    public void WhatBelongsToWindowsAndGames_IsLeftAlone(string folder)
    {
        Film("C", folder, "intro.mp4");

        Assert.Empty(Find(drives: ["C"]));
    }

    [Fact]
    public void ShortClipsAndHiddenFolders_DoNotCount()
    {
        Film("D", "Phone", "clip.mp4", megabytes: 8);
        Film("D", "Secret", "Vesper.mkv");
        File.SetAttributes(At("D", "Secret"), FileAttributes.Directory | FileAttributes.Hidden);

        Assert.Empty(Find(drives: ["D"]));
    }

    [Fact]
    public void AFolderThatIsNotThere_IsNoProblem() => Assert.Empty(Find(folders: ["nowhere"], drives: ["Z"]));

    [Fact]
    public void WhenTimeIsUp_TheSearchJustEnds()
    {
        Film("D", "Movies", "Vesper.mkv");
        using var over = new CancellationTokenSource();
        over.Cancel();

        Assert.Empty(MoviePlaces.Find([], [At("D")], over.Token));
    }

    [Fact]
    public void APlaceSaysWhatItIs()
    {
        Assert.Equal(("Movies", "Drive D · 318 videos"), Words(new(@"D:\Movies", 318)));
        Assert.Equal(("Drive E", "The whole drive · 1 video"), Words(new(@"E:\", 1)));
        Assert.Equal(("Movies", "Drive D · more than 318 videos"), Words(new(@"D:\Movies", 318, More: true)));
        Assert.Equal(("Videos", "Your Windows folder · 24 videos"), Words(new(@"C:\Users\Sam\Videos", 24)));

        static (string, string) Words(MoviePlace place) => (place.Name, place.About);
    }

    private IReadOnlyList<MoviePlace> Find(string[]? folders = null, string[]? drives = null)
        => MoviePlaces.Find([.. (folders ?? []).Select(folder => At(folder))], [.. (drives ?? []).Select(drive => At(drive))]);

    private string At(params string[] parts) => Path.Combine([_temp, .. parts]);

    private void Film(params string[] parts) => Film(60, parts);

    private void Film(string drive, string folder, string name, int megabytes) => Film(megabytes, drive, folder, name);

    private void Film(int megabytes, params string[] parts)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(At(parts))!);
        using var file = File.Create(At(parts));
        file.SetLength(megabytes * 1024L * 1024);
    }
}
