using System;
using System.Collections.Generic;
using System.Globalization;

namespace ShotPost.Models;

/// <summary>Sync state of a Scheibe compared to the local sync store.</summary>
public enum SyncItemState
{
    /// <summary>Never sent.</summary>
    Neu,

    /// <summary>Already sent, content has changed since.</summary>
    Geaendert,

    /// <summary>Already sent, content unchanged.</summary>
    Unveraendert,

    /// <summary>Changed less than the quiet period ago (the shooter may still be shooting).</summary>
    Zurueckgestellt,
}

/// <summary>A Scheibe together with its Serien and Treffer – the unit of synchronization.</summary>
public sealed class SyncItem
{
    public required Scheibe Scheibe { get; init; }
    public required IReadOnlyList<Serie> Serien { get; init; }
    public required IReadOnlyList<Treffer> Treffer { get; init; }

    /// <summary>SHA-256 of the JSON sent for this Scheibe.</summary>
    public required string Hash { get; init; }
    public required SyncItemState State { get; init; }

    /// <summary>Time of the last successful transfer; <c>null</c> = never.</summary>
    public DateTime? LastSyncedAt { get; init; }

    public int ScheibenID => Scheibe.ScheibenID;

    public string Name => $"{Scheibe.Vorname} {Scheibe.Nachname}".Trim();

    public string? Disziplin => Scheibe.Disziplin;

    public string ZeitstempelText =>
        Scheibe.Zeitstempel?.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture) ?? "";

    public string StateText =>
        State switch
        {
            SyncItemState.Neu => "Neu",
            SyncItemState.Geaendert => "Geändert",
            SyncItemState.Unveraendert => "Bereits gesendet",
            _ => "Zurückgestellt",
        };

    public string LastSyncedText =>
        LastSyncedAt?.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture) ?? "–";
}
