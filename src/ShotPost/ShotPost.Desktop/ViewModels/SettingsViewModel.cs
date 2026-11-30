using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MySqlConnector;
using ShotPost.Data;
using ShotPost.Models;
using ShotPost.Services;

namespace ShotPost.ViewModels;

public sealed record SyncIntervalOption(int Minutes, string Label);

public partial class SettingsViewModel : ViewModelBase
{
    private static readonly JsonSerializerOptions PreviewJsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly SettingsService _settingsService;

    public SettingsViewModel()
        : this(new SettingsService()) { }

    public SettingsViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;
        SelectedSyncInterval = SyncIntervalOptions[2];

        ScheibenTable = new DataTableViewModel(
            "Scheiben",
            "Ein Ergebnis je Schütze und Scheibe.",
            typeof(Scheibe)
        );
        SerienTable = new DataTableViewModel("Serien", "Summen je Serie.", typeof(Serie));
        TrefferTable = new DataTableViewModel("Treffer", "Jeder einzelne Schuss.", typeof(Treffer));
        Tables = [ScheibenTable, SerienTable, TrefferTable];
        foreach (var table in Tables)
            table.Changed += UpdatePayloadPreview;

        Apply(_settingsService.Load());
        ShowLoadError();
    }

    public IReadOnlyList<SyncIntervalOption> SyncIntervalOptions { get; } =
    [
        new(1, "Jede Minute"),
        new(2, "Alle 2 Minuten"),
        new(5, "Alle 5 Minuten"),
        new(10, "Alle 10 Minuten"),
        new(15, "Alle 15 Minuten"),
        new(30, "Alle 30 Minuten"),
        new(60, "Jede Stunde"),
    ];

    // Positionen der Unterseiten im TabControl der SettingsView (Reihenfolge der Einrichtung).
    public const int DatabaseTabIndex = 0;
    public const int ServerTabIndex = 1;
    public const int DataTabIndex = 3;

    /// <summary>Aktuell gezeigte Unterseite.</summary>
    [ObservableProperty]
    public partial int SelectedTabIndex { get; set; }

    // Server
    [ObservableProperty]
    public partial string ServerUrl { get; set; } = "";

    [ObservableProperty]
    public partial string ServerHeaderName { get; set; } = "";

    [ObservableProperty]
    public partial string ServerHeaderValue { get; set; } = "";

    // Datenauswahl
    public DataTableViewModel ScheibenTable { get; }
    public DataTableViewModel SerienTable { get; }
    public DataTableViewModel TrefferTable { get; }
    public IReadOnlyList<DataTableViewModel> Tables { get; }

    [ObservableProperty]
    public partial bool SendProbeschuesse { get; set; }

    /// <summary>Beispiel, wie die gesendeten Daten mit der aktuellen Auswahl aufgebaut sind.</summary>
    [ObservableProperty]
    public partial string PayloadPreview { get; set; } = "";

    // Darstellung
    [ObservableProperty]
    public partial Color PrimaryColor { get; set; }

    // Synchronisation
    [ObservableProperty]
    public partial bool AutoSyncEnabled { get; set; } = true;

    [ObservableProperty]
    public partial SyncIntervalOption SelectedSyncInterval { get; set; }

    // Datenbank
    [ObservableProperty]
    public partial string DbHost { get; set; } = "";

    [ObservableProperty]
    public partial decimal? DbPort { get; set; }

    [ObservableProperty]
    public partial string DbUser { get; set; } = "";

    [ObservableProperty]
    public partial string DbPassword { get; set; } = "";

    [ObservableProperty]
    public partial string DbName { get; set; } = "";

    // Rueckmeldungen
    [ObservableProperty]
    public partial string StatusMessage { get; set; } = "";

    [ObservableProperty]
    public partial bool StatusIsError { get; set; }

    [ObservableProperty]
    public partial string DbTestMessage { get; set; } = "";

    [ObservableProperty]
    public partial bool DbTestIsError { get; set; }

    /// <summary>Farbaenderung sofort als Vorschau anwenden; dauerhaft erst nach "Speichern".</summary>
    partial void OnPrimaryColorChanged(Color value) => ThemeService.ApplyPrimaryColor(value);

    [RelayCommand]
    private void SelectPresetColor(string hex) => PrimaryColor = ThemeService.ParseOrDefault(hex);

    [RelayCommand]
    private void Save()
    {
        var url = ServerUrl.Trim();
        if (
            url.Length > 0
            && (
                !Uri.TryCreate(url, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            )
        )
        {
            SetStatus("Die Server-Adresse muss mit http:// oder https:// beginnen.", isError: true);
            return;
        }

        if (DbPort is not (>= 1 and <= 65535))
        {
            SetStatus("Der Datenbank-Port muss zwischen 1 und 65535 liegen.", isError: true);
            return;
        }

        var headerName = ServerHeaderName.Trim();
        if (CheckHeader(headerName, ServerHeaderValue) is { } headerError)
        {
            SetStatus(headerError, isError: true);
            return;
        }

        try
        {
            _settingsService.Save(ToSettings());
            ServerUrl = url;
            ServerHeaderName = headerName;

            // Speichern bleibt erlaubt, aber ein Token ueber http:// geht unverschluesselt raus.
            if (
                headerName.Length > 0
                && Uri.TryCreate(url, UriKind.Absolute, out var saved)
                && saved.Scheme == Uri.UriSchemeHttp
                && !saved.IsLoopback
            )
                SetStatus(
                    "Gespeichert. Achtung: Der Zugangsschlüssel wird über http:// unverschlüsselt gesendet – https:// empfohlen.",
                    isError: false
                );
            else
                SetStatus("Einstellungen gespeichert.", isError: false);
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            SetStatus($"Speichern fehlgeschlagen: {ex.Message}", isError: true);
        }
    }

    /// <summary>Verwirft ungespeicherte Aenderungen.</summary>
    [RelayCommand]
    private void Reset()
    {
        Apply(_settingsService.Load());
        DbTestMessage = "";
        SetStatus("Änderungen verworfen.", isError: false);
        ShowLoadError();
    }

    /// <summary>
    /// Beim Verlassen der Einstellungen: nur die Farbvorschau auf den gespeicherten Stand
    /// zuruecksetzen. Ungespeicherte Eingaben bleiben erhalten, damit beim Nachsehen auf einer
    /// anderen Seite nichts verloren geht.
    /// </summary>
    public void Leave() =>
        ThemeService.ApplyPrimaryColor(
            ThemeService.ParseOrDefault(_settingsService.Load().PrimaryColor)
        );

    /// <summary>Beim Oeffnen der Einstellungen: eine ungespeicherte Farbe wieder als Vorschau zeigen.</summary>
    public void Enter() => ThemeService.ApplyPrimaryColor(PrimaryColor);

    /// <summary>
    /// Fehlermeldung fuer einen ungueltigen Zusatz-Header; <c>null</c>, wenn er passt oder leer ist.
    /// Erlaubt sind Token-Zeichen nach RFC 9110, Content-Header gehoeren nicht an den Request.
    /// </summary>
    private static string? CheckHeader(string name, string value)
    {
        if (name.Length == 0)
            return null;
        if (!HeaderNameRegex().IsMatch(name))
            return $"Der Header-Name „{name}“ enthält ungültige Zeichen (z. B. Leerzeichen, Doppelpunkt oder Umlaute).";
        if (name.StartsWith("Content-", StringComparison.OrdinalIgnoreCase))
            return $"Der Header „{name}“ wird von ShotPost selbst gesetzt und kann nicht angegeben werden.";
        if (value.Contains('\r') || value.Contains('\n'))
            return "Der Header-Wert darf keinen Zeilenumbruch enthalten.";
        return null;
    }

    [GeneratedRegex(@"^[!#$%&'*+.^_`|~0-9A-Za-z-]+$")]
    private static partial Regex HeaderNameRegex();

    private void ShowLoadError()
    {
        if (_settingsService.LoadError is { } error)
            SetStatus(error, isError: true);
    }

    /// <summary>Prueft die eingegebenen Zugangsdaten. Nur lesender Zugriff, kein Sync.</summary>
    [RelayCommand]
    private async Task TestDatabaseAsync()
    {
        if (DbPort is not (>= 1 and <= 65535))
        {
            SetDbTest("Der Port muss zwischen 1 und 65535 liegen.", isError: true);
            return;
        }

        var dbName = DbName.Trim();
        var builder = SsmdbReader.BuildConnectionString(
            DbHost,
            (int)DbPort.Value,
            DbUser,
            DbPassword,
            dbName
        );

        SetDbTest("Verbindung wird geprüft…", isError: false);
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await using var connection = new MySqlConnection(builder.ConnectionString);
            await connection.OpenAsync(cts.Token);
            var schema = await SsmdbSchemaDetector.DetectAsync(connection, dbName, cts.Token);
            SetDbTest(
                $"Verbindung erfolgreich. Erkannte SSMDB2-Version: {schema.VersionLabel}. "
                    + "Klicke auf „Speichern“, um die Zugangsdaten zu übernehmen.",
                isError: false
            );
        }
        catch (OperationCanceledException)
        {
            SetDbTest("Zeitüberschreitung beim Verbinden.", isError: true);
        }
        catch (Exception ex)
            when (ex is MySqlException or SsmdbSchemaException or InvalidOperationException)
        {
            SetDbTest($"Verbindung fehlgeschlagen. {FehlerText.Describe(ex)}", isError: true);
        }
    }

    /// <summary>Der aktuelle (ungespeicherte) Stand der Eingaben.</summary>
    private AppSettings ToSettings() =>
        new()
        {
            ServerUrl = ServerUrl.Trim(),
            ServerHeaderName = ServerHeaderName.Trim(),
            ServerHeaderValue = ServerHeaderValue,
            SendScheiben = ScheibenTable.IsEnabled,
            SendSerien = SerienTable.IsEnabled,
            SendTreffer = TrefferTable.IsEnabled,
            SendProbeschuesse = SendProbeschuesse,
            ScheibenFelder = ScheibenTable.SelectedFieldNames,
            SerienFelder = SerienTable.SelectedFieldNames,
            TrefferFelder = TrefferTable.SelectedFieldNames,
            PrimaryColor = ThemeService.ToHex(PrimaryColor),
            AutoSyncEnabled = AutoSyncEnabled,
            SyncIntervalMinutes = SelectedSyncInterval.Minutes,
            DbHost = DbHost.Trim(),
            DbPort = (int)(DbPort ?? 0),
            DbUser = DbUser.Trim(),
            DbPassword = DbPassword,
            DbName = DbName.Trim(),
        };

    private void Apply(AppSettings s)
    {
        ServerUrl = s.ServerUrl;
        ServerHeaderName = s.ServerHeaderName;
        ServerHeaderValue = s.ServerHeaderValue;
        AutoSyncEnabled = s.AutoSyncEnabled;
        ScheibenTable.Load(s.SendScheiben, s.ScheibenFelder);
        SerienTable.Load(s.SendSerien, s.SerienFelder);
        TrefferTable.Load(s.SendTreffer, s.TrefferFelder);
        SendProbeschuesse = s.SendProbeschuesse;
        PrimaryColor = ThemeService.ParseOrDefault(s.PrimaryColor);
        SelectedSyncInterval = SyncIntervalOptions.FirstOrDefault(o =>
            o.Minutes == s.SyncIntervalMinutes
        ) ?? SyncIntervalOptions[2];
        DbHost = s.DbHost;
        DbPort = s.DbPort;
        DbUser = s.DbUser;
        DbPassword = s.DbPassword;
        DbName = s.DbName;
        UpdatePayloadPreview();
    }

    /// <summary>Zeigt mit leeren Beispieldatensaetzen, welche Felder gesendet wuerden.</summary>
    private void UpdatePayloadPreview()
    {
        // Stellung 1: ein Wertungsschuss, damit er unabhaengig vom Probeschuss-Schalter erscheint.
        var payload = PayloadBuilder.BuildBatch(
            [new Scheibe()],
            [new Serie()],
            [new Treffer { Stellung = 1 }],
            ToSettings()
        );
        PayloadPreview = JsonSerializer.Serialize(payload, PreviewJsonOptions);
    }

    private void SetStatus(string message, bool isError)
    {
        StatusIsError = isError;
        StatusMessage = message;
    }

    private void SetDbTest(string message, bool isError)
    {
        DbTestIsError = isError;
        DbTestMessage = message;
    }
}
