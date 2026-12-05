# ShotPost.Core

`src/ShotPost/ShotPost.Core/` enthält alles **ohne Oberfläche**: Datenzugriff, Modelle und
Services. Das Projekt referenziert kein Avalonia, damit es neben der Desktop-App auch das
[TestKit](/getStarted/testkit) nutzen kann.

| Ordner | Inhalt | Seite |
| --- | --- | --- |
| `Data/` | `SsmdbReader`, `SsmdbSchemaDetector`, `SsmdbSchema`, `SsmdbQueries`, `SyncStore` | [Datenzugriff](./data-access), [Schemaversionen](./schema-versions), [Lokaler Store](../sync/store) |
| `Models/` | `Scheibe`, `Serie`, `Treffer`, `AppSettings`, `SyncRun`, `SyncItem` | [Modelle](./models) |
| `Services/` | `SettingsService` | [Einstellungen](./settings) |
| | `PayloadBuilder` | [Payload](./payload) |
| | `SyncService`, `SyncScheduler`, `ServerClient`, `ErrorText` | [Synchronisation](../sync/) |
| | `InstallationService` | [Installer](/getStarted/installer#einstellungen-bei-neuinstallation-und-update) |
| | `AppLog` | [Logdatei](#logdatei-applog) |

**Pakete:** [MySqlConnector](https://mysqlconnector.net/) (SSMDB2),
[Dapper](https://www.learndapper.com/) (Mapping),
[Microsoft.Data.Sqlite](https://learn.microsoft.com/dotnet/standard/data/sqlite/) (`sync.db`).

::: tip Wohin mit neuem Code?
Alles ohne UI-Bezug gehört nach Core. Braucht Code Avalonia (z.B. `ThemeService`), liegt er in
[ShotPost.Desktop](../desktop/).
:::

## Logdatei (`AppLog`)

Statische Klasse, die Textzeilen an `<Datenordner>/logs/shotpost-yyyy-MM-dd.log` anhängt
(`AppLog.Info`, `Warn`, `Error(text, exception)`). Schreiben wirft nie; ein Lock schützt vor
gleichzeitigen Zugriffen. `DeleteOldFiles()` (beim App-Start) löscht Dateien älter als 14 Tage.

| Wer schreibt | Was |
| --- | --- |
| `App.axaml.cs`, `Program.cs` | Start/Ende, Neuinstallation, unbehandelte Ausnahmen |
| `SyncService` | eine Zeile je Lauf (`LogRun`), bei „Unerwarteter Fehler“ mit Stacktrace |
| `SettingsService` | Speichern, defekte/nicht lesbare `settings.json` |
| `SettingsViewModel`, `SyncViewModel`, `DatabaseViewModel` | Verbindungstest, Ladefehler |

Passwörter und Header-Werte werden nicht geloggt. Tools setzen `AppLog.Directory` um (TestKit:
`%AppData%\ShotPost\testkit\logs`, Screenshots: Temp-Ordner). Für Nutzer beschrieben im
Handbuch unter `user-docs/help/logs.md`.

