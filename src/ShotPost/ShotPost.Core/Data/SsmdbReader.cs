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

/// <summary>One page of rows from an SSMDB2 table. <see cref="Rows"/> is a List&lt;Scheibe|Serie|Treffer&gt;.</summary>
public sealed record SsmdbPage(IList Rows, long TotalCount, string VersionLabel);

/// <summary>All Scheiben of a day with their Serien and Treffer.</summary>
public sealed record SsmdbDayData(
    List<Scheibe> Scheiben,
    List<Serie> Serien,
    List<Treffer> Treffer,
    string VersionLabel
);

/// <summary>Read-only access to the Meyton database. Executes SELECTs only.</summary>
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
            // Meyton stores "0000-00-00 00:00:00" in some rows; without this, reading fails.
            // The value arrives as DateTime.MinValue and becomes null (see ClearZeroDates).
            ConvertZeroDateTime = true,
        };

    /// <param name="settings">Connection credentials.</param>
    /// <param name="table">SsmdbSchema.ScheibenTableName, SerienTableName or TrefferTableName.</param>
    /// <param name="limit">Rows per page; <c>null</c> = all.</param>
    /// <param name="offset">Number of rows to skip.</param>
    /// <param name="ct">Cancellation.</param>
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

        // The table name comes from the fixed list below, never from user input.
        var sql = table switch
        {
            SsmdbSchema.ScheibenTableName => SsmdbQueries.Scheiben(schema),
            SsmdbSchema.SerienTableName => SsmdbQueries.Serien(schema),
            SsmdbSchema.TrefferTableName => SsmdbQueries.Treffer(schema),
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
            SsmdbSchema.ScheibenTableName => await QueryAsync<Scheibe>(connection, query),
            SsmdbSchema.SerienTableName => await QueryAsync<Serie>(connection, query),
            _ => await QueryAsync<Treffer>(connection, query),
        };

        return new SsmdbPage(rows, total, schema.VersionLabel);
    }

    /// <summary>Number of ScheibenIDs per "IN (...)" query.</summary>
    private const int IdChunkSize = 500;

    /// <summary>
    /// Reads all Scheiben of a day together with their Serien and Treffer. The day is determined by
    /// Scheiben.Zeitstempel; if that is empty, by Startzeit.
    /// </summary>
    public static async Task<SsmdbDayData> ReadDayAsync(
        AppSettings settings,
        DateOnly day,
        CancellationToken ct = default
    )
    {
        var databaseName = settings.DbName.Trim();
        await using var connection = new MySqlConnection(
            BuildConnectionString(settings).ConnectionString
        );
        await connection.OpenAsync(ct);
        var schema = await SsmdbSchemaDetector.DetectAsync(connection, databaseName, ct);

        var start = day.ToDateTime(TimeOnly.MinValue);
        var end = start.AddDays(1);
        const string dayFilter =
            "(`Zeitstempel` >= @von AND `Zeitstempel` < @bis)"
            // A zero date (0000-00-00) counts as empty, like NULL.
            + " OR ((`Zeitstempel` IS NULL OR `Zeitstempel` < '1000-01-01')"
            + " AND `Startzeit` >= @von AND `Startzeit` < @bis)";

        var scheiben = await QueryAsync<Scheibe>(
            connection,
            new CommandDefinition(
                SsmdbQueries.Scheiben(schema, dayFilter),
                new { von = start, bis = end },
                cancellationToken: ct
            )
        );

        var serien = new List<Serie>();
        var treffer = new List<Treffer>();
        foreach (var chunk in scheiben.Select(s => s.ScheibenID).Chunk(IdChunkSize))
        {
            // Dapper expands "IN @ids" into a parameter list.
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

    /// <summary>
    /// Reads ScheibenID, Startzeit and Zeitstempel of all Scheiben (see SourceAnchors); the other
    /// properties stay empty.
    /// </summary>
    public static async Task<List<Scheibe>> ReadScheibenTimesAsync(
        AppSettings settings,
        CancellationToken ct = default
    )
    {
        await using var connection = new MySqlConnection(
            BuildConnectionString(settings).ConnectionString
        );
        await connection.OpenAsync(ct);
        return await QueryAsync<Scheibe>(
            connection,
            new CommandDefinition(
                $"SELECT `ScheibenID`, `Startzeit`, `Zeitstempel` FROM `{SsmdbSchema.ScheibenTableName}`",
                cancellationToken: ct
            )
        );
    }

    // Dapper maps columns to properties by name (case-insensitive).
    private static async Task<List<T>> QueryAsync<T>(
        MySqlConnection connection,
        CommandDefinition query
    )
    {
        var rows = (await connection.QueryAsync<T>(query)).AsList();
        foreach (var row in rows)
            ClearZeroDates(row);
        return rows;
    }

    /// <summary>Zero dates (DateTime.MinValue via ConvertZeroDateTime) become null.</summary>
    private static void ClearZeroDates(object? row)
    {
        switch (row)
        {
            case Scheibe s:
                s.Startzeit = NullIfZero(s.Startzeit);
                s.Zeitstempel = NullIfZero(s.Zeitstempel);
                break;
            case Treffer t:
                t.Zeitstempel = NullIfZero(t.Zeitstempel);
                break;
        }
    }

    private static DateTime? NullIfZero(DateTime? value) =>
        value == DateTime.MinValue ? null : value;
}
