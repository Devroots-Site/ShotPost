# Oberfläche & Navigation

## Seiten

| ViewModel | View | Aufgabe |
| --- | --- | --- |
| `MainViewModel` | `MainWindow` | Fenster mit Navigation, hält die aktuelle Seite |
| `LoadingViewModel` | `LoadingView` | Ladebildschirm beim Start |
| `HomeViewModel` | `HomeView` | Startseite: Sync-Dashboard |
| `SyncViewModel` | `SyncView` | Reiter „Sync manuell triggern": einen Tag ansehen und senden |
| `DatabaseViewModel` | `DatabaseView` | Tabellen der SSMDB2 ansehen |
| `SettingsViewModel` | `SettingsView` | Einstellungen in fünf Reitern |

## Navigation

`MainViewModel.CurrentView` enthält das ViewModel der aktuellen Seite. Das `MainWindow` bindet
ein `ContentControl` daran; der [`ViewLocator`](/framework/#viewlocator) erzeugt die passende View.

```csharp
[RelayCommand]
private void ShowSettings() => CurrentView = _settings;
```

- Die ViewModels der Seiten werden **einmal** erzeugt und wiederverwendet – ihr Zustand bleibt
  beim Wechsel erhalten.
- `IsHomeActive`, `IsSyncActive`, `IsDatabaseActive`, `IsSettingsActive` markieren den aktiven Eintrag.
- Solange der Ladebildschirm läuft, ist die Navigation ausgeblendet (`IsNavigationVisible`).
- Beim Öffnen laden die Seiten ihren Stand: `HomeViewModel.RefreshAsync`,
  `SyncViewModel.ActivateAsync`, `DatabaseViewModel.LoadAsync`.
- Beim Verlassen (`OnCurrentViewChanged`): Die Einstellungen verwerfen ungespeicherte Eingaben
  samt Farbvorschau (`SettingsViewModel.DiscardUnsaved`), die Sync-Seite merkt sich, dass sie
  nicht mehr sichtbar ist (`SyncViewModel.Deactivate`).

### Sprung in die Datenbank-Einstellungen

Fehlen Zugangsdaten oder schlägt die Verbindung fehl, zeigt die Datenbank-Ansicht einen Button zu
den Einstellungen. Dafür bekommt `DatabaseViewModel` eine `Action` übergeben, die den Reiter
„Datenbank" auswählt.

::: warning Reiter-Reihenfolge
`SettingsViewModel.DatabaseTabIndex` (aktuell `4`) muss zur Position des Reiters im `TabControl`
von `SettingsView.axaml` passen. Wer Reiter umsortiert, passt die Konstante an.
:::

## Startseite (Dashboard)

Karten in einem `WrapPanel` (brechen bei schmalem Fenster um):

| Karte | Inhalt |
| --- | --- |
| Letzter Sync | Zeitpunkt, Status-Badge, Auslöser/Tag/Dauer, Fehlertext |
| Nächster Sync | Uhrzeit + Countdown (`DispatcherTimer`, 1 s) aus `SyncScheduler.NextRunAt` |
| Was wurde gesynct | Zahlen des letzten Laufs (neu, aktualisiert, unverändert, zurückgestellt, offen, Serien, Treffer) |
| Heute | Anzahl der heutigen Scheiben im Sync-Store |

Darunter in voller Breite: **Verlauf** (die letzten 10 Läufe). Jeder Eintrag besteht aus zwei Zeilen – oben
Zeit, Auslöser und Status-Badge (in einem `WrapPanel`), darunter Tage und Ergebnis –, damit auch
bei schmalem Fenster alles lesbar bleibt.

Darüber „Jetzt synchronisieren" (heute) und – nur nach einem Fehlschlag – **„Sync neu starten"**
(`SyncService.RetryLastAsync`, gleiche Tage). Ist der Sync nicht eingerichtet
(`SyncService.CheckConfiguration`), erscheint ein Hinweis mit Button zu den Einstellungen; beide
Sync-Buttons sind dann deaktiviert, und „Nächster Sync" zeigt statt eines Countdowns „Startet,
sobald der Sync eingerichtet ist."

Die ViewModels hören auf die Events von `SyncService` (`RunStarted`, `Progress`, `RunCompleted`)
und `SyncScheduler.Changed` und aktualisieren sich über `Dispatcher.UIThread.Post`.

## Sync manuell triggern

`CalendarDatePicker` (Standard: heute) → `SyncService.PlanAsync` füllt ein DataGrid mit allen
Scheiben des Tages und ihrem [Zustand](./sync#zustande-einer-scheibe). „Tag synchronisieren" sendet
neue und geänderte, mit „Alles neu senden" auch unveränderte Scheiben. Danach wird die Vorschau
neu geladen.

- Endet ein anderer Lauf (Automatik, „Jetzt synchronisieren"), während die Seite offen ist, lädt
  sie die Vorschau ebenfalls neu.
- Ein geleertes Datumsfeld springt zurück auf heute.
- „Zu den Einstellungen" erscheint nur, wenn die Einstellungen helfen (`ShowSettingsHint`): Sync
  nicht eingerichtet oder Datenbankzugriff gescheitert – nicht etwa bei HTTP-Fehlern.

## Datenbank-Ansicht

`DatabaseViewModel.LoadAsync` ist der zentrale Ablauf:

- bricht einen noch laufenden Ladevorgang ab (`CancellationTokenSource`),
- prüft, ob Host, Benutzer und Datenbankname gesetzt sind (`IsConfigured`),
- lädt eine Seite über [`SsmdbReader.ReadPageAsync`](./datenzugriff) mit 30 s Zeitlimit,
- springt auf die letzte vorhandene Seite, falls die Tabelle inzwischen geschrumpft ist.

Seitengrößen: 100, 1000 oder alle. Ein Wechsel von Tabelle oder Seitengröße lädt ab Seite 1 neu.

## Responsives Layout

`MainWindow.axaml.cs` setzt unter **760 px** Fensterbreite die Klasse `compact` am Fenster.
Styles mit `Window.compact …` verschieben dann die Navigation nach oben und verkleinern Abstände.

## Gemeinsame Styles

In `App.axaml` definiert und in allen Views nutzbar:

| Klasse | Wirkung |
| --- | --- |
| `pageTitle` | Seitenüberschrift |
| `pageHeader`, `pageSide`, `tabPage`, `footer` | einheitliche Seitenabstände |
| `primary` (Button) | Hauptaktion in der Hauptfarbe |
| `card`, `cardTitle` (Border/TextBlock) | Karte mit Rahmen und Überschrift |
| `hint`, `label`, `error`, `value` (TextBlock) | Hinweistext, Feldbeschriftung, Fehler, große Kennzahl |
| `badge` + `ok`/`fail` (Border) | Status-Kennzeichen grün/rot |

::: tip Farben immer als DynamicResource
Die `Brand…`-Ressourcen werden zur Laufzeit vom [`ThemeService`](./einstellungen#theme)
überschrieben. Mit `StaticResource` würde eine View die Farbänderung nicht mitbekommen.
:::
