namespace ShotPost.Models;

/// <summary>Table "Serien". PK: ScheibenID, Stellung, Serie. Identical in all versions.</summary>
public sealed class Serie
{
    public int ScheibenID { get; set; }
    public short Stellung { get; set; }

    /// <summary>Sequential number of the Serie within a Stellung.</summary>
    public short SerieNr { get; set; }
    public int? Ring { get; set; }
    public int? Ring01 { get; set; }
}
