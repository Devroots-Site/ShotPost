using System.Collections.Generic;

namespace ShotPost.Models;

/// <summary>Vom Benutzer einstellbare Werte. Wird als JSON gespeichert (siehe SettingsService).</summary>
public sealed class AppSettings
{
    public const string DefaultPrimaryColor = "#2563EB";

    // Zielserver
    public string ServerUrl { get; set; } = "";

    // Optionaler Header fuer jeden POST, z.B. "Authorization" / "Bearer abc". Leer = keiner.
    public string ServerHeaderName { get; set; } = "";
    public string ServerHeaderValue { get; set; } = "";

    // Welche Tabellen an den Server gehen
    public bool SendScheiben { get; set; } = true;
    public bool SendSerien { get; set; } = true;
    public bool SendTreffer { get; set; } = true;
    public bool SendProbeschuesse { get; set; }

    // Welche Felder (Property-Namen der Modelle) je Tabelle gesendet werden. null = alle.
    public List<string>? ScheibenFelder { get; set; }
    public List<string>? SerienFelder { get; set; }
    public List<string>? TrefferFelder { get; set; }

    // Darstellung
    public string PrimaryColor { get; set; } = DefaultPrimaryColor;

    // Synchronisation: automatischer Sync des heutigen Tages im Intervall (siehe SyncScheduler)
    public bool AutoSyncEnabled { get; set; } = true;
    public int SyncIntervalMinutes { get; set; } = 5;

    // Meyton-Datenbank (SSMDB2). Passwort und Header-Wert liegen im Klartext in der Datei.
    public string DbHost { get; set; } = "localhost";
    public int DbPort { get; set; } = 3306;
    public string DbUser { get; set; } = "";
    public string DbPassword { get; set; } = "";
    public string DbName { get; set; } = "SSMDB2";

    /// <summary>
    /// Ersetzt null und ungueltige Werte (z.B. <c>"ServerUrl": null</c> in einer von Hand
    /// bearbeiteten Datei) durch die Standardwerte. System.Text.Json setzt null auch bei
    /// nicht-nullable Properties.
    /// </summary>
    public AppSettings Normalize()
    {
        ServerUrl ??= "";
        ServerHeaderName ??= "";
        ServerHeaderValue ??= "";
        PrimaryColor ??= DefaultPrimaryColor;
        DbHost ??= "localhost";
        DbUser ??= "";
        DbPassword ??= "";
        DbName ??= "SSMDB2";
        if (DbPort is < 1 or > 65535)
            DbPort = 3306;
        if (SyncIntervalMinutes < 1)
            SyncIntervalMinutes = 5;
        return this;
    }
}
