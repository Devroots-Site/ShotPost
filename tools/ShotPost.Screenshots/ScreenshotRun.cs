using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using ShotPost.Data;
using ShotPost.Models;
using ShotPost.Services;
using ShotPost.TestKit;
using ShotPost.ViewModels;
using ShotPost.Views;

namespace ShotPost.Screenshots;

/// <summary>
/// Plays through the app like a user and saves a screenshot after each step. Settings, sync store
/// and log live in a temporary folder; the real user data is never touched.
/// </summary>
public sealed class ScreenshotRun(string outputFolder)
{
    private const int Width = 1100;
    private const int Height = 720;

    /// <summary>Below 760 px the navigation moves to the top (MainWindow.CompactBreakpoint).</summary>
    private const int CompactWidth = 700;

    /// <summary>Test database used for the pictures (port 3309, see docker-compose.yml).</summary>
    private const int DbVersion = 9;

    private const string ExampleLogDirectory = @"C:\Users\verein\AppData\Roaming\ShotPost\logs";

    private readonly DateOnly _today = DateOnly.FromDateTime(DateTime.Now);
    private readonly List<string> _saved = [];

    public async Task RunAsync()
    {
        Directory.CreateDirectory(outputFolder);
        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;

        var work = Path.Combine(Path.GetTempPath(), "shotpost-screenshots");
        if (Directory.Exists(work))
            Directory.Delete(work, recursive: true);
        Directory.CreateDirectory(work);
        AppLog.Directory = Path.Combine(work, "logs");

        using var server = new FakeServer();
        var settingsService = new SettingsService(Path.Combine(work, "settings.json"));
        var settings = new AppSettings
        {
            DbHost = "localhost",
            DbPort = TestDb.Port(DbVersion),
            DbUser = "shotpost",
            DbPassword = "shotpost",
            DbName = TestDb.Name(DbVersion),
            ServerUrl = server.Url,
        };
        settingsService.Save(settings);

        // Fixed starting point: only the Scheiben created here (TestKit IDs >= 1000).
        var generator = new TestDataGenerator(settings);
        await generator.ClearAsync();
        var firstIds = await generator.GenerateAsync(6, _today, 20, false, false);

        var sync = new SyncService(settingsService, new SyncStore(Path.Combine(work, "sync.db")));
        var scheduler = new SyncScheduler(settingsService, sync);
        var main = new MainViewModel(settingsService, sync, scheduler);
        var window = new MainWindow
        {
            DataContext = main,
            Width = Width,
            Height = Height,
        };
        window.Show();

        // Start screen (shown before the first page)
        await CaptureAsync(window, "loading");

        // History: two automatic runs, a failed one (server reports an error), a retry.
        await sync.RunAsync([_today], SyncTrigger.Automatic, resendAll: false);
        await sync.RunAsync([_today], SyncTrigger.Automatic, resendAll: false);
        await generator.GenerateAsync(2, _today, 20, false, false);
        server.StatusCode = 503;
        await sync.RunAsync([_today], SyncTrigger.Automatic, resendAll: false);

        scheduler.Start();
        await WaitUntilAsync(() => scheduler.NextRunAt is not null, "nächster Sync");
        main.ShowHomeCommand.Execute(null);
        await CaptureAsync(window, "home-error");

        server.StatusCode = 200;
        await sync.RetryLastAsync();
        main.ShowHomeCommand.Execute(null);
        await CaptureAsync(window, "home");

        window.Width = CompactWidth;
        await CaptureAsync(window, "home-compact");
        window.Width = Width;

        // „Tag nachsenden“: one new, one changed and one Scheibe that is still being shot on.
        await generator.GenerateAsync(1, _today, 20, false, false);
        await generator.ChangeAsync(firstIds[0]);
        await generator.GenerateAsync(1, _today, 20, false, live: true);
        main.ShowSyncCommand.Execute(null);
        var syncPage = (SyncViewModel)main.CurrentView;
        await WaitUntilAsync(() => !syncPage.IsLoading && syncPage.HasItems, "Vorschau");
        await CaptureAsync(window, "sync");

        // „Meyton-Daten“
        main.ShowDatabaseCommand.Execute(null);
        var database = (DatabaseViewModel)main.CurrentView;
        await WaitUntilAsync(() => !database.IsLoading && database.ShowData, "Meyton-Daten");
        await CaptureAsync(window, "database");

        // Settings, one picture per tab
        // The log path is read once when the page is built: show a typical path instead of the
        // temporary folder (no real user name in the manual), then switch back.
        var logDirectory = AppLog.Directory;
        AppLog.Directory = ExampleLogDirectory;
        main.ShowSettingsCommand.Execute(null);
        await Task.Delay(200);
        Dispatcher.UIThread.RunJobs();
        AppLog.Directory = logDirectory;

        var settingsPage = (SettingsViewModel)main.CurrentView;
        await settingsPage.TestDatabaseCommand.ExecuteAsync(null);

        // Typical inputs of a club instead of the Docker values (not saved).
        settingsPage.DbHost = "192.168.0.10";
        settingsPage.DbPort = 3306;
        settingsPage.DbUser = "meyton";
        settingsPage.DbName = "SSMDB2";
        settingsPage.ServerUrl = "https://ergebnisse.example.de/api/shotpost";
        string[] tabs =
        [
            "settings-database",
            "settings-server",
            "settings-sync",
            "settings-data",
            "settings-appearance",
        ];
        for (var i = 0; i < tabs.Length; i++)
        {
            settingsPage.SelectedTabIndex = i;
            await CaptureAsync(window, tabs[i]);
        }

        scheduler.Dispose();
        window.Close();

        await CaptureNotConfiguredAsync(work);

        Console.WriteLine($"{_saved.Count} Screenshots gespeichert in {outputFolder}:");
        foreach (var file in _saved)
            Console.WriteLine($"  {file}");
    }

    /// <summary>Fresh install without settings: home page and „Meyton-Daten“.</summary>
    private async Task CaptureNotConfiguredAsync(string work)
    {
        var empty = Path.Combine(work, "empty");
        var settingsService = new SettingsService(Path.Combine(empty, "settings.json"));
        var sync = new SyncService(settingsService, new SyncStore(Path.Combine(empty, "sync.db")));
        using var scheduler = new SyncScheduler(settingsService, sync);
        var main = new MainViewModel(settingsService, sync, scheduler);
        var window = new MainWindow
        {
            DataContext = main,
            Width = Width,
            Height = Height,
        };
        window.Show();

        main.ShowHomeCommand.Execute(null);
        await CaptureAsync(window, "home-not-configured");

        main.ShowDatabaseCommand.Execute(null);
        var database = (DatabaseViewModel)main.CurrentView;
        await WaitUntilAsync(() => !database.IsLoading, "Meyton-Daten");
        await CaptureAsync(window, "database-not-configured");

        window.Close();
    }

    private async Task CaptureAsync(Window window, string name)
    {
        // Let bindings, layout and the 1-second clock of the home page settle.
        await Task.Delay(400);
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();

        var frame = window.CaptureRenderedFrame()
            ?? throw new InvalidOperationException($"Kein Bild für {name}.");
        var file = Path.Combine(outputFolder, $"{name}.png");
        frame.Save(file, new PngBitmapEncoderOptions());
        _saved.Add(Path.GetFileName(file));
    }

    private static async Task WaitUntilAsync(Func<bool> condition, string what)
    {
        var end = DateTime.Now.AddSeconds(30);
        while (!condition())
        {
            if (DateTime.Now > end)
                throw new TimeoutException($"Zeitüberschreitung beim Warten auf: {what}");
            await Task.Delay(50);
        }
    }
}
