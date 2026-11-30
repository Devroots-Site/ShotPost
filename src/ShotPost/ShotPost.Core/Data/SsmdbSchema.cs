using System;
using System.Collections.Generic;

namespace ShotPost.Data;

/// <summary>
/// Describes which columns actually exist in the connected SSMDB2.
/// Instead of branching on a version number (which is not stored in the database), it uses
/// feature detection. This also covers unknown intermediate versions.
/// </summary>
public sealed class SsmdbSchema
{
    public const string TabelleScheiben = "Scheiben";
    public const string TabelleSerien = "Serien";
    public const string TabelleTreffer = "Treffer";

    private readonly Dictionary<string, HashSet<string>> _columns;

    public SsmdbSchema(string databaseName, Dictionary<string, HashSet<string>> columns)
    {
        DatabaseName = databaseName;
        _columns = new Dictionary<string, HashSet<string>>(
            columns,
            StringComparer.OrdinalIgnoreCase
        );
    }

    public string DatabaseName { get; }

    public bool Has(string table, string column) =>
        _columns.TryGetValue(table, out var cols) && cols.Contains(column);

    // Changes compared to V5
    public bool HasStandNrText => Has(TabelleScheiben, "StandNrText"); // since V8
    public bool HasTrefferSerie => Has(TabelleTreffer, "Serie"); // since V8
    public bool HasBesterTeiler001 => Has(TabelleScheiben, "BesterTeiler001"); // since V9

    /// <summary>Rough classification for logs/display. V5 and V7 cannot be told apart by their column names.</summary>
    public string VersionLabel =>
        HasBesterTeiler001 ? "V9 oder neuer"
        : HasStandNrText || HasTrefferSerie ? "V8"
        : "V5/V7";
}
