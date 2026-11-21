using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using ShotPost.Models;

namespace ShotPost.Services;

/// <summary>
/// Startet den automatischen Sync des heutigen Tages im eingestellten Intervall. Beim ersten Lauf
/// nach Mitternacht wird zusaetzlich der Vortag mitgenommen (Nachzuegler vom Abend).
/// </summary>
public sealed class SyncScheduler : IDisposable
{
    /// <summary>Verzoegerung des ersten Laufs nach dem Start.</summary>
    private static readonly TimeSpan StartDelay = TimeSpan.FromSeconds(10);

    private readonly SettingsService _settingsService;
    private readonly SyncService _syncService;
    private readonly CancellationTokenSource _stop = new();
    private CancellationTokenSource _wake = new();
    private DateTime? _lastTick;
    private DateOnly? _lastSuccessfulDay;
    private bool _started;

    public SyncScheduler(SettingsService settingsService, SyncService syncService)
    {
        _settingsService = settingsService;
        _syncService = syncService;
        _settingsService.Saved += Reschedule;
    }

    /// <summary>Zeitpunkt des naechsten automatischen Laufs; <c>null</c> = Automatik aus.</summary>
    public DateTime? NextRunAt { get; private set; }

    public bool IsEnabled { get; private set; }

    public int IntervalMinutes { get; private set; }

    /// <summary>NextRunAt, IsEnabled oder IntervalMinutes haben sich geaendert.</summary>
    public event Action? Changed;

    public void Start()
    {
        if (_started)
            return;
        _started = true;
        _ = LoopAsync();
    }

    /// <summary>Einstellungen neu lesen und den naechsten Termin neu berechnen.</summary>
    public void Reschedule()
    {
        var old = _wake;
        _wake = new CancellationTokenSource();
        old.Cancel();
        old.Dispose();
    }

    public void Dispose()
    {
        _settingsService.Saved -= Reschedule;
        _stop.Cancel();
        _stop.Dispose();
        _wake.Dispose();
    }

    private async Task LoopAsync()
    {
        _lastSuccessfulDay = await LoadLastSuccessfulDayAsync();

        while (!_stop.IsCancellationRequested)
        {
            var settings = _settingsService.Load();
            IsEnabled = settings.AutoSyncEnabled;
            IntervalMinutes = Math.Max(1, settings.SyncIntervalMinutes);

            var now = DateTime.Now;
            DateTime? next = null;
            if (IsEnabled)
            {
                next = _lastTick is { } last
                    ? last.AddMinutes(IntervalMinutes)
                    : now.Add(StartDelay);
                if (next < now)
                    next = now;
            }

            NextRunAt = next;
            Changed?.Invoke();

            var delay = next is { } n ? n - now : Timeout.InfiniteTimeSpan;
            if (!await WaitAsync(delay))
                continue; // Geweckt (Einstellungen geaendert) oder gestoppt.

            _lastTick = DateTime.Now;

            // Nicht eingerichtet: still auslassen statt alle paar Minuten einen Fehllauf zu protokollieren.
            if (SyncService.CheckConfiguration(_settingsService.Load()) is not null)
                continue;

            NextRunAt = null;
            Changed?.Invoke();

            var heute = DateOnly.FromDateTime(DateTime.Now);
            var tage = new List<DateOnly>();
            if (_lastSuccessfulDay is { } d && d < heute)
                tage.Add(heute.AddDays(-1));
            tage.Add(heute);

            var run = await _syncService.RunAsync(
                tage,
                SyncTrigger.Automatisch,
                alleNeuSenden: false,
                _stop.Token
            );
            if (run?.Status == SyncRunStatus.Erfolgreich)
                _lastSuccessfulDay = heute;
        }
    }

    /// <summary>Wartet; <c>false</c>, wenn vorher geweckt oder gestoppt wurde.</summary>
    private async Task<bool> WaitAsync(TimeSpan delay)
    {
        if (_stop.IsCancellationRequested)
            return false;

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
            _stop.Token,
            _wake.Token
        );
        try
        {
            await Task.Delay(delay, linked.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private async Task<DateOnly?> LoadLastSuccessfulDayAsync()
    {
        try
        {
            var run = await _syncService.Store.GetLastSuccessfulRunAsync(SyncTrigger.Automatisch);
            return run is null ? null : DateOnly.FromDateTime(run.StartedAt);
        }
        catch (Exception ex) when (ex is SqliteException or IOException)
        {
            return null;
        }
    }
}
