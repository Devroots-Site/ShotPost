---
code:
  - text: Meldungen zu Datenbank und Netzwerk
    path: src/ShotPost/ShotPost.Core/Services/ErrorText.cs
  - text: Meldungen des Servers
    path: src/ShotPost/ShotPost.Core/Services/ServerClient.cs
  - text: Prüfung der Einrichtung
    path: src/ShotPost/ShotPost.Core/Services/SyncService.cs
---

# Fehlermeldungen

ShotPost übersetzt technische Fehler in eine verständliche Meldung. Steht dahinter
„(Details: …)“ oder „(Server: …)“, ist das die Originalmeldung, die beim Melden eines Fehlers
hilft. Alle Meldungen stehen zusätzlich in der [Logdatei](./logs).

## Einrichtung

| Meldung | Ursache | Lösung |
| --- | --- | --- |
| Die Meyton-Datenbank ist nicht eingerichtet. | Adresse, Benutzer oder Datenbankname fehlt | [Einstellungen › Datenbank](../settings/database) ausfüllen und speichern |
| Es ist keine gültige Server-Adresse eingerichtet. | Server-Adresse fehlt oder beginnt nicht mit `http://`/`https://` | [Einstellungen › Server](../settings/server) |
| Es ist keine Tabelle zum Senden ausgewählt. | Scheiben, Serien und Treffer sind alle ausgeschaltet | [Einstellungen › Daten](../settings/data): mindestens eine Tabelle einschalten |

## Meyton-Datenbank

| Meldung | Ursache | Lösung |
| --- | --- | --- |
| Benutzername oder Passwort für die Meyton-Datenbank ist falsch. | Anmeldung abgelehnt | Zugangsdaten prüfen, mit „Verbindung testen“ kontrollieren |
| Die angegebene Datenbank gibt es nicht (meist heißt sie SSMDB2). | Falscher Datenbankname | Datenbankname prüfen |
| Die Meyton-Datenbank ist nicht erreichbar. | Rechner aus, falsche Adresse/Port, Netzwerk oder Firewall | Meyton-Rechner einschalten, Adresse und Port prüfen, Netzwerkverbindung testen |
| Zeitüberschreitung beim Verbinden. / Zeitüberschreitung beim Laden der Daten. | Keine Antwort innerhalb der Wartezeit | Wie „nicht erreichbar“; bei sehr großen Tabellen auf der Seite Meyton-Daten weniger Zeilen pro Seite wählen |

## Server

| Meldung | Ursache | Lösung |
| --- | --- | --- |
| Der Server ist nicht erreichbar. | Keine Internet-/Netzwerkverbindung oder falsche Adresse | Verbindung und Server-Adresse prüfen |
| Der Server hat den Zugang abgelehnt. | Antwort 401 oder 403: Zugangsschlüssel fehlt oder ist falsch | Feldname und Schlüssel mit dem Server-Betreiber abgleichen |
| Unter dieser Server-Adresse wurde nichts gefunden. | Antwort 404: Adresse stimmt nicht | Server-Adresse prüfen |
| Der Server erkennt diese Meyton-Datenbank nicht wieder und hat nichts gespeichert. | Antwort 409: falsche oder zurückgesetzte Meyton-Datenbank | Datenbanknamen prüfen; stimmt er, bestätigt ein Administrator die Datenbank im Dashboard unter „Schützen“ (siehe [So arbeitet der Sync](../sync-explained)) |
| Der Server hat einen Fehler gemeldet. | Antwort 5xx: Problem auf dem Server | Später erneut versuchen („Sync neu starten“), sonst Server-Betreiber informieren |
| Der Server leitet auf eine andere Adresse um (…). | Antwort 3xx, z. B. `http://` statt `https://` | Die in der Meldung genannte Zieladresse als Server-Adresse eintragen |
| Der Server hat die Daten nicht angenommen. | Andere Antwort, z. B. 400 | Meldung mit „(Server: …)“ an den Server-Betreiber geben |
| Der Header '…' ist ungültig oder nicht erlaubt und wurde nicht gesendet. | Feldname des Zugangsschlüssels ungültig | Feldname unter Einstellungen › Server korrigieren |
| Zeitüberschreitung beim Lesen oder Senden. | Datenbank oder Server haben nicht rechtzeitig geantwortet (Server: 30 Sekunden) | Später erneut versuchen; bei Wiederholung Netzwerk prüfen |

## Sonstiges

| Meldung | Bedeutung |
| --- | --- |
| Es läuft bereits ein Sync. Bitte kurz warten. | Ein anderer Sync läuft noch; danach erneut versuchen |
| Der Sync wurde abgebrochen. | ShotPost wurde während eines Laufs beendet; der nächste Sync holt den Rest nach |
| Die Einstellungsdatei war defekt. … | `settings.json` war beschädigt; ShotPost nutzt Standardwerte, die alte Datei liegt als Sicherung daneben (siehe [Datenordner](./data-folder)) |
| Speichern fehlgeschlagen: … | Die Einstellungsdatei ließ sich nicht schreiben, z. B. fehlende Rechte oder voller Datenträger |
| Unerwarteter Fehler: … | Ein Fehler, den ShotPost nicht zuordnen kann. Details stehen in der [Logdatei](./logs); bitte mit der Logdatei melden |
