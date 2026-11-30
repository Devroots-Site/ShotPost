using System.Collections.Generic;
using System.Linq;

namespace ShotPost.Data;

/// <summary>
/// A column in the SELECT. Only set <see cref="Alias"/> if the model property is named differently
/// than the database column (Dapper maps by name).
/// </summary>
public sealed record SsmdbColumn(string Name, string? Alias = null)
{
    public static implicit operator SsmdbColumn(string name) => new(name);

    /// <summary>Name under which the column appears in the result.</summary>
    public string ResultName => Alias ?? Name;
}

/// <summary>
/// Builds SELECT statements that return the same column names in EVERY schema version: missing
/// columns come back as "NULL AS column". This way Dapper maps all versions to the same models.
/// All names come from fixed lists (no user input in the SQL).
/// </summary>
public static class SsmdbQueries
{
    public static readonly SsmdbColumn[] ScheibenColumns =
    [
        "ScheibenID",
        "Starterliste",
        "StarterlistenID",
        "Startzeit",
        "StartNr",
        "Nachname",
        "Vorname",
        "Geschlecht",
        "Land",
        "SportpassID",
        "StandNr",
        "StandNrText",
        "Disziplin",
        "DisziplinID",
        "Klasse",
        "KlassenID",
        "Verein",
        "VereinsID",
        "Mannschaft",
        "MannschaftsID",
        "Rangliste",
        "RanglistenID",
        "Gruppe",
        "GruppenID",
        "Status",
        "Trefferzahl",
        "TotalRing",
        "TotalRing01",
        "BesterTeiler01",
        "BesterTeiler001",
        "Zeitstempel",
    ];

    public static readonly SsmdbColumn[] SerienColumns =
    [
        "ScheibenID",
        "Stellung",
        new("Serie", "SerieNr"),
        "Ring",
        "Ring01",
    ];

    public static readonly SsmdbColumn[] TrefferColumns =
    [
        "ScheibenID",
        "Stellung",
        new("Treffer", "TrefferNr"),
        "Serie",
        "x",
        "y",
        "Innenzehner",
        "Wertung",
        "Text",
        "Ring",
        "Ring01",
        "Teiler01",
        "Teiler001",
        "Zeitstempel",
        "Millisekunden",
    ];

    /// <param name="whereClause">Optional, e.g. "Zeitstempel &gt; @seit". The caller supplies the parameters.</param>
    public static string Scheiben(SsmdbSchema schema, string? whereClause = null) =>
        Build(schema, SsmdbSchema.ScheibenTableName, ScheibenColumns, whereClause, "ScheibenID");

    public static string Serien(SsmdbSchema schema, string? whereClause = null) =>
        Build(
            schema,
            SsmdbSchema.SerienTableName,
            SerienColumns,
            whereClause,
            "ScheibenID, Stellung, Serie"
        );

    public static string Treffer(SsmdbSchema schema, string? whereClause = null) =>
        Build(
            schema,
            SsmdbSchema.TrefferTableName,
            TrefferColumns,
            whereClause,
            "ScheibenID, Stellung, Treffer"
        );

    private static string Build(
        SsmdbSchema schema,
        string table,
        IEnumerable<SsmdbColumn> columns,
        string? where,
        string orderBy
    )
    {
        var select = string.Join(", ", columns.Select(c => Select(schema, table, c)));

        var sql = $"SELECT {select} FROM `{table}`";
        if (!string.IsNullOrWhiteSpace(where))
            sql += $" WHERE {where}";
        return sql + $" ORDER BY {orderBy}";
    }

    private static string Select(SsmdbSchema schema, string table, SsmdbColumn c)
    {
        if (!schema.Has(table, c.Name))
            return $"NULL AS `{c.ResultName}`";
        return c.Alias is null ? $"`{c.Name}`" : $"`{c.Name}` AS `{c.Alias}`";
    }
}
