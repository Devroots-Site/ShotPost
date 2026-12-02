---
code:
  - text: Einstellungsdatei
    path: src/ShotPost/ShotPost.Core/Services/SettingsService.cs
  - text: Sync-Stand und Verlauf
    path: src/ShotPost/ShotPost.Core/Data/SyncStore.cs
  - text: Zurücksetzen bei Neuinstallation
    path: src/ShotPost/ShotPost.Core/Services/InstallationService.cs
---

# Datenordner

Alles, was ShotPost sich merkt, liegt in einem Ordner des angemeldeten Benutzers, getrennt vom
Programm. Ein Update ändert daran nichts.

| System | Datenordner |
| --- | --- |
| Windows | `%AppData%\ShotPost` (also `C:\Users\<Name>\AppData\Roaming\ShotPost`) |
| Linux | `~/.config/ShotPost` |
| macOS | `~/.config/ShotPost` |

## Inhalt

| Datei / Ordner | Inhalt |
| --- | --- |
| `settings.json` | Alle Einstellungen als Text, auch Passwort und Zugangsschlüssel (unverschlüsselt) |
| `settings.json.defekt` | Sicherung einer beschädigten Einstellungsdatei (nur wenn das einmal passiert ist) |
| `sync.db` | Gesendeter Stand je Scheibe und Verlauf aller Sync-Läufe (SQLite-Datenbank) |
| `logs/` | [Logdateien](./logs), eine pro Tag |
| `install.id` | Kennung der Installation, damit ShotPost Update und Neuinstallation unterscheidet |

## Typische Handgriffe

ShotPost vorher schließen.

| Ziel | Vorgehen |
| --- | --- |
| Einstellungen auf einen anderen Rechner übernehmen | `settings.json` in den Datenordner des anderen Rechners kopieren |
| Einstellungen komplett zurücksetzen | `settings.json` löschen; ShotPost startet wie bei der Ersteinrichtung |
| Beschädigte Einstellungen wiederherstellen | `settings.json.defekt` prüfen, reparieren und als `settings.json` speichern |
| Alles erneut an den Server senden | `sync.db` löschen. Dabei geht auch der Verlauf verloren. Für einzelne Tage reicht [Tag nachsenden](../guide/resend-day) mit „Alles neu senden“. |

::: warning Datenschutz
`settings.json` enthält das Passwort der Meyton-Datenbank und gegebenenfalls den
Zugangsschlüssel des Servers. Die Datei nicht ungeprüft weitergeben, etwa beim Melden eines
Fehlers. Die Logdateien enthalten diese Angaben nicht.
:::

Die `sync.db` lässt sich bei Bedarf mit einem SQLite-Programm (z. B.
[DB Browser for SQLite](https://sqlitebrowser.org/)) öffnen. Die Tabelle `SyncRuns` enthält jeden
Lauf mit Zeit, Ergebnis und Fehlermeldung (Spalte `Fehler`), auch ältere als die zehn auf der
Startseite.
