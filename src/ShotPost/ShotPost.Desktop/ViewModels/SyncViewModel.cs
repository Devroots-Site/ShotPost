using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using ShotPost.Data;
using ShotPost.Models;
using ShotPost.Services;

namespace ShotPost.ViewModels;

/// <summary>Seite „Tag nachsenden“: einen beliebigen Tag ansehen und senden.</summary>
public partial class SyncViewModel : ViewModelBase
{
    private readonly SettingsService _settingsService;
    private readonly SyncService _syncService;
    private readonly Action _openSettings;
    private CancellationTokenSource? _previewCts;
    private bool _activated;
    private bool _isVisible;
    private bool _ownRun;

    public SyncViewModel()
        : this(new SettingsService(), () => { }) { }

    private SyncViewModel(SettingsService settingsService, Action openSettings)
        : this(settingsService, new SyncService(settingsService, new SyncStore()), openSettings) { }

    /// <param name="openSettings">Oeffnet die Einstellungen.</param>
    public SyncViewModel(
        SettingsService settingsService,
        SyncService syncService,
        Action openSettings
    )
    {
        _settingsService = settingsService;
        _syncService = syncService;
        _openSettings = openSettings;

        _syncService.RunStarted += () => Dispatcher.UIThread.Post(() => IsRunning = true);
        _syncService.Progress += (done, total) =>
            Dispatcher.UIThread.Post(() =>
            {
                ProgressIsIndeterminate = false;
                ProgressMaximum = Math.Max(1, total);
                ProgressValue = done;
            });
        _syncService.RunCompleted += completed =>
            Dispatcher.UIThread.Post(() =>
            {
                IsRunning = false;
                ProgressIsIndeterminate = true;

                // Lauf vom Scheduler oder von der Startseite: Vorschau aktualisieren, solange die
                // Seite offen ist. Eigene Laeufe laden in SyncDayAsync selbst neu.
                if (_isVisible && !_ownRun)
                    _ = LoadPreviewAsync();
            });
    }

    [ObservableProperty]
    public partial DateTime? SelectedDate { get; set; } = DateTime.Today;

    /// <summary>Auch bereits gesendete, unveraenderte Scheiben erneut senden.</summary>
    [ObservableProperty]
    public partial bool AlleNeuSenden { get; set; }

    /// <summary>Scheiben des gewaehlten Tages mit ihrem Sync-Zustand.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasItems), nameof(ShowEmpty))]
    public partial IReadOnlyList<SyncItem> Items { get; set; } = [];

    [ObservableProperty]
    public partial string PlanSummary { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowEmpty))]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SyncDayCommand), nameof(LoadPreviewCommand))]
    public partial bool IsRunning { get; set; }

    [ObservableProperty]
    public partial double ProgressValue { get; set; }

    [ObservableProperty]
    public partial double ProgressMaximum { get; set; } = 1;

    [ObservableProperty]
    public partial bool ProgressIsIndeterminate { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMessage), nameof(ShowEmpty))]
    public partial string Message { get; set; } = "";

    [ObservableProperty]
    public partial bool MessageIsError { get; set; }

    /// <summary>Button „Zu den Einstellungen“ nur zeigen, wenn die Einstellungen helfen.</summary>
    [ObservableProperty]
    public partial bool ShowSettingsHint { get; set; }

    public bool HasItems => Items.Count > 0;

    public bool HasMessage => Message.Length > 0;

    public bool ShowEmpty => !HasItems && !IsLoading && !(HasMessage && MessageIsError);

    private DateOnly SelectedDay => DateOnly.FromDateTime(SelectedDate ?? DateTime.Today);

    partial void OnSelectedDateChanged(DateTime? value)
    {
        // Geleertes Feld: wieder heute anzeigen statt still mit heute zu arbeiten. Die Zuweisung
        // loest diesen Handler erneut aus und laedt dann die Vorschau.
        if (value is null)
        {
            SelectedDate = DateTime.Today;
            return;
        }

        if (_activated)
            _ = LoadPreviewAsync();
    }

    /// <summary>Beim Oeffnen der Seite: Vorschau fuer den gewaehlten Tag laden.</summary>
    public Task ActivateAsync()
    {
        _activated = true;
        _isVisible = true;
        IsRunning = _syncService.IsRunning;
        return LoadPreviewAsync();
    }

    /// <summary>Beim Verlassen der Seite (aufgerufen von MainViewModel).</summary>
    public void Deactivate() => _isVisible = false;

    /// <summary>Liest den Tag und gleicht ihn mit dem Sync-Store ab, ohne zu senden.</summary>
    [RelayCommand(CanExecute = nameof(CanLoadPreview))]
    private async Task LoadPreviewAsync()
    {
        _previewCts?.Cancel();
        var cts = _previewCts = new CancellationTokenSource();

        var error = SyncService.CheckConfiguration(_settingsService.Load());
        if (error is not null)
        {
            Items = [];
            PlanSummary = "";
            // Eine noch laufende alte Vorschau setzt IsLoading nicht mehr zurueck (_previewCts ist neu).
            IsLoading = false;
            SetMessage(error, isError: true, settingsHint: true);
            return;
        }

        IsLoading = true;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cts.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            var plan = await _syncService.PlanAsync(SelectedDay, timeout.Token);
            if (cts.IsCancellationRequested)
                return;

            Items = plan.Items;
            PlanSummary =
                $"{plan.Items.Count} Scheiben · {plan.Count(SyncItemState.Neu)} neu · "
                + $"{plan.Count(SyncItemState.Geaendert)} geändert · "
                + $"{plan.Count(SyncItemState.Unveraendert)} bereits gesendet · "
                + $"{plan.Count(SyncItemState.Zurueckgestellt)} zurückgestellt";
            if (MessageIsError)
                SetMessage("", isError: false);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Von einer neueren Vorschau abgeloest.
        }
        catch (OperationCanceledException)
        {
            ShowPreviewError("Zeitüberschreitung beim Laden der Daten.");
        }
        catch (Exception ex) when (ex is MySqlException or SsmdbSchemaException)
        {
            // Meist falscher DB-Zugang: die Einstellungen helfen.
            ShowPreviewError(
                $"Laden fehlgeschlagen. {FehlerText.Describe(ex)}",
                settingsHint: true
            );
        }
        catch (Exception ex)
            when (ex is InvalidOperationException or SqliteException or IOException)
        {
            ShowPreviewError($"Laden fehlgeschlagen: {ex.Message}");
        }
        finally
        {
            if (_previewCts == cts)
                IsLoading = false;
        }
    }

    /// <summary>Sendet den gewaehlten Tag (neue und geaenderte, optional alle Scheiben).</summary>
    [RelayCommand(CanExecute = nameof(CanSync))]
    private async Task SyncDayAsync()
    {
        SetMessage("", isError: false);
        SyncRun? run;
        _ownRun = true;
        try
        {
            run = await _syncService.RunAsync([SelectedDay], SyncTrigger.Manuell, AlleNeuSenden);
        }
        finally
        {
            // RunCompleted wird per Post auf den UI-Thread gereicht und liest _ownRun erst danach.
            Dispatcher.UIThread.Post(() => _ownRun = false);
        }

        if (run is null)
        {
            SetMessage("Es läuft bereits ein Sync. Bitte kurz warten.", isError: true);
            return;
        }

        // Nicht versehentlich beim naechsten Mal wieder alles senden.
        AlleNeuSenden = false;

        SetMessage(
            run.IstFehlgeschlagen
                ? $"Sync fehlgeschlagen: {run.Fehler} ({run.ErgebnisText})"
                : $"Sync erfolgreich: {run.ErgebnisText}.",
            run.IstFehlgeschlagen,
            settingsHint: run.IstFehlgeschlagen
                && SyncService.CheckConfiguration(_settingsService.Load()) is not null
        );
        await LoadPreviewAsync();
    }

    [RelayCommand]
    private void OpenSettings() => _openSettings();

    private bool CanLoadPreview() => !IsRunning;

    private bool CanSync() => !IsRunning;

    private void ShowPreviewError(string message, bool settingsHint = false)
    {
        Items = [];
        PlanSummary = "";
        SetMessage(message, isError: true, settingsHint);
    }

    private void SetMessage(string message, bool isError, bool settingsHint = false)
    {
        MessageIsError = isError;
        ShowSettingsHint = settingsHint;
        Message = message;
    }
}
