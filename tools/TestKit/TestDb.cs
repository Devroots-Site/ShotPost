using System;
using System.IO;
using ShotPost.Models;
using ShotPost.Services;

namespace ShotPost.TestKit;

/// <summary>
/// Zugang zu den Docker-Testdatenbanken (siehe docker-compose.yml) und Ablage der
/// TestKit-eigenen Dateien. Die Einstellungen und der Sync-Store der App bleiben unberuehrt.
/// </summary>
public static class TestDb
{
    /// <summary>TestKit-Scheiben beginnen hier; darunter liegen Grunddump und SQL-Testdaten.</summary>
    public const int ErsteId = 1000;

    public static string Ordner =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ShotPost",
            "testkit"
        );

    public static string SettingsPath => Path.Combine(Ordner, "settings.json");

    public static string SyncStorePath => Path.Combine(Ordner, "sync.db");

    public static string Name(int version) => $"ssmdb2_v{version}";

    public static int Port(int version) =>
        version switch
        {
            5 => 3306,
            7 => 3307,
            8 => 3308,
            9 => 3309,
            _ => throw new ArgumentOutOfRangeException(nameof(version)),
        };

    /// <summary>
    /// Feldauswahl, Tabellen und Header aus den App-Einstellungen; DB-Zugang der Testversion und
    /// Server-Adresse aus dem TestKit.
    /// </summary>
    public static AppSettings Settings(int version, string serverUrl)
    {
        var settings = new SettingsService().Load();
        settings.DbHost = "localhost";
        settings.DbPort = Port(version);
        settings.DbUser = "shotpost";
        settings.DbPassword = "shotpost";
        settings.DbName = Name(version);
        settings.ServerUrl = serverUrl;
        return settings;
    }
}
