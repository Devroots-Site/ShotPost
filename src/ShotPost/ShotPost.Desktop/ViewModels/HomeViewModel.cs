using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using ShotPost.Data;
using ShotPost.Models;
using ShotPost.Services;

namespace ShotPost.ViewModels;

/// <summary>Startseite: Uebersicht ueber den Sync (letzter Lauf, naechster Lauf, Verlauf).</summary>
public partial class HomeViewModel : ViewModelBase
{
    private const int HistoryCount = 10;
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    private readonly SettingsService _settingsService;
    private readonly SyncService _syncService;
    private readonly SyncScheduler _scheduler;
    private readonly Action _openSettings;
    private readonly DispatcherTimer _clock;

    public HomeViewModel()
        : this(new SettingsService(), () => { }) { }

    private HomeViewModel(SettingsService settingsService, Action openSettings)
        : this(settingsService, new SyncService(settingsService, new SyncStore()), openSettings) { }

    private HomeViewModel(
        SettingsService settingsService,
        SyncService syncService,
        Action openSettings
    )
        : this(
            settingsService,
            syncService,
            new SyncScheduler(settingsService, syncService),
            openSettings
        ) { }

    /// <param name="openSettings">Oeffnet die Einstellungen.</param>
    public HomeViewModel(
        SettingsService settingsService,
        SyncService syncService,
        SyncScheduler scheduler,
        Action openSettings
    )
    {
        _settingsService = settingsService;
        _syncService = syncService;
        _scheduler = scheduler;
        _openSettings = openSettings;

        _syncService.RunStarted += () => Dispatcher.UIThread.Post(OnRunStarted);
        _syncService.Progress += (done, total) =>
            Dispatcher.UIThread.Post(() => OnProgress(done, total));
        _syncService.RunCompleted += run => Dispatcher.UIThread.Post(() => _ = RefreshAsync());
        _scheduler.Changed += () => Dispatcher.UIThread.Post(UpdateNextRun);
        _settingsService.Saved += () => Dispatcher.UIThread.Post(UpdateConfiguration);

        _clock = new DispatcherTimer(
            TimeSpan.FromSeconds(1),
            DispatcherPriority.Background,
            (_, _) => UpdateNextRun()
        );

        UpdateConfiguration();
        UpdateNextRun();
    }

    // Einrichtung
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SyncNowCommand), nameof(RetryCommand))]
    public partial string ConfigurationError { get; set; } = "";

    public bool IsConfigured => ConfigurationError.Length == 0;

    // Laufender Sync
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SyncNowCommand), nameof(RetryCommand))]
    public partial bool IsRunning { get; set; }

    [ObservableProperty]
    public partial double ProgressValue { get; set; }

    [ObservableProperty]
    public partial double ProgressMaximum { get; set; } = 1;

    [ObservableProperty]
    public partial bool ProgressIsIndeterminate { get; set; } = true;

    [ObservableProperty]
    public partial string ProgressText { get; set; } = "";

    // Letzter Sync
    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HasLastRun),
        nameof(LastRunFailed),
        nameof(LastRunSucceeded),
        nameof(LastRunTimeText),
        nameof(LastRunDetails)
    )]
    [NotifyCanExecuteChangedFor(nameof(RetryCommand))]
    public partial SyncRun? LastRun { get; set; }

    public bool HasLastRun => LastRun is not null;

    public bool LastRunFailed => LastRun?.IstFehlgeschlagen == true;

    public bool LastRunSucceeded => LastRun is { IstFehlgeschlagen: false };

    public string LastRunTimeText =>
        LastRun is { } r ? FormatRelative(r.FinishedAt) : "Noch kein Sync";

    public string LastRunDetails =>
        LastRun is { } r
            ? $"{r.TriggerText} · Tag {r.TageText} · Dauer {r.Dauer.TotalSeconds.ToString("0.0", German)} s"
            : "Sobald der erste Sync gelaufen ist, steht hier das Ergebnis.";

    // Naechster Sync
    [ObservableProperty]
    public partial string NextRunText { get; set; } = "";

    [ObservableProperty]
    public partial string NextRunCountdown { get; set; } = "";

    [ObservableProperty]
    public partial string IntervalText { get; set; } = "";

    // Heute
    [ObservableProperty]
    public partial int TodaySyncedCount { get; set; }

    /// <summary>Die letzten Laeufe, neuester zuerst.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHistory), nameof(LastSuccessText))]
    public partial IReadOnlyList<SyncRun> History { get; set; } = [];

    public bool HasHistory => History.Count > 0;

    /// <summary>Bei einem Fehler: seit wann nichts mehr angekommen ist.</summary>
    public string LastSuccessText =>
        History.FirstOrDefault(r => !r.IstFehlgeschlagen) is { } ok
            ? $"Zuletzt erfolgreich: {FormatRelative(ok.FinishedAt)}"
            : $"In den letzten {HistoryCount} Läufen nicht erfolgreich.";

    partial void OnConfigurationErrorChanged(string value)
    {
        OnPropertyChanged(nameof(IsConfigured));
        UpdateNextRun();
    }

    /// <summary>Wird beim Oeffnen der Seite und nach jedem Lauf aufgerufen.</summary>
    public async Task RefreshAsync()
    {
        _clock.Start();
        UpdateConfiguration();
        IsRunning = _syncService.IsRunning;
        LastRun = _syncService.LastRun;
        UpdateNextRun();

        try
        {
            History = await _syncService.Store.GetRecentRunsAsync(HistoryCount);
            TodaySyncedCount = await _syncService.Store.CountSyncedAsync(
                SyncService.SourceKey(_settingsService.Load()),
                DateOnly.FromDateTime(DateTime.Now)
            );
        }
        catch (Exception ex) when (ex is SqliteException or IOException)
        {
            History = [];
            TodaySyncedCount = 0;
        }
    }

    /// <summary>Sendet die heutigen neuen/geaenderten Scheiben sofort.</summary>
    [RelayCommand(CanExecute = nameof(CanStartSync))]
    private async Task SyncNowAsync() =>
        await _syncService.RunAsync(
            [DateOnly.FromDateTime(DateTime.Now)],
            SyncTrigger.Manuell,
            alleNeuSenden: false
        );

    /// <summary>Wiederholt den fehlgeschlagenen Lauf mit denselben Tagen.</summary>
    [RelayCommand(CanExecute = nameof(CanRetry))]
    private async Task RetryAsync() => await _syncService.RetryLastAsync();

    [RelayCommand]
    private void OpenSettings() => _openSettings();

    // Nicht eingerichtet: ein Klick wuerde nur einen Fehllauf protokollieren.
    private bool CanStartSync() => !IsRunning && IsConfigured;

    private bool CanRetry() => !IsRunning && IsConfigured && LastRunFailed;

    private void OnRunStarted()
    {
        IsRunning = true;
        ProgressIsIndeterminate = true;
        ProgressText = "Daten werden gelesen…";
    }

    private void OnProgress(int done, int total)
    {
        ProgressIsIndeterminate = false;
        ProgressMaximum = Math.Max(1, total);
        ProgressValue = done;
        ProgressText =
            total == 0 ? "Nichts Neues zu senden." : $"{done} von {total} Scheiben gesendet";
    }

    private void UpdateConfiguration() =>
        ConfigurationError = SyncService.CheckConfiguration(_settingsService.Load()) ?? "";

    private void UpdateNextRun()
    {
        // Der Scheduler laesst Termine ohne Einrichtung still aus: keinen Countdown zeigen.
        if (!IsConfigured)
        {
            IntervalText = "Startet, sobald der Sync eingerichtet ist.";
            NextRunText = "–";
            NextRunCountdown = "";
            return;
        }

        IntervalText = _scheduler.IsEnabled
            ? $"Automatisch alle {_scheduler.IntervalMinutes} Min. – solange ShotPost geöffnet ist."
            : "Automatischer Sync ist ausgeschaltet.";

        if (_syncService.IsRunning)
        {
            NextRunText = "Läuft gerade";
            NextRunCountdown = "";
        }
        else if (_scheduler.NextRunAt is { } next)
        {
            NextRunText = next.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            var left = next - DateTime.Now;
            NextRunCountdown =
                left <= TimeSpan.Zero
                    ? "gleich"
                    : $"in {(int)left.TotalMinutes:00}:{left.Seconds:00}";
        }
        else
        {
            NextRunText = "–";
            NextRunCountdown = "";
        }
    }

    private static string FormatRelative(DateTime time)
    {
        var day =
            time.Date == DateTime.Today ? "Heute"
            : time.Date == DateTime.Today.AddDays(-1) ? "Gestern"
            : time.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        return $"{day}, {time.ToString("HH:mm:ss", CultureInfo.InvariantCulture)}";
    }
}
