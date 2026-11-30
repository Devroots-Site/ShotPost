using System;
using System.IO;
using ShotPost.Models;
using ShotPost.Services;

namespace ShotPost.TestKit;

/// <summary>
/// Access to the Docker test databases (see docker-compose.yml) and storage for the TestKit's own
/// files. The app's settings and sync store stay untouched.
/// </summary>
public static class TestDb
{
    /// <summary>TestKit Scheiben start here; below lie the base dump and SQL test data.</summary>
    public const int FirstId = 1000;

    public static string Folder =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ShotPost",
            "testkit"
        );

    public static string SettingsPath => Path.Combine(Folder, "settings.json");

    public static string SyncStorePath => Path.Combine(Folder, "sync.db");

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
    /// Field selection, tables and headers from the app settings; DB access of the test version
    /// and server address from the TestKit.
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
