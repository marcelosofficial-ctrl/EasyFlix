using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using EasyFlix.Core.Models;

namespace EasyFlix.Core.Services;

/// <summary>A film or show as an online source knows it.</summary>
/// <param name="Popularity">How many people know it, within one source.</param>
public sealed record OnlineTitle(
    string Provider, string ProviderId, string Title, string? Year, string Description, Uri Page, Uri? Poster, Uri? Backdrop, double Popularity, IReadOnlyList<string> Names)
{
    public bool IsAnime { get; init; }

    /// <summary>Out of ten.</summary>
    public double? Rating { get; init; }
}

/// <param name="Sure">The one that is right, or null.</param>
/// <param name="Choices">Up to three that could be meant, for the user to choose from.</param>
public sealed record OnlineAnswer(OnlineTitle? Sure, double Confidence, IReadOnlyList<OnlineTitle> Choices);

/// <summary>Looks titles up: AniList for anime, TVmaze for shows, TMDB for films. Sends nothing but the title and the year.</summary>
public sealed partial class OnlineTitles(HttpClient http, Func<string?> tmdbKey)
{
    private const int LongestQuery = 120;
    private const string AniList = "AniList";
    private readonly Dictionary<string, (SemaphoreSlim Turn, TimeSpan Pause)> _hosts = new()
    {
        // Each source says how often it may be asked: 30 a minute, 20 in 10 seconds, about 40 a second.
        ["graphql.anilist.co"] = (new(1, 1), TimeSpan.FromSeconds(2.1)),
        ["api.tvmaze.com"] = (new(1, 1), TimeSpan.FromSeconds(.5)),
        ["api.themoviedb.org"] = (new(1, 1), TimeSpan.FromSeconds(.03))
    };

    /// <summary>Replaces the wait between two questions in tests.</summary>
    public TimeSpan? Pause { get; init; }

    public bool KnowsMovies => tmdbKey() is { } key && !string.IsNullOrWhiteSpace(key) && key != _refusedKey;

    private string? _refusedKey;

    /// <returns>False if TMDB says that the key is wrong.</returns>
    public async Task<bool> IsKeyGoodAsync(CancellationToken cancellationToken = default)
    {
        _refusedKey = null;
        await AskTmdbAsync<JsonElement?>("configuration", string.Empty, cancellationToken);
        return KnowsMovies;
    }

    private async Task<T?> AskTmdbAsync<T>(string path, string query, CancellationToken cancellationToken)
    {
        if (tmdbKey() is not { } key || key == _refusedKey) return default;
        // TMDB gives people two keys: a short one for the address and a long one for the header. Both are fine.
        var isToken = key.StartsWith("eyJ", StringComparison.Ordinal);
        try
        {
            return await AskAsync<T>(() => new(HttpMethod.Get, $"https://api.themoviedb.org/3/{path}?{(isToken ? "" : $"api_key={Uri.EscapeDataString(key)}&")}{query}")
            {
                Headers = { Authorization = isToken ? new("Bearer", key) : null }
            }, cancellationToken);
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            _refusedKey = key;
            return default;
        }
    }

    /// <param name="names">What the title may be called, the best name first.</param>
    /// <param name="looksLikeAFilm">False for a video that shows no sign of being a film, such as holiday.mp4.</param>
    /// <exception cref="HttpRequestException">A source could not be asked, so "no match" is not sure.</exception>
    public async Task<OnlineAnswer> FindAsync(MediaKind kind, IReadOnlyList<string> names, string? year, bool looksLikeAFilm, CancellationToken cancellationToken = default)
    {
        names = names.Where(name => name.Count(char.IsLetterOrDigit) > 1).Select(name => name.Length > LongestQuery ? name[..LongestQuery] : name)
            .Distinct(StringComparer.OrdinalIgnoreCase).Take(3).ToArray();
        Func<string, Task<IReadOnlyList<OnlineTitle>>>[] sources = kind switch
        {
            // AniList knows only anime. A film with the same name that it does not know may be meant, so without a year it only asks.
            MediaKind.Movie => [Movies, async name => (await Anime(name, films: true)).Where(title => MetadataMatchPolicy.IsCalled(title, names)).ToArray()],
            MediaKind.Anime => [name => Anime(name, films: false), Shows, TmdbShows],
            _ => [Shows, TmdbShows, name => Anime(name, films: false)]
        };

        var choices = new List<OnlineTitle>();
        HttpRequestException? problem = null;
        foreach (var source in sources)
        {
            var found = new List<OnlineTitle>();
            foreach (var name in names)
            {
                try
                {
                    found.AddRange((await source(name)).Where(title => found.All(known => known.ProviderId != title.ProviderId)));
                }
                catch (HttpRequestException exception)
                {
                    problem = exception;
                    break;
                }
                if (MetadataMatchPolicy.Pick(names, year, looksLikeAFilm, found) is { } sure && !(kind == MediaKind.Movie && year is null && sure.Title.Provider == AniList))
                {
                    if (kind == MediaKind.TvShow && sure.Title.IsAnime && await AsAnimeAsync(sure.Title) is { } anime) sure = anime;
                    return new(sure.Title, sure.Confidence, []);
                }
            }
            choices.AddRange(MetadataMatchPolicy.Choices(names, year, looksLikeAFilm, found)
                .Where(title => choices.All(known => known.Year != title.Year || !MediaNameParser.SameText(known.Title, title.Title))));
        }

        return choices.Count == 0 && problem is not null ? throw problem : new(null, 0, choices.Take(3).ToArray());

        // All anime comes from one source, so one show under two names is noticed.
        async Task<(OnlineTitle Title, double Confidence)?> AsAnimeAsync(OnlineTitle show)
        {
            try { return MetadataMatchPolicy.Pick([show.Title, .. names], show.Year, true, await Anime(show.Title, films: false)); }
            catch (HttpRequestException) { return null; }
        }

        async Task<IReadOnlyList<OnlineTitle>> Movies(string name)
        {
            if (!KnowsMovies) return [];
            var found = await SearchTmdbAsync("movie", name, year, cancellationToken);
            return year is null || MetadataMatchPolicy.Pick(names, year, looksLikeAFilm, found) is not null
                ? found
                : [.. found, .. (await SearchTmdbAsync("movie", name, null, cancellationToken)).Where(title => found.All(known => known.ProviderId != title.ProviderId))];
        }

        async Task<IReadOnlyList<OnlineTitle>> TmdbShows(string name) => KnowsMovies ? await SearchTmdbAsync("tv", name, null, cancellationToken) : [];
        Task<IReadOnlyList<OnlineTitle>> Shows(string name) => SearchTvMazeAsync(name, cancellationToken);
        Task<IReadOnlyList<OnlineTitle>> Anime(string name, bool films) => SearchAniListAsync(name, films, cancellationToken);
    }

    /// <summary>What the sources have for words the user typed, best first.</summary>
    public async Task<IReadOnlyList<OnlineTitle>> SearchAsync(MediaKind kind, string words, CancellationToken cancellationToken = default)
    {
        var films = kind == MediaKind.Movie;
        Task<IReadOnlyList<OnlineTitle>>[] sources =
        [
            KnowsMovies ? SearchTmdbAsync(films ? "movie" : "tv", words, null, cancellationToken) : Task.FromResult<IReadOnlyList<OnlineTitle>>([]),
            films ? Task.FromResult<IReadOnlyList<OnlineTitle>>([]) : SearchTvMazeAsync(words, cancellationToken),
            SearchAniListAsync(words, films, cancellationToken)
        ];
        try { await Task.WhenAll(sources); }
        catch (HttpRequestException) when (sources.Any(source => source is { IsCompletedSuccessfully: true, Result.Count: > 0 })) { }

        var order = kind == MediaKind.Anime ? sources.Reverse() : sources;
        return order.Where(source => source.IsCompletedSuccessfully).SelectMany(source => source.Result.Where(title => title.Poster is not null).Take(3))
            .OrderByDescending(title => MetadataMatchPolicy.IsCalled(title, [words])).Take(6).ToArray();
    }

    private async Task<IReadOnlyList<OnlineTitle>> SearchTmdbAsync(string type, string name, string? year, CancellationToken cancellationToken)
    {
        var answer = await AskTmdbAsync<TmdbAnswer>($"search/{type}", $"query={Uri.EscapeDataString(name)}{(year is null ? "" : $"&year={year}")}", cancellationToken);
        return (answer?.Results ?? []).Where(result => (result.Title ?? result.Name) is { Length: > 0 }).Select(result => new OnlineTitle(
            "TMDB", result.Id.ToString(), (result.Title ?? result.Name)!, YearOf(result.ReleaseDate ?? result.FirstAirDate), result.Overview ?? string.Empty,
            new Uri($"https://www.themoviedb.org/{type}/{result.Id}"), Picture("w780", result.PosterPath), Picture("w1280", result.BackdropPath), result.VoteCount,
            Names(result.Title, result.Name, result.OriginalTitle, result.OriginalName)) { Rating = RatingOf(result.VoteAverage, result.VoteCount) }).ToArray();

        static Uri? Picture(string size, string? path) => string.IsNullOrWhiteSpace(path) ? null : new($"https://image.tmdb.org/t/p/{size}{path}");
    }

    private async Task<IReadOnlyList<OnlineTitle>> SearchTvMazeAsync(string name, CancellationToken cancellationToken)
    {
        var rows = await AskAsync<TvMazeRow[]>(() => new(HttpMethod.Get, $"https://api.tvmaze.com/search/shows?q={Uri.EscapeDataString(name)}"), cancellationToken);
        return (rows ?? []).Select(row => row.Show).OfType<TvMazeShow>().Where(show => show.Name is { Length: > 0 } && show.Url is not null).Select(show => new OnlineTitle(
            "TVmaze", show.Id.ToString(), show.Name!, YearOf(show.Premiered), PlainText(show.Summary), new Uri(show.Url!), Link(show.Image?.Original ?? show.Image?.Medium), null,
            // Its weight goes from 0 to 100. Ten times as well known is 25 points more.
            Math.Pow(10, show.Weight / 25.0), Names(show.Name)) { IsAnime = show.Genres?.Contains("Anime") == true, Rating = show.Rating?.Average }).ToArray();
    }

    private async Task<IReadOnlyList<OnlineTitle>> SearchAniListAsync(string name, bool films, CancellationToken cancellationToken)
    {
        const string query = "query($name:String){Page(perPage:10){media(search:$name,type:ANIME,isAdult:false){id siteUrl format popularity averageScore startDate{year} title{romaji english native} synonyms description(asHtml:false) coverImage{extraLarge} bannerImage}}}";
        var answer = await AskAsync<AniListAnswer>(() => new(HttpMethod.Post, "https://graphql.anilist.co")
        {
            Content = JsonContent.Create(new { query, variables = new { name } })
        }, cancellationToken);
        return (answer?.Data?.Page?.Media ?? [])
            .Where(media => films ? media.Format == "MOVIE" : media.Format is "TV" or "TV_SHORT" or "ONA" or "OVA")
            .Select(media => (Media: media, Names: Names([media.Title?.English, media.Title?.Romaji, media.Title?.Native, .. media.Synonyms ?? []])))
            .Where(item => item.Names.Length > 0 && item.Media.SiteUrl is not null)
            .Select(item => new OnlineTitle(
                AniList, item.Media.Id.ToString(), item.Names[0], item.Media.StartDate?.Year?.ToString(), PlainText(item.Media.Description), new Uri(item.Media.SiteUrl!),
                Link(item.Media.CoverImage?.ExtraLarge), Link(item.Media.BannerImage), item.Media.Popularity, item.Names) { IsAnime = true, Rating = item.Media.AverageScore / 10 }).ToArray();
    }

    /// <summary>Whether the source of this page can be asked what its people think of a title.</summary>
    public bool CanRate(Uri page) => page.Host switch
    {
        "www.themoviedb.org" => KnowsMovies && RatedPage().IsMatch(page.AbsolutePath),
        "www.tvmaze.com" or "anilist.co" => RatedPage().IsMatch(page.AbsolutePath),
        _ => false
    };

    /// <returns>Out of ten, or null if too few people have said anything.</returns>
    public async Task<double?> RatingAsync(Uri page, CancellationToken cancellationToken = default)
    {
        var (type, id) = (RatedPage().Match(page.AbsolutePath).Groups[1].Value, RatedPage().Match(page.AbsolutePath).Groups[2].Value);
        switch (page.Host)
        {
            case "www.themoviedb.org":
                var title = await AskTmdbAsync<TmdbTitle>($"{type}/{id}", string.Empty, cancellationToken);
                return RatingOf(title?.VoteAverage, title?.VoteCount ?? 0);
            case "www.tvmaze.com":
                return (await AskAsync<TvMazeShow>(() => new(HttpMethod.Get, $"https://api.tvmaze.com/shows/{id}"), cancellationToken))?.Rating?.Average;
            default:
                var answer = await AskAsync<AniListAnswer>(() => new(HttpMethod.Post, "https://graphql.anilist.co")
                {
                    Content = JsonContent.Create(new { query = "query($id:Int){Media(id:$id){averageScore}}", variables = new { id = int.Parse(id) } })
                }, cancellationToken);
                return answer?.Data?.Media?.AverageScore / 10;
        }
    }

    /// <summary>A 10 from three people says nothing.</summary>
    private static double? RatingOf(double? average, int votes) => votes >= 10 && average > 0 ? average : null;

    private async Task<T?> AskAsync<T>(Func<HttpRequestMessage> request, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            using var message = request();
            message.Headers.UserAgent.ParseAdd("EasyFlix");
            var (turn, pause) = _hosts[message.RequestUri!.Host];
            // The others wait in line, so a source that asks for a break gets it from all of them.
            await turn.WaitAsync(cancellationToken);
            try
            {
                using var response = await http.SendAsync(message, cancellationToken);
                var busy = response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500;
                if (!busy || attempt == 3)
                {
                    response.EnsureSuccessStatusCode();
                    await Task.Delay(Pause ?? pause, cancellationToken);
                    return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                }
                var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(2 * attempt);
                await Task.Delay(Pause ?? (wait < TimeSpan.FromSeconds(70) ? wait : TimeSpan.FromSeconds(70)), cancellationToken);
            }
            catch (Exception exception) when (exception is JsonException or NotSupportedException or IOException || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
            {
                throw new HttpRequestException("The answer could not be read.", exception);
            }
            finally
            {
                turn.Release();
            }
        }
    }

    private static string[] Names(params string?[] names) => names.OfType<string>().Where(name => name.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    private static string? YearOf(string? date) => date is { Length: >= 4 } && date[..4].All(char.IsAsciiDigit) ? date[..4] : null;

    private static Uri? Link(string? value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? uri : null;

    private static string PlainText(string? value)
        => Spaces().Replace(WebUtility.HtmlDecode(Markup().Replace(Breaks().Replace(value ?? string.Empty, " "), string.Empty)), " ").Trim();

    /// <summary>HTML, AniList's hidden spoilers and its note of the source.</summary>
    [GeneratedRegex(@"<[^>]+>|~!.*?!~|\(Source:[^)]*\)", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Markup();

    [GeneratedRegex(@"<(br|/?p)\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex Breaks();

    [GeneratedRegex(@"^/(movie|tv|shows|anime)/(\d{1,9})(?:[/-]|$)")]
    private static partial Regex RatedPage();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    private sealed record TmdbAnswer([property: JsonPropertyName("results")] TmdbTitle[]? Results);
    private sealed record TmdbTitle(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("title")] string? Title,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("original_title")] string? OriginalTitle,
        [property: JsonPropertyName("original_name")] string? OriginalName,
        [property: JsonPropertyName("release_date")] string? ReleaseDate,
        [property: JsonPropertyName("first_air_date")] string? FirstAirDate,
        [property: JsonPropertyName("overview")] string? Overview,
        [property: JsonPropertyName("poster_path")] string? PosterPath,
        [property: JsonPropertyName("backdrop_path")] string? BackdropPath,
        [property: JsonPropertyName("vote_count")] int VoteCount,
        [property: JsonPropertyName("vote_average")] double? VoteAverage);

    private sealed record TvMazeRow([property: JsonPropertyName("show")] TvMazeShow? Show);
    private sealed record TvMazeShow(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("url")] string? Url,
        [property: JsonPropertyName("premiered")] string? Premiered,
        [property: JsonPropertyName("weight")] int Weight,
        [property: JsonPropertyName("summary")] string? Summary,
        [property: JsonPropertyName("genres")] string[]? Genres,
        [property: JsonPropertyName("image")] TvMazeImage? Image,
        [property: JsonPropertyName("rating")] TvMazeRating? Rating);
    private sealed record TvMazeRating([property: JsonPropertyName("average")] double? Average);
    private sealed record TvMazeImage([property: JsonPropertyName("medium")] string? Medium, [property: JsonPropertyName("original")] string? Original);

    private sealed record AniListAnswer([property: JsonPropertyName("data")] AniListData? Data);
    private sealed record AniListData([property: JsonPropertyName("Page")] AniListPage? Page, [property: JsonPropertyName("Media")] AniListMedia? Media);
    private sealed record AniListPage([property: JsonPropertyName("media")] AniListMedia[]? Media);
    private sealed record AniListMedia(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("siteUrl")] string? SiteUrl,
        [property: JsonPropertyName("format")] string? Format,
        [property: JsonPropertyName("popularity")] int Popularity,
        [property: JsonPropertyName("averageScore")] double? AverageScore,
        [property: JsonPropertyName("startDate")] AniListDate? StartDate,
        [property: JsonPropertyName("title")] AniListNames? Title,
        [property: JsonPropertyName("synonyms")] string[]? Synonyms,
        [property: JsonPropertyName("description")] string? Description,
        [property: JsonPropertyName("coverImage")] AniListCover? CoverImage,
        [property: JsonPropertyName("bannerImage")] string? BannerImage);
    private sealed record AniListDate([property: JsonPropertyName("year")] int? Year);
    private sealed record AniListNames([property: JsonPropertyName("romaji")] string? Romaji, [property: JsonPropertyName("english")] string? English, [property: JsonPropertyName("native")] string? Native);
    private sealed record AniListCover([property: JsonPropertyName("extraLarge")] string? ExtraLarge);
}
