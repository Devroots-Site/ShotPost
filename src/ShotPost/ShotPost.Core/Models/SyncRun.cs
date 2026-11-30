using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ShotPost.Models;

/// <summary>What triggered a sync run.</summary>
public enum SyncTrigger
{
    Automatic = 0,
    Manual = 1,
    Retry = 2,
}

public enum SyncRunStatus
{
    Succeeded = 0,
    Failed = 1,
    Cancelled = 2,
}

/// <summary>A completed sync run. Logged in the local sync store.</summary>
public sealed class SyncRun
{
    public long Id { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime FinishedAt { get; set; }
    public SyncTrigger Trigger { get; set; }

    /// <summary>Synchronized days (by Scheiben.Zeitstempel).</summary>
    public IReadOnlyList<DateOnly> Days { get; set; } = [];

    /// <summary>Manual: resend unchanged Scheiben as well.</summary>
    public bool ResendAll { get; set; }

    // Scheiben per result
    public int NewCount { get; set; }
    public int ChangedCount { get; set; }
    public int UnchangedCount { get; set; }

    /// <summary>Younger than the quiet period, handled in the next run.</summary>
    public int DeferredCount { get; set; }

    /// <summary>Were scheduled to be sent but did not arrive because of an error.</summary>
    public int PendingCount { get; set; }

    // Rows sent along
    public int SerienCount { get; set; }
    public int TrefferCount { get; set; }

    public SyncRunStatus Status { get; set; }
    public string? Error { get; set; }

    public int SentCount => NewCount + ChangedCount;

    public TimeSpan Duration => FinishedAt - StartedAt;

    public bool IsFailed => Status != SyncRunStatus.Succeeded;

    public string DaysText =>
        string.Join(", ", Days.Select(d => d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)));

    public string TriggerText =>
        Trigger switch
        {
            SyncTrigger.Manual => "Manuell",
            SyncTrigger.Retry => "Wiederholung",
            _ => "Automatisch",
        };

    public string StatusText =>
        Status switch
        {
            SyncRunStatus.Succeeded => "Erfolgreich",
            SyncRunStatus.Cancelled => "Abgebrochen",
            _ => "Fehlgeschlagen",
        };

    public string TimeText => StartedAt.ToString("dd.MM. HH:mm:ss", CultureInfo.InvariantCulture);

    public string ResultText =>
        $"{SentCount} gesendet · {UnchangedCount} unverändert"
        + (DeferredCount > 0 ? $" · {DeferredCount} zurückgestellt" : "")
        + (PendingCount > 0 ? $" · {PendingCount} offen" : "");
}
