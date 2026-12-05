using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.Sqlite;
using ShotPost.Models;

namespace ShotPost.Data;

/// <summary>A successfully sent Scheibe: which content (hash) reached the server and when.</summary>
public sealed record SyncedEntry(int ScheibenID, DateOnly Day, string Hash, DateTime SyncedAt);

/// <summary>
/// Local sync store (SQLite, file sync.db next to settings.json). Remembers the last sent hash per
/// source and ScheibenID and logs every sync run.
/// The Meyton database itself is left untouched.
/// </summary>
public sealed class SyncStore
{
    private const string DateFormat = "yyyy-MM-dd";
    private const int IdChunkSize = 500;

    private const string CreateSql = """
        CREATE TABLE IF NOT EXISTS SyncedScheiben (
            Quelle     TEXT    NOT NULL,
            ScheibenID INTEGER NOT NULL,
            Tag        TEXT    NOT NULL,
            Hash       TEXT    NOT NULL,
            SyncedAt   TEXT    NOT NULL,
            PRIMARY KEY (Quelle, ScheibenID)
        );
        CREATE INDEX IF NOT EXISTS IX_SyncedScheiben_Tag ON SyncedScheiben (Quelle, Tag);

        CREATE TABLE IF NOT EXISTS SyncRuns (
            Id              INTEGER PRIMARY KEY AUTOINCREMENT,
            StartedAt       TEXT    NOT NULL,
            FinishedAt      TEXT    NOT NULL,
            Ausloeser       INTEGER NOT NULL,
            Tage            TEXT    NOT NULL,
            AlleNeuSenden   INTEGER NOT NULL,
            Neu             INTEGER NOT NULL,
            Geaendert       INTEGER NOT NULL,
            Unveraendert    INTEGER NOT NULL,
            Zurueckgestellt INTEGER NOT NULL,
            Offen           INTEGER NOT NULL,
            Serien          INTEGER NOT NULL,
            Treffer         INTEGER NOT NULL,
            Status          INTEGER NOT NULL,
            Fehler          TEXT    NULL
        );
        """;

    private const string RunColumns = """
        Id, StartedAt, FinishedAt, Ausloeser, Tage, AlleNeuSenden, Neu, Geaendert,
        Unveraendert, Zurueckgestellt, Offen, Serien, Treffer, Status, Fehler
        """;

    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _initialized;

    // Before the first SqliteConnection: on old Linux systems fall back to the system SQLite.
    static SyncStore() => SqliteNativeLibrary.Register();

    public SyncStore()
        : this(
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ShotPost",
                "sync.db"
            )
        ) { }

    public SyncStore(string filePath) => FilePath = filePath;

    public string FilePath { get; }

    /// <summary>Last sent state per ScheibenID (only for Scheiben that were already sent).</summary>
    public async Task<Dictionary<int, SyncedEntry>> GetSyncedAsync(
        string source,
        IEnumerable<int> scheibenIds,
        CancellationToken ct = default
    )
    {
        await using var connection = await OpenAsync(ct);
        var result = new Dictionary<int, SyncedEntry>();
        foreach (var chunk in scheibenIds.Chunk(IdChunkSize))
        {
            var rows = await connection.QueryAsync<SyncedRow>(
                new CommandDefinition(
                    """
                    SELECT ScheibenID, Tag, Hash, SyncedAt FROM SyncedScheiben
                    WHERE Quelle = @quelle AND ScheibenID IN @ids
                    """,
                    new { quelle = source, ids = chunk },
                    cancellationToken: ct
                )
            );
            foreach (var row in rows)
            {
                var entry = row.ToEntry();
                result[entry.ScheibenID] = entry;
            }
        }

        return result;
    }

    /// <summary>Marks Scheiben as sent (one transaction per call).</summary>
    public async Task MarkSyncedAsync(
        string source,
        IEnumerable<SyncedEntry> entries,
        CancellationToken ct = default
    )
    {
        await using var connection = await OpenAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        await connection.ExecuteAsync(
            new CommandDefinition(
                """
                INSERT INTO SyncedScheiben (Quelle, ScheibenID, Tag, Hash, SyncedAt)
                VALUES (@Quelle, @ScheibenID, @Tag, @Hash, @SyncedAt)
                ON CONFLICT (Quelle, ScheibenID) DO UPDATE SET
                    Tag = excluded.Tag, Hash = excluded.Hash, SyncedAt = excluded.SyncedAt
                """,
                entries.Select(e => new
                {
                    Quelle = source,
                    e.ScheibenID,
                    Tag = e.Day.ToString(DateFormat, CultureInfo.InvariantCulture),
                    e.Hash,
                    SyncedAt = FormatTime(e.SyncedAt),
                }),
                transaction,
                cancellationToken: ct
            )
        );
        await transaction.CommitAsync(ct);
    }

    /// <summary>Number of Scheiben of a day that are already on the server.</summary>
    public async Task<int> CountSyncedAsync(
        string source,
        DateOnly day,
        CancellationToken ct = default
    )
    {
        await using var connection = await OpenAsync(ct);
        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                "SELECT COUNT(*) FROM SyncedScheiben WHERE Quelle = @quelle AND Tag = @tag",
                new
                {
                    quelle = source,
                    tag = day.ToString(DateFormat, CultureInfo.InvariantCulture),
                },
                cancellationToken: ct
            )
        );
    }

    public async Task<long> AddRunAsync(SyncRun run, CancellationToken ct = default)
    {
        await using var connection = await OpenAsync(ct);
        return await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(
                """
                INSERT INTO SyncRuns (StartedAt, FinishedAt, Ausloeser, Tage, AlleNeuSenden, Neu,
                    Geaendert, Unveraendert, Zurueckgestellt, Offen, Serien, Treffer, Status, Fehler)
                VALUES (@StartedAt, @FinishedAt, @Ausloeser, @Tage, @AlleNeuSenden, @Neu,
                    @Geaendert, @Unveraendert, @Zurueckgestellt, @Offen, @Serien, @Treffer, @Status, @Fehler);
                SELECT last_insert_rowid();
                """,
                SyncRunRow.From(run),
                cancellationToken: ct
            )
        );
    }

    /// <summary>The most recent runs, newest first.</summary>
    public async Task<List<SyncRun>> GetRecentRunsAsync(int count, CancellationToken ct = default)
    {
        await using var connection = await OpenAsync(ct);
        var rows = await connection.QueryAsync<SyncRunRow>(
            new CommandDefinition(
                $"SELECT {RunColumns} FROM SyncRuns ORDER BY Id DESC LIMIT @count",
                new { count },
                cancellationToken: ct
            )
        );
        return rows.Select(r => r.ToRun()).ToList();
    }

    /// <summary>Last successful run for a trigger; <c>null</c> = none.</summary>
    public async Task<SyncRun?> GetLastSuccessfulRunAsync(
        SyncTrigger trigger,
        CancellationToken ct = default
    )
    {
        await using var connection = await OpenAsync(ct);
        var row = await connection.QueryFirstOrDefaultAsync<SyncRunRow>(
            new CommandDefinition(
                $"""
                SELECT {RunColumns} FROM SyncRuns
                WHERE Ausloeser = @trigger AND Status = @status
                ORDER BY Id DESC LIMIT 1
                """,
                new { trigger = (long)trigger, status = (long)SyncRunStatus.Succeeded },
                cancellationToken: ct
            )
        );
        return row?.ToRun();
    }

    private async Task<SqliteConnection> OpenAsync(CancellationToken ct)
    {
        var connection = new SqliteConnection(
            new SqliteConnectionStringBuilder { DataSource = FilePath }.ToString()
        );
        try
        {
            if (!_initialized)
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

            await connection.OpenAsync(ct);
            await EnsureCreatedAsync(connection, ct);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private async Task EnsureCreatedAsync(SqliteConnection connection, CancellationToken ct)
    {
        if (_initialized)
            return;

        await _initLock.WaitAsync(ct);
        try
        {
            if (_initialized)
                return;

            await connection.ExecuteAsync(new CommandDefinition(CreateSql, cancellationToken: ct));
            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private static string FormatTime(DateTime value) =>
        value.ToString("O", CultureInfo.InvariantCulture);

    private static DateTime ParseTime(string value) =>
        DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    private static DateOnly ParseDate(string value) =>
        DateOnly.ParseExact(value, DateFormat, CultureInfo.InvariantCulture);

    // SQLite only knows INTEGER/TEXT: rows are converted via these helper classes.
    private sealed class SyncedRow
    {
        public long ScheibenID { get; set; }
        public string Tag { get; set; } = "";
        public string Hash { get; set; } = "";
        public string SyncedAt { get; set; } = "";

        public SyncedEntry ToEntry() =>
            new((int)ScheibenID, ParseDate(Tag), Hash, ParseTime(SyncedAt));
    }

    private sealed class SyncRunRow
    {
        public long Id { get; set; }
        public string StartedAt { get; set; } = "";
        public string FinishedAt { get; set; } = "";
        public long Ausloeser { get; set; }
        public string Tage { get; set; } = "";
        public long AlleNeuSenden { get; set; }
        public long Neu { get; set; }
        public long Geaendert { get; set; }
        public long Unveraendert { get; set; }
        public long Zurueckgestellt { get; set; }
        public long Offen { get; set; }
        public long Serien { get; set; }
        public long Treffer { get; set; }
        public long Status { get; set; }
        public string? Fehler { get; set; }

        public static SyncRunRow From(SyncRun r) =>
            new()
            {
                StartedAt = FormatTime(r.StartedAt),
                FinishedAt = FormatTime(r.FinishedAt),
                Ausloeser = (long)r.Trigger,
                Tage = string.Join(
                    ",",
                    r.Days.Select(t => t.ToString(DateFormat, CultureInfo.InvariantCulture))
                ),
                AlleNeuSenden = r.ResendAll ? 1 : 0,
                Neu = r.NewCount,
                Geaendert = r.ChangedCount,
                Unveraendert = r.UnchangedCount,
                Zurueckgestellt = r.DeferredCount,
                Offen = r.PendingCount,
                Serien = r.SerienCount,
                Treffer = r.TrefferCount,
                Status = (long)r.Status,
                Fehler = r.Error,
            };

        public SyncRun ToRun() =>
            new()
            {
                Id = Id,
                StartedAt = ParseTime(StartedAt),
                FinishedAt = ParseTime(FinishedAt),
                Trigger = (SyncTrigger)Ausloeser,
                Days = Tage.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(ParseDate)
                    .ToList(),
                ResendAll = AlleNeuSenden != 0,
                NewCount = (int)Neu,
                ChangedCount = (int)Geaendert,
                UnchangedCount = (int)Unveraendert,
                DeferredCount = (int)Zurueckgestellt,
                PendingCount = (int)Offen,
                SerienCount = (int)Serien,
                TrefferCount = (int)Treffer,
                Status = (SyncRunStatus)Status,
                Error = Fehler,
            };
    }
}
