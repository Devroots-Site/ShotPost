using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using MySqlConnector;
using ShotPost.Data;
using ShotPost.Models;

namespace ShotPost.TestKit;

/// <summary>
/// Writes, changes and deletes TestKit Scheiben (ID from <see cref="TestDb.FirstId"/>) including
/// Serien and Treffer. Columns that only exist from V8/V9 on are filled only when present.
/// </summary>
public sealed class TestDataGenerator(AppSettings settings)
{
    private const int ShotIntervalSeconds = 45;
    private const int ShotsPerSerie = 10;

    private static readonly (string FirstName, string LastName, string Gender)[] People =
    [
        ("Anna", "Mueller", "female"),
        ("Lukas", "Schmidt", "male"),
        ("Sophie", "Weber", "female"),
        ("Jonas", "Fischer", "male"),
        ("Marie", "Wagner", "female"),
        ("Felix", "Becker", "male"),
        ("Lena", "Hoffmann", "female"),
        ("Paul", "Schaefer", "male"),
        ("Emma", "Koch", "female"),
        ("Max", "Richter", "male"),
        ("Mia", "Klein", "female"),
        ("Ben", "Wolf", "male"),
    ];

    private static readonly (string Name, int Id)[] Disciplines =
    [
        ("LG 10m", 10110000),
        ("LP 10m", 20110000),
        ("KK 50m liegend", 40180000),
    ];

    private static readonly (string Name, int Id)[] Clubs =
    [
        ("SV Testhausen", 7),
        ("SG Musterdorf", 8),
        ("Schuetzengilde Beispielstadt", 9),
    ];

    private readonly Random _random = new();

    private string ConnectionString => SsmdbReader.BuildConnectionString(settings).ConnectionString;

    /// <summary>Creates <paramref name="count"/> Scheiben and returns their IDs.</summary>
    public async Task<IReadOnlyList<int>> GenerateAsync(
        int count,
        DateOnly day,
        int shots,
        bool sighters,
        bool live
    )
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        var schema = await SsmdbSchemaDetector.DetectAsync(connection, settings.DbName);

        var lastId = await LastIdAsync(connection);
        var nextId = lastId is { } l ? l + 1 : TestDb.FirstId;

        var today = day == DateOnly.FromDateTime(DateTime.Now);
        var ids = new List<int>();

        await using var tx = await connection.BeginTransactionAsync();
        for (var i = 0; i < count; i++)
        {
            // Today: last shot more than 60 s ago (quiet period), otherwise daytime from 9 am.
            // Each further Scheibe lies 3 minutes earlier or later.
            DateTime end;
            if (today && live && i == 0)
                end = DateTime.Now;
            else if (today)
                end = DateTime.Now.AddMinutes(-2 - (3 * i));
            else
                end = day.ToDateTime(new TimeOnly(9, 0))
                    .AddSeconds(ShotIntervalSeconds * shots)
                    .AddMinutes(3 * i);

            var id = nextId + i;
            await InsertScheibeAsync(
                connection,
                tx,
                schema,
                id,
                end,
                shots,
                sighters,
                live && i == 0
            );
            ids.Add(id);
        }
        await tx.CommitAsync();
        return ids;
    }

    /// <summary>
    /// Corrects the 2nd Treffer of the Scheibe by +1.0 ring (Serie and total along with it).
    /// Without <paramref name="id"/> the newest TestKit Scheibe. Returns the ID or <c>null</c>.
    /// </summary>
    public async Task<int?> ChangeAsync(int? id)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        id ??= await LastIdAsync(connection);
        if (id is null)
            return null;

        var treffer = await connection.QueryFirstOrDefaultAsync<TrefferRow>(
            """
            SELECT Treffer AS Nr, Ring01 FROM Treffer
            WHERE ScheibenID = @id AND Stellung = 1
            ORDER BY Treffer LIMIT 1 OFFSET 1
            """,
            new { id }
        );
        if (treffer is null)
            return null;

        // +1.0 ring; values above 10.9 are impossible, so use -1.0 instead.
        var delta = treffer.Ring01 <= 99 ? 10 : -10;
        var newRing01 = treffer.Ring01 + delta;
        var ringDelta = (newRing01 / 10) - (treffer.Ring01 / 10);
        var serie = ((treffer.Nr - 1) / ShotsPerSerie) + 1;

        await using var tx = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(
            """
            UPDATE Treffer SET Ring01 = @neu, Ring = @ring, Text = @text, Innenzehner = @iz
            WHERE ScheibenID = @id AND Stellung = 1 AND Treffer = @nr
            """,
            new
            {
                id,
                nr = treffer.Nr,
                neu = newRing01,
                ring = newRing01 / 10,
                text = Text(newRing01),
                iz = newRing01 >= 104 ? 1 : 0,
            },
            tx
        );
        await connection.ExecuteAsync(
            """
            UPDATE Serien SET Ring01 = Ring01 + @delta, Ring = Ring + @ringDelta
            WHERE ScheibenID = @id AND Stellung = 1 AND Serie = @serie
            """,
            new
            {
                id,
                delta,
                ringDelta,
                serie,
            },
            tx
        );
        await connection.ExecuteAsync(
            """
            UPDATE Scheiben SET
              TotalRing01 = (SELECT SUM(Ring01) FROM Serien WHERE ScheibenID = @id AND Stellung > 0),
              TotalRing = (SELECT SUM(Ring) FROM Treffer WHERE ScheibenID = @id AND Stellung > 0)
            WHERE ScheibenID = @id
            """,
            new { id },
            tx
        );
        await tx.CommitAsync();
        return id;
    }

    /// <summary>Deletes all TestKit Scheiben; returns the count.</summary>
    public async Task<int> ClearAsync()
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var tx = await connection.BeginTransactionAsync();
        var p = new { erste = TestDb.FirstId };
        await connection.ExecuteAsync("DELETE FROM Treffer WHERE ScheibenID >= @erste", p, tx);
        await connection.ExecuteAsync("DELETE FROM Serien WHERE ScheibenID >= @erste", p, tx);
        var count = await connection.ExecuteAsync(
            "DELETE FROM Scheiben WHERE ScheibenID >= @erste",
            p,
            tx
        );
        await tx.CommitAsync();
        return count;
    }

    private async Task InsertScheibeAsync(
        MySqlConnection connection,
        MySqlTransaction tx,
        SsmdbSchema schema,
        int id,
        DateTime end,
        int shots,
        bool sighters,
        bool live
    )
    {
        var person = People[_random.Next(People.Length)];
        var discipline = Disciplines[_random.Next(Disciplines.Length)];
        var club = Clubs[_random.Next(Clubs.Length)];
        var standNr = (id % 10) + 1;
        var sighterCount = sighters ? _random.Next(3, 6) : 0;

        // Backwards in time from the last shot: sighters first, then scoring shots.
        var firstShot = end.AddSeconds(-ShotIntervalSeconds * (shots + sighterCount - 1));
        var treffer = new List<object>();
        var serien = new Dictionary<int, (int Ring, int Ring01)>();
        var bestTeiler = int.MaxValue;
        var total01 = 0;
        var totalRing = 0;

        for (var n = 0; n < sighterCount + shots; n++)
        {
            var isSighter = n < sighterCount;
            var stellung = isSighter ? 0 : 1;
            var nr = isSighter ? n + 1 : n - sighterCount + 1;
            var ring01 = _random.Next(85, 110);
            var teiler01 = _random.Next(5, 900);
            var serie = ((nr - 1) / ShotsPerSerie) + 1;

            if (!isSighter)
            {
                serien.TryGetValue(serie, out var s);
                serien[serie] = (s.Ring + (ring01 / 10), s.Ring01 + ring01);
                total01 += ring01;
                totalRing += ring01 / 10;
                bestTeiler = Math.Min(bestTeiler, teiler01);
            }

            treffer.Add(
                new
                {
                    id,
                    stellung,
                    nr,
                    serie,
                    x = _random.Next(-900, 901),
                    y = _random.Next(-900, 901),
                    iz = ring01 >= 104 ? 1 : 0,
                    ring = ring01 / 10,
                    ring01,
                    text = Text(ring01),
                    teiler01,
                    teiler001 = (teiler01 * 10) + _random.Next(10),
                    zeit = firstShot.AddSeconds(ShotIntervalSeconds * n),
                    ms = _random.Next(1000),
                }
            );
        }

        var hasStandNrText = schema.HasStandNrText;
        var hasTeiler001 = schema.HasBesterTeiler001;
        await connection.ExecuteAsync(
            $"""
            INSERT INTO Scheiben (ScheibenID, Starterliste, StarterlistenID, Startzeit, StartNr,
              Nachname, Vorname, Geschlecht, Land, SportpassID, StandNr,
              {(hasStandNrText ? "StandNrText," : "")} Disziplin, DisziplinID,
              Klasse, KlassenID, Verein, VereinsID, Mannschaft, MannschaftsID, Rangliste,
              RanglistenID, Gruppe, GruppenID, Status, Trefferzahl, TotalRing, TotalRing01,
              BesterTeiler01, {(hasTeiler001 ? "BesterTeiler001," : "")} Zeitstempel)
            VALUES (@id, 'TestKit', 9, @start, @id, @nachname, @vorname, @geschlecht, 'GER',
              @sportpass, @standNr, {(hasStandNrText ? "@standNrText," : "")} @disziplin,
              @disziplinId, @klasse, @klassenId, @verein, @vereinsId, @mannschaft, 1,
              'TestKit-Rangliste', 9, 'Gruppe A', 1, 'S', @schuss, @totalRing, @total01,
              @bester, {(hasTeiler001 ? "@bester001," : "")} @zeitstempel)
            """,
            new
            {
                id,
                start = firstShot.AddMinutes(-2),
                nachname = person.LastName,
                vorname = person.FirstName,
                geschlecht = person.Gender,
                sportpass = 9_000_000 + id,
                standNr,
                standNrText = $"Stand {standNr}",
                disziplin = $"{discipline.Name} {shots} Schuss",
                disziplinId = discipline.Id + shots,
                klasse = person.Gender == "female" ? "Damen" : "Herren",
                klassenId = person.Gender == "female" ? 1 : 2,
                verein = club.Name,
                vereinsId = club.Id,
                mannschaft = $"{club.Name} 1",
                schuss = shots,
                totalRing,
                total01,
                bester = bestTeiler,
                bester001 = bestTeiler * 10,
                // Live: Scheibe was just updated; otherwise shortly after the last shot.
                zeitstempel = live ? end : end.AddSeconds(15),
            },
            tx
        );

        await connection.ExecuteAsync(
            """
            INSERT INTO Serien (ScheibenID, Stellung, Serie, Ring, Ring01)
            VALUES (@id, 1, @serie, @ring, @ring01)
            """,
            serien.Select(s => new
            {
                id,
                serie = s.Key,
                ring = s.Value.Ring,
                ring01 = s.Value.Ring01,
            }),
            tx
        );

        await connection.ExecuteAsync(
            $"""
            INSERT INTO Treffer (ScheibenID, Stellung, Treffer,
              {(schema.HasTrefferSerie ? "Serie," : "")} x, y, Innenzehner, Wertung, Text, Ring,
              Ring01, Teiler01, Teiler001, Zeitstempel, Millisekunden)
            VALUES (@id, @stellung, @nr, {(schema.HasTrefferSerie ? "@serie," : "")} @x, @y,
              @iz, 1, @text, @ring, @ring01, @teiler01, @teiler001, @zeit, @ms)
            """,
            treffer,
            tx
        );
    }

    private static Task<int?> LastIdAsync(MySqlConnection connection) =>
        connection.ExecuteScalarAsync<int?>(
            "SELECT MAX(ScheibenID) FROM Scheiben WHERE ScheibenID >= @erste",
            new { erste = TestDb.FirstId }
        );

    private static string Text(int ring01) =>
        (ring01 / 10.0).ToString("0.0", CultureInfo.InvariantCulture);

    private sealed class TrefferRow
    {
        public int Nr { get; init; }
        public int Ring01 { get; init; }
    }
}
