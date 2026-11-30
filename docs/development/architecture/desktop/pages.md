# Seiten

Die drei Arbeitsseiten der App. Die Einstellungsseite steht unter [Einstellungen & Theme](./settings-theme), der Seitenwechsel unter [Navigation](./navigation).

## Startseite (Dashboard)

Karten in einem `WrapPanel` (brechen bei schmalem Fenster um):

| Karte | Inhalt |
| --- | --- |
| Letzter Sync | Zeitpunkt, Status-Badge, Auslöser/Tag/Dauer, Fehlertext; bei Fehler zusätzlich „Zuletzt erfolgreich" aus dem Verlauf |
| Nächster Sync | Uhrzeit + Countdown (`DispatcherTimer`, 1 s) aus `SyncScheduler.NextRunAt`, Hinweis „solange ShotPost geöffnet ist" |
| Ergebnis des letzten Syncs | Zahlen des letzten Laufs (neu, aktualisiert, unverändert, zurückgestellt, nicht angekommen, Serien, Treffer) |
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

## Tag nachsenden

`CalendarDatePicker` (Standard: heute) → `SyncService.PlanAsync` füllt ein DataGrid mit allen
Scheiben des Tages und ihrem [Zustand](../sync/#zustande-einer-scheibe). „Tag synchronisieren" sendet
neue und geänderte, mit „Alles neu senden" auch unveränderte Scheiben. Danach wird die Vorschau
neu geladen und „Alles neu senden" wieder ausgeschaltet. Während ein Sync läuft, steht ein Hinweis
neben den gesperrten Buttons.

- Endet ein anderer Lauf (Automatik, „Jetzt synchronisieren"), während die Seite offen ist, lädt
  sie die Vorschau ebenfalls neu.
- Ein geleertes Datumsfeld springt zurück auf heute.
- „Zu den Einstellungen" erscheint nur, wenn die Einstellungen helfen (`ShowSettingsHint`): Sync
  nicht eingerichtet oder Datenbankzugriff gescheitert – nicht etwa bei HTTP-Fehlern.

## Meyton-Daten

`DatabaseViewModel.LoadAsync` ist der zentrale Ablauf:

- bricht einen noch laufenden Ladevorgang ab (`CancellationTokenSource`),
- prüft, ob Host, Benutzer und Datenbankname gesetzt sind (`IsConfigured`),
- lädt eine Seite über [`SsmdbReader.ReadPageAsync`](../core/data-access) mit 30 s Zeitlimit,
- springt auf die letzte vorhandene Seite, falls die Tabelle inzwischen geschrumpft ist.

Seitengrößen: 100, 1000 oder alle. Ein Wechsel von Tabelle oder Seitengröße lädt ab Seite 1 neu.
