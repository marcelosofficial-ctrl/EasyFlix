using System.Text.Json;
using EasyFlix.Core.Rooms;

namespace EasyFlix.Core.Tests;

public sealed class RoomLettersTests
{
    private static readonly Uri Service = new("https://room.example");
    private static readonly string Room = new('a', 64);
    private const string Key = "AbCdEfGhIjKlMnOpQrSt_-";
    private const string Person = """{"id":"abcdefgh","name":"Mika","picture":"fox","host":true,"control":true,"asks":false,"waiting":false,"here":true}""";
    private const string Anchor = """{"playing":false,"place":0,"at":5,"seq":3}""";

    private static (RoomView View, RoomNews News)? Apply(RoomView? view, string json) => RoomLetters.Apply(view, JsonDocument.Parse(json).RootElement);

    private static RoomView Welcome(string people = Person, string film = "null")
        => Apply(null, $$"""{"t":"welcome","you":"abcdefgh","session":"x","now":5,"film":{{film}},"anchor":{{Anchor}},"next":null,"everyone":false,"locked":false,"people":[{{people}}]}""")!.Value.View;

    [Fact]
    public void Link_IsReadBackFromAChatMessage()
    {
        var pass = RoomLink.Read(Service, $"Film starts at 8! {RoomLink.Write(Service, Room, Key)} bring snacks");
        Assert.Equal(new RoomPass(Room, Key), pass);
    }

    [Theory]
    [InlineData("")]
    [InlineData("https://room.example/")]
    [InlineData("https://room.example/#short.AbCdEfGhIjKlMnOpQrSt_-")]
    [InlineData("https://evil.example/#aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.AbCdEfGhIjKlMnOpQrSt_-")]
    [InlineData("https://room.example.evil.example/#aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.AbCdEfGhIjKlMnOpQrSt_-")]
    [InlineData("http://room.example/#aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.AbCdEfGhIjKlMnOpQrSt_-")]
    [InlineData("https://room.example/#aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.AbCdEfGhIjKlMnOpQrSt_-X")]
    public void Link_OfAnotherServerOrBrokenIsRefused(string text) => Assert.Null(RoomLink.Read(Service, text));

    [Fact]
    public void Welcome_BuildsTheView()
    {
        var view = Welcome(film: """{"key":"k:1","title":"Night Ferry","year":2026,"season":null,"episode":null,"name":null,"length":5400}""");
        Assert.True(view.Me is { Name: "Mika", Host: true });
        Assert.Equal(new RoomFilm("k:1", "Night Ferry", 2026, null, null, null, 5400), view.Film);
        Assert.Equal(new RoomAnchor(false, 0, 5, 3), view.Anchor);
    }

    [Fact]
    public void Anchor_OlderThanTheKnownOneIsIgnored()
    {
        var view = Welcome();
        Assert.Null(Apply(view, """{"t":"anchor","anchor":{"playing":true,"place":9,"at":1,"seq":3},"by":"abcdefgh","did":"play"}"""));
        var (next, news) = Apply(view, """{"t":"anchor","anchor":{"playing":true,"place":9,"at":1,"seq":4},"by":"abcdefgh","did":"play"}""")!.Value;
        Assert.Equal(9, next.Anchor.Place);
        Assert.Equal(new RoomNews("anchor", "abcdefgh", "play"), news);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"t":5}""")]
    [InlineData("""{"t":"format"}""")]
    [InlineData("""{"t":"anchor"}""")]
    [InlineData("""{"t":"anchor","anchor":{"playing":"yes","place":9,"at":1,"seq":4},"by":"abcdefgh","did":"play"}""")]
    [InlineData("""{"t":"anchor","anchor":{"playing":true,"place":9,"at":1,"seq":4},"by":"<b>","did":"play"}""")]
    [InlineData("""{"t":"people","people":7,"everyone":false,"locked":false}""")]
    [InlineData("""{"t":"film","film":{"key":"k","title":"\n","year":null,"season":null,"episode":null,"name":null,"length":null},"anchor":{"playing":false,"place":0,"at":1,"seq":4},"by":"abcdefgh"}""")]
    public void Nonsense_ChangesNothing(string json) => Assert.Null(Apply(Welcome(), json));

    [Fact]
    public void Names_AreCleanedAndCutAgain()
    {
        var long_ = new string('x', 90);
        var view = Welcome(Person.Replace("Mika", "  Ka\\u202Ei\\n " + long_) + "," + Person.Replace("Mika", "\\u200B").Replace("abcdefgh", "bbbbbbbb"));
        Assert.Equal("Kai " + new string('x', 20), view.People[0].Name);
        Assert.Equal("Someone", view.People[1].Name);
    }

    [Fact]
    public void Clean_KeepsOtherAlphabetsAndWholeEmoji()
    {
        Assert.Equal("ゆき", RoomLetters.Clean("ゆき", 24));
        Assert.Equal("ab😀", RoomLetters.Clean("ab😀c", 3));
        Assert.Equal("", RoomLetters.Clean(null, 3));
    }

    [Theory]
    [InlineData("Night Ferry", 2026, null, null, "night ferry", 2026, null, null, true)]
    [InlineData("Night Ferry", 2026, null, null, "Night Ferry", 2027, null, null, true)]
    [InlineData("Night Ferry", 2026, null, null, "Night Ferry", 1998, null, null, false)]
    [InlineData("Night Ferry", 2026, null, null, "Night Ferry", null, null, null, true)]
    [InlineData("Harbor: Lights", 2024, 1, 4, "Harbor Lights", 2020, 1, 4, true)]
    [InlineData("Harbor Lights", 2024, 1, 4, "Harbor Lights", 2024, 1, 5, false)]
    [InlineData("Harbor Lights", 2024, 1, 4, "Harbor Lights", 2024, null, null, false)]
    public void Film_IsFoundInTheOwnLibrary(string title, int? year, int? season, int? episode, string mine, int? myYear, int? mySeason, int? myEpisode, bool same)
        => Assert.Equal(same, new RoomFilm("k", title, year, season, episode, null, null).IsSameAs(mine, myYear, mySeason, myEpisode));
}
