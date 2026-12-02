# Einstellungen & Theme

Oberfläche der Einstellungen (`ViewModels/SettingsViewModel.cs`, `Views/SettingsView.axaml`) und die
Hauptfarbe (`Services/ThemeService.cs`). Speicherung und Inhalt von `AppSettings` stehen unter
[Einstellungen](../core/settings) in ShotPost.Core.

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

Der Reiter Synchronisation enthält zusätzlich die Karte „Protokoll“: Pfad der
[Logdatei](../core/#logdatei-applog) (`x:Static s:AppLog.Directory`) und „Log-Ordner öffnen“
(`OpenLogFolderCommand`, `Process.Start` mit `UseShellExecute`; öffnet Explorer, Finder bzw.
`xdg-open`). Schlägt das fehl, steht der Grund in `LogFolderError`.

Sind Scheiben, Serien und Treffer alle ausgeschaltet, gilt der Sync als nicht eingerichtet (siehe
[Synchronisation](../sync/#ablauf-eines-laufs)).

Eine neue Einstellung hinzufügen: siehe [Einstellungen](../core/settings#eine-neue-einstellung-hinzufugen).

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

Wie die Farben in XAML eingebunden werden: [Layout & Styles](./layout-styles#gemeinsame-styles).
