---
code:
  - text: Ansicht (Reiter Datenbank)
    path: src/ShotPost/ShotPost.Desktop/Views/SettingsView.axaml
  - text: Verbindungstest
    path: src/ShotPost/ShotPost.Desktop/ViewModels/SettingsViewModel.cs
  - text: Erkennung der SSMDB2-Version
    path: src/ShotPost/ShotPost.Core/Data/SsmdbSchemaDetector.cs
---

# Einstellungen › Datenbank

Zugang zur Meyton-Datenbank (SSMDB2). ShotPost liest dort nur, es schreibt nichts.

![Reiter Datenbank](/screenshots/settings-database.png)

| Feld | Inhalt | Standard |
| --- | --- | --- |
| Adresse | Name oder IP-Adresse des Meyton-Rechners, z. B. `192.168.0.10` | `localhost` |
| Port | Port der Datenbank | `3306` |
| Benutzer | Benutzername der Meyton-Datenbank | leer |
| Passwort | Passwort dazu (wird unverschlüsselt gespeichert) | leer |
| Datenbankname | Name der Datenbank | `SSMDB2` |

## Verbindung testen

**„Verbindung testen“** prüft die eingegebenen Werte sofort, auch ohne zu speichern. Das
Ergebnis steht darunter:

- „Verbindung erfolgreich. Erkannte SSMDB2-Version: …“: Alles in Ordnung. Danach auf
  „Speichern“ klicken.
- „Verbindung fehlgeschlagen. …“: Die Meldung nennt die Ursache, etwa ein falsches Passwort
  oder einen nicht erreichbaren Rechner. Erklärungen: [Fehlermeldungen](../help/messages).
- „Zeitüberschreitung beim Verbinden.“: Der Rechner hat innerhalb von 10 Sekunden nicht
  geantwortet. Adresse, Netzwerk und Firewall prüfen.

Jeder Test wird in der [Logdatei](../help/logs) festgehalten.

## Unterstützte Versionen

ShotPost erkennt die SSMDB2-Version selbst. Es ist keine Auswahl nötig. Welche Version erkannt
wurde, zeigen der Verbindungstest und die Seite [Meyton-Daten](../guide/meyton-data).

## Datenbank wechseln

Wird auf eine andere Meyton-Datenbank umgestellt (andere Adresse, anderer Port oder Name),
beginnt ShotPost dort mit einem eigenen Sync-Stand. Die Scheiben der neuen Datenbank gelten
also zunächst alle als „Neu“.
