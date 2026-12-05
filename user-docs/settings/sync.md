---
code:
  - text: Ansicht (Reiter Synchronisation)
    path: src/ShotPost/ShotPost.Desktop/Views/SettingsView.axaml
  - text: Automatischer Sync
    path: src/ShotPost/ShotPost.Core/Services/SyncScheduler.cs
  - text: Logdatei
    path: src/ShotPost/ShotPost.Core/Services/AppLog.cs
---

# Einstellungen › Synchronisation

![Reiter Synchronisation](/screenshots/settings-sync.png)

## Automatischer Sync

| Einstellung | Wirkung | Standard |
| --- | --- | --- |
| „Heutige Ergebnisse automatisch senden“ | Schaltet den automatischen Sync an oder aus | An |
| Abstand | „Jede Minute“, „Alle 2 Minuten“, „Alle 5 Minuten“, „Alle 10 Minuten“, „Alle 15 Minuten“, „Alle 30 Minuten“ oder „Jede Stunde“ | Alle 5 Minuten |

Gesendet werden die neuen und geänderten Scheiben des heutigen Tages, **solange ShotPost
geöffnet ist**. Nach dem Speichern gilt der neue Abstand sofort; die Startseite zeigt die
nächste Uhrzeit.

Ist der automatische Sync aus, sendet ShotPost nur über „Jetzt synchronisieren“ auf der
[Startseite](../guide/home) oder über [Tag nachsenden](../guide/resend-day).

Wie der automatische Sync verpasste Tage nachholt, steht unter
[So arbeitet der Sync](../sync-explained).

## Protokoll

ShotPost schreibt jeden Sync, jeden Verbindungsfehler und unerwartete Fehler in eine Logdatei
pro Tag. Der Bereich zeigt den Ordner der Logdateien; **„Log-Ordner öffnen“** öffnet ihn im
Explorer, Finder bzw. Dateimanager.

Was in den Dateien steht und wie man sie liest: [Logdateien](../help/logs).
