using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ShotPost.Models;

namespace ShotPost.Services;

/// <summary>
/// Startet den automatischen Sync des heutigen Tages im eingestellten Intervall. Liegt der letzte
/// erfolgreiche automatische Lauf vor heute, werden die Tage ab diesem Lauf mitgenommen
/// (Nachzuegler vom Abend bzw. Tage, an denen ShotPost aus war; hoechstens 7 Tage zurueck).
/// </summary>
public sealed class SyncScheduler : IDisposable
{
    /// <summary>Verzoegerung des ersten Laufs nach dem Start.</summary>
    private static readonly TimeSpan StartDelay = TimeSpan.FromSeconds(10);

    /// <summary>So viele Tage vor heute holt die Automatik hoechstens nach.</summary>
    private const int MaxNachholTage = 7;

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
            try
            {
                await TickAsync();
            }
            catch (Exception)
            {
                // Ein einzelner Fehler darf die Automatik nicht beenden. _lastTick bleibt gesetzt,
                // der naechste Lauf folgt also erst nach dem Intervall. Die kurze Pause verhindert
                // einen Sofort-Loop, falls der Fehler schon vor dem Warten auftritt.
                await WaitAsync(StartDelay);
            }
        }
    }

    /// <summary>Wartet auf den naechsten Termin und fuehrt dann einen Lauf aus.</summary>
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
            return; // Geweckt (Einstellungen geaendert) oder gestoppt.

        _lastTick = DateTime.Now;
        await RunOnceAsync();
    }

    private async Task RunOnceAsync()
    {
        // Nicht eingerichtet: still auslassen statt alle paar Minuten einen Fehllauf zu protokollieren.
        if (SyncService.CheckConfiguration(_settingsService.Load()) is not null)
            return;

        NextRunAt = null;
        Changed?.Invoke();

        var startedAt = DateTime.Now;
        var heute = DateOnly.FromDateTime(startedAt);
        var tage = new List<DateOnly>();
        if (_lastSuccessfulDay is { } d && d < heute)
        {
            // Luecke seit dem letzten erfolgreichen Lauf nachholen (hoechstens MaxNachholTage).
            // Der Tag d selbst zaehlt mit, wegen der Nachzuegler nach dem letzten Lauf.
            var grenze = heute.AddDays(-MaxNachholTage);
            for (var t = d < grenze ? grenze : d; t < heute; t = t.AddDays(1))
                tage.Add(t);
        }
        tage.Add(heute);

        var run = await _syncService.RunAsync(
            tage,
            SyncTrigger.Automatisch,
            alleNeuSenden: false,
            _stop.Token
        );

        // Erst wenn der Lauf nach Ablauf der Ruhezeit seit Mitternacht gestartet ist, ist jede
        // Scheibe der Vortage aelter als die Ruhezeit und wurde nicht mehr nur zurueckgestellt.
        if (
            run?.Status == SyncRunStatus.Erfolgreich
            && startedAt >= heute.ToDateTime(TimeOnly.MinValue) + SyncService.Ruhezeit
        )
            _lastSuccessfulDay = heute;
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
            // Wie in RunOnceAsync: ein Lauf innerhalb der Ruhezeit nach Mitternacht zaehlt noch
            // fuer den Vortag, sonst gingen dessen zurueckgestellte Nachzuegler nach einem Neustart verloren.
            return run is null ? null : DateOnly.FromDateTime(run.StartedAt - SyncService.Ruhezeit);
        }
        catch (Exception)
        {
            // Z.B. kein Zugriff auf sync.db oder eine defekte Zeile darin.
            return null;
        }
    }
}
