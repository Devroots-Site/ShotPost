using System;

namespace ShotPost.Models;

/// <summary>
/// Table "Treffer". PK: ScheibenID, Stellung, Treffer.
/// Since V8 additionally the column "Serie"; there Stellung 0 is the sighting (Probe) position.
/// </summary>
public sealed class Treffer
{
    public int ScheibenID { get; set; }
    public short Stellung { get; set; }

    /// <summary>Sequential number of the Treffer within the Stellung (column "Treffer").</summary>
    public short TrefferNr { get; set; }

    /// <summary>Since V8: number of the Serie the Treffer belongs to.</summary>
    public short? Serie { get; set; }

    /// <summary>x coordinate in 1/100 mm, origin = target center.</summary>
    public int? X { get; set; }

    /// <summary>y coordinate in 1/100 mm, origin = target center.</summary>
    public int? Y { get; set; }
    public bool? Innenzehner { get; set; }

    /// <summary>Scoring mode 0..12, see <see cref="Wertungsmodus"/>.</summary>
    public int? Wertung { get; set; }
    public string? Text { get; set; }
    public int? Ring { get; set; }
    public int? Ring01 { get; set; }
    public int? Teiler01 { get; set; }
    public int? Teiler001 { get; set; }
    public DateTime? Zeitstempel { get; set; }
    public short? Millisekunden { get; set; }

    /// <summary>Sighting position (since V8: Stellung = 0).</summary>
    public bool IstProbe => Stellung == 0;
}

/// <summary>Values of the column Treffer.Wertung (the same in all versions).</summary>
public enum Wertungsmodus
{
    Unbekannt = 0,
    ZehntelRinge = 1,
    GanzeRinge = 2,
    Teiler = 3,
    Trefferumkreis = 4,
    KomplettVerdeckt = 5,
    Schweizer100er = 6,
    ZehntelRingePlusBesterTeiler = 7,
    GanzeRingePlusBesterTeiler = 8,
    ZehntelTeiler = 9,
    Verdeckt = 10,
    HundertstelTeiler = 11,
    Nachkommastelle = 12,
}
