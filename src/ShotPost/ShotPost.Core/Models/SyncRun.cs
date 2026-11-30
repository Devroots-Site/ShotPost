using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ShotPost.Models;

/// <summary>Wodurch ein Sync-Lauf ausgeloest wurde.</summary>
public enum SyncTrigger
{
    Automatisch = 0,
    Manuell = 1,
    Wiederholung = 2,
}

public enum SyncRunStatus
{
    Erfolgreich = 0,
    Fehlgeschlagen = 1,
    Abgebrochen = 2,
}

/// <summary>Ein abgeschlossener Sync-Lauf. Wird im lokalen Sync-Store protokolliert.</summary>
public sealed class SyncRun
{
    public long Id { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime FinishedAt { get; set; }
    public SyncTrigger Trigger { get; set; }

    /// <summary>Synchronisierte Tage (nach Scheiben.Zeitstempel).</summary>
    public IReadOnlyList<DateOnly> Tage { get; set; } = [];

    /// <summary>Manuell: auch unveraenderte Scheiben erneut senden.</summary>
    public bool AlleNeuSenden { get; set; }

    // Scheiben je Ergebnis
    public int Neu { get; set; }
    public int Geaendert { get; set; }
    public int Unveraendert { get; set; }

    /// <summary>Juenger als die Ruhezeit, kommt beim naechsten Lauf dran.</summary>
    public int Zurueckgestellt { get; set; }

    /// <summary>Waren zum Senden vorgesehen, sind wegen eines Fehlers aber nicht angekommen.</summary>
    public int Offen { get; set; }

    // Mitgesendete Zeilen
    public int Serien { get; set; }
    public int Treffer { get; set; }

    public SyncRunStatus Status { get; set; }
    public string? Fehler { get; set; }

    public int Gesendet => Neu + Geaendert;

    public TimeSpan Dauer => FinishedAt - StartedAt;

    public bool IstFehlgeschlagen => Status != SyncRunStatus.Erfolgreich;

    public string TageText =>
        string.Join(", ", Tage.Select(t => t.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)));

    public string TriggerText =>
        Trigger switch
        {
            SyncTrigger.Manuell => "Manuell",
            SyncTrigger.Wiederholung => "Wiederholung",
            _ => "Automatisch",
        };

    public string StatusText =>
        Status switch
        {
            SyncRunStatus.Erfolgreich => "Erfolgreich",
            SyncRunStatus.Abgebrochen => "Abgebrochen",
            _ => "Fehlgeschlagen",
        };

    public string ZeitText => StartedAt.ToString("dd.MM. HH:mm:ss", CultureInfo.InvariantCulture);

    public string ErgebnisText =>
        $"{Gesendet} gesendet · {Unveraendert} unverändert"
        + (Zurueckgestellt > 0 ? $" · {Zurueckgestellt} zurückgestellt" : "")
        + (Offen > 0 ? $" · {Offen} offen" : "");
}
