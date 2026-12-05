---
code:
  - text: Ansicht
    path: src/ShotPost/ShotPost.Desktop/Views/SettingsView.axaml
  - text: Logik der Seite
    path: src/ShotPost/ShotPost.Desktop/ViewModels/SettingsViewModel.cs
  - text: Gespeicherte Werte
    path: src/ShotPost/ShotPost.Core/Models/AppSettings.cs
---

# Einstellungen

Die Einstellungen sind auf fünf Reiter verteilt:

| Reiter | Inhalt |
| --- | --- |
| [Datenbank](./database) | Zugang zur Meyton-Datenbank, Verbindungstest |
| [Server](./server) | Ziel-Adresse und optionaler Zugangsschlüssel |
| [Synchronisation](./sync) | Automatischer Sync an/aus, Abstand, Protokoll (Logdateien) |
| [Daten](./data) | Welche Tabellen und Felder gesendet werden |
| [Darstellung](./appearance) | Hauptfarbe der App |

## Speichern und verwerfen

Änderungen gelten erst nach **„Speichern“** unten auf der Seite. Die Meldung daneben bestätigt
das Speichern oder nennt einen Fehler, z. B. „Die Server-Adresse muss mit http:// oder https://
beginnen.“

**„Änderungen verwerfen“** setzt alle Eingaben auf den zuletzt gespeicherten Stand zurück.

Wer die Einstellungen ohne Speichern verlässt, verliert nichts: Die Eingaben bleiben bis zum
Speichern oder Verwerfen stehen. Nur die Farbvorschau wird beim Verlassen zurückgenommen.

## Wo die Einstellungen liegen

Gespeichert wird in der Datei `settings.json` im [Datenordner](../help/data-folder). Passwort
und Zugangsschlüssel stehen dort **unverschlüsselt**. Unter Linux und macOS kann nur der
eigene Benutzer die Datei lesen.

Ist die Datei beschädigt, startet ShotPost mit den Standardwerten, legt eine Sicherung als
`settings.json.defekt` an und zeigt das in den Einstellungen an.
