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

**Pakete:** [MySqlConnector](https://mysqlconnector.net/) (SSMDB2),
[Dapper](https://www.learndapper.com/) (Mapping),
[Microsoft.Data.Sqlite](https://learn.microsoft.com/dotnet/standard/data/sqlite/) (`sync.db`).

::: tip Wohin mit neuem Code?
Alles ohne UI-Bezug gehört nach Core. Braucht Code Avalonia (z.B. `ThemeService`), liegt er in
[ShotPost.Desktop](../desktop/).
:::
