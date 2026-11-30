using System;

namespace ShotPost.Models;

/// <summary>
/// Table "Scheiben" (SSMDB2). Matches the V9 schema (superset of all versions).
/// Columns missing in older versions stay <c>null</c>:
///   StandNrText     since V8
///   BesterTeiler001 since V9
/// </summary>
public sealed class Scheibe
{
    public int ScheibenID { get; set; }
    public string? Starterliste { get; set; }
    public int? StarterlistenID { get; set; }
    public DateTime? Startzeit { get; set; }
    public int? StartNr { get; set; }
    public string? Nachname { get; set; }
    public string? Vorname { get; set; }

    /// <summary>'male', 'female' or 'unknown'.</summary>
    public string? Geschlecht { get; set; }

    /// <summary>IOC country code.</summary>
    public string? Land { get; set; }

    /// <summary>int(11) or bigint(20) depending on the version -> always long.</summary>
    public long? SportpassID { get; set; }
    public short? StandNr { get; set; }

    /// <summary>Since V8: alphanumeric lane number (e.g. "H" for ISSF finals).</summary>
    public string? StandNrText { get; set; }
    public string? Disziplin { get; set; }
    public int? DisziplinID { get; set; }
    public string? Klasse { get; set; }
    public int? KlassenID { get; set; }
    public string? Verein { get; set; }
    public int? VereinsID { get; set; }
    public string? Mannschaft { get; set; }
    public int? MannschaftsID { get; set; }
    public string? Rangliste { get; set; }
    public int? RanglistenID { get; set; }
    public string? Gruppe { get; set; }
    public int? GruppenID { get; set; }

    /// <summary>e.g. RWK, Liga, Heim, Gast, S, E, F, AK, Einlage, GMM, BMM, I.</summary>
    public string? Status { get; set; }
    public short? Trefferzahl { get; set; }
    public int? TotalRing { get; set; }
    public int? TotalRing01 { get; set; }
    public int? BesterTeiler01 { get; set; }

    /// <summary>Since V9.</summary>
    public int? BesterTeiler001 { get; set; }
    public DateTime? Zeitstempel { get; set; }
}
