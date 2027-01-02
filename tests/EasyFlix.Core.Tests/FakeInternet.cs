using System.Net;
using System.Text;

namespace EasyFlix.Core.Tests;

/// <summary>Answers like TMDB, TVmaze and AniList, without a connection.</summary>
internal sealed class FakeInternet : HttpMessageHandler
{
    public string[] Movies = [];
    public string Shows = "[]";
    public string Anime = """{"data":{"Page":{"media":[]}}}""";
    /// <summary>What a source says when it is asked for one title by its number.</summary>
    public string One = "{}";
    public bool Broken, Nonsense;
    public int BusyAnswers;
    public string GoodKey = "test";
    public readonly List<string> Asked = [];
    public readonly List<string> Agents = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.AbsoluteUri;
        var content = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        lock (Asked)
        {
            Asked.Add(url + content);
            Agents.Add(request.Headers.UserAgent.ToString());
        }
        if (Broken) throw new HttpRequestException("No internet.");
        if (BusyAnswers-- > 0) return new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        if (url.Contains("themoviedb") && !url.Contains($"api_key={GoodKey}") && request.Headers.Authorization?.Parameter != GoodKey) return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        var text = Nonsense ? "<html>Welcome to the hotel</html>"
            : content.Contains("Media(id") || url.Contains("/shows/") || url.Contains("/3/movie/") || url.Contains("/3/tv/") ? One
            : url.Contains("/search/movie") ? "{\"results\":[" + string.Join(",", Movies) + "]}"
            : url.Contains("tvmaze") ? Shows
            : url.Contains("anilist") ? Anime : "{\"results\":[]}";
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(text, Encoding.UTF8, Nonsense ? "text/html" : "application/json") };
    }

    public static string Show(int id, string name, int year, int weight, string genre = "Drama", string rating = "null")
        => $$$"""{"score":1,"show":{"id":{{{id}}},"name":"{{{name}}}","url":"https://www.tvmaze.com/shows/{{{id}}}","premiered":"{{{year}}}-09-13","weight":{{{weight}}},"rating":{"average":{{{rating}}}},"genres":["Action","{{{genre}}}"],"summary":"<p>About it.</p>","image":{"original":"https://static.tvmaze.com/{{{id}}}.jpg"} } }""";

    public static string Series(int id, string name, int year, int popularity, string? other = null, string score = "null")
        => $$$"""{"id":{{{id}}},"siteUrl":"https://anilist.co/anime/{{{id}}}","format":"TV","popularity":{{{popularity}}},"averageScore":{{{score}}},"startDate":{"year":{{{year}}}},"title":{"romaji":"{{{other ?? name}}}","english":"{{{name}}}","native":null},"synonyms":[],"description":"About it.","coverImage":{"extraLarge":"https://s4.anilist.co/{{{id}}}.jpg"},"bannerImage":null}""";

    public static string AnimeList(params string[] media) => "{\"data\":{\"Page\":{\"media\":[" + string.Join(",", media) + "]}}}";

    public static string Movie(int id, string title, int year, int votes, string rating = "0")
        => $$"""{"id":{{id}},"title":"{{title}}","original_title":"{{title}}","release_date":"{{year}}-05-01","overview":"About it.","poster_path":"/p{{id}}.jpg","backdrop_path":null,"vote_count":{{votes}},"vote_average":{{rating}}}""";
}
