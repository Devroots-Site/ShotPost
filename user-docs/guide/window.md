---
code:
  - text: Hauptfenster
    path: src/ShotPost/ShotPost.Desktop/Views/MainWindow.axaml
  - text: Navigation
    path: src/ShotPost/ShotPost.Desktop/ViewModels/MainViewModel.cs
  - text: Ladebildschirm
    path: src/ShotPost/ShotPost.Desktop/Views/LoadingView.axaml
---

# Aufbau des Fensters

## Beim Start

Nach dem Öffnen zeigt ShotPost kurz einen Ladebildschirm. In dieser Zeit wird der letzte
Sync-Stand geladen und der automatische Sync gestartet. Danach öffnet sich die Seite **Start**.

![Ladebildschirm](/screenshots/loading.png)

## Navigation

Links im Fenster stehen die vier Seiten der App. Die geöffnete Seite ist hervorgehoben.

| Eintrag | Inhalt |
| --- | --- |
| [Start](./home) | Stand des Syncs: letzter und nächster Lauf, Ergebnis, Verlauf |
| [Tag nachsenden](./resend-day) | Einen beliebigen Tag prüfen und senden |
| [Meyton-Daten](./meyton-data) | Tabellen der Meyton-Datenbank ansehen |
| [Einstellungen](../settings/) | Datenbank, Server, Synchronisation, Daten, Darstellung |

## Schmales Fenster

Ist das Fenster schmaler als etwa 760 Pixel, wandert die Navigation als Leiste nach oben und die
Ränder werden kleiner. Die Bedienung bleibt gleich.

![Schmales Fenster mit Navigation oben](/screenshots/home-compact.png)

## Hell und dunkel

ShotPost folgt der Einstellung des Betriebssystems (helles oder dunkles Design). Die Hauptfarbe
der Navigation lässt sich unter [Einstellungen › Darstellung](../settings/appearance) ändern.
