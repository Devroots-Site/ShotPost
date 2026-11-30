using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ShotPost.Data;
using ShotPost.Services;
using ShotPost.ViewModels;
using ShotPost.Views;

namespace ShotPost;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Frisch installiert: alte Einstellungen und Sync-Verlauf verwerfen (Update: behalten).
            InstallationService.ResetIfFreshInstall();

            var settingsService = new SettingsService();
            ThemeService.ApplyPrimaryColor(
                ThemeService.ParseOrDefault(settingsService.Load().PrimaryColor)
            );

            var syncService = new SyncService(settingsService, new SyncStore());
            var scheduler = new SyncScheduler(settingsService, syncService);
            desktop.ShutdownRequested += (_, _) => scheduler.Dispose();

            var mainViewModel = new MainViewModel(settingsService, syncService, scheduler);
            desktop.MainWindow = new MainWindow { DataContext = mainViewModel };
            _ = mainViewModel.InitializeAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
