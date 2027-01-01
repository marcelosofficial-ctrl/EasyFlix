using System.Net;
using System.Text;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

/// <summary>A right picture is set, an unsure one is a question, and a wrong one never appears.</summary>
public sealed class OnlineTitlesTests
{
    private readonly Internet _internet = new();

    [Theory]
    [InlineData("Dune", "1984", "841")]
    [InlineData("Dune", "2021", "438631")]
    [InlineData("Dune", "2022", "438631")] // one year off happens between festival and cinema
    [InlineData("Dune", "1999", null)]
    [InlineData("Dune", null, null)]
    [InlineData("Dune Part Two", "2024", "693134")]
    public async Task AFilmNeedsTheSameTitleAndYear(string title, string? year, string? expected)
    {
        _internet.Movies = [Movie(438631, "Dune", 2021, 12000), Movie(841, "Dune", 1984, 3000), Movie(693134, "Dune: Part Two", 2024, 7000)];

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
        _internet.Movies = [Movie(19995, "Avatar", 2009, 31000), Movie(7, "Avatar", 2011, 12), Movie(374475, "Graduation", 2016, 400)];
        Assert.Equal(expected, (await Online().FindAsync(MediaKind.Movie, [title], null, looksLikeAFilm)).Sure?.ProviderId);
    }

    [Fact]
    public async Task AnOrdinaryVideoNameGivesNoQuestionAboutOtherFilms()
    {
        _internet.Movies = [Movie(1, "Anna", 2019, 3000), Movie(2, "Anna Karenina", 2012, 3000), Movie(3, "Birthday Girl", 2001, 300)];

        var answer = await Online().FindAsync(MediaKind.Movie, ["Anna Birthday"], null, false);

        Assert.Null(answer.Sure);
        Assert.Empty(answer.Choices);
    }

    [Fact]
    public async Task ShowsWithTheSameNameAreAQuestion()
    {
        _internet.Shows = """
            [{"show":{"id":526,"name":"The Office","url":"https://tvmaze.com/shows/526","premiered":"2005-03-24","weight":99,"summary":"<p>Paper &amp; people.</p>","image":{"original":"https://static.tvmaze.com/a.jpg"}}},
             {"show":{"id":527,"name":"The Office","url":"https://tvmaze.com/shows/527","premiered":"2001-07-09","weight":95,"image":{"original":"https://static.tvmaze.com/b.jpg"}}},
             {"show":{"id":528,"name":"The Office","url":"https://tvmaze.com/shows/528","premiered":"1995-03-11","weight":30,"image":null}}]
            """;

        var answer = await Online(key: null).FindAsync(MediaKind.TvShow, ["The Office"], null, true);

        Assert.Null(answer.Sure);
        Assert.Equal(["526", "527"], answer.Choices.Select(choice => choice.ProviderId));
        Assert.Equal("Paper & people.", answer.Choices[0].Description);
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
        _internet.Movies = [Movie(841, "Dune", 1984, 3000)];
        _internet.BusyAnswers = 2;
        Assert.Equal("841", (await Online().FindAsync(MediaKind.Movie, ["Dune"], "1984", true)).Sure?.ProviderId);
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

    private static string Movie(int id, string title, int year, int votes)
        => $$"""{"id":{{id}},"title":"{{title}}","original_title":"{{title}}","release_date":"{{year}}-05-01","overview":"About it.","poster_path":"/p{{id}}.jpg","backdrop_path":null,"vote_count":{{votes}}}""";

    private sealed class Internet : HttpMessageHandler
    {
        public string[] Movies = [];
        public string Shows = "[]";
        public string Anime = """{"data":{"Page":{"media":[]}}}""";
        public bool Broken, Nonsense;
        public int BusyAnswers;
        public readonly List<string> Asked = [];
        public readonly List<string> Agents = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.AbsoluteUri;
            Asked.Add(url + (request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken)));
            Agents.Add(request.Headers.UserAgent.ToString());
            if (Broken) throw new HttpRequestException("No internet.");
            if (BusyAnswers-- > 0) return new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            var text = Nonsense ? "<html>Welcome to the hotel</html>"
                : url.Contains("/search/movie") ? "{\"results\":[" + string.Join(",", Movies) + "]}"
                : url.Contains("tvmaze") ? Shows
                : url.Contains("anilist") ? Anime : "{\"results\":[]}";
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(text, Encoding.UTF8, Nonsense ? "text/html" : "application/json") };
        }
    }
}
