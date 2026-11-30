# Einstellungen

`Core/Services/SettingsService.cs` liest und schreibt `Core/Models/AppSettings.cs` als JSON.
Die Einstellungsseite und die Hauptfarbe sind unter [Einstellungen & Theme](../desktop/settings-theme)
beschrieben.

## Speicherung

```text
%AppData%\ShotPost\settings.json
```

- `Load()` liefert bei fehlender oder defekter Datei die **Standardwerte** – es wirft nicht.
  `null`-Werte und ungültige Zahlen ersetzt `AppSettings.Normalize()` durch die Standardwerte.
- Ist die Datei kein gültiges JSON, legt `Load()` eine Sicherung `settings.json.defekt` an und
  setzt `LoadError`. Die Einstellungsseite zeigt diesen Hinweis als Fehler an, damit das nächste
  Speichern die alte Konfiguration nicht unbemerkt ersetzt.
- `Save()` legt den Ordner bei Bedarf an, schreibt erst `settings.json.tmp` und ersetzt dann die
  Datei (nie halb geschrieben). Lesen und Schreiben laufen unter einem Lock, weil Scheduler und
  Sync die Datei von anderen Threads lesen. Danach löst `Save()` das Event `Saved` aus (der
  [`SyncScheduler`](../sync/scheduler) liest dann Intervall und Schalter neu).
- Ein zweiter Konstruktor nimmt einen anderen Dateipfad, z. B. für Tests.
- Nach einer frischen Installation löscht `InstallationService` die Datei vor dem ersten
  `Load()`, bei einem Update bleibt sie (siehe [Installer](/getStarted/installer#einstellungen-bei-neuinstallation-und-update)).

::: warning Passwort im Klartext
Das Datenbank-Passwort und der Wert des Server-Headers stehen unverschlüsselt in der Datei. Unter
Windows schützt `%AppData%` die Datei per ACL; unter Linux/macOS legt `Save()` Ordner und Datei
nur für den eigenen Benutzer an (`0700`/`0600`).
:::

## Inhalt von AppSettings

| Gruppe | Properties |
| --- | --- |
| Zielserver | `ServerUrl`, `ServerHeaderName`, `ServerHeaderValue` (optionaler Header) |
| Welche Tabellen | `SendScheiben`, `SendSerien`, `SendTreffer`, `SendProbeschuesse` |
| Welche Felder | `ScheibenFelder`, `SerienFelder`, `TrefferFelder` (`null` = alle) |
| Darstellung | `PrimaryColor` (Standard `#2563EB`) |
| Synchronisation | `AutoSyncEnabled` (Standard an), `SyncIntervalMinutes` (Standard 5) |
| Datenbank | `DbHost`, `DbPort`, `DbUser`, `DbPassword`, `DbName` |

Alte `settings.json`-Dateien bleiben lesbar: fehlende Werte erhalten den Standardwert.

## Eine neue Einstellung hinzufügen

1. Property mit Standardwert in `AppSettings`
2. `[ObservableProperty]` im `SettingsViewModel`
3. In `Apply` (laden) **und** `ToSettings` (speichern) ergänzen
4. Eingabefeld im passenden Reiter von `SettingsView.axaml`

Schritte 2–4 betreffen die Oberfläche – siehe [SettingsViewModel](../desktop/settings-theme#settingsviewmodel).
