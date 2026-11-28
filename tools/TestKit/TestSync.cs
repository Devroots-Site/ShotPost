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
/// Fuehrt Vorschau und Sync mit dem <see cref="SyncService"/> der App aus – mit eigener
/// settings.json und eigenem sync.db unter %AppData%\ShotPost\testkit.
/// </summary>
public static class TestSync
{
    /// <summary>Loescht den Test-Sync-Store (alle Versionen).</summary>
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

    public static async Task<bool> PlanAsync(AppSettings settings, DateOnly tag)
    {
        var service = Create(settings);
        var plan = await service.PlanAsync(tag);
        Console.WriteLine(
            $"  {plan.Items.Count} Scheiben am {tag:dd.MM.yyyy} ({plan.VersionLabel})"
        );
        foreach (var item in plan.Items.OrderBy(i => i.ScheibenID))
            Console.WriteLine(
                $"  {item.ScheibenID, 6}  {item.State, -15}  {item.Name, -20}  "
                    + $"{item.Serien.Count} Serien, {item.Treffer.Count} Treffer"
            );
        foreach (var state in Enum.GetValues<SyncItemState>())
            Console.Write($"  {state}: {plan.Count(state)}");
        Console.WriteLine();
        return true;
    }

    public static async Task<bool> SyncAsync(AppSettings settings, DateOnly tag, bool alleNeu)
    {
        var service = Create(settings);
        service.Progress += (gesendet, gesamt) =>
        {
            if (gesendet > 0)
                Console.WriteLine($"  gesendet {gesendet}/{gesamt}");
        };

        var run = await service.RunAsync([tag], SyncTrigger.Manuell, alleNeu);
        if (run is null)
        {
            Console.Error.WriteLine("  Es laeuft bereits ein Sync.");
            return false;
        }

        Console.WriteLine(
            $"  {run.Status}: Neu {run.Neu}, Geaendert {run.Geaendert}, "
                + $"Unveraendert {run.Unveraendert}, Zurueckgestellt {run.Zurueckgestellt}, "
                + $"Offen {run.Offen} | Serien {run.Serien}, Treffer {run.Treffer}"
        );
        if (run.Fehler is not null)
            Console.Error.WriteLine($"  Fehler: {run.Fehler}");
        return run.Status == SyncRunStatus.Erfolgreich;
    }

    private static SyncService Create(AppSettings settings)
    {
        // SyncService liest die Einstellungen selbst ueber den SettingsService.
        var settingsService = new SettingsService(TestDb.SettingsPath);
        settingsService.Save(settings);
        return new SyncService(settingsService, new SyncStore(TestDb.SyncStorePath));
    }
}
