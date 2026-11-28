using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using ShotPost.Models;

namespace ShotPost.Services;

/// <summary>Laedt und speichert die Einstellungen unter %AppData%\ShotPost\settings.json.</summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    // Scheduler und Sync lesen von anderen Threads, waehrend die Oberflaeche speichert.
    private readonly Lock _gate = new();

    public SettingsService()
        : this(
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ShotPost",
                "settings.json"
            )
        ) { }

    /// <param name="filePath">Abweichender Speicherort, z.B. fuer Tests.</param>
    public SettingsService(string filePath) => FilePath = filePath;

    public string FilePath { get; }

    /// <summary>Pfad der Sicherungskopie, die bei einer defekten Datei angelegt wird.</summary>
    public string BackupPath => FilePath + ".defekt";

    /// <summary>
    /// Hinweis, falls die Datei beim letzten <see cref="Load"/> defekt war und durch die
    /// Standardwerte ersetzt wurde; sonst <c>null</c>.
    /// </summary>
    public string? LoadError { get; private set; }

    /// <summary>Liefert die gespeicherten Einstellungen; bei fehlender oder defekter Datei die Standardwerte.</summary>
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
                // Sicherung anlegen, bevor das naechste Speichern die alte Konfiguration ueberschreibt.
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
                return new AppSettings();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new AppSettings();
            }
        }
    }

    /// <summary>Nach jedem erfolgreichen Speichern (z.B. damit der SyncScheduler das Intervall neu liest).</summary>
    public event Action? Saved;

    /// <summary>
    /// Schreibt erst eine Temp-Datei und ersetzt dann die alte, damit nie eine halbe Datei
    /// gelesen wird. Unter Linux/macOS nur fuer den eigenen Benutzer lesbar (Passwort, Token).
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
        Saved?.Invoke();
    }
}
