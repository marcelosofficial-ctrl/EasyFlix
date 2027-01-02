using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

/// <summary>A right picture is set, an unsure one is a question, and a wrong one never appears.</summary>
public sealed class OnlineTitlesTests
{
    private readonly FakeInternet _internet = new();

    [Theory]
    [InlineData("Dune", "1984", "841")]
    [InlineData("Dune", "2021", "438631")]
    [InlineData("Dune", "2022", "438631")] // one year off happens between festival and cinema
    [InlineData("Dune", "1999", null)]
    [InlineData("Dune", null, null)]
    [InlineData("Dune Part Two", "2024", "693134")]
    public async Task AFilmNeedsTheSameTitleAndYear(string title, string? year, string? expected)
    {
        _internet.Movies = [FakeInternet.Movie(438631, "Dune", 2021, 12000), FakeInternet.Movie(841, "Dune", 1984, 3000), FakeInternet.Movie(693134, "Dune: Part Two", 2024, 7000)];

        var answer = await Online().FindAsync(MediaKind.Movie, [title], year, true);

        Assert.Equal(expected, answer.Sure?.ProviderId);
        if (expected is null) Assert.Equal(["438631", "841", "693134"], answer.Choices.Select(choice => choice.ProviderId).Order(Comparer<string>.Create((a, b) => Order(a) - Order(b))));
        static int Order(string id) => Array.IndexOf(["438631", "841", "693134"], id);
    }

    [Theory]
    [InlineData("Avatar", false, "19995")]
    [InlineData("Avatar", true, "19995")]
    [InlineData("Graduation", true, "374475")]
    [InlineData("Graduation", false, null)] // graduation.mp4 is more likely someone's own video
    public async Task WithoutAYearOnlyAFamousFilmIsSure(string title, bool looksLikeAFilm, string? expected)
    {
        _internet.Movies = [FakeInternet.Movie(19995, "Avatar", 2009, 31000), FakeInternet.Movie(7, "Avatar", 2011, 12), FakeInternet.Movie(374475, "Graduation", 2016, 400)];
        Assert.Equal(expected, (await Online().FindAsync(MediaKind.Movie, [title], null, looksLikeAFilm)).Sure?.ProviderId);
    }

    [Fact]
    public async Task AnOrdinaryVideoNameGivesNoQuestionAboutOtherFilms()
    {
        _internet.Movies = [FakeInternet.Movie(1, "Anna", 2019, 3000), FakeInternet.Movie(2, "Anna Karenina", 2012, 3000), FakeInternet.Movie(3, "Birthday Girl", 2001, 300)];

        var answer = await Online().FindAsync(MediaKind.Movie, ["Anna Birthday"], null, false);

        Assert.Null(answer.Sure);
        Assert.Empty(answer.Choices);
    }

    [Fact]
    public async Task ShowsWithTheSameNameAreAQuestion()
    {
        _internet.Shows = """
            [{"show":{"id":526,"name":"The Office","url":"https://tvmaze.com/shows/526","premiered":"2005-03-24","weight":99,"summary":"<p><b>Paper</b>, &amp; people.</p><p>Nine to five.</p>","image":{"original":"https://static.tvmaze.com/a.jpg"}}},
             {"show":{"id":527,"name":"The Office","url":"https://tvmaze.com/shows/527","premiered":"2001-07-09","weight":95,"image":{"original":"https://static.tvmaze.com/b.jpg"}}},
             {"show":{"id":528,"name":"The Office","url":"https://tvmaze.com/shows/528","premiered":"1995-03-11","weight":30,"image":null}}]
            """;

        var answer = await Online(key: null).FindAsync(MediaKind.TvShow, ["The Office"], null, true);

        Assert.Null(answer.Sure);
        Assert.Equal(["526", "527"], answer.Choices.Select(choice => choice.ProviderId));
        Assert.Equal("Paper, & people. Nine to five.", answer.Choices[0].Description);
        Assert.Equal("526", (await Online(key: null).FindAsync(MediaKind.TvShow, ["The Office"], "2005", true)).Sure?.ProviderId);
    }

    [Fact]
    public async Task AnimeComesFromAniListWithoutAKey()
    {
        _internet.Anime = """
            {"data":{"Page":{"media":[
              {"id":97962,"siteUrl":"https://anilist.co/anime/97962","format":"SPECIAL","popularity":7526,"startDate":{"year":2016},"title":{"romaji":"Suntory","english":null,"native":null},"synonyms":["Your Name."],"description":null,"coverImage":{"extraLarge":"https://s4.anilist.co/a.jpg"},"bannerImage":null},
              {"id":21519,"siteUrl":"https://anilist.co/anime/21519","format":"MOVIE","popularity":740301,"startDate":{"year":2016},"title":{"romaji":"Kimi no Na wa.","english":"Your Name.","native":"君の名は。"},"synonyms":[],"description":"Mitsuha.<br><br>(Source: Funimation)","coverImage":{"extraLarge":"https://s4.anilist.co/b.jpg"},"bannerImage":"https://s4.anilist.co/c.jpg"},
              {"id":21355,"siteUrl":"https://anilist.co/anime/21355","format":"TV","popularity":649840,"startDate":{"year":2016},"title":{"romaji":"Re:Zero kara Hajimeru Isekai Seikatsu","english":"Re:ZERO -Starting Life in Another World-","native":null},"synonyms":["Re Zero"],"description":"","coverImage":{"extraLarge":"https://s4.anilist.co/d.jpg"},"bannerImage":null},
              {"id":136,"siteUrl":"https://anilist.co/anime/136","format":"TV","popularity":139582,"startDate":{"year":1999},"title":{"romaji":"HUNTER×HUNTER","english":"Hunter x Hunter","native":null},"synonyms":[],"description":"","coverImage":{"extraLarge":"https://s4.anilist.co/e.jpg"},"bannerImage":null},
              {"id":11061,"siteUrl":"https://anilist.co/anime/11061","format":"TV","popularity":870678,"startDate":{"year":2011},"title":{"romaji":"HUNTER×HUNTER (2011)","english":"Hunter x Hunter (2011)","native":null},"synonyms":[],"description":"","coverImage":{"extraLarge":"https://s4.anilist.co/f.jpg"},"bannerImage":null}]}}}
            """;
        var online = Online(key: null);

        var film = (await online.FindAsync(MediaKind.Movie, ["Your Name"], "2016", true)).Sure!;
        Assert.Equal(("AniList", "21519", "Mitsuha.", "https://s4.anilist.co/c.jpg"), (film.Provider, film.ProviderId, film.Description, film.Backdrop?.ToString()));
        Assert.Equal("21355", (await online.FindAsync(MediaKind.Anime, ["Re Zero"], null, true)).Sure?.ProviderId);
        Assert.Equal(["11061", "136"], (await online.FindAsync(MediaKind.Anime, ["Hunter X Hunter"], null, true)).Choices.Select(choice => choice.ProviderId));
        Assert.Equal("11061", (await online.FindAsync(MediaKind.Anime, ["Hunter X Hunter"], "2011", true)).Sure?.ProviderId);
    }

    [Fact]
    public async Task OnlyTheTitleAndTheYearAreSent()
    {
        await Online().FindAsync(MediaKind.Movie, ["The Prestige"], "2006", true);

        Assert.All(_internet.Asked, asked => Assert.DoesNotContain("Users", asked));
        Assert.Contains(_internet.Asked, asked => asked.Contains("query=The%20Prestige&year=2006"));
        Assert.All(_internet.Agents, agent => Assert.Equal("EasyFlix", agent));
    }

    [Fact]
    public async Task ABrokenConnectionIsNotTheSameAsNoMatch()
    {
        _internet.Broken = true;
        await Assert.ThrowsAsync<HttpRequestException>(() => Online().FindAsync(MediaKind.Movie, ["Dune"], "2021", true));

        _internet.Broken = false;
        _internet.Nonsense = true; // a hotel network that answers everything with its own page
        await Assert.ThrowsAsync<HttpRequestException>(() => Online().FindAsync(MediaKind.TvShow, ["Dark"], null, true));
    }

    [Fact]
    public async Task ASourceThatIsBusyIsAskedAgain()
    {
        _internet.Movies = [FakeInternet.Movie(841, "Dune", 1984, 3000)];
        _internet.BusyAnswers = 2;
        Assert.Equal("841", (await Online().FindAsync(MediaKind.Movie, ["Dune"], "1984", true)).Sure?.ProviderId);
    }

    [Fact]
    public async Task AWrongKeyIsNoticedAndTheOtherSourcesStillWork()
    {
        var online = Online(key: "typo");
        Assert.True(online.KnowsMovies);
        Assert.False(await online.IsKeyGoodAsync());
        Assert.False(online.KnowsMovies);
        Assert.Null((await online.FindAsync(MediaKind.Movie, ["Dune"], "1984", true)).Sure);

        Assert.True(await Online().IsKeyGoodAsync());
    }

    [Fact]
    public async Task TheLongKeyOfTmdbWorksToo()
    {
        _internet.GoodKey = "eyJhbGciOi.test";
        _internet.Movies = [FakeInternet.Movie(841, "Dune", 1984, 3000)];
        Assert.Equal("841", (await Online(_internet.GoodKey).FindAsync(MediaKind.Movie, ["Dune"], "1984", true)).Sure?.ProviderId);
        Assert.All(_internet.Asked, asked => Assert.DoesNotContain("eyJ", asked));
    }

    [Fact]
    public async Task AnAnimeFilmWithoutAYearIsOnlyAsked()
    {
        // Without a key for films EasyFlix cannot know that there is another Paprika.
        _internet.Anime = """
            {"data":{"Page":{"media":[
              {"id":1943,"siteUrl":"https://anilist.co/anime/1943","format":"MOVIE","popularity":300000,"startDate":{"year":2006},"title":{"romaji":"Paprika","english":"Paprika","native":null},"synonyms":[],"description":"","coverImage":{"extraLarge":"https://s4.anilist.co/p.jpg"},"bannerImage":null},
              {"id":5,"siteUrl":"https://anilist.co/anime/5","format":"MOVIE","popularity":300,"startDate":{"year":1999},"title":{"romaji":"Paprika Tales","english":null,"native":null},"synonyms":[],"description":"","coverImage":{"extraLarge":"https://s4.anilist.co/q.jpg"},"bannerImage":null}]}}}
            """;
        var answer = await Online(key: null).FindAsync(MediaKind.Movie, ["Paprika"], null, true);
        Assert.Null(answer.Sure);
        Assert.Equal(["1943"], answer.Choices.Select(choice => choice.ProviderId));
        Assert.Equal("1943", (await Online(key: null).FindAsync(MediaKind.Movie, ["Paprika"], "2006", true)).Sure?.ProviderId);
    }

    [Theory]
    [InlineData("Arcane", "55138")]
    [InlineData("The Walking Dead Dead City", "60879")]
    [InlineData("Avatar", null)] // two well known shows are called so
    [InlineData("Beef", "59000")] // little known, but a file with an episode number is a show
    public async Task AShowIsFoundByTheShortNameInFileNames(string name, string? expected)
    {
        _internet.Shows = "[" + string.Join(",",
            FakeInternet.Show(55138, "Arcane: League of Legends", 2021, 99), FakeInternet.Show(63633, "Arcane: Bridging the Rift", 2022, 71), FakeInternet.Show(90154, "Arcanes", 2025, 42),
            FakeInternet.Show(60879, "The Walking Dead: Dead City", 2023, 100), FakeInternet.Show(59000, "Beef", 2023, 40),
            FakeInternet.Show(555, "Avatar: The Last Airbender", 2005, 97), FakeInternet.Show(45039, "Avatar: The Last Airbender", 2024, 96)) + "]";
        Assert.Equal(expected, (await Online(key: null).FindAsync(MediaKind.TvShow, [name], null, true)).Sure?.ProviderId);
    }

    [Theory]
    [InlineData("Borat", "2006", "496")]
    [InlineData("Borat", "2007", null)]
    [InlineData("The Lord of the Rings", null, null)] // the little known one of 1978 is hardly the one that is meant
    [InlineData("The Lord of the Rings", "1978", "123")]
    public async Task AFilmIsFoundByTheNameBeforeItsSubtitle(string name, string? year, string? expected)
    {
        _internet.Movies = [FakeInternet.Movie(496, "Borat: Cultural Learnings of America", 2006, 7000), FakeInternet.Movie(123, "The Lord of the Rings", 1978, 900),
            FakeInternet.Movie(120, "The Lord of the Rings: The Fellowship of the Ring", 2001, 26000)];
        Assert.Equal(expected, (await Online().FindAsync(MediaKind.Movie, [name], year, true)).Sure?.ProviderId);
    }

    [Fact]
    public async Task AShowThatIsAnimeIsLookedUpWithTheAnimeSource()
    {
        _internet.Shows = "[" + FakeInternet.Show(48945, "Cyberpunk: Edgerunners", 2022, 98, "Anime") + "]";
        _internet.Anime = FakeInternet.AnimeList(FakeInternet.Series(120377, "Cyberpunk: Edgerunners", 2022, 424954));
        var online = Online(key: null);

        Assert.Equal(("AniList", "120377"), Key(await online.FindAsync(MediaKind.TvShow, ["Cyberpunk Edgerunners"], null, true)));

        _internet.Anime = FakeInternet.AnimeList();
        Assert.Equal(("TVmaze", "48945"), Key(await online.FindAsync(MediaKind.TvShow, ["Cyberpunk Edgerunners"], null, true)));

        static (string?, string?) Key(OnlineAnswer answer) => (answer.Sure?.Provider, answer.Sure?.ProviderId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("()[]")]
    public async Task ANameThatSaysNothingIsNotSent(string name)
    {
        Assert.Null((await Online().FindAsync(MediaKind.Movie, [name], null, true)).Sure);
        Assert.Empty(_internet.Asked);
    }

    private OnlineTitles Online(string? key = "test") => new(new HttpClient(_internet), () => key) { Pause = TimeSpan.Zero };
}
