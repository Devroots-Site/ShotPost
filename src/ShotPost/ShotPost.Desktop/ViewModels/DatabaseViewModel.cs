using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MySqlConnector;
using ShotPost.Data;
using ShotPost.Services;

namespace ShotPost.ViewModels;

/// <param name="Size">Rows per page; <c>null</c> = all.</param>
/// <param name="Label">Display text.</param>
public sealed record PageSizeOption(int? Size, string Label);

/// <summary>
/// Shows the entries of the Meyton database configured in the settings.
/// Read-only – for looking things up, not a query tool.
/// </summary>
public partial class DatabaseViewModel : ViewModelBase
{
    private readonly SettingsService _settingsService;
    private readonly Action _openSettings;
    private CancellationTokenSource? _loadCts;
    private bool _activated;

    public DatabaseViewModel()
        : this(new SettingsService(), () => { }) { }

    /// <param name="settingsService">Source of the stored credentials.</param>
    /// <param name="openSettings">Opens the settings on the "Datenbank" tab.</param>
    public DatabaseViewModel(SettingsService settingsService, Action openSettings)
    {
        _settingsService = settingsService;
        _openSettings = openSettings;
        SelectedTable = Tables[0];
        SelectedPageSize = PageSizeOptions[0];
    }

    public IReadOnlyList<string> Tables { get; } =
    [SsmdbSchema.ScheibenTableName, SsmdbSchema.SerienTableName, SsmdbSchema.TrefferTableName];

    public IReadOnlyList<PageSizeOption> PageSizeOptions { get; } =
    [new(100, "100"), new(1000, "1000"), new(null, "Alle")];

    [ObservableProperty]
    public partial string SelectedTable { get; set; }

    [ObservableProperty]
    public partial PageSizeOption SelectedPageSize { get; set; }

    /// <summary>Rows of the current page (List&lt;Scheibe|Serie|Treffer&gt;).</summary>
    [ObservableProperty]
    public partial IEnumerable? Rows { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSetupPrompt), nameof(ShowData))]
    public partial bool IsConfigured { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError), nameof(ShowSetupPrompt), nameof(ShowData))]
    public partial string ErrorMessage { get; set; } = "";

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial string ConnectionText { get; set; } = "";

    [ObservableProperty]
    public partial string PageText { get; set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
    public partial int PageIndex { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(NextPageCommand))]
    public partial long TotalCount { get; set; }

    public bool HasError => ErrorMessage.Length > 0;

    /// <summary>No credentials or connection failed: hint with a button to the settings.</summary>
    public bool ShowSetupPrompt => !IsConfigured || HasError;

    public bool ShowData => !ShowSetupPrompt;

    private int TotalPages =>
        SelectedPageSize.Size is { } size ? (int)Math.Max(1, (TotalCount + size - 1) / size) : 1;

    /// <summary>Reloads the current page from the database.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task RefreshAsync() => LoadAsync();

    [RelayCommand(CanExecute = nameof(CanGoToPreviousPage))]
    private Task PreviousPageAsync()
    {
        PageIndex--;
        return LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(CanGoToNextPage))]
    private Task NextPageAsync()
    {
        PageIndex++;
        return LoadAsync();
    }

    [RelayCommand]
    private void OpenSettings() => _openSettings();

    private bool CanGoToPreviousPage() => PageIndex > 0;

    private bool CanGoToNextPage() => PageIndex < TotalPages - 1;

    partial void OnSelectedTableChanged(string value) => ReloadFromFirstPage();

    partial void OnSelectedPageSizeChanged(PageSizeOption value) => ReloadFromFirstPage();

    private void ReloadFromFirstPage()
    {
        if (!_activated)
            return;

        PageIndex = 0;
        _ = LoadAsync();
    }

    /// <summary>Reads the stored credentials and loads the current page. Cancels a running load.</summary>
    public async Task LoadAsync()
    {
        _activated = true;
        _loadCts?.Cancel();
        var cts = _loadCts = new CancellationTokenSource();

        var settings = _settingsService.Load();
        IsConfigured =
            !string.IsNullOrWhiteSpace(settings.DbHost)
            && !string.IsNullOrWhiteSpace(settings.DbUser)
            && !string.IsNullOrWhiteSpace(settings.DbName);
        if (!IsConfigured)
        {
            // An old load that is still running no longer resets IsLoading (_loadCts is new).
            IsLoading = false;
            ErrorMessage = "";
            Rows = null;
            ConnectionText = "";
            return;
        }

        IsLoading = true;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cts.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));

            var size = SelectedPageSize.Size;
            var page = await SsmdbReader.ReadPageAsync(
                settings,
                SelectedTable,
                size,
                (long)PageIndex * (size ?? 0),
                timeout.Token
            );

            // The table has shrunk since the last load: jump to the last existing page.
            if (size is { } s && page.Rows.Count == 0 && page.TotalCount > 0 && PageIndex > 0)
            {
                PageIndex = (int)((page.TotalCount - 1) / s);
                page = await SsmdbReader.ReadPageAsync(
                    settings,
                    SelectedTable,
                    size,
                    (long)PageIndex * s,
                    timeout.Token
                );
            }

            if (cts.IsCancellationRequested)
                return;

            ErrorMessage = "";
            TotalCount = page.TotalCount;
            Rows = page.Rows;
            ConnectionText =
                $"{settings.DbName.Trim()} @ {settings.DbHost.Trim()}:{settings.DbPort} · SSMDB2 {page.VersionLabel} · Stand {DateTime.Now:HH:mm:ss}";
            PageText =
                $"Seite {PageIndex + 1} von {TotalPages} · {TotalCount} {(TotalCount == 1 ? "Eintrag" : "Einträge")}";
            NextPageCommand.NotifyCanExecuteChanged();
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Superseded by a newer load.
        }
        catch (OperationCanceledException)
        {
            AppLog.Warn("Meyton-Daten: Zeitüberschreitung beim Laden.");
            ShowError("Zeitüberschreitung beim Laden der Daten.");
        }
        catch (Exception ex)
            when (ex
                    is MySqlException
                        or SsmdbSchemaException
                        or InvalidOperationException
                        or System.Data.DataException
            )
        {
            AppLog.Error("Meyton-Daten: Laden fehlgeschlagen.", ex);
            ShowError($"Verbindung fehlgeschlagen. {ErrorText.Describe(ex)}");
        }
        finally
        {
            if (_loadCts == cts)
                IsLoading = false;
        }
    }

    private void ShowError(string message)
    {
        Rows = null;
        ConnectionText = "";
        ErrorMessage = message;
    }
}
