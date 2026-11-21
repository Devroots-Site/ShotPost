using System;
using System.IO;
using System.Text.Json;
using ShotPost.Models;

namespace ShotPost.Services;

/// <summary>Laedt und speichert die Einstellungen unter %AppData%\ShotPost\settings.json.</summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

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

    /// <summary>Liefert die gespeicherten Einstellungen; bei fehlender oder defekter Datei die Standardwerte.</summary>
    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new AppSettings();

            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions)
                ?? new AppSettings();
        }
        catch (Exception ex)
            when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    /// <summary>Nach jedem erfolgreichen Speichern (z.B. damit der SyncScheduler das Intervall neu liest).</summary>
    public event Action? Saved;

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, JsonOptions));
        Saved?.Invoke();
    }
}
