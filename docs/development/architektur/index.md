# Architektur im Überblick

ShotPost folgt dem **MVVM-Muster**: Views zeigen an, ViewModels halten Zustand und Befehle,
darunter liegen Services und der Datenzugriff.

```text
┌──────────────────────────────────────────────────────────┐
│ Views (XAML)            MainWindow, HomeView, …          │
└──────────────▲───────────────────────────────────────────┘
               │ Bindings
┌──────────────┴───────────────────────────────────────────┐
│ ViewModels              MainViewModel, HomeViewModel,    │
│                         SyncViewModel, …                 │
└───────┬──────────────────────────────┬───────────────────┘
        │                              │
┌───────▼──────────────┐   ┌───────────▼───────────────────┐
│ Services             │   │ Data                          │
│ SettingsService      │   │ SsmdbReader → SchemaDetector  │
│ ThemeService         │   │ → SsmdbQueries → Dapper       │
│ PayloadBuilder       │   │ SyncStore (SQLite)            │
│ SyncService/Scheduler│   │                               │
│ ServerClient ──► Server   │                               │
└───────┬──────────────┘   └──────┬────────────────┬───────┘
        │                         │                │
 settings.json      Meyton-Datenbank (SSMDB2)   sync.db
```

Models (`Scheibe`, `Serie`, `Treffer`, `AppSettings`, `SyncRun`, `SyncItem`) werden von allen
Schichten genutzt.

**Projekte:** Views, ViewModels und `ThemeService` liegen in `ShotPost.Desktop` (Avalonia).
Models, Data und die übrigen Services liegen in `ShotPost.Core` – ohne Avalonia, damit auch das
[TestKit](/getStarted/testkit) sie nutzen kann. Siehe [Projektstruktur](/getStarted/projektstruktur).

## Programmstart

1. `Program.Main` konfiguriert Avalonia und startet die Desktop-Lebensdauer.
2. `App.OnFrameworkInitializationCompleted`:
   - ruft `InstallationService.ResetIfFreshInstall()` auf: nach einer frischen Installation
     werden alte Einstellungen und Sync-Verlauf verworfen (siehe [Installer](/getStarted/installer#einstellungen-bei-neuinstallation-und-update)),
   - erstellt den `SettingsService` und wendet die gespeicherte Hauptfarbe an,
   - erstellt `SyncService` (mit `SyncStore`) und `SyncScheduler`; beim Beenden wird der Scheduler gestoppt,
   - erstellt `MainViewModel` und setzt es als `DataContext` des `MainWindow`,
   - ruft `InitializeAsync()` auf: kurzer Ladebildschirm (lädt dabei den letzten Sync-Lauf),
     startet den [automatischen Sync](./sync#automatik), danach die Startseite.

::: info Kein DI-Container
Abhängigkeiten werden von Hand über Konstruktoren durchgereicht (`MainViewModel` bekommt
`SettingsService`, `SyncService` und `SyncScheduler` und gibt sie an die Unter-ViewModels weiter). Die parameterlosen Konstruktoren
der ViewModels existieren nur für die Design-Vorschau in der IDE.
:::

## Grundsätze

- **Nur lesend:** Auf die Meyton-Datenbank laufen ausschließlich `SELECT`s. Was schon gesendet
  wurde, merkt sich ShotPost im eigenen [Sync-Store](./sync#lokaler-store-sqlite).
- **Kein Nutzer-Input im SQL:** Tabellen- und Spaltennamen stammen aus festen Listen, Werte gehen
  als Parameter.
- **Feature-Erkennung statt Versionsnummer:** Die SSMDB2 kennt ihre Version nicht – geprüft wird,
  welche Spalten existieren.

## Die Bereiche im Detail

- [Oberfläche & Navigation](./oberflaeche)
- [Datenzugriff (SSMDB2)](./datenzugriff)
- [Modelle](./modelle)
- [Einstellungen & Theme](./einstellungen)
- [Payload](./payload)
- [Synchronisation](./sync)
