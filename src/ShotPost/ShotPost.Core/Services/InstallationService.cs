using System;
using System.IO;

namespace ShotPost.Services;

/// <summary>
/// Erkennt eine frische Installation und setzt dann die Benutzerdaten (settings.json, sync.db)
/// zurueck. Ein Update behaelt sie.
/// <para>
/// Der Installer legt bei der ersten Installation eine Datei <c>install.id</c> mit einer
/// zufaelligen Kennung an und laesst sie bei Updates stehen; die Deinstallation entfernt sie.
/// Die App merkt sich die Kennung im Datenordner. Weicht sie ab, wurde neu installiert.
/// Ohne Marker (z.B. <c>dotnet run</c>) passiert nichts.
/// </para>
/// </summary>
public static class InstallationService
{
    public const string MarkerFileName = "install.id";

    /// <summary>Unter macOS liegt der Marker ausserhalb des App-Bundles (Signatur bleibt intakt).</summary>
    private const string MacMarkerPath = "/Library/Application Support/ShotPost/" + MarkerFileName;

    /// <summary>Dateien im Datenordner, die eine frische Installation loescht.</summary>
    private static readonly string[] UserFiles =
    [
        "settings.json",
        "settings.json.tmp",
        "settings.json.defekt",
        "sync.db",
        "sync.db-wal",
        "sync.db-shm",
        "sync.db-journal",
    ];

    public static string DefaultDataDirectory =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ShotPost"
        );

    /// <summary>Pfad des Installer-Markers fuer diese Plattform.</summary>
    public static string DefaultMarkerPath =>
        OperatingSystem.IsMacOS()
            ? MacMarkerPath
            : Path.Combine(AppContext.BaseDirectory, MarkerFileName);

    /// <summary>Beim Start vor dem ersten Laden der Einstellungen aufrufen.</summary>
    /// <returns><c>true</c>, wenn die Benutzerdaten zurueckgesetzt wurden.</returns>
    public static bool ResetIfFreshInstall() =>
        ResetIfFreshInstall(DefaultMarkerPath, DefaultDataDirectory);

    /// <param name="markerPath">install.id des Installers.</param>
    /// <param name="dataDirectory">Ordner mit settings.json und sync.db.</param>
    public static bool ResetIfFreshInstall(string markerPath, string dataDirectory)
    {
        try
        {
            if (!File.Exists(markerPath))
                return false;
            var installId = File.ReadAllText(markerPath).Trim();
            if (installId.Length == 0)
                return false;

            var knownIdPath = Path.Combine(dataDirectory, MarkerFileName);
            if (File.Exists(knownIdPath) && File.ReadAllText(knownIdPath).Trim() == installId)
                return false;

            if (OperatingSystem.IsWindows())
                Directory.CreateDirectory(dataDirectory);
            else
                Directory.CreateDirectory(
                    dataDirectory,
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                );

            foreach (var file in UserFiles)
                File.Delete(Path.Combine(dataDirectory, file));

            File.WriteAllText(knownIdPath, installId);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Lieber mit alten Einstellungen starten als gar nicht.
            return false;
        }
    }
}
