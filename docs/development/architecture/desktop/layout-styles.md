# Layout & Styles

## Responsives Layout

`MainWindow.axaml.cs` setzt unter **760 px** Fensterbreite die Klasse `compact` am Fenster.
Styles mit `Window.compact …` verschieben dann die Navigation nach oben, blenden den Titel aus
(damit alle Einträge ab der Mindestbreite von 480 px passen) und verkleinern Abstände.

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
Die `Brand…`-Ressourcen werden zur Laufzeit vom [`ThemeService`](./settings-theme#theme)
überschrieben. Mit `StaticResource` würde eine View die Farbänderung nicht mitbekommen.
:::
