# ShotPost.Desktop

`src/ShotPost/ShotPost.Desktop/` ist die Avalonia-App. Sie referenziert
[ShotPost.Core](../core/) und enthält nur, was die Oberfläche braucht.

| Datei / Ordner | Inhalt | Seite |
| --- | --- | --- |
| `Program.cs` | Einstieg, konfiguriert Avalonia | [Programmstart](#programmstart) |
| `App.axaml(.cs)` | Startlogik, gemeinsame Styles und `Brand…`-Ressourcen | [Programmstart](#programmstart), [Layout & Styles](./layout-styles) |
| `ViewLocator.cs` | findet zur ViewModel-Klasse die View (`XyzViewModel` → `Views/XyzView`) | [Framework](/framework/#viewlocator) |
| `ViewModels/` | Zustand und Befehle der Seiten (CommunityToolkit.Mvvm) | [Navigation](./navigation), [Seiten](./pages) |
| `Views/` | XAML der Seiten und das `MainWindow` | [Seiten](./pages) |
| `Services/ThemeService.cs` | leitet aus der Hauptfarbe die `Brand…`-Ressourcen ab | [Einstellungen & Theme](./settings-theme#theme) |

## Seiten

| ViewModel | View | Aufgabe |
| --- | --- | --- |
| `MainViewModel` | `MainWindow` | Fenster mit Navigation, hält die aktuelle Seite |
| `LoadingViewModel` | `LoadingView` | Ladebildschirm beim Start |
| `HomeViewModel` | `HomeView` | Startseite: Sync-Dashboard |
| `SyncViewModel` | `SyncView` | Seite „Tag nachsenden": einen Tag ansehen und senden |
| `DatabaseViewModel` | `DatabaseView` | Seite „Meyton-Daten": Tabellen der SSMDB2 ansehen |
| `SettingsViewModel` | `SettingsView` | Einstellungen in fünf Reitern |

Details: [Seiten](./pages), [Einstellungen & Theme](./settings-theme).
Wie eine neue Seite dazukommt, steht im [Rezept: neue Seite](/framework/new-page).

## Programmstart

1. `Program.Main` hängt unbehandelte Ausnahmen (`AppDomain`, `TaskScheduler`) an die
   [Logdatei](../core/#logdatei-applog), konfiguriert Avalonia und startet die Desktop-Lebensdauer.
2. `App.OnFrameworkInitializationCompleted`:
   - räumt alte Logdateien auf und loggt Version, Betriebssystem und Datenordner,
   - ruft `InstallationService.ResetIfFreshInstall()` auf: nach einer frischen Installation
     werden alte Einstellungen und Sync-Verlauf verworfen (siehe [Installer](/getStarted/installer#einstellungen-bei-neuinstallation-und-update)),
   - erstellt den `SettingsService` und wendet die gespeicherte Hauptfarbe an,
   - erstellt `SyncService` (mit `SyncStore`) und `SyncScheduler`; beim Beenden wird der Scheduler gestoppt,
   - erstellt `MainViewModel` und setzt es als `DataContext` des `MainWindow`,
   - ruft `InitializeAsync()` auf: kurzer Ladebildschirm (lädt dabei den letzten Sync-Lauf),
     startet den [automatischen Sync](../sync/scheduler), danach die Startseite.

::: info Kein DI-Container
Abhängigkeiten werden von Hand über Konstruktoren durchgereicht (`MainViewModel` bekommt
`SettingsService`, `SyncService` und `SyncScheduler` und gibt sie an die Unter-ViewModels weiter).
Die parameterlosen Konstruktoren der ViewModels existieren nur für die Design-Vorschau in der IDE.
:::
