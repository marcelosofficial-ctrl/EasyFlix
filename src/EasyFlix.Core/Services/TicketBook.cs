using System.Globalization;
using Microsoft.Data.Sqlite;

namespace EasyFlix.Core.Services;

/// <param name="TitleId">The title in the library, or null when its file is gone.</param>
public sealed record Ticket(
    string Id, string MediaFileId, string? TitleId, string Title, string? Year, string? ArtworkPath, DateTimeOffset SeenUtc, string Note);

/// <summary>One ticket for every film that was watched to the end. It stays when the file goes.</summary>
public sealed class TicketBook(CatalogStore store)
{
    public const int LongestNote = 38;

    // Looking at the last minutes again on the same evening is not a second visit.
    private static readonly TimeSpan SameEvening = TimeSpan.FromHours(12);

    public async Task<IReadOnlyList<Ticket>> LoadAsync(CancellationToken cancellationToken = default)
    {
        await store.InitializeAsync(cancellationToken);
        await using var connection = await store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        // The library may know a better name or poster by now.
        command.CommandText = """
            SELECT k.Id, k.MediaFileId, t.Id, COALESCE(t.DisplayTitle, k.Title), COALESCE(t.Year, k.Year),
                   COALESCE(NULLIF(t.ArtworkPath, ''), k.ArtworkPath), k.SeenUtc, k.Note
            FROM Ticket k
            LEFT JOIN MediaFile f ON f.Id = k.MediaFileId
            LEFT JOIN MediaTitle t ON t.Id = f.TitleId
            ORDER BY k.SeenUtc DESC;
            """;
        var tickets = new List<Ticket>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            tickets.Add(new Ticket(reader.GetString(0), reader.GetString(1), Text(reader, 2), reader.GetString(3), Text(reader, 4), Text(reader, 5),
                DateTimeOffset.Parse(reader.GetString(6), CultureInfo.InvariantCulture), reader.GetString(7)));
        return tickets;
    }

    public Task WriteAsync(string ticketId, string note, CancellationToken cancellationToken = default)
        => ChangeAsync("UPDATE Ticket SET Note = $note WHERE Id = $id;", cancellationToken,
            ("$id", ticketId), ("$note", string.Join(' ', note.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))));

    public Task RemoveAsync(string ticketId, CancellationToken cancellationToken = default)
        => ChangeAsync("DELETE FROM Ticket WHERE Id = $id;", cancellationToken, ("$id", ticketId));

    public Task BringBackAsync(Ticket ticket, CancellationToken cancellationToken = default)
        => ChangeAsync(Insert, cancellationToken, Values(ticket));

    /// <summary>
    /// Call it before the new place is saved. Prints a ticket when a film comes to its end and was playing in its second half
    /// before, so skipping to the end leaves none.
    /// </summary>
    internal static async Task<Ticket?> PrintAsync(
        SqliteConnection connection, SqliteTransaction transaction, string mediaFileId, double position, double? duration, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (!PlaybackProgressPolicy.IsCompleted(position, duration)) return null;
        var films = await FilmsAsync(connection, transaction, """
            AND p.MediaFileId = $id AND p.PositionSeconds >= $half
            AND NOT EXISTS (SELECT 1 FROM Ticket WHERE MediaFileId = $id AND SeenUtc > $evening)
            """, cancellationToken, ("$id", mediaFileId), ("$half", duration!.Value / 2), ("$evening", (now - SameEvening).ToString("O")));
        if (films is not [var film] || PlaybackProgressPolicy.IsCompleted(film.Position, duration)) return null;

        var ticket = film.Ticket with { SeenUtc = now };
        await CatalogStore.ExecuteAsync(connection, transaction, Insert, cancellationToken, Values(ticket));
        return ticket;
    }

    /// <summary>Makes the book in a library that has none, with a ticket for every film that was finished before.</summary>
    internal static async Task OpenBookAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        using var transaction = connection.BeginTransaction();
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Ticket';";
            if (await command.ExecuteScalarAsync(cancellationToken) is not 0L) return;
        }

        // No link to MediaFile, because a ticket stays when the file goes.
        await CatalogStore.ExecuteAsync(connection, transaction, """
            CREATE TABLE Ticket (
                Id TEXT NOT NULL PRIMARY KEY,
                MediaFileId TEXT NOT NULL,
                Title TEXT NOT NULL,
                Year TEXT NULL,
                ArtworkPath TEXT NULL,
                SeenUtc TEXT NOT NULL,
                Note TEXT NOT NULL DEFAULT ''
            );
            """, cancellationToken);
        foreach (var film in await FilmsAsync(connection, transaction, string.Empty, cancellationToken))
            if (PlaybackProgressPolicy.IsCompleted(film.Position, film.Duration))
                await CatalogStore.ExecuteAsync(connection, transaction, Insert, cancellationToken, Values(film.Ticket));
        transaction.Commit();
    }

    private static async Task<List<(Ticket Ticket, double Position, double? Duration)>> FilmsAsync(
        SqliteConnection connection, SqliteTransaction transaction, string condition, CancellationToken cancellationToken, params (string Name, object Value)[] values)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"""
            SELECT p.MediaFileId, t.Id, t.DisplayTitle, t.Year, t.ArtworkPath, p.UpdatedUtc, p.PositionSeconds, p.DurationSeconds, f.Path
            FROM PlaybackProgress p
            JOIN MediaFile f ON f.Id = p.MediaFileId
            JOIN MediaTitle t ON t.Id = f.TitleId
            WHERE {CatalogStore.IsFilm} {condition};
            """;
        foreach (var (name, value) in values) command.Parameters.AddWithValue(name, value);
        var films = new List<(Ticket, double, double?)>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            if (!HomeVideo.IsMatch(reader.GetString(8)))
                films.Add((new Ticket(Guid.NewGuid().ToString("N"), reader.GetString(0), reader.GetString(1), reader.GetString(2), Text(reader, 3), Text(reader, 4),
                    DateTimeOffset.Parse(reader.GetString(5), CultureInfo.InvariantCulture), string.Empty), reader.GetDouble(6), reader.IsDBNull(7) ? null : reader.GetDouble(7)));
        return films;
    }

    private const string Insert = """
        INSERT OR IGNORE INTO Ticket(Id, MediaFileId, Title, Year, ArtworkPath, SeenUtc, Note)
        VALUES($id, $file, $title, $year, $art, $seen, $note);
        """;

    private static (string, object?)[] Values(Ticket ticket) =>
    [
        ("$id", ticket.Id), ("$file", ticket.MediaFileId), ("$title", ticket.Title), ("$year", ticket.Year),
        ("$art", ticket.ArtworkPath), ("$seen", ticket.SeenUtc.ToUniversalTime().ToString("O")), ("$note", ticket.Note)
    ];

    private async Task ChangeAsync(string sql, CancellationToken cancellationToken, params (string, object?)[] values)
    {
        await store.InitializeAsync(cancellationToken);
        await using var connection = await store.OpenAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();
        await CatalogStore.ExecuteAsync(connection, transaction, sql, cancellationToken, values);
        transaction.Commit();
    }

    private static string? Text(SqliteDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetString(column);
}
