using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShotPost.Data;
using ShotPost.Services;

namespace ShotPost.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly HomeViewModel _home;
    private readonly SyncViewModel _sync;
    private readonly DatabaseViewModel _database;
    private readonly SettingsViewModel _settings;
    private readonly SyncService _syncService;
    private readonly SyncScheduler _scheduler;
    private readonly SettingsService _settingsService;

    public MainViewModel()
        : this(new SettingsService()) { }

    private MainViewModel(SettingsService settingsService)
        : this(settingsService, new SyncService(settingsService, new SyncStore())) { }

    private MainViewModel(SettingsService settingsService, SyncService syncService)
        : this(settingsService, syncService, new SyncScheduler(settingsService, syncService)) { }

    public MainViewModel(
        SettingsService settingsService,
        SyncService syncService,
        SyncScheduler scheduler
    )
    {
        _syncService = syncService;
        _scheduler = scheduler;
        _settings = new SettingsViewModel(settingsService);
        _database = new DatabaseViewModel(settingsService, ShowDatabaseSettings);
        _settingsService = settingsService;
        _home = new HomeViewModel(settingsService, syncService, scheduler, ShowSetupSettings);
        _sync = new SyncViewModel(settingsService, syncService, ShowSetupSettings);
    }

    /// <summary>
    /// The view model currently shown in the main window.
    /// The ViewLocator resolves the matching view (e.g. LoadingViewModel -> LoadingView).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(IsNavigationVisible),
        nameof(IsHomeActive),
        nameof(IsSyncActive),
        nameof(IsDatabaseActive),
        nameof(IsSettingsActive)
    )]
    public partial ViewModelBase CurrentView { get; set; } = new LoadingViewModel();

    /// <summary>The navigation stays hidden while the loading screen is shown.</summary>
    public bool IsNavigationVisible => CurrentView is not LoadingViewModel;

    public bool IsHomeActive => CurrentView is HomeViewModel;

    public bool IsSyncActive => CurrentView is SyncViewModel;

    public bool IsDatabaseActive => CurrentView is DatabaseViewModel;

    public bool IsSettingsActive => CurrentView is SettingsViewModel;

    partial void OnCurrentViewChanged(ViewModelBase oldValue, ViewModelBase newValue)
    {
        // The color preview only applies while the settings are open; inputs are kept.
        if (ReferenceEquals(oldValue, _settings) && !ReferenceEquals(newValue, _settings))
            _settings.Leave();
        if (ReferenceEquals(newValue, _settings) && !ReferenceEquals(oldValue, _settings))
            _settings.Enter();

        // The sync page only reloads its preview after other runs while it is visible.
        if (ReferenceEquals(oldValue, _sync) && !ReferenceEquals(newValue, _sync))
            _sync.Deactivate();
    }

    /// <summary>Briefly shows the loading screen, starts the automatic sync and switches to the home page.</summary>
    public async Task InitializeAsync()
    {
        await Task.WhenAll(Task.Delay(TimeSpan.FromSeconds(1.2)), _syncService.InitializeAsync());
        _scheduler.Start();
        ShowHome();
    }

    [RelayCommand]
    private void ShowHome()
    {
        CurrentView = _home;
        _ = _home.RefreshAsync();
    }

    /// <summary>Opens the "Tag nachsenden" page and loads the preview.</summary>
    [RelayCommand]
    private void ShowSync()
    {
        CurrentView = _sync;
        _ = _sync.ActivateAsync();
    }

    /// <summary>Opens the database view and loads the current state.</summary>
    [RelayCommand]
    private void ShowDatabase()
    {
        CurrentView = _database;
        _ = _database.LoadAsync();
    }

    [RelayCommand]
    private void ShowSettings() => CurrentView = _settings;

    private void ShowDatabaseSettings()
    {
        _settings.SelectedTabIndex = SettingsViewModel.DatabaseTabIndex;
        CurrentView = _settings;
    }

    /// <summary>"Zu den Einstellungen" when setup is incomplete: open the tab with the gap directly.</summary>
    private void ShowSetupSettings()
    {
        var tab = SyncService.FindConfigurationProblem(_settingsService.Load()) switch
        {
            ConfigurationProblem.Datenbank => SettingsViewModel.DatabaseTabIndex,
            ConfigurationProblem.Server => SettingsViewModel.ServerTabIndex,
            ConfigurationProblem.Daten => SettingsViewModel.DataTabIndex,
            _ => (int?)null,
        };
        if (tab is { } index)
            _settings.SelectedTabIndex = index;
        CurrentView = _settings;
    }
}
