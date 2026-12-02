---
code:
  - text: Startseite (Fehleranzeige)
    path: src/ShotPost/ShotPost.Desktop/Views/HomeView.axaml
  - text: Übersetzung technischer Fehler
    path: src/ShotPost/ShotPost.Core/Services/ErrorText.cs
---

# Fehlersuche

Wenn Ergebnisse nicht beim Server ankommen, hilft diese Reihenfolge.

## 1. Startseite ansehen

Die Karte „Letzter Sync“ zeigt, ob der letzte Lauf erfolgreich war, und nennt bei einem Fehler
die Ursache. Der Verlauf darunter zeigt, seit wann es nicht mehr klappt.

![Startseite nach einem fehlgeschlagenen Sync](/screenshots/home-error.png)

Die Bedeutung jeder Meldung und was zu tun ist: [Fehlermeldungen](./messages).

## 2. Einrichtung prüfen

| Prüfen | Wo |
| --- | --- |
| Ist die Meyton-Datenbank erreichbar? | Einstellungen › Datenbank › „Verbindung testen“ |
| Sind die Daten in der Datenbank? | Seite [Meyton-Daten](../guide/meyton-data) |
| Stimmt die Server-Adresse? | Einstellungen › Server |
| Ist der automatische Sync an? | Einstellungen › Synchronisation, oder Karte „Nächster Sync“ auf der Startseite |

## 3. Einzelne Scheibe fehlt

Auf der Seite [Tag nachsenden](../guide/resend-day) den Tag wählen und den Zustand der Scheibe
ansehen:

| Zustand | Bedeutung |
| --- | --- |
| Neu oder Geändert | Ist noch nicht beim Server. „Tag synchronisieren“ sendet sie. |
| Zurückgestellt | Es wurde gerade noch geschossen. Kommt beim nächsten Sync. |
| Bereits gesendet | Ist laut ShotPost beim Server. Fehlt sie dort trotzdem, mit „Alles neu senden“ erneut schicken und den Server-Betreiber informieren. |
| Nicht in der Liste | Steht nicht in der Meyton-Datenbank für diesen Tag. Auf der Seite Meyton-Daten prüfen. |

## 4. Logdatei lesen

Die [Logdatei](./logs) enthält jeden Lauf mit Meldung, auch ältere als die zehn auf der
Startseite, und bei unerwarteten Fehlern technische Details. Sie liegt im Ordner, den
Einstellungen › Synchronisation › „Log-Ordner öffnen“ anzeigt.

## 5. Fehler melden

Hilft nichts davon, den Fehler im
[Issue-Tracker](https://github.com/Devroots-Site/ShotPost/issues) melden, mit:

- Logdatei des betroffenen Tages
- was vorher gemacht wurde und was stattdessen erwartet war
- Betriebssystem und ShotPost-Version (stehen in der Logdatei nach jedem Start)

Die Datei `settings.json` enthält Passwörter und sollte nicht mitgeschickt werden.
