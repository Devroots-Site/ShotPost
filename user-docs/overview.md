---
code:
  - text: Programmstart
    path: src/ShotPost/ShotPost.Desktop/App.axaml.cs
  - text: Sync-Ablauf
    path: src/ShotPost/ShotPost.Core/Services/SyncService.cs
---

# Was ist ShotPost?

ShotPost liest die Ergebnisse einer Meyton-Schießanlage aus der Meyton-Datenbank (SSMDB2) und
schickt sie an einen Server, zum Beispiel an die Ergebnisseite eines Vereins oder einer Liga.

![Startseite von ShotPost](/screenshots/home.png)

## Was ShotPost macht

- **Heute automatisch senden:** Solange ShotPost geöffnet ist, werden neue und geänderte
  Ergebnisse des heutigen Tages in einem festen Abstand gesendet (Standard: alle 5 Minuten).
- **Andere Tage nachsenden:** Ein beliebiger Tag lässt sich von Hand prüfen und senden.
- **Nur Änderungen senden:** ShotPost merkt sich, welche Scheibe in welchem Stand schon beim
  Server ist. Unveränderte Scheiben werden nicht doppelt gesendet.
- **Meyton-Daten ansehen:** Die Tabellen der Meyton-Datenbank lassen sich direkt in der App
  durchblättern.

## Was ShotPost nicht macht

- ShotPost **ändert nichts** an der Meyton-Datenbank. Der Zugriff ist rein lesend.
- ShotPost ist **kein Server**. Die Adresse, an die gesendet wird, kommt vom Betreiber des
  Servers.
- Ist ShotPost geschlossen, wird nichts gesendet. Beim nächsten Start holt der automatische Sync
  verpasste Tage nach (bis zu 7 Tage zurück), siehe [So arbeitet der Sync](./sync-explained).

## Voraussetzungen

| Was | Wofür |
| --- | --- |
| Netzwerkzugriff auf den Meyton-Rechner | Lesen der Ergebnisse (MySQL/MariaDB, meist Port 3306) |
| Benutzername und Passwort der Meyton-Datenbank | Anmeldung an der Datenbank |
| Server-Adresse (beginnt mit `https://` oder `http://`) | Ziel der Ergebnisse |
| Optional: Zugangsschlüssel | Nur, wenn der Server-Betreiber einen vorgibt |

## Begriffe

| Begriff | Bedeutung |
| --- | --- |
| Scheibe | Ein Ergebnis eines Schützen in einer Disziplin, mit Gesamtringen und bestem Teiler |
| Serie | Die Summe einer Serie (z. B. 10 Schuss) einer Scheibe |
| Treffer | Ein einzelner Schuss mit Ringwert und Position |
| Sync | Ein Durchgang: Daten lesen, mit dem zuletzt gesendeten Stand vergleichen, Neues senden |
| Probeschüsse | Schüsse vor der Wertung; werden nur auf Wunsch mitgesendet |
