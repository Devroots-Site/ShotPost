using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ShotPost.Models;

namespace ShotPost.Services;

/// <summary>
/// Starts the automatic sync of today at the configured interval. If the last successful
/// automatic run was before today, the days since that run are included as well
/// (late results from the evening or days on which ShotPost was off; at most 7 days back).
/// </summary>
public sealed class SyncScheduler : IDisposable
{
    /// <summary>Delay of the first run after startup.</summary>
    private static readonly TimeSpan StartDelay = TimeSpan.FromSeconds(10);

    /// <summary>The automatic sync catches up at most this many days before today.</summary>
    private const int MaxCatchUpDays = 7;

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

    /// <summary>Time of the next automatic run; <c>null</c> = automatic sync off.</summary>
    public DateTime? NextRunAt { get; private set; }

    public bool IsEnabled { get; private set; }

    public int IntervalMinutes { get; private set; }

    /// <summary>NextRunAt, IsEnabled or IntervalMinutes have changed.</summary>
    public event Action? Changed;

    public void Start()
    {
        if (_started)
            return;
        _started = true;
        _ = LoopAsync();
    }

    /// <summary>Re-reads the settings and recalculates the next run time.</summary>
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
            try
            {
                await TickAsync();
            }
            catch (Exception)
            {
                // A single error must not stop the automatic sync. _lastTick stays set, so the
                // next run only follows after the interval. The short pause prevents an
                // immediate loop in case the error occurs before the wait.
                await WaitAsync(StartDelay);
            }
        }
    }

    /// <summary>Waits for the next scheduled time and then executes a run.</summary>
    private async Task TickAsync()
    {
        var settings = _settingsService.Load();
        IsEnabled = settings.AutoSyncEnabled;
        IntervalMinutes = Math.Max(1, settings.SyncIntervalMinutes);

        var now = DateTime.Now;
        DateTime? next = null;
        if (IsEnabled)
        {
            next = _lastTick is { } last ? last.AddMinutes(IntervalMinutes) : now.Add(StartDelay);
            if (next < now)
                next = now;
        }

        NextRunAt = next;
        Changed?.Invoke();

        var delay = next is { } n ? n - now : Timeout.InfiniteTimeSpan;
        if (!await WaitAsync(delay))
            return; // Woken up (settings changed) or stopped.

        _lastTick = DateTime.Now;
        await RunOnceAsync();
    }

    private async Task RunOnceAsync()
    {
        // Not configured: skip silently instead of logging a failed run every few minutes.
        if (SyncService.CheckConfiguration(_settingsService.Load()) is not null)
            return;

        NextRunAt = null;
        Changed?.Invoke();

        var startedAt = DateTime.Now;
        var today = DateOnly.FromDateTime(startedAt);
        var days = new List<DateOnly>();
        if (_lastSuccessfulDay is { } d && d < today)
        {
            // Catch up on the gap since the last successful run (at most MaxCatchUpDays).
            // Day d itself is included because of late results after the last run.
            var cutoff = today.AddDays(-MaxCatchUpDays);
            for (var t = d < cutoff ? cutoff : d; t < today; t = t.AddDays(1))
                days.Add(t);
        }
        days.Add(today);

        var run = await _syncService.RunAsync(
            days,
            SyncTrigger.Automatic,
            resendAll: false,
            _stop.Token
        );

        // Only if the run started after the QuietPeriod (quiet period) has passed since midnight is
        // every Scheibe of the previous days older than the QuietPeriod and no longer just deferred.
        if (
            run?.Status == SyncRunStatus.Succeeded
            && startedAt >= today.ToDateTime(TimeOnly.MinValue) + SyncService.QuietPeriod
        )
            _lastSuccessfulDay = today;
    }

    /// <summary>Waits; <c>false</c> if woken up or stopped before.</summary>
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
            var run = await _syncService.Store.GetLastSuccessfulRunAsync(SyncTrigger.Automatic);
            // As in RunOnceAsync: a run within the QuietPeriod after midnight still counts for the
            // previous day, otherwise its deferred late results would be lost after a restart.
            return run is null
                ? null
                : DateOnly.FromDateTime(run.StartedAt - SyncService.QuietPeriod);
        }
        catch (Exception)
        {
            // E.g. no access to sync.db or a corrupt row in it.
            return null;
        }
    }
}
