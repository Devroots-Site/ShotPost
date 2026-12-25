---
code:
  - text: Sync-Ablauf
    path: src/ShotPost/ShotPost.Core/Services/SyncService.cs
  - text: Automatischer Sync
    path: src/ShotPost/ShotPost.Core/Services/SyncScheduler.cs
  - text: Gesendeter Stand (sync.db)
    path: src/ShotPost/ShotPost.Core/Data/SyncStore.cs
---

# So arbeitet der Sync

Diese Seite erklärt, was bei einem Sync im Hintergrund passiert. Für die Bedienung ist das nicht
nötig, hilft aber, Zahlen auf der Startseite und im Verlauf einzuordnen.

## Ein Sync in vier Schritten

1. **Lesen:** ShotPost liest die Scheiben des Tages mit ihren Serien und Treffern aus der
   Meyton-Datenbank.
2. **Vergleichen:** Für jede Scheibe wird ein Fingerabdruck aus genau den Daten gebildet, die
   gesendet würden. ShotPost vergleicht ihn mit dem Fingerabdruck, der zuletzt beim Server
   angekommen ist.
3. **Senden:** Neue und geänderte Scheiben gehen in Paketen zu je 25 Scheiben an den Server.
   Eine Stichprobe von Scheiben-Nummern mit Uhrzeit geht mit, damit der Server die
   Meyton-Datenbank wiedererkennt.
4. **Merken:** Nach jedem angekommenen Paket wird sofort festgehalten, welcher Stand beim Server
   ist. Bricht der Sync danach ab, wird dieses Paket nicht doppelt gesendet.

Jeder Lauf landet im Verlauf auf der [Startseite](./guide/home) und in der
[Logdatei](./help/logs).

## Wann eine Scheibe gesendet wird

| Situation | Ergebnis |
| --- | --- |
| Scheibe ist neu | wird gesendet |
| Ein Treffer wurde nachträglich korrigiert | Fingerabdruck ändert sich, wird erneut gesendet |
| Die Feldauswahl unter Einstellungen › Daten wurde geändert | Fingerabdruck ändert sich, wird erneut gesendet |
| Nichts hat sich geändert | wird übersprungen |
| Letzter Schuss liegt weniger als 60 Sekunden zurück | wird zurückgestellt und beim nächsten Sync gesendet |

Die Wartezeit von 60 Sekunden verhindert, dass eine Scheibe nach jedem einzelnen Schuss gesendet
wird, solange noch geschossen wird.

## Wenn der Server die Datenbank nicht wiedererkennt

Nach einem Zurücksetzen der Meyton-Datenbank können Nummern neu vergeben werden. Damit alte
Ergebnisse nicht überschrieben werden, prüft der Server, ob er Scheiben aus der Datenbank schon
kennt. Kennt er keine, speichert er nichts, und der Sync schlägt mit einer
[Meldung](./help/messages#server) fehl. Ein Administrator entscheidet dann im Dashboard, ob es
dieselbe oder eine neue Datenbank ist. Der nächste Sync sendet die Scheiben nach, der automatische
höchstens 7 Tage zurück. Ältere Tage lassen sich über [Tag nachsenden](./guide/resend-day) senden.

Eine Neuinstallation von ShotPost oder eine wiederhergestellte Sicherung der Meyton-Datenbank
braucht normalerweise keine Bestätigung.

## Automatischer Sync

- Läuft nur, **solange ShotPost geöffnet ist**. Der erste Lauf folgt etwa 10 Sekunden nach dem
  Start, danach im eingestellten Abstand.
- Sendet den heutigen Tag. War der letzte erfolgreiche automatische Sync vor heute (z. B.
  ShotPost war über Nacht oder mehrere Tage aus), werden die Tage seitdem mitgenommen,
  **höchstens 7 Tage zurück**. Ältere Tage lassen sich über
  [Tag nachsenden](./guide/resend-day) senden.
- Ist ShotPost nicht vollständig eingerichtet, wird der automatische Sync still übersprungen.
  Es entstehen dann keine Fehler im Verlauf.
- Ein Fehler stoppt den automatischen Sync nicht. Der nächste Lauf versucht es erneut, und was
  nicht angekommen ist, wird dabei mitgesendet.

## Gleichzeitige Läufe

Es läuft immer nur ein Sync. Wird während eines Laufs ein weiterer gestartet (von Hand oder
automatisch), wird dieser nicht ausgeführt. Auf der Seite „Tag nachsenden“ erscheint dann
„Es läuft bereits ein Sync. Bitte kurz warten.“

## Was ShotPost sich merkt

Im [Datenordner](./help/data-folder) liegt die Datei `sync.db`. Sie enthält je Scheibe den
zuletzt gesendeten Fingerabdruck und den Verlauf aller Sync-Läufe. Wird sie gelöscht, gilt beim
nächsten Sync alles wieder als „Neu“ und wird erneut gesendet.
