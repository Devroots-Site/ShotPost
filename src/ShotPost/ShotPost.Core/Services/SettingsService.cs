using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using ShotPost.Models;

namespace ShotPost.Services;

/// <summary>Loads and saves the settings at %AppData%\ShotPost\settings.json.</summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    // Scheduler and sync read from other threads while the UI saves.
    private readonly Lock _gate = new();

    public SettingsService()
        : this(
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ShotPost",
                "settings.json"
            )
        ) { }

    /// <param name="filePath">Alternative storage location, e.g. for tests.</param>
    public SettingsService(string filePath) => FilePath = filePath;

    public string FilePath { get; }

    /// <summary>Path of the backup copy created when the file is corrupt.</summary>
    public string BackupPath => FilePath + ".defekt";

    /// <summary>
    /// Notice if the file was corrupt during the last <see cref="Load"/> and was replaced by the
    /// defaults; otherwise <c>null</c>.
    /// </summary>
    public string? LoadError { get; private set; }

    /// <summary>Returns the saved settings; the defaults if the file is missing or corrupt.</summary>
    public AppSettings Load()
    {
        lock (_gate)
        {
            try
            {
                LoadError = null;
                if (!File.Exists(FilePath))
                    return new AppSettings();

                var settings = JsonSerializer.Deserialize<AppSettings>(
                    File.ReadAllText(FilePath),
                    JsonOptions
                ) ?? new AppSettings();
                return settings.Normalize();
            }
            catch (JsonException)
            {
                // Create a backup before the next save overwrites the old configuration.
                try
                {
                    File.Copy(FilePath, BackupPath, overwrite: true);
                    LoadError =
                        $"Die Einstellungsdatei war defekt. Eine Sicherung liegt unter {BackupPath}.";
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    LoadError = "Die Einstellungsdatei war defekt, es gelten die Standardwerte.";
                }
                AppLog.Warn($"{LoadError} ({FilePath})");
                return new AppSettings();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppLog.Error($"Einstellungen konnten nicht gelesen werden ({FilePath}).", ex);
                return new AppSettings();
            }
        }
    }

    /// <summary>Raised after every successful save (e.g. so the SyncScheduler re-reads the interval).</summary>
    public event Action? Saved;

    /// <summary>
    /// Writes a temp file first and then replaces the old one, so a half-written file is never
    /// read. On Linux/macOS readable only by the current user (password, token).
    /// </summary>
    public void Save(AppSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        lock (_gate)
        {
            var dir = Path.GetDirectoryName(FilePath)!;
            if (OperatingSystem.IsWindows())
                Directory.CreateDirectory(dir);
            else
                Directory.CreateDirectory(
                    dir,
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                );

            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, json);
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(tmp, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            File.Move(tmp, FilePath, overwrite: true);
            LoadError = null;
        }
        AppLog.Info($"Einstellungen gespeichert ({FilePath}).");
        Saved?.Invoke();
    }
}
