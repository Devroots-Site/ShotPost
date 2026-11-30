using System;
using System.Collections.Generic;
using System.Globalization;

namespace ShotPost.Models;

/// <summary>Sync-Zustand einer Scheibe im Vergleich zum lokalen Sync-Store.</summary>
public enum SyncItemState
{
    /// <summary>Noch nie gesendet.</summary>
    Neu,

    /// <summary>Schon gesendet, Inhalt hat sich seitdem geaendert.</summary>
    Geaendert,

    /// <summary>Schon gesendet, Inhalt unveraendert.</summary>
    Unveraendert,

    /// <summary>Wurde vor weniger als der Ruhezeit geaendert (Schuetze schiesst evtl. noch).</summary>
    Zurueckgestellt,
}

/// <summary>Eine Scheibe samt Serien und Treffern – die Einheit, in der synchronisiert wird.</summary>
public sealed class SyncItem
{
    public required Scheibe Scheibe { get; init; }
    public required IReadOnlyList<Serie> Serien { get; init; }
    public required IReadOnlyList<Treffer> Treffer { get; init; }

    /// <summary>SHA-256 des JSON, das fuer diese Scheibe gesendet wird.</summary>
    public required string Hash { get; init; }
    public required SyncItemState State { get; init; }

    /// <summary>Zeitpunkt der letzten erfolgreichen Uebertragung; <c>null</c> = nie.</summary>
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
