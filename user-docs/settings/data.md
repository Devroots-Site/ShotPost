---
code:
  - text: Ansicht (Reiter Daten)
    path: src/ShotPost/ShotPost.Desktop/Views/SettingsView.axaml
  - text: Feldauswahl je Tabelle
    path: src/ShotPost/ShotPost.Desktop/ViewModels/DataTableViewModel.cs
  - text: Aufbau des gesendeten Objekts
    path: src/ShotPost/ShotPost.Core/Services/PayloadBuilder.cs
---

# Einstellungen › Daten

Hier wird festgelegt, was beim Server ankommt: welche Tabellen und welche Felder je Tabelle.

![Reiter Daten](/screenshots/settings-data.png)

## Tabellen

| Tabelle | Inhalt |
| --- | --- |
| Scheiben | Ein Ergebnis je Schütze und Scheibe |
| Serien | Summen je Serie |
| Treffer | Jeder einzelne Schuss |

Der Schalter neben dem Tabellennamen schaltet die ganze Tabelle an oder aus. Ist sie aus, steht
dort „Wird nicht gesendet“. Ist sie an, steht dort, wie viele Felder ausgewählt sind, z. B.
„31 von 31 Feldern“. Mindestens eine Tabelle muss an sein, sonst meldet die Startseite
„Es ist keine Tabelle zum Senden ausgewählt.“

## Felder

Jedes Feld lässt sich einzeln an- oder abwählen. „Alle“ und „Keine“ wählen alle Felder einer
Tabelle auf einmal an oder ab.

Ausgegraute Felder (z. B. `ScheibenID`) sind Schlüsselfelder. Sie werden immer gesendet, damit
der Server Scheiben, Serien und Treffer einander zuordnen kann.

## Optionen

**„Probeschüsse mitsenden“** (Standard: aus): Ist der Schalter an, gehen auch die Probeschüsse
als Treffer an den Server.

## Vorschau des gesendeten Objekts

Der aufklappbare Bereich „Vorschau des gesendeten Objekts“ zeigt, wie eine Übertragung mit der
aktuellen Auswahl aufgebaut ist. Diese Ansicht ist für Absprachen mit dem Server-Betreiber
gedacht.

::: info Auswahl geändert – was passiert?
Ändert sich die Feldauswahl, ändert sich auch der Inhalt jeder Scheibe. Wird ein Tag danach
erneut synchronisiert, gehen alle seine Scheiben als „Geändert“ noch einmal an den Server.
:::
