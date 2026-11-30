# Einstellungen & Theme

## Speicherung

`SettingsService` liest und schreibt `AppSettings` als JSON:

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
  [`SyncScheduler`](./sync#automatik) liest dann Intervall und Schalter neu).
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

## SettingsViewModel

Die Einstellungsseite arbeitet auf einer **Kopie**: Änderungen landen erst mit „Speichern" in der
Datei.

| Methode | Aufgabe |
| --- | --- |
| `Apply(AppSettings)` | Werte aus der Datei in die Oberfläche übernehmen |
| `ToSettings()` | aktuellen Stand der Eingaben als `AppSettings` (für Speichern und Payload-Vorschau) |
| `Save` | prüfen (URL-Schema, Port 1–65535, Header) und speichern |
| `Reset` | Button „Änderungen verwerfen“: zurück zum gespeicherten Stand |
| `Leave()` / `Enter()` | beim Verlassen/Öffnen der Seite (`MainViewModel`): Farbvorschau zurücksetzen bzw. wieder anwenden; Eingaben bleiben erhalten |
| `TestDatabaseAsync` | Verbindung mit den **eingegebenen** Werten testen (10 s Zeitlimit) |

Die Reiter der Seite in Einrichtungsreihenfolge: Datenbank · Server · Synchronisation · Daten · Darstellung.
In der Oberfläche heißt der Header „Zugangsschlüssel (optional)“ mit den Feldern „Feldname“ und „Schlüssel“.

Ein erfolgreicher Verbindungstest erinnert daran, dass erst „Speichern“ die Zugangsdaten übernimmt.

Prüfungen beim Speichern des Server-Headers:

- Der Name darf nur Token-Zeichen nach [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110#name-tokens)
  enthalten (keine Leerzeichen, kein `:`, keine Umlaute). `Content-…`-Header sind nicht erlaubt,
  die setzt ShotPost selbst.
- Der Wert darf keinen Zeilenumbruch enthalten.
- Geht ein Header über `http://` an einen anderen Rechner, wird trotzdem gespeichert, aber mit
  dem Hinweis, dass er unverschlüsselt übertragen wird.

Sind Scheiben, Serien und Treffer alle ausgeschaltet, gilt der Sync als nicht eingerichtet (siehe
[Synchronisation](./sync#ablauf-eines-laufs)).

### Eine neue Einstellung hinzufügen

1. Property mit Standardwert in `AppSettings`
2. `[ObservableProperty]` im `SettingsViewModel`
3. In `Apply` (laden) **und** `ToSettings` (speichern) ergänzen
4. Eingabefeld im passenden Reiter von `SettingsView.axaml`

Alte `settings.json`-Dateien bleiben lesbar: fehlende Werte erhalten den Standardwert.

## Theme

`ThemeService.ApplyPrimaryColor` leitet aus der Hauptfarbe alle `Brand…`-Ressourcen ab
(dunklere und hellere Variante, Verlauf für die Navigation) und setzt sie in
`Application.Current.Resources`.

- Beim Start wendet `App` die gespeicherte Farbe an.
- In den Einstellungen wirkt eine Farbänderung **sofort als Vorschau**; dauerhaft wird sie erst
  mit „Speichern". Wer die Seite ohne Speichern verlässt, bekommt wieder die gespeicherte Farbe
  (`Leave`); beim Zurückkehren gilt die Vorschau wieder (`Enter`). Ungespeicherte Eingaben bleiben stehen.
- Die Standardwerte der Ressourcen stehen in `App.axaml`.

Neue Ressourcen, die der Hauptfarbe folgen sollen, müssen an beiden Stellen ergänzt werden:
Standardwert in `App.axaml`, Berechnung im `ThemeService`.
