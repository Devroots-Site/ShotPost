# Architektur im Überblick

ShotPost liest Meyton-Ergebnisse aus der SSMDB2 (nur lesend) und sendet sie an einen Server.
Diese Seite zeigt, wie der Code aufgebaut ist; die Bereiche darunter gehen ins Detail.

## Projekte

Alle Projekte stehen in `ShotPost.slnx`:

| Projekt | Zweck | Referenziert | Details |
| --- | --- | --- | --- |
| `src/ShotPost/ShotPost.Core` | Datenzugriff, Modelle, Services – **ohne Avalonia** | – | [ShotPost.Core](./core/) |
| `src/ShotPost/ShotPost.Desktop` | Avalonia-App: Views, ViewModels, `ThemeService` | Core | [ShotPost.Desktop](./desktop/) |
| `tools/ShotPost.TestKit` | Testdaten + Sync ohne Oberfläche | Core | [TestKit](/getStarted/testkit) |
| `tools/ShotPost.MockServer` | lokaler Server zum Ausprobieren des Syncs | – | [Test-Server](/getStarted/testserver) |
| `tools/ShotPost.Screenshots` | rendert die App headless für die Bilder im Benutzerhandbuch | Desktop, TestKit | [Benutzerhandbuch](/getStarted/user-docs#screenshots) |

::: tip Abhängigkeitsregel
Desktop und Tools hängen von Core ab, nie umgekehrt. Core darf kein Avalonia referenzieren –
neuer Code ohne UI-Bezug gehört deshalb nach Core. Namespaces bleiben in allen Projekten `ShotPost.*`.
:::

## Schichten

ShotPost folgt dem **MVVM-Muster**: Views zeigen an, ViewModels halten Zustand und Befehle,
darunter liegen Services und der Datenzugriff.

```text
            ShotPost.Desktop
┌──────────────────────────────────────────────────────────┐
│ Views (XAML)            MainWindow, HomeView, …          │
└──────────────▲───────────────────────────────────────────┘
               │ Bindings
┌──────────────┴───────────────────────────────────────────┐
│ ViewModels              MainViewModel, HomeViewModel,    │
│                         SyncViewModel, …                 │
└───────┬──────────────────────────────┬───────────────────┘
        │       ShotPost.Core          │
┌───────▼──────────────┐   ┌───────────▼───────────────────┐
│ Services             │   │ Data                          │
│ SettingsService      │   │ SsmdbReader → SchemaDetector  │
│ PayloadBuilder       │   │ → SsmdbQueries → Dapper       │
│ SyncService/Scheduler│   │ SyncStore (SQLite)            │
│ ServerClient ──► Server   │                               │
└───────┬──────────────┘   └──────┬────────────────┬───────┘
        │                         │                │
 settings.json      Meyton-Datenbank (SSMDB2)   sync.db
```

Models (`Scheibe`, `Serie`, `Treffer`, `AppSettings`, `SyncRun`, `SyncItem`) werden von allen
Schichten genutzt. `ThemeService` braucht Avalonia und liegt deshalb in Desktop.

## Wo finde ich was?

| Ordner / Datei | Thema | Seite |
| --- | --- | --- |
| `Core/Data/Ssmdb*` | SSMDB2 lesen | [Datenzugriff](./core/data-access), [Schemaversionen](./core/schema-versions) |
| `Core/Models/` | Scheibe, Serie, Treffer | [Modelle](./core/models) |
| `Core/Services/SettingsService.cs` | `settings.json` | [Einstellungen](./core/settings) |
| `Core/Services/PayloadBuilder.cs` | JSON an den Server | [Payload](./core/payload) |
| `Core/Services/Sync*`, `ServerClient.cs` | Sync-Lauf, Automatik, HTTP | [Synchronisation](./sync/), [Automatik](./sync/scheduler), [Was gesendet wird](./sync/server-requests) |
| `Core/Data/SyncStore.cs` | `sync.db` | [Lokaler Store](./sync/store) |
| `Desktop/Program.cs`, `App.axaml.cs` | Programmstart | [ShotPost.Desktop](./desktop/#programmstart) |
| `Desktop/ViewModels/MainViewModel.cs` | Seitenwechsel | [Navigation](./desktop/navigation) |
| `Desktop/Views/`, `ViewModels/` | Startseite, Tag nachsenden, Meyton-Daten | [Seiten](./desktop/pages) |
| `Desktop/ViewModels/SettingsViewModel.cs`, `ThemeService.cs` | Einstellungsseite, Hauptfarbe | [Einstellungen & Theme](./desktop/settings-theme) |
| `Desktop/App.axaml`, `MainWindow.axaml.cs` | Styles, schmales Fenster | [Layout & Styles](./desktop/layout-styles) |

`Core/` = `src/ShotPost/ShotPost.Core/`, `Desktop/` = `src/ShotPost/ShotPost.Desktop/`.

## Programmstart in Kürze

`Program.Main` startet Avalonia, `App` baut von Hand die Services (`SettingsService`,
`SyncService`, `SyncScheduler`) und das `MainViewModel` – **ohne DI-Container**. Nach dem
Ladebildschirm startet der automatische Sync. Details unter [Programmstart](./desktop/#programmstart).

## Grundsätze

- **Nur lesend:** Auf die Meyton-Datenbank laufen ausschließlich `SELECT`s. Was schon gesendet
  wurde, merkt sich ShotPost im eigenen [Sync-Store](./sync/store).
- **Kein Nutzer-Input im SQL:** Tabellen- und Spaltennamen stammen aus festen Listen, Werte gehen
  als Parameter.
- **Feature-Erkennung statt Versionsnummer:** Die SSMDB2 kennt ihre Version nicht – geprüft wird,
  welche Spalten existieren (siehe [Schemaversionen](./core/schema-versions)).
