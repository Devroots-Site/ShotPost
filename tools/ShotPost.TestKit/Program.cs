// TestKit fuer ShotPost: Testdaten in den Docker-Testdatenbanken anlegen, aendern, loeschen und
// mit dem echten Sync-Code der App an den Test-Server senden.
//
//   dotnet run --project tools/ShotPost.TestKit -- <befehl> [optionen]
//
// Befehle und Optionen: siehe TestKitOptions.Usage bzw. docs/getStarted/testkit.md

using System;
using MySqlConnector;
using ShotPost.TestKit;

var options = TestKitOptions.Parse(args);
if (options is null)
{
    Console.Error.WriteLine(TestKitOptions.Usage);
    return 1;
}

if (options.Reset && options.Command is "sync" or "plan")
    TestSync.Reset();

var ok = true;
foreach (var version in options.Versionen)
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
                    options.Tag,
                    options.Schuss,
                    options.Probe,
                    options.Live
                );
                Console.WriteLine(
                    $"  {ids.Count} Scheiben am {options.Tag:dd.MM.yyyy} angelegt: "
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
                ok &= await TestSync.PlanAsync(settings, options.Tag);
                break;
            case "sync":
                ok &= await TestSync.SyncAsync(settings, options.Tag, options.AlleNeu);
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
