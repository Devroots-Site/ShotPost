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

/// <summary>Result of comparing a day: every Scheibe with its sync state.</summary>
public sealed record SyncPlan(DateOnly Day, IReadOnlyList<SyncItem> Items, string VersionLabel)
{
    public int Count(SyncItemState state) => Items.Count(i => i.State == state);
}

/// <summary>Missing part of the setup, see <see cref="SyncService.FindConfigurationProblem"/>.</summary>
public enum ConfigurationProblem
{
    None,
    Database,
    Server,
    Data,
}

/// <summary>
/// Synchronizes Scheiben (with Serien and Treffer) to the server. Flow per day:
/// read -> hash per Scheibe -> compare with the local SyncStore -> send new/changed ones in batches
/// -> mark after each successful batch. See docs/development/architektur/sync.md.
/// </summary>
public sealed class SyncService(SettingsService settingsService, SyncStore store)
{
    /// <summary>Scheiben per POST.</summary>
    public const int BatchSize = 25;

    /// <summary>How long a Scheibe must stay unchanged before it is sent.</summary>
    public static readonly TimeSpan QuietPeriod = TimeSpan.FromSeconds(60);

    private readonly SemaphoreSlim _runLock = new(1, 1);

    public SyncStore Store => store;

    public bool IsRunning { get; private set; }

    /// <summary>Last completed run (also from an earlier session).</summary>
    public SyncRun? LastRun { get; private set; }

    public event Action? RunStarted;

    /// <summary>(sent, total) in Scheiben.</summary>
    public event Action<int, int>? Progress;

    public event Action<SyncRun>? RunCompleted;

    /// <summary>Loads the last run from the store. Errors here are not critical.</summary>
    public async Task InitializeAsync()
    {
        try
        {
            LastRun = (await store.GetRecentRunsAsync(1)).FirstOrDefault();
        }
        catch (Exception)
        {
            // Display only: without a readable store there simply is no last run.
            LastRun = null;
        }
    }

    /// <summary>Identifier of the Meyton database in the store, so switching databases mixes nothing up.</summary>
    public static string SourceKey(AppSettings s) =>
        $"{s.DbHost.Trim()}:{s.DbPort}/{s.DbName.Trim()}";

    /// <summary>
    /// Error message if the database or server is not configured or no table is selected for
    /// sending; otherwise <c>null</c>.
    /// </summary>
    public static string? CheckConfiguration(AppSettings s) =>
        FindConfigurationProblem(s) switch
        {
            ConfigurationProblem.Database => "Die Meyton-Datenbank ist nicht eingerichtet.",
            ConfigurationProblem.Server => "Es ist keine gültige Server-Adresse eingerichtet.",
            ConfigurationProblem.Data => "Es ist keine Tabelle zum Senden ausgewählt.",
            _ => null,
        };

    /// <summary>Which part of the setup is missing first (the UI opens the matching tab).</summary>
    public static ConfigurationProblem FindConfigurationProblem(AppSettings s)
    {
        if (
            string.IsNullOrWhiteSpace(s.DbHost)
            || string.IsNullOrWhiteSpace(s.DbUser)
            || string.IsNullOrWhiteSpace(s.DbName)
        )
            return ConfigurationProblem.Database;

        if (
            !Uri.TryCreate(s.ServerUrl.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        )
            return ConfigurationProblem.Server;

        if (!s.SendScheiben && !s.SendSerien && !s.SendTreffer)
            return ConfigurationProblem.Data;

        return ConfigurationProblem.None;
    }

    /// <summary>Compares a day without sending anything (preview in the „Tag nachsenden“ tab).</summary>
    public Task<SyncPlan> PlanAsync(DateOnly day, CancellationToken ct = default) =>
        Task.Run(() => PlanAsync(settingsService.Load(), day, ct), ct);

    /// <summary>Repeats the last run with the same days.</summary>
    public Task<SyncRun?> RetryLastAsync(CancellationToken ct = default) =>
        LastRun is { } last
            ? RunAsync(last.Days, SyncTrigger.Retry, last.ResendAll, ct)
            : RunAsync([DateOnly.FromDateTime(DateTime.Now)], SyncTrigger.Retry, false, ct);

    /// <summary>
    /// Executes a run. Returns <c>null</c> if a run is already active.
    /// Does not throw: errors are recorded in the returned <see cref="SyncRun"/>.
    /// </summary>
    public async Task<SyncRun?> RunAsync(
        IReadOnlyList<DateOnly> days,
        SyncTrigger trigger,
        bool resendAll,
        CancellationToken ct = default
    )
    {
        if (!await _runLock.WaitAsync(0, ct))
            return null;

        var run = new SyncRun
        {
            StartedAt = DateTime.Now,
            Trigger = trigger,
            Days = days,
            ResendAll = resendAll,
        };
        Exception? unexpected = null;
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
            run.Status = SyncRunStatus.Cancelled;
            run.Error = "Der Sync wurde abgebrochen.";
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
            Fail(run, ErrorText.Describe(ex));
        }
        catch (Exception ex)
        {
            // E.g. mapping errors from Dapper or a corrupt row in the SyncStore.
            Fail(run, $"Unerwarteter Fehler: {ex.Message}");
            unexpected = ex;
        }
        finally
        {
            try
            {
                run.FinishedAt = DateTime.Now;
                await SaveRunAsync(run);
                LastRun = run;
                LogRun(run, unexpected);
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
        // Compare all days first so the progress knows the total count.
        var toSend = new List<SyncItem>();
        foreach (var day in run.Days)
        {
            // Read, hash and compare off the UI thread.
            var plan = await Task.Run(() => PlanAsync(settings, day, ct), ct);
            run.DeferredCount += plan.Count(SyncItemState.Deferred);
            foreach (var item in plan.Items)
            {
                if (item.State is SyncItemState.New or SyncItemState.Changed)
                    toSend.Add(item);
                else if (item.State == SyncItemState.Unchanged && run.ResendAll)
                    toSend.Add(item);
                else if (item.State == SyncItemState.Unchanged)
                    run.UnchangedCount++;
            }
        }

        var source = SourceKey(settings);
        run.PendingCount = toSend.Count;
        var sent = 0;
        Progress?.Invoke(0, toSend.Count);
        if (toSend.Count == 0)
        {
            run.Status = SyncRunStatus.Succeeded;
            return;
        }

        var anchors = SourceAnchors.Sample(await SsmdbReader.ReadScheibenTimesAsync(settings, ct));

        foreach (var batch in toSend.Chunk(BatchSize))
        {
            var payload = PayloadBuilder.BuildBatch(
                batch.Select(i => i.Scheibe),
                batch.SelectMany(i => i.Serien),
                batch.SelectMany(i => i.Treffer),
                settings
            );
            // Not part of BuildBatch: the sample must not change the hash of a Scheibe.
            payload["Quelle"] = SourceAnchors.Build(
                anchors,
                toSend.Take(sent).Select(i => i.Scheibe)
            );
            await ServerClient.PostAsync(settings, payload, ct);

            // From here on the batch is on the server: mark it immediately so it is not sent twice.
            var now = DateTime.Now;
            await store.MarkSyncedAsync(
                source,
                batch.Select(i => new SyncedEntry(i.ScheibenID, DayOf(i.Scheibe), i.Hash, now)),
                CancellationToken.None
            );

            foreach (var item in batch)
            {
                if (item.State == SyncItemState.New)
                    run.NewCount++;
                else
                    run.ChangedCount++;
                if (settings.SendSerien)
                    run.SerienCount += item.Serien.Count;
                if (settings.SendTreffer)
                    run.TrefferCount += PayloadBuilder
                        .FilterTreffer(item.Treffer, settings)
                        .Count();
            }

            sent += batch.Length;
            run.PendingCount = toSend.Count - sent;
            Progress?.Invoke(sent, toSend.Count);
        }

        run.Status = SyncRunStatus.Succeeded;
    }

    private async Task<SyncPlan> PlanAsync(AppSettings settings, DateOnly day, CancellationToken ct)
    {
        var data = await SsmdbReader.ReadDayAsync(settings, day, ct);
        var serien = data.Serien.ToLookup(s => s.ScheibenID);
        var treffer = data.Treffer.ToLookup(t => t.ScheibenID);
        var synced = await store.GetSyncedAsync(
            SourceKey(settings),
            data.Scheiben.Select(s => s.ScheibenID),
            ct
        );
        var cutoff = DateTime.Now - QuietPeriod;

        var items = data
            .Scheiben.Select(scheibe =>
            {
                var scheibeSerien = serien[scheibe.ScheibenID].ToList();
                var scheibeTreffer = treffer[scheibe.ScheibenID].ToList();
                var hash = ComputeHash(settings, scheibe, scheibeSerien, scheibeTreffer);
                synced.TryGetValue(scheibe.ScheibenID, out var entry);

                var lastChange = scheibeTreffer
                    .Select(t => t.Zeitstempel)
                    .Append(scheibe.Zeitstempel)
                    .Max();
                var state =
                    lastChange > cutoff ? SyncItemState.Deferred
                    : entry is null ? SyncItemState.New
                    : entry.Hash != hash ? SyncItemState.Changed
                    : SyncItemState.Unchanged;

                return new SyncItem
                {
                    Scheibe = scheibe,
                    Serien = scheibeSerien,
                    Treffer = scheibeTreffer,
                    Hash = hash,
                    State = state,
                    LastSyncedAt = entry?.SyncedAt,
                };
            })
            .ToList();

        return new SyncPlan(day, items, data.VersionLabel);
    }

    /// <summary>
    /// SHA-256 over exactly the JSON that would be sent for this Scheibe. If the data or the field
    /// selection changes, the hash changes and the Scheibe is sent again.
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

    private static DateOnly DayOf(Scheibe s) =>
        DateOnly.FromDateTime(s.Zeitstempel ?? s.Startzeit ?? DateTime.Now);

    private static void Fail(SyncRun run, string message)
    {
        run.Status = SyncRunStatus.Failed;
        run.Error = message;
    }

    private async Task SaveRunAsync(SyncRun run)
    {
        try
        {
            run.Id = await store.AddRunAsync(run);
        }
        catch (Exception ex)
        {
            // The history is display only; an error here must not fail the sync.
            AppLog.Error(
                $"Sync-Lauf konnte nicht im Verlauf ({store.FilePath}) gespeichert werden.",
                ex
            );
        }
    }

    /// <summary>One line per run in the log file (see <see cref="AppLog"/>).</summary>
    private static void LogRun(SyncRun run, Exception? unexpected)
    {
        var text =
            $"Sync {run.TriggerText} · Tag {run.DaysText} · {run.StatusText} · {run.ResultText}"
            + $" · {run.Duration.TotalSeconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} s";
        if (run.Status == SyncRunStatus.Succeeded)
            AppLog.Info(text);
        else
            AppLog.Error($"{text} · {run.Error}", unexpected);
    }
}
