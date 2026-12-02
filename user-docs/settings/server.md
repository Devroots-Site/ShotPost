---
code:
  - text: Ansicht (Reiter Server)
    path: src/ShotPost/ShotPost.Desktop/Views/SettingsView.axaml
  - text: Senden an den Server
    path: src/ShotPost/ShotPost.Core/Services/ServerClient.cs
---

# Einstellungen › Server

Wohin die Ergebnisse geschickt werden. Adresse und gegebenenfalls Zugangsschlüssel kommen vom
Betreiber des Servers.

![Reiter Server](/screenshots/settings-server.png)

| Feld | Inhalt |
| --- | --- |
| Server-Adresse | Vollständige Adresse, beginnt mit `https://` oder `http://`, z. B. `https://ergebnisse.example.de/api/shotpost` |
| Feldname | Nur bei Zugangsschlüssel: Name des Feldes, z. B. `Authorization` |
| Schlüssel | Nur bei Zugangsschlüssel: der Wert, z. B. `Bearer abc123` |

Die beiden Felder unter „Zugangsschlüssel (optional)“ bleiben leer, wenn der Server-Betreiber
keinen Schlüssel vorgibt.

::: tip https verwenden
Wird ein Zugangsschlüssel über eine `http://`-Adresse gesendet, ist er unterwegs nicht
verschlüsselt. ShotPost speichert trotzdem, weist aber beim Speichern darauf hin.
:::

## Technische Details

Der aufklappbare Bereich „Technische Details“ beschreibt für den Server-Betreiber, wie die Daten
ankommen:

- Jede Übertragung ist ein HTTP-POST mit JSON an die Server-Adresse, aufgebaut wie die Vorschau
  unter [Daten](./data).
- Je Anfrage gehen höchstens 25 Scheiben mit ihren Serien und Treffern mit.
- Jede Antwort mit Status 2xx gilt als angekommen. Weiterleitungen (3xx) werden nicht verfolgt,
  sondern als Fehler gemeldet.
- Der Zugangsschlüssel wird als zusätzlicher HTTP-Header gesendet.
- Antwortet der Server nicht innerhalb von 30 Sekunden, bricht der Sync mit
  „Zeitüberschreitung beim Lesen oder Senden.“ ab.

## Häufige Fehler beim Speichern

| Meldung | Lösung |
| --- | --- |
| Die Server-Adresse muss mit http:// oder https:// beginnen. | Adresse vollständig eintragen |
| Der Header-Name „…“ enthält ungültige Zeichen | Feldname ohne Leerzeichen, Doppelpunkt oder Umlaute |
| Der Header „Content-…“ wird von ShotPost selbst gesetzt | Anderen Feldnamen verwenden |
