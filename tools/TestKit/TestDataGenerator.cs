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
/// Schreibt, aendert und loescht TestKit-Scheiben (ID ab <see cref="TestDb.ErsteId"/>) samt
/// Serien und Treffern. Spalten, die es erst ab V8/V9 gibt, werden nur befuellt, wenn vorhanden.
/// </summary>
public sealed class TestDataGenerator(AppSettings settings)
{
    private const int SchussAbstandSekunden = 45;
    private const int SchussJeSerie = 10;

    private static readonly (string Vorname, string Nachname, string Geschlecht)[] Personen =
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

    private static readonly (string Name, int Id)[] Disziplinen =
    [
        ("LG 10m", 10110000),
        ("LP 10m", 20110000),
        ("KK 50m liegend", 40180000),
    ];

    private static readonly (string Name, int Id)[] Vereine =
    [
        ("SV Testhausen", 7),
        ("SG Musterdorf", 8),
        ("Schuetzengilde Beispielstadt", 9),
    ];

    private readonly Random _random = new();

    private string ConnectionString => SsmdbReader.BuildConnectionString(settings).ConnectionString;

    /// <summary>Legt <paramref name="count"/> Scheiben an und liefert deren IDs.</summary>
    public async Task<IReadOnlyList<int>> GenerateAsync(
        int count,
        DateOnly tag,
        int schuss,
        bool probe,
        bool live
    )
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        var schema = await SsmdbSchemaDetector.DetectAsync(connection, settings.DbName);

        var letzteId = await LetzteIdAsync(connection);
        var naechsteId = letzteId is { } l ? l + 1 : TestDb.ErsteId;

        var heute = tag == DateOnly.FromDateTime(DateTime.Now);
        var ids = new List<int>();

        await using var tx = await connection.BeginTransactionAsync();
        for (var i = 0; i < count; i++)
        {
            // Heute: letzter Schuss vor > 60 s (Ruhezeit), sonst tagsueber ab 9 Uhr.
            // Jede weitere Scheibe liegt 3 Minuten frueher bzw. spaeter.
            DateTime ende;
            if (heute && live && i == 0)
                ende = DateTime.Now;
            else if (heute)
                ende = DateTime.Now.AddMinutes(-2 - (3 * i));
            else
                ende = tag.ToDateTime(new TimeOnly(9, 0))
                    .AddSeconds(SchussAbstandSekunden * schuss)
                    .AddMinutes(3 * i);

            var id = naechsteId + i;
            await InsertScheibeAsync(
                connection,
                tx,
                schema,
                id,
                ende,
                schuss,
                probe,
                live && i == 0
            );
            ids.Add(id);
        }
        await tx.CommitAsync();
        return ids;
    }

    /// <summary>
    /// Korrigiert den 2. Treffer der Scheibe um +1,0 Ring (Serie und Total mit). Ohne
    /// <paramref name="id"/> die neueste TestKit-Scheibe. Liefert die ID oder <c>null</c>.
    /// </summary>
    public async Task<int?> ChangeAsync(int? id)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        id ??= await LetzteIdAsync(connection);
        if (id is null)
            return null;

        var treffer = await connection.QueryFirstOrDefaultAsync<TrefferZeile>(
            """
            SELECT Treffer AS Nr, Ring01 FROM Treffer
            WHERE ScheibenID = @id AND Stellung = 1
            ORDER BY Treffer LIMIT 1 OFFSET 1
            """,
            new { id }
        );
        if (treffer is null)
            return null;

        // +1,0 Ring; ueber 10,9 geht es nicht, dann stattdessen -1,0.
        var delta = treffer.Ring01 <= 99 ? 10 : -10;
        var neu = treffer.Ring01 + delta;
        var ringDelta = (neu / 10) - (treffer.Ring01 / 10);
        var serie = ((treffer.Nr - 1) / SchussJeSerie) + 1;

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
                neu,
                ring = neu / 10,
                text = Text(neu),
                iz = neu >= 104 ? 1 : 0,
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

    /// <summary>Loescht alle TestKit-Scheiben; liefert die Anzahl.</summary>
    public async Task<int> ClearAsync()
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var tx = await connection.BeginTransactionAsync();
        var p = new { erste = TestDb.ErsteId };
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
        DateTime ende,
        int schuss,
        bool probe,
        bool live
    )
    {
        var person = Personen[_random.Next(Personen.Length)];
        var disziplin = Disziplinen[_random.Next(Disziplinen.Length)];
        var verein = Vereine[_random.Next(Vereine.Length)];
        var standNr = (id % 10) + 1;
        var probeschuesse = probe ? _random.Next(3, 6) : 0;

        // Zeitlich rueckwaerts vom letzten Schuss: erst Probe, dann Wertung.
        var ersterSchuss = ende.AddSeconds(-SchussAbstandSekunden * (schuss + probeschuesse - 1));
        var treffer = new List<object>();
        var serien = new Dictionary<int, (int Ring, int Ring01)>();
        var besterTeiler = int.MaxValue;
        var total01 = 0;
        var totalRing = 0;

        for (var n = 0; n < probeschuesse + schuss; n++)
        {
            var istProbe = n < probeschuesse;
            var stellung = istProbe ? 0 : 1;
            var nr = istProbe ? n + 1 : n - probeschuesse + 1;
            var ring01 = _random.Next(85, 110);
            var teiler01 = _random.Next(5, 900);
            var serie = ((nr - 1) / SchussJeSerie) + 1;

            if (!istProbe)
            {
                serien.TryGetValue(serie, out var s);
                serien[serie] = (s.Ring + (ring01 / 10), s.Ring01 + ring01);
                total01 += ring01;
                totalRing += ring01 / 10;
                besterTeiler = Math.Min(besterTeiler, teiler01);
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
                    zeit = ersterSchuss.AddSeconds(SchussAbstandSekunden * n),
                    ms = _random.Next(1000),
                }
            );
        }

        var hatStandNrText = schema.HasStandNrText;
        var hatTeiler001 = schema.HasBesterTeiler001;
        await connection.ExecuteAsync(
            $"""
            INSERT INTO Scheiben (ScheibenID, Starterliste, StarterlistenID, Startzeit, StartNr,
              Nachname, Vorname, Geschlecht, Land, SportpassID, StandNr,
              {(hatStandNrText ? "StandNrText," : "")} Disziplin, DisziplinID,
              Klasse, KlassenID, Verein, VereinsID, Mannschaft, MannschaftsID, Rangliste,
              RanglistenID, Gruppe, GruppenID, Status, Trefferzahl, TotalRing, TotalRing01,
              BesterTeiler01, {(hatTeiler001 ? "BesterTeiler001," : "")} Zeitstempel)
            VALUES (@id, 'TestKit', 9, @start, @id, @nachname, @vorname, @geschlecht, 'GER',
              @sportpass, @standNr, {(hatStandNrText ? "@standNrText," : "")} @disziplin,
              @disziplinId, @klasse, @klassenId, @verein, @vereinsId, @mannschaft, 1,
              'TestKit-Rangliste', 9, 'Gruppe A', 1, 'S', @schuss, @totalRing, @total01,
              @bester, {(hatTeiler001 ? "@bester001," : "")} @zeitstempel)
            """,
            new
            {
                id,
                start = ersterSchuss.AddMinutes(-2),
                nachname = person.Nachname,
                vorname = person.Vorname,
                geschlecht = person.Geschlecht,
                sportpass = 9_000_000 + id,
                standNr,
                standNrText = $"Stand {standNr}",
                disziplin = $"{disziplin.Name} {schuss} Schuss",
                disziplinId = disziplin.Id + schuss,
                klasse = person.Geschlecht == "female" ? "Damen" : "Herren",
                klassenId = person.Geschlecht == "female" ? 1 : 2,
                verein = verein.Name,
                vereinsId = verein.Id,
                mannschaft = $"{verein.Name} 1",
                schuss,
                totalRing,
                total01,
                bester = besterTeiler,
                bester001 = besterTeiler * 10,
                // Live: Scheibe gerade erst aktualisiert; sonst kurz nach dem letzten Schuss.
                zeitstempel = live ? ende : ende.AddSeconds(15),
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

    private static Task<int?> LetzteIdAsync(MySqlConnection connection) =>
        connection.ExecuteScalarAsync<int?>(
            "SELECT MAX(ScheibenID) FROM Scheiben WHERE ScheibenID >= @erste",
            new { erste = TestDb.ErsteId }
        );

    private static string Text(int ring01) =>
        (ring01 / 10.0).ToString("0.0", CultureInfo.InvariantCulture);

    private sealed class TrefferZeile
    {
        public int Nr { get; init; }
        public int Ring01 { get; init; }
    }
}
