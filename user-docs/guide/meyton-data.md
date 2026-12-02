---
code:
  - text: Ansicht
    path: src/ShotPost/ShotPost.Desktop/Views/DatabaseView.axaml
  - text: Logik der Seite
    path: src/ShotPost/ShotPost.Desktop/ViewModels/DatabaseViewModel.cs
  - text: Lesen aus der SSMDB2
    path: src/ShotPost/ShotPost.Core/Data/SsmdbReader.cs
---

# Meyton-Daten

Diese Seite zeigt die Einträge der Meyton-Datenbank so, wie ShotPost sie liest. Damit lässt sich
prüfen, ob die Verbindung stimmt und ob ein Ergebnis überhaupt in der Datenbank steht.

![Meyton-Daten](/screenshots/database.png)

## Bedienung

| Element | Wirkung |
| --- | --- |
| „Aktualisieren“ | Lädt den aktuellen Stand aus der Datenbank |
| Reiter Scheiben / Serien / Treffer | Wählt die Tabelle |
| Spaltenkopf | Sortiert nach dieser Spalte, Spaltenbreite per Ziehen änderbar |
| „Zeilen pro Seite“ | 100, 1000 oder „Alle“ |
| „Zurück“ / „Weiter“ | Blättert seitenweise, rechts daneben Seite und Anzahl der Einträge |

Neben den Reitern steht, mit welcher Datenbank ShotPost verbunden ist, welche SSMDB2-Version
erkannt wurde und wann zuletzt geladen wurde (z. B. „SSMDB2 @ 192.168.0.10:3306 · SSMDB2 V9 oder
neuer · Stand 14:57:50“).

Die Seite ist nur zum Ansehen. Es lässt sich nichts bearbeiten oder löschen.

## Keine Datenbank verbunden

Ist die Datenbank nicht eingerichtet oder nicht erreichbar, erscheint „Keine Datenbank verbunden“
mit der Ursache. „Zu den Einstellungen“ öffnet den Reiter **Datenbank**.

![Meyton-Daten ohne Verbindung](/screenshots/database-not-configured.png)
