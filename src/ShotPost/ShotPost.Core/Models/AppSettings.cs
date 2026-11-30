using System.Collections.Generic;

namespace ShotPost.Models;

/// <summary>User-configurable values. Stored as JSON (see SettingsService).</summary>
public sealed class AppSettings
{
    public const string DefaultPrimaryColor = "#2563EB";

    // Target server
    public string ServerUrl { get; set; } = "";

    // Optional header for every POST, e.g. "Authorization" / "Bearer abc". Empty = none.
    public string ServerHeaderName { get; set; } = "";
    public string ServerHeaderValue { get; set; } = "";

    // Which tables are sent to the server
    public bool SendScheiben { get; set; } = true;
    public bool SendSerien { get; set; } = true;
    public bool SendTreffer { get; set; } = true;
    public bool SendProbeschuesse { get; set; }

    // Which fields (model property names) are sent per table. null = all.
    public List<string>? ScheibenFelder { get; set; }
    public List<string>? SerienFelder { get; set; }
    public List<string>? TrefferFelder { get; set; }

    // Appearance
    public string PrimaryColor { get; set; } = DefaultPrimaryColor;

    // Synchronization: automatic sync of today at a fixed interval (see SyncScheduler)
    public bool AutoSyncEnabled { get; set; } = true;
    public int SyncIntervalMinutes { get; set; } = 5;

    // Meyton database (SSMDB2). Password and header value are stored in plain text in the file.
    public string DbHost { get; set; } = "localhost";
    public int DbPort { get; set; } = 3306;
    public string DbUser { get; set; } = "";
    public string DbPassword { get; set; } = "";
    public string DbName { get; set; } = "SSMDB2";

    /// <summary>
    /// Replaces null and invalid values (e.g. <c>"ServerUrl": null</c> in a hand-edited file)
    /// with the defaults. System.Text.Json sets null even on non-nullable properties.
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
