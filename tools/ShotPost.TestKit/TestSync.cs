using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using ShotPost.Data;
using ShotPost.Models;
using ShotPost.Services;

namespace ShotPost.TestKit;

/// <summary>
/// Runs preview and sync with the app's <see cref="SyncService"/> – using its own
/// settings.json and its own sync.db under %AppData%\ShotPost\testkit.
/// </summary>
public static class TestSync
{
    /// <summary>Deletes the test sync store (all versions).</summary>
    public static void Reset()
    {
        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            var path = TestDb.SyncStorePath + suffix;
            if (File.Exists(path))
                File.Delete(path);
        }
        Console.WriteLine($"Test-Sync-Store geleert: {TestDb.SyncStorePath}");
    }

    public static async Task<bool> PlanAsync(AppSettings settings, DateOnly day)
    {
        var service = Create(settings);
        var plan = await service.PlanAsync(day);
        Console.WriteLine(
            $"  {plan.Items.Count} Scheiben am {day:dd.MM.yyyy} ({plan.VersionLabel})"
        );
        foreach (var item in plan.Items.OrderBy(i => i.ScheibenID))
            Console.WriteLine(
                $"  {item.ScheibenID, 6}  {item.StateText, -16}  {item.Name, -20}  "
                    + $"{item.Serien.Count} Serien, {item.Treffer.Count} Treffer"
            );
        foreach (var state in Enum.GetValues<SyncItemState>())
            Console.Write($"  {SyncItem.TextOf(state)}: {plan.Count(state)}");
        Console.WriteLine();
        return true;
    }

    public static async Task<bool> SyncAsync(AppSettings settings, DateOnly day, bool sendAll)
    {
        var service = Create(settings);
        service.Progress += (sent, total) =>
        {
            if (sent > 0)
                Console.WriteLine($"  gesendet {sent}/{total}");
        };

        var run = await service.RunAsync([day], SyncTrigger.Manual, sendAll);
        if (run is null)
        {
            Console.Error.WriteLine("  Es laeuft bereits ein Sync.");
            return false;
        }

        Console.WriteLine(
            $"  {run.StatusText}: Neu {run.NewCount}, Geaendert {run.ChangedCount}, "
                + $"Unveraendert {run.UnchangedCount}, Zurueckgestellt {run.DeferredCount}, "
                + $"Offen {run.PendingCount} | Serien {run.SerienCount}, Treffer {run.TrefferCount}"
        );
        if (run.Error is not null)
            Console.Error.WriteLine($"  Fehler: {run.Error}");
        return run.Status == SyncRunStatus.Succeeded;
    }

    private static SyncService Create(AppSettings settings)
    {
        // SyncService reads the settings itself via the SettingsService.
        var settingsService = new SettingsService(TestDb.SettingsPath);
        settingsService.Save(settings);
        return new SyncService(settingsService, new SyncStore(TestDb.SyncStorePath));
    }
}
