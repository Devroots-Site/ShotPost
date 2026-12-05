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

/// <summary>"Tag nachsenden" page: view and send any day.</summary>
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

    /// <param name="openSettings">Opens the settings.</param>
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

                // Run from the scheduler or the home page: refresh the preview while the page is
                // open. Own runs reload by themselves in SyncDayAsync.
                if (_isVisible && !_ownRun)
                    _ = LoadPreviewAsync();
            });
    }

    [ObservableProperty]
    public partial DateTime? SelectedDate { get; set; } = DateTime.Today;

    /// <summary>Also resend Scheiben that were already sent and are unchanged.</summary>
    [ObservableProperty]
    public partial bool ResendAll { get; set; }

    /// <summary>Scheiben of the selected day with their sync state.</summary>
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

    /// <summary>Only show the "Zu den Einstellungen" button when the settings help.</summary>
    [ObservableProperty]
    public partial bool ShowSettingsHint { get; set; }

    public bool HasItems => Items.Count > 0;

    public bool HasMessage => Message.Length > 0;

    public bool ShowEmpty => !HasItems && !IsLoading && !(HasMessage && MessageIsError);

    private DateOnly SelectedDay => DateOnly.FromDateTime(SelectedDate ?? DateTime.Today);

    partial void OnSelectedDateChanged(DateTime? value)
    {
        // Cleared field: show today again instead of silently working with today. The assignment
        // triggers this handler again, which then loads the preview.
        if (value is null)
        {
            SelectedDate = DateTime.Today;
            return;
        }

        if (_activated)
            _ = LoadPreviewAsync();
    }

    /// <summary>When the page is opened: load the preview for the selected day.</summary>
    public Task ActivateAsync()
    {
        _activated = true;
        _isVisible = true;
        IsRunning = _syncService.IsRunning;
        return LoadPreviewAsync();
    }

    /// <summary>When leaving the page (called by MainViewModel).</summary>
    public void Deactivate() => _isVisible = false;

    /// <summary>Reads the day and compares it with the sync store without sending.</summary>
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
            // An old preview that is still running no longer resets IsLoading (_previewCts is new).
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
                $"{plan.Items.Count} Scheiben · {plan.Count(SyncItemState.New)} neu · "
                + $"{plan.Count(SyncItemState.Changed)} geändert · "
                + $"{plan.Count(SyncItemState.Unchanged)} bereits gesendet · "
                + $"{plan.Count(SyncItemState.Deferred)} zurückgestellt";
            if (MessageIsError)
                SetMessage("", isError: false);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Superseded by a newer preview.
        }
        catch (OperationCanceledException)
        {
            AppLog.Warn("Tag nachsenden: Zeitüberschreitung beim Laden der Vorschau.");
            ShowPreviewError("Zeitüberschreitung beim Laden der Daten.");
        }
        catch (Exception ex) when (ex is MySqlException or SsmdbSchemaException)
        {
            // Usually wrong DB credentials: the settings help.
            AppLog.Error("Tag nachsenden: Vorschau konnte nicht geladen werden.", ex);
            ShowPreviewError($"Laden fehlgeschlagen. {ErrorText.Describe(ex)}", settingsHint: true);
        }
        catch (Exception ex)
            when (ex is InvalidOperationException or SqliteException or IOException)
        {
            AppLog.Error("Tag nachsenden: Vorschau konnte nicht geladen werden.", ex);
            ShowPreviewError($"Laden fehlgeschlagen: {ex.Message}");
        }
        finally
        {
            if (_previewCts == cts)
                IsLoading = false;
        }
    }

    /// <summary>Sends the selected day (new and changed, optionally all Scheiben).</summary>
    [RelayCommand(CanExecute = nameof(CanSync))]
    private async Task SyncDayAsync()
    {
        SetMessage("", isError: false);
        SyncRun? run;
        _ownRun = true;
        try
        {
            run = await _syncService.RunAsync([SelectedDay], SyncTrigger.Manual, ResendAll);
        }
        finally
        {
            // RunCompleted is posted to the UI thread and only reads _ownRun afterwards.
            Dispatcher.UIThread.Post(() => _ownRun = false);
        }

        if (run is null)
        {
            SetMessage("Es läuft bereits ein Sync. Bitte kurz warten.", isError: true);
            return;
        }

        // Don't accidentally send everything again next time.
        ResendAll = false;

        SetMessage(
            run.IsFailed
                ? $"Sync fehlgeschlagen: {run.Error} ({run.ResultText})"
                : $"Sync erfolgreich: {run.ResultText}.",
            run.IsFailed,
            settingsHint: run.IsFailed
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
