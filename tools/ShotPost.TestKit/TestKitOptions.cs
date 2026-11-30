using System;
using System.Collections.Generic;
using System.Globalization;

namespace ShotPost.TestKit;

/// <summary>Command-line options of the TestKit.</summary>
public sealed record TestKitOptions(
    string Command,
    IReadOnlyList<int> Versions,
    int Count,
    DateOnly Day,
    bool Sighters,
    bool Live,
    int Shots,
    int? Id,
    bool SendAll,
    bool Reset,
    string ServerUrl
)
{
    public const string DefaultServerUrl = "http://localhost:5080/sync";

    public static readonly int[] AllVersions = [5, 7, 8, 9];

    public const string Usage = """
        Aufruf: dotnet run --project tools/ShotPost.TestKit -- <befehl> [optionen]

        Befehle:
          generate   neue Testscheiben anlegen (IDs ab 1000)
          change     Aenderung simulieren: 1 Treffer einer TestKit-Scheibe +1,0 Ring
          clear      alle TestKit-Scheiben (ID >= 1000) loeschen
          plan       Vorschau: Sync-Zustand je Scheibe, nichts wird gesendet
          sync       Tag mit dem Sync der App an den Server senden

        Optionen:
          --v <5|7|8|9>       Testdatenbank (Standard 9)
          --all               alle vier Testdatenbanken
          --day <tag>         heute (Standard), gestern oder yyyy-MM-dd
          --count <n>         generate: Anzahl Scheiben (Standard 5)
          --schuss <n>        generate: Schuss je Scheibe (Standard 20)
          --probe             generate: zusaetzlich Probeschuesse (Stellung 0)
          --live              generate: letzter Schuss "jetzt" -> wird zurueckgestellt
          --id <n>            change: diese Scheibe statt der neuesten
          --alle-neu          sync: auch unveraenderte Scheiben senden
          --reset             sync/plan: Test-Sync-Store vorher leeren
          --server <url>      sync: Ziel (Standard http://localhost:5080/sync)
        """;

    /// <summary>Parses the options; <c>null</c> on invalid input.</summary>
    public static TestKitOptions? Parse(string[] args)
    {
        if (args.Length == 0)
            return null;

        var command = args[0].ToLowerInvariant();
        if (command is not ("generate" or "change" or "clear" or "plan" or "sync"))
            return null;

        int[] versions = [9];
        var count = 5;
        var day = DateOnly.FromDateTime(DateTime.Now);
        var sighters = false;
        var live = false;
        var shots = 20;
        int? id = null;
        var sendAll = false;
        var reset = false;
        var server = DefaultServerUrl;

        for (var i = 1; i < args.Length; i++)
        {
            var hasValue = i + 1 < args.Length;
            var value = hasValue ? args[i + 1] : "";
            switch (args[i])
            {
                case "--v" when hasValue && int.TryParse(value, out var v):
                    if (Array.IndexOf(AllVersions, v) < 0)
                        return null;
                    versions = [v];
                    i++;
                    break;
                case "--all":
                    versions = AllVersions;
                    break;
                case "--day" when hasValue && ParseDay(value) is { } t:
                    day = t;
                    i++;
                    break;
                case "--count"
                    when hasValue && int.TryParse(value, out var c) && c is >= 1 and <= 1000:
                    count = c;
                    i++;
                    break;
                case "--schuss"
                    when hasValue && int.TryParse(value, out var s) && s is >= 1 and <= 120:
                    shots = s;
                    i++;
                    break;
                case "--id" when hasValue && int.TryParse(value, out var n):
                    id = n;
                    i++;
                    break;
                case "--server" when hasValue:
                    server = value;
                    i++;
                    break;
                case "--probe":
                    sighters = true;
                    break;
                case "--live":
                    live = true;
                    break;
                case "--alle-neu":
                    sendAll = true;
                    break;
                case "--reset":
                    reset = true;
                    break;
                default:
                    return null;
            }
        }

        return new TestKitOptions(
            command,
            versions,
            count,
            day,
            sighters,
            live,
            shots,
            id,
            sendAll,
            reset,
            server
        );
    }

    private static DateOnly? ParseDay(string value)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        return value.ToLowerInvariant() switch
        {
            "heute" => today,
            "gestern" => today.AddDays(-1),
            _ => DateOnly.TryParseExact(
                value,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var d
            )
                ? d
                : null,
        };
    }
}
