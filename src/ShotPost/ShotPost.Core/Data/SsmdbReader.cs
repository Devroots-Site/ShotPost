using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using MySqlConnector;
using ShotPost.Models;

namespace ShotPost.Data;

/// <summary>Eine Seite Zeilen einer SSMDB2-Tabelle. <see cref="Rows"/> ist eine List&lt;Scheibe|Serie|Treffer&gt;.</summary>
public sealed record SsmdbPage(IList Rows, long TotalCount, string VersionLabel);

/// <summary>Alle Scheiben eines Tages mit ihren Serien und Treffern.</summary>
public sealed record SsmdbDayData(
    List<Scheibe> Scheiben,
    List<Serie> Serien,
    List<Treffer> Treffer,
    string VersionLabel
);

/// <summary>Lesender Zugriff auf die Meyton-Datenbank. Fuehrt ausschliesslich SELECTs aus.</summary>
public static class SsmdbReader
{
    public static MySqlConnectionStringBuilder BuildConnectionString(AppSettings s) =>
        BuildConnectionString(s.DbHost, s.DbPort, s.DbUser, s.DbPassword, s.DbName);

    public static MySqlConnectionStringBuilder BuildConnectionString(
        string host,
        int port,
        string user,
        string password,
        string database
    ) =>
        new()
        {
            Server = host.Trim(),
            Port = (uint)port,
            UserID = user.Trim(),
            Password = password,
            Database = database.Trim(),
            ConnectionTimeout = 5,
        };

    /// <param name="settings">Zugangsdaten.</param>
    /// <param name="table">SsmdbSchema.TabelleScheiben, TabelleSerien oder TabelleTreffer.</param>
    /// <param name="limit">Zeilen pro Seite; <c>null</c> = alle.</param>
    /// <param name="offset">Anzahl zu ueberspringender Zeilen.</param>
    /// <param name="ct">Abbruch.</param>
    public static async Task<SsmdbPage> ReadPageAsync(
        AppSettings settings,
        string table,
        int? limit,
        long offset,
        CancellationToken ct = default
    )
    {
        var databaseName = settings.DbName.Trim();
        await using var connection = new MySqlConnection(
            BuildConnectionString(settings).ConnectionString
        );
        await connection.OpenAsync(ct);
        var schema = await SsmdbSchemaDetector.DetectAsync(connection, databaseName, ct);

        // Tabellenname stammt aus der festen Liste unten, nie aus Nutzereingaben.
        var sql = table switch
        {
            SsmdbSchema.TabelleScheiben => SsmdbQueries.Scheiben(schema),
            SsmdbSchema.TabelleSerien => SsmdbQueries.Serien(schema),
            SsmdbSchema.TabelleTreffer => SsmdbQueries.Treffer(schema),
            _ => throw new ArgumentException($"Unbekannte Tabelle '{table}'.", nameof(table)),
        };

        var total = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition($"SELECT COUNT(*) FROM `{table}`", cancellationToken: ct)
        );

        object? param = null;
        if (limit is { } pageSize)
        {
            sql += " LIMIT @limit OFFSET @offset";
            param = new { limit = pageSize, offset };
        }

        var query = new CommandDefinition(sql, param, cancellationToken: ct);
        IList rows = table switch
        {
            SsmdbSchema.TabelleScheiben => await QueryAsync<Scheibe>(connection, query),
            SsmdbSchema.TabelleSerien => await QueryAsync<Serie>(connection, query),
            _ => await QueryAsync<Treffer>(connection, query),
        };

        return new SsmdbPage(rows, total, schema.VersionLabel);
    }

    /// <summary>Anzahl ScheibenIDs je "IN (...)"-Abfrage.</summary>
    private const int IdChunkSize = 500;

    /// <summary>
    /// Liest alle Scheiben eines Tages samt ihren Serien und Treffern. Der Tag richtet sich nach
    /// Scheiben.Zeitstempel; ist der leer, nach Startzeit.
    /// </summary>
    public static async Task<SsmdbDayData> ReadDayAsync(
        AppSettings settings,
        DateOnly tag,
        CancellationToken ct = default
    )
    {
        var databaseName = settings.DbName.Trim();
        await using var connection = new MySqlConnection(
            BuildConnectionString(settings).ConnectionString
        );
        await connection.OpenAsync(ct);
        var schema = await SsmdbSchemaDetector.DetectAsync(connection, databaseName, ct);

        var von = tag.ToDateTime(TimeOnly.MinValue);
        var bis = von.AddDays(1);
        const string tagFilter =
            "(`Zeitstempel` >= @von AND `Zeitstempel` < @bis)"
            + " OR (`Zeitstempel` IS NULL AND `Startzeit` >= @von AND `Startzeit` < @bis)";

        var scheiben = await QueryAsync<Scheibe>(
            connection,
            new CommandDefinition(
                SsmdbQueries.Scheiben(schema, tagFilter),
                new { von, bis },
                cancellationToken: ct
            )
        );

        var serien = new List<Serie>();
        var treffer = new List<Treffer>();
        foreach (var chunk in scheiben.Select(s => s.ScheibenID).Chunk(IdChunkSize))
        {
            // Dapper expandiert "IN @ids" zu einer Parameterliste.
            var param = new { ids = chunk };
            serien.AddRange(
                await QueryAsync<Serie>(
                    connection,
                    new CommandDefinition(
                        SsmdbQueries.Serien(schema, "`ScheibenID` IN @ids"),
                        param,
                        cancellationToken: ct
                    )
                )
            );
            treffer.AddRange(
                await QueryAsync<Treffer>(
                    connection,
                    new CommandDefinition(
                        SsmdbQueries.Treffer(schema, "`ScheibenID` IN @ids"),
                        param,
                        cancellationToken: ct
                    )
                )
            );
        }

        return new SsmdbDayData(scheiben, serien, treffer, schema.VersionLabel);
    }

    // Dapper mappt Spalten ueber den Namen auf die Properties (Gross-/Kleinschreibung egal).
    private static async Task<List<T>> QueryAsync<T>(
        MySqlConnection connection,
        CommandDefinition query
    ) => (await connection.QueryAsync<T>(query)).AsList();
}
