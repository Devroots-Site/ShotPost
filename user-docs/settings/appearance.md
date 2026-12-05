---
code:
  - text: Ansicht (Reiter Darstellung)
    path: src/ShotPost/ShotPost.Desktop/Views/SettingsView.axaml
  - text: Anwenden der Farbe
    path: src/ShotPost/ShotPost.Desktop/Services/ThemeService.cs
---

# Einstellungen › Darstellung

![Reiter Darstellung](/screenshots/settings-appearance.png)

## Hauptfarbe

Die Hauptfarbe bestimmt die Navigation, den Ladebildschirm, Hauptschaltflächen und
Fortschrittsbalken.

- Die runden Felder sind feste Farben: Blau (Standard), Grün, Rot, Orange, Violett und Grau.
- Das Feld mit dem Pfeil öffnet einen Farbwähler für eine beliebige Farbe.

Die Farbe wird sofort als Vorschau angezeigt und erst mit **„Speichern“** übernommen. Ohne
Speichern springt sie beim Verlassen der Einstellungen auf die gespeicherte Farbe zurück.

Helles oder dunkles Design lässt sich in ShotPost nicht einstellen; die App folgt dem
Betriebssystem.
