using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using EasyFlix.Core.Services;

namespace EasyFlix.Core.Rooms;

/// <summary>What lets someone into a room. Key is in the link, Host only on the PC that opened it, Session brings the same person back.</summary>
public sealed record RoomPass(string Room, string? Key, string? Host = null, string? Session = null);

/// <summary>The link friends get. The secrets stand behind the #, which browsers never send to a server.</summary>
public static partial class RoomLink
{
    public static string Write(Uri service, string room, string key) => $"{service.GetLeftPart(UriPartial.Authority)}/#{room}.{key}";

    /// <summary>Finds the link in pasted text. Only links of our own service count, so nobody can send EasyFlix to another server.</summary>
    public static RoomPass? Read(Uri service, string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var start = text.IndexOf(service.GetLeftPart(UriPartial.Authority) + "/#", StringComparison.OrdinalIgnoreCase);
        if (start < 0) return null;
        var match = Secrets().Match(text, start);
        return match.Success ? new(match.Groups[1].Value, match.Groups[2].Value) : null;
    }

    [GeneratedRegex(@"#([0-9a-f]{64})\.([A-Za-z0-9_-]{22})(?![A-Za-z0-9_-])")]
    private static partial Regex Secrets();
}

/// <summary>The film in the room. Never a file name or a path.</summary>
public sealed record RoomFilm(string Key, string Title, int? Year, int? Season, int? Episode, string? Name, double? Length)
{
    /// <summary>Is this the same film or episode as one in the own library? A year only counts when both know it.</summary>
    public bool IsSameAs(string title, int? year, int? season, int? episode)
        => Season == season && Episode == episode
           && (Year is null || year is null || Season is not null || Math.Abs(Year.Value - year.Value) <= 1)
           && Plain(Title) is { Length: > 0 } mine && mine == Plain(title);

    private static string Plain(string title) => string.Join(' ', MetadataMatchPolicy.PlainWords(title));
}

public sealed record RoomPerson(string Id, string Name, string Picture, bool Host, bool Control, bool Asks, bool Waiting, bool Here);

public sealed record RoomNext(RoomFilm Film, double At);

/// <summary>Everything EasyFlix knows about the room right now.</summary>
public sealed record RoomView(
    string You,
    IReadOnlyList<RoomPerson> People,
    bool Everyone,
    bool Locked,
    RoomFilm? Film,
    RoomAnchor Anchor,
    RoomNext? Next)
{
    public RoomPerson? Me => People.FirstOrDefault(person => person.Id == You);
}

/// <summary>One letter from the room, already built into the view. Kind and Did are the words the room uses.</summary>
public sealed record RoomNews(string Kind, string? By = null, string? Did = null, string? Key = null);

/// <summary>Reads letters from the room. What comes over the internet is checked here once more, whoever sent it.</summary>
public static class RoomLetters
{
    private const int MostPeople = 12;

    /// <returns>The new view and what happened, or null when the letter makes no sense.</returns>
    public static (RoomView View, RoomNews News)? Apply(RoomView? view, JsonElement letter)
    {
        try
        {
            var kind = letter.GetProperty("t").GetString();
            if (kind == "welcome")
                return (new(Id(letter.GetProperty("you")), People(letter), Flag(letter, "everyone"), Flag(letter, "locked"),
                    Film(letter.GetProperty("film")), Anchor(letter.GetProperty("anchor")), Next(letter.GetProperty("next"))), new(kind));
            if (view is null) return null;

            switch (kind)
            {
                case "people":
                    return (view with { People = People(letter), Everyone = Flag(letter, "everyone"), Locked = Flag(letter, "locked") }, new(kind));
                case "anchor":
                    var anchor = Anchor(letter.GetProperty("anchor"));
                    // Letters can overtake each other when a connection comes back.
                    return anchor.Seq <= view.Anchor.Seq ? null : (view with { Anchor = anchor }, new(kind, Id(letter.GetProperty("by")), Word(letter, "did")));
                case "film":
                    return (view with { Film = Film(letter.GetProperty("film")), Anchor = Anchor(letter.GetProperty("anchor")), Next = null }, new(kind, Id(letter.GetProperty("by"))));
                case "next":
                    var film = Film(letter.GetProperty("film"));
                    return (view with { Next = film is null ? null : new(film, Number(letter, "at")) }, new(kind));
                case "link":
                    return (view, new(kind, Key: letter.GetProperty("key").GetString()));
                case "no":
                    return (view, new(kind, Did: Word(letter, "what")));
                default:
                    return null;
            }
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    /// <summary>One line without control characters, invisible characters or tricks with the reading direction.</summary>
    public static string Clean(string? text, int most)
    {
        var clean = new StringBuilder();
        var letters = 0;
        foreach (var rune in Regex.Replace(text ?? string.Empty, @"\s+", " ").EnumerateRunes())
        {
            if (rune == Rune.ReplacementChar || Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.PrivateUse
                or UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator) continue;
            if (clean.Length == 0 && rune.Value == ' ') continue;
            if (letters++ == most) break;
            clean.Append(rune.ToString());
        }
        return clean.ToString().TrimEnd();
    }

    private static RoomPerson[] People(JsonElement letter)
        => letter.GetProperty("people").EnumerateArray().Take(MostPeople).Select(person => new RoomPerson(
            Id(person.GetProperty("id")),
            Clean(person.GetProperty("name").GetString(), 24) is { Length: > 0 } name ? name : "Someone",
            Word(person, "picture"),
            Flag(person, "host"), Flag(person, "control"), Flag(person, "asks"), Flag(person, "waiting"), Flag(person, "here"))).ToArray();

    private static RoomFilm? Film(JsonElement film)
        => film.ValueKind == JsonValueKind.Null ? null : new(
            film.GetProperty("key").GetString() ?? throw new FormatException(),
            Clean(film.GetProperty("title").GetString(), 120) is { Length: > 0 } title ? title : throw new FormatException(),
            Whole(film, "year"), Whole(film, "season"), Whole(film, "episode"),
            Clean(film.GetProperty("name").GetString(), 120) is { Length: > 0 } name ? name : null,
            film.GetProperty("length").ValueKind == JsonValueKind.Null ? null : Number(film, "length"));

    private static RoomNext? Next(JsonElement next)
        => next.ValueKind == JsonValueKind.Null ? null : new(Film(next.GetProperty("film")) ?? throw new FormatException(), Number(next, "at"));

    private static RoomAnchor Anchor(JsonElement anchor)
        => new(Flag(anchor, "playing"), Math.Max(0, Number(anchor, "place")), Number(anchor, "at"), anchor.GetProperty("seq").GetInt64());

    private static bool Flag(JsonElement from, string name) => from.GetProperty(name).GetBoolean();
    private static int? Whole(JsonElement from, string name) => from.GetProperty(name) is { ValueKind: JsonValueKind.Number } value ? value.GetInt32() : null;
    private static double Number(JsonElement from, string name) => from.GetProperty(name).GetDouble() is var value && double.IsFinite(value) ? value : throw new FormatException();
    private static string Word(JsonElement from, string name) => from.GetProperty(name).GetString() is { Length: > 0 and <= 16 } word && word.All(char.IsAsciiLetterLower) ? word : throw new FormatException();
    private static string Id(JsonElement id) => id.GetString() is { Length: 8 } text && text.All(char.IsAsciiLetterOrDigit) ? text : throw new FormatException();
}
