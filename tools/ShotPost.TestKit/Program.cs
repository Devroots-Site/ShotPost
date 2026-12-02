// TestKit for ShotPost: creates, changes and deletes test data in the Docker test databases and
// sends it to the test server using the app's real sync code.
//
//   dotnet run --project tools/ShotPost.TestKit -- <command> [options]
//
// Commands and options: see TestKitOptions.Usage or docs/getStarted/testkit.md

using System;
using System.IO;
using MySqlConnector;
using ShotPost.Services;
using ShotPost.TestKit;

// Test syncs log next to the test store, not into the app's log folder.
AppLog.Directory = Path.Combine(TestDb.Folder, "logs");

var options = TestKitOptions.Parse(args);
if (options is null)
{
    Console.Error.WriteLine(TestKitOptions.Usage);
    return 1;
}

if (options.Reset && options.Command is "sync" or "plan")
    TestSync.Reset();

var ok = true;
foreach (var version in options.Versions)
{
    Console.WriteLine($"== V{version} (localhost:{TestDb.Port(version)}/{TestDb.Name(version)})");
    var settings = TestDb.Settings(version, options.ServerUrl);
    var generator = new TestDataGenerator(settings);
    try
    {
        switch (options.Command)
        {
            case "generate":
                var ids = await generator.GenerateAsync(
                    options.Count,
                    options.Day,
                    options.Shots,
                    options.Sighters,
                    options.Live
                );
                Console.WriteLine(
                    $"  {ids.Count} Scheiben am {options.Day:dd.MM.yyyy} angelegt: "
                        + (ids.Count == 1 ? $"ID {ids[0]}" : $"ID {ids[0]}–{ids[^1]}")
                        + (options.Live ? $" (ID {ids[0]} 'schiesst noch')" : "")
                );
                break;
            case "change":
                var id = await generator.ChangeAsync(options.Id);
                if (id is null)
                {
                    Console.Error.WriteLine("  Keine passende TestKit-Scheibe gefunden.");
                    ok = false;
                }
                else
                    Console.WriteLine($"  Scheibe {id}: 2. Treffer um 1,0 Ring korrigiert.");
                break;
            case "clear":
                Console.WriteLine($"  {await generator.ClearAsync()} TestKit-Scheiben geloescht.");
                break;
            case "plan":
                ok &= await TestSync.PlanAsync(settings, options.Day);
                break;
            case "sync":
                ok &= await TestSync.SyncAsync(settings, options.Day, options.SendAll);
                break;
        }
    }
    catch (MySqlException ex)
    {
        Console.Error.WriteLine(
            $"  Datenbankfehler: {ex.Message} – laufen die Container (docker compose up -d)?"
        );
        ok = false;
    }
}

return ok ? 0 : 1;
