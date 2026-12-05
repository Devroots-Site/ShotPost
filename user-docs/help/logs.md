---
code:
  - text: Schreiben der Logdatei
    path: src/ShotPost/ShotPost.Core/Services/AppLog.cs
  - text: Eintrag je Sync-Lauf
    path: src/ShotPost/ShotPost.Core/Services/SyncService.cs
---

# Logdateien

ShotPost schreibt mit, was es tut und was dabei schiefgeht. Die Logdatei ist der erste Blick,
wenn ein Fehler nicht klar ist oder wenn jemand anderes bei der Fehlersuche helfen soll.

## Wo liegen die Logdateien?

Am einfachsten über **Einstellungen › Synchronisation › „Log-Ordner öffnen“**. Dort steht auch
der vollständige Pfad.

| System | Ordner |
| --- | --- |
| Windows | `%AppData%\ShotPost\logs` (also `C:\Users\<Name>\AppData\Roaming\ShotPost\logs`) |
| Linux | `~/.config/ShotPost/logs` |
| macOS | `~/.config/ShotPost/logs` |

Unter Windows lässt sich `%AppData%\ShotPost\logs` direkt in die Adresszeile des Explorers
eingeben. Unter Linux und macOS ist `.config` ein versteckter Ordner (im Finder:
<kbd>Cmd</kbd> + <kbd>Shift</kbd> + <kbd>.</kbd>, in den meisten Linux-Dateimanagern:
<kbd>Strg</kbd> + <kbd>H</kbd>).

Je Tag gibt es eine Datei, z. B. `shotpost-2026-12-02.log`. Dateien, die älter als 14 Tage
sind, löscht ShotPost beim Start.

## Was steht drin?

Jede Zeile beginnt mit Datum, Uhrzeit und einer Stufe:

| Stufe | Bedeutung |
| --- | --- |
| `INFO` | Normaler Ablauf: Start, Ende, gespeicherte Einstellungen, erfolgreicher Sync |
| `WARN` | Auffälligkeit ohne Abbruch, z. B. Zeitüberschreitung oder defekte Einstellungsdatei |
| `ERROR` | Fehler, z. B. fehlgeschlagener Sync oder Verbindungstest |

Erfasst werden:

- Start und Ende von ShotPost mit Version, Betriebssystem und Datenordner
- jeder Sync-Lauf mit Auslöser, Tag, Ergebnis, Dauer und gegebenenfalls Fehlermeldung
- jeder Verbindungstest unter Einstellungen › Datenbank
- Fehler beim Laden der Vorschau (Tag nachsenden) und der Meyton-Daten
- Speichern der Einstellungen, defekte oder nicht lesbare Einstellungsdatei
- unerwartete Fehler mit technischen Details (Fehlertyp und Stelle im Programm)

Passwörter und Zugangsschlüssel stehen **nicht** in der Logdatei.

## Beispiel

```text
2026-12-02 14:57:48.058 INFO  Sync Automatisch · Tag 02.12.2026 · Erfolgreich · 6 gesendet · 0 unverändert · 0.2 s
2026-12-02 15:02:48.133 ERROR Sync Automatisch · Tag 02.12.2026 · Fehlgeschlagen · 0 gesendet · 6 unverändert · 2 offen · 0.0 s · Der Server hat einen Fehler gemeldet. Versuche es später erneut oder wende dich an den Server-Betreiber. (Server: 503 Service Unavailable)
2026-12-02 15:03:10.618 INFO  Sync Wiederholung · Tag 02.12.2026 · Erfolgreich · 2 gesendet · 6 unverändert · 0.0 s
2026-12-02 15:05:51.047 INFO  Verbindungstest 192.168.0.10:3306/SSMDB2 erfolgreich, SSMDB2 V9 oder neuer.
```

Gelesen: Der erste Sync hat 6 Scheiben gesendet. Beim zweiten Lauf hat der Server mit einem
Fehler (503) geantwortet, 2 Scheiben blieben offen. Die Wiederholung hat sie nachgeliefert.

## So hilft die Logdatei weiter

1. Datei vom Tag des Problems öffnen (ein normaler Texteditor reicht).
2. Nach `ERROR` suchen. Der Text hinter der Ergebnisspalte ist dieselbe Meldung, die auch in der
   App erscheint. Was sie bedeutet: [Fehlermeldungen](./messages).
3. Bei „Unerwarteter Fehler“ folgen mehrere Zeilen mit technischen Details. Diese Zeilen beim
   Melden des Fehlers bitte vollständig mitschicken.

Ein Fehler lässt sich im [Issue-Tracker des Projekts](https://github.com/Devroots-Site/ShotPost/issues)
melden. Hilfreich sind dabei die Logdatei des betroffenen Tages, die ShotPost-Version (steht in
der ersten Zeile nach dem Start) und eine kurze Beschreibung, was vorher gemacht wurde.
