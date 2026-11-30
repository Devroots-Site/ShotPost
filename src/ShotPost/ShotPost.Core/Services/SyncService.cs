using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using ShotPost.Data;
using ShotPost.Models;

namespace ShotPost.Services;

/// <summary>Ergebnis des Abgleichs eines Tages: jede Scheibe mit ihrem Sync-Zustand.</summary>
public sealed record SyncPlan(DateOnly Tag, IReadOnlyList<SyncItem> Items, string VersionLabel)
{
    public int Count(SyncItemState state) => Items.Count(i => i.State == state);
}

/// <summary>Fehlender Teil der Einrichtung, siehe <see cref="SyncService.FindConfigurationProblem"/>.</summary>
public enum ConfigurationProblem
{
    None,
    Datenbank,
    Server,
    Daten,
}

/// <summary>
/// Synchronisiert Scheiben (mit Serien und Treffern) an den Server. Ablauf je Tag:
/// lesen -> Hash je Scheibe -> Abgleich mit dem lokalen SyncStore -> neue/geaenderte in Batches
/// senden -> nach jedem erfolgreichen Batch markieren. Siehe docs/development/architektur/sync.md.
/// </summary>
public sealed class SyncService(SettingsService settingsService, SyncStore store)
{
    /// <summary>Scheiben je POST.</summary>
    public const int BatchSize = 25;

    /// <summary>So lange muss eine Scheibe unveraendert sein, bevor sie gesendet wird.</summary>
    public static readonly TimeSpan Ruhezeit = TimeSpan.FromSeconds(60);

    private readonly SemaphoreSlim _runLock = new(1, 1);

    public SyncStore Store => store;

    public bool IsRunning { get; private set; }

    /// <summary>Zuletzt abgeschlossener Lauf (auch aus einer frueheren Sitzung).</summary>
    public SyncRun? LastRun { get; private set; }

    public event Action? RunStarted;

    /// <summary>(gesendet, gesamt) in Scheiben.</summary>
    public event Action<int, int>? Progress;

    public event Action<SyncRun>? RunCompleted;

    /// <summary>Laedt den letzten Lauf aus dem Store. Fehler hier sind nicht kritisch.</summary>
    public async Task InitializeAsync()
    {
        try
        {
            LastRun = (await store.GetRecentRunsAsync(1)).FirstOrDefault();
        }
        catch (Exception)
        {
            // Nur Anzeige: ohne lesbaren Store gibt es eben keinen letzten Lauf.
            LastRun = null;
        }
    }

    /// <summary>Kennung der Meyton-Datenbank im Store, damit ein DB-Wechsel nichts vermischt.</summary>
    public static string SourceKey(AppSettings s) =>
        $"{s.DbHost.Trim()}:{s.DbPort}/{s.DbName.Trim()}";

    /// <summary>
    /// Fehlermeldung, wenn Datenbank oder Server nicht eingerichtet sind oder keine Tabelle zum
    /// Senden ausgewaehlt ist; sonst <c>null</c>.
    /// </summary>
    public static string? CheckConfiguration(AppSettings s) =>
        FindConfigurationProblem(s) switch
        {
            ConfigurationProblem.Datenbank => "Die Meyton-Datenbank ist nicht eingerichtet.",
            ConfigurationProblem.Server => "Es ist keine gültige Server-Adresse eingerichtet.",
            ConfigurationProblem.Daten => "Es ist keine Tabelle zum Senden ausgewählt.",
            _ => null,
        };

    /// <summary>Welcher Teil der Einrichtung zuerst fehlt (die Oberflaeche oeffnet den passenden Reiter).</summary>
    public static ConfigurationProblem FindConfigurationProblem(AppSettings s)
    {
        if (
            string.IsNullOrWhiteSpace(s.DbHost)
            || string.IsNullOrWhiteSpace(s.DbUser)
            || string.IsNullOrWhiteSpace(s.DbName)
        )
            return ConfigurationProblem.Datenbank;

        if (
            !Uri.TryCreate(s.ServerUrl.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        )
            return ConfigurationProblem.Server;

        if (!s.SendScheiben && !s.SendSerien && !s.SendTreffer)
            return ConfigurationProblem.Daten;

        return ConfigurationProblem.None;
    }

    /// <summary>Gleicht einen Tag ab, ohne etwas zu senden (Vorschau im Reiter „Tag nachsenden“).</summary>
    public Task<SyncPlan> PlanAsync(DateOnly tag, CancellationToken ct = default) =>
        Task.Run(() => PlanAsync(settingsService.Load(), tag, ct), ct);

    /// <summary>Wiederholt den letzten Lauf mit denselben Tagen.</summary>
    public Task<SyncRun?> RetryLastAsync(CancellationToken ct = default) =>
        LastRun is { } last
            ? RunAsync(last.Tage, SyncTrigger.Wiederholung, last.AlleNeuSenden, ct)
            : RunAsync([DateOnly.FromDateTime(DateTime.Now)], SyncTrigger.Wiederholung, false, ct);

    /// <summary>
    /// Fuehrt einen Lauf aus. Liefert <c>null</c>, wenn bereits ein Lauf aktiv ist.
    /// Wirft nicht: Fehler stehen im zurueckgegebenen <see cref="SyncRun"/>.
    /// </summary>
    public async Task<SyncRun?> RunAsync(
        IReadOnlyList<DateOnly> tage,
        SyncTrigger trigger,
        bool alleNeuSenden,
        CancellationToken ct = default
    )
    {
        if (!await _runLock.WaitAsync(0, ct))
            return null;

        var run = new SyncRun
        {
            StartedAt = DateTime.Now,
            Trigger = trigger,
            Tage = tage,
            AlleNeuSenden = alleNeuSenden,
        };
        try
        {
            IsRunning = true;
            RunStarted?.Invoke();

            var settings = settingsService.Load();
            var configError = CheckConfiguration(settings);
            if (configError is not null)
                Fail(run, configError);
            else
                await ExecuteAsync(settings, run, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            run.Status = SyncRunStatus.Abgebrochen;
            run.Fehler = "Der Sync wurde abgebrochen.";
        }
        catch (OperationCanceledException)
        {
            Fail(run, "Zeitüberschreitung beim Lesen oder Senden.");
        }
        catch (Exception ex)
            when (ex
                    is MySqlException
                        or SsmdbSchemaException
                        or InvalidOperationException
                        or HttpRequestException
                        or SyncServerException
                        or SqliteException
                        or IOException
            )
        {
            Fail(run, FehlerText.Describe(ex));
        }
        catch (Exception ex)
        {
            // Z.B. Mapping-Fehler aus Dapper oder eine defekte Zeile im SyncStore.
            Fail(run, $"Unerwarteter Fehler: {ex.Message}");
        }
        finally
        {
            try
            {
                run.FinishedAt = DateTime.Now;
                await SaveRunAsync(run);
                LastRun = run;
            }
            finally
            {
                IsRunning = false;
                _runLock.Release();
            }
        }

        RunCompleted?.Invoke(run);
        return run;
    }

    private async Task ExecuteAsync(AppSettings settings, SyncRun run, CancellationToken ct)
    {
        // Erst alle Tage abgleichen, damit der Fortschritt die Gesamtzahl kennt.
        var zuSenden = new List<SyncItem>();
        foreach (var tag in run.Tage)
        {
            // Lesen, Hashen und Abgleichen abseits des UI-Threads.
            var plan = await Task.Run(() => PlanAsync(settings, tag, ct), ct);
            run.Zurueckgestellt += plan.Count(SyncItemState.Zurueckgestellt);
            foreach (var item in plan.Items)
            {
                if (item.State is SyncItemState.Neu or SyncItemState.Geaendert)
                    zuSenden.Add(item);
                else if (item.State == SyncItemState.Unveraendert && run.AlleNeuSenden)
                    zuSenden.Add(item);
                else if (item.State == SyncItemState.Unveraendert)
                    run.Unveraendert++;
            }
        }

        var quelle = SourceKey(settings);
        run.Offen = zuSenden.Count;
        var gesendet = 0;
        Progress?.Invoke(0, zuSenden.Count);

        foreach (var batch in zuSenden.Chunk(BatchSize))
        {
            var payload = PayloadBuilder.BuildBatch(
                batch.Select(i => i.Scheibe),
                batch.SelectMany(i => i.Serien),
                batch.SelectMany(i => i.Treffer),
                settings
            );
            await ServerClient.PostAsync(settings, payload, ct);

            // Ab hier ist der Batch beim Server: sofort markieren, damit er nicht doppelt geht.
            var now = DateTime.Now;
            await store.MarkSyncedAsync(
                quelle,
                batch.Select(i => new SyncedEntry(i.ScheibenID, TagOf(i.Scheibe), i.Hash, now)),
                CancellationToken.None
            );

            foreach (var item in batch)
            {
                if (item.State == SyncItemState.Neu)
                    run.Neu++;
                else
                    run.Geaendert++;
                if (settings.SendSerien)
                    run.Serien += item.Serien.Count;
                if (settings.SendTreffer)
                    run.Treffer += PayloadBuilder.FilterTreffer(item.Treffer, settings).Count();
            }

            gesendet += batch.Length;
            run.Offen = zuSenden.Count - gesendet;
            Progress?.Invoke(gesendet, zuSenden.Count);
        }

        run.Status = SyncRunStatus.Erfolgreich;
    }

    private async Task<SyncPlan> PlanAsync(AppSettings settings, DateOnly tag, CancellationToken ct)
    {
        var data = await SsmdbReader.ReadDayAsync(settings, tag, ct);
        var serien = data.Serien.ToLookup(s => s.ScheibenID);
        var treffer = data.Treffer.ToLookup(t => t.ScheibenID);
        var synced = await store.GetSyncedAsync(
            SourceKey(settings),
            data.Scheiben.Select(s => s.ScheibenID),
            ct
        );
        var grenze = DateTime.Now - Ruhezeit;

        var items = data
            .Scheiben.Select(scheibe =>
            {
                var eigeneSerien = serien[scheibe.ScheibenID].ToList();
                var eigeneTreffer = treffer[scheibe.ScheibenID].ToList();
                var hash = ComputeHash(settings, scheibe, eigeneSerien, eigeneTreffer);
                synced.TryGetValue(scheibe.ScheibenID, out var entry);

                var letzteAenderung = eigeneTreffer
                    .Select(t => t.Zeitstempel)
                    .Append(scheibe.Zeitstempel)
                    .Max();
                var state =
                    letzteAenderung > grenze ? SyncItemState.Zurueckgestellt
                    : entry is null ? SyncItemState.Neu
                    : entry.Hash != hash ? SyncItemState.Geaendert
                    : SyncItemState.Unveraendert;

                return new SyncItem
                {
                    Scheibe = scheibe,
                    Serien = eigeneSerien,
                    Treffer = eigeneTreffer,
                    Hash = hash,
                    State = state,
                    LastSyncedAt = entry?.SyncedAt,
                };
            })
            .ToList();

        return new SyncPlan(tag, items, data.VersionLabel);
    }

    /// <summary>
    /// SHA-256 ueber genau das JSON, das fuer diese Scheibe gesendet wuerde. Aendern sich Daten
    /// oder Feldauswahl, aendert sich der Hash und die Scheibe wird erneut gesendet.
    /// </summary>
    private static string ComputeHash(
        AppSettings settings,
        Scheibe scheibe,
        IEnumerable<Serie> serien,
        IEnumerable<Treffer> treffer
    )
    {
        var payload = PayloadBuilder.BuildBatch([scheibe], serien, treffer, settings);
        var json = JsonSerializer.SerializeToUtf8Bytes(payload, ServerClient.JsonOptions);
        return Convert.ToHexString(SHA256.HashData(json));
    }

    private static DateOnly TagOf(Scheibe s) =>
        DateOnly.FromDateTime(s.Zeitstempel ?? s.Startzeit ?? DateTime.Now);

    private static void Fail(SyncRun run, string message)
    {
        run.Status = SyncRunStatus.Fehlgeschlagen;
        run.Fehler = message;
    }

    private async Task SaveRunAsync(SyncRun run)
    {
        try
        {
            run.Id = await store.AddRunAsync(run);
        }
        catch (Exception)
        {
            // Protokoll ist nur Anzeige; ein Fehler hier darf den Sync nicht kippen.
        }
    }
}
