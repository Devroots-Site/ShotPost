using System;
using System.IO;

namespace ShotPost.Services;

/// <summary>
/// Detects a fresh installation and then resets the user data (settings.json, sync.db).
/// An update keeps it.
/// <para>
/// On first installation the installer creates a file <c>install.id</c> with a random ID and
/// leaves it in place on updates; uninstalling removes it.
/// The app remembers the ID in its data folder. If it differs, the app was freshly installed.
/// Without a marker (e.g. <c>dotnet run</c>) nothing happens.
/// </para>
/// </summary>
public static class InstallationService
{
    public const string MarkerFileName = "install.id";

    /// <summary>On macOS the marker lives outside the app bundle (so the signature stays intact).</summary>
    private const string MacMarkerPath = "/Library/Application Support/ShotPost/" + MarkerFileName;

    /// <summary>Files in the data folder that a fresh installation deletes.</summary>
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

    /// <summary>Path of the installer marker for this platform.</summary>
    public static string DefaultMarkerPath =>
        OperatingSystem.IsMacOS()
            ? MacMarkerPath
            : Path.Combine(AppContext.BaseDirectory, MarkerFileName);

    /// <summary>Call at startup before the settings are loaded for the first time.</summary>
    /// <returns><c>true</c> if the user data was reset.</returns>
    public static bool ResetIfFreshInstall() =>
        ResetIfFreshInstall(DefaultMarkerPath, DefaultDataDirectory);

    /// <param name="markerPath">The installer's install.id.</param>
    /// <param name="dataDirectory">Folder containing settings.json and sync.db.</param>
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
            // Better to start with old settings than not at all.
            return false;
        }
    }
}
