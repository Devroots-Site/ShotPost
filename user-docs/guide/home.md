---
code:
  - text: Ansicht
    path: src/ShotPost/ShotPost.Desktop/Views/HomeView.axaml
  - text: Logik der Seite
    path: src/ShotPost/ShotPost.Desktop/ViewModels/HomeViewModel.cs
  - text: Automatischer Sync
    path: src/ShotPost/ShotPost.Core/Services/SyncScheduler.cs
---

# Start

Die Startseite zeigt auf einen Blick, ob die Übertragung läuft.

![Startseite](/screenshots/home.png)

## Schaltflächen

| Schaltfläche | Wirkung |
| --- | --- |
| „Jetzt synchronisieren“ | Sendet sofort die neuen und geänderten Scheiben von heute. |
| „Sync neu starten“ | Erscheint nur, wenn der letzte Sync fehlgeschlagen ist. Wiederholt ihn mit denselben Tagen. |

Während ein Sync läuft, zeigt ein Balken unter der Überschrift den Fortschritt, daneben steht
z. B. „12 von 30 Scheiben gesendet“. Ein zweiter Sync kann in dieser Zeit nicht gestartet werden.

## Die Karten

### Letzter Sync

Zeitpunkt, Ergebnis („Erfolgreich“ oder „Fehlgeschlagen“), Auslöser (Automatisch, Manuell,
Wiederholung), Tag und Dauer. Bei einem Fehler steht darunter die Fehlermeldung und wann der
letzte erfolgreiche Sync war.

### Nächster Sync

Uhrzeit und Countdown des nächsten automatischen Syncs sowie der eingestellte Abstand. Steht hier
„Automatischer Sync ist ausgeschaltet.“, sendet ShotPost nur auf Knopfdruck.

### Ergebnis des letzten Syncs

| Zeile | Bedeutung |
| --- | --- |
| Neue Scheiben | Zum ersten Mal gesendet |
| Aktualisierte Scheiben | Schon einmal gesendet, seitdem aber geändert (z. B. korrigierter Treffer) |
| Unverändert | Schon beim Server, nichts zu tun |
| Zurückgestellt | Auf der Scheibe wurde vor weniger als einer Minute noch geschossen. Sie kommt beim nächsten Sync. |
| Nicht angekommen | Sollte gesendet werden, ist wegen eines Fehlers aber nicht beim Server. Wird beim nächsten Sync erneut gesendet. |
| Serien, Treffer | Anzahl der mitgesendeten Zeilen |

### Heute

Wie viele Scheiben von heute bereits beim Server sind.

### Verlauf

Die letzten 10 Sync-Läufe mit Uhrzeit, Auslöser, Ergebnis und Anzahl der gesendeten,
unveränderten, zurückgestellten und offenen Scheiben. Ältere Läufe stehen in der
[Logdatei](../help/logs).

## Wenn etwas schiefgeht

Schlägt ein Sync fehl, wird die Karte „Letzter Sync“ rot markiert und „Sync neu starten“
erscheint als Hauptschaltfläche.

![Startseite nach einem fehlgeschlagenen Sync](/screenshots/home-error.png)

Die Meldung nennt die Ursache und wo sie behoben wird. Eine Übersicht aller Meldungen steht
unter [Fehlermeldungen](../help/messages). Bereits gesendete Scheiben gehen dabei nicht verloren:
Was nicht angekommen ist, wird beim nächsten Sync erneut gesendet.

## Wenn der Sync nicht eingerichtet ist

Fehlt die Datenbank, die Server-Adresse oder eine Tabelle zum Senden, zeigt die Startseite den
Hinweis „Sync ist noch nicht eingerichtet“. Die Schaltfläche „Zu den Einstellungen“ führt direkt
zum passenden Reiter, siehe [Ersteinrichtung](../setup).
