# Test-Server

`tools/MockServer` ist ein kleiner lokaler Server zum Ausprobieren des [Syncs](/architektur/sync).
Er nimmt die POSTs von ShotPost an, gibt sie lesbar in der Konsole aus und kann Fehler simulieren.
Technisch eine ASP.NET-Core-Minimal-API ohne Zusatzpakete.

## Starten

```bash
dotnet run --project tools/MockServer
```

Dann in ShotPost unter **Einstellungen → Server** eintragen: `http://localhost:5080/sync`
(jeder Pfad funktioniert) und speichern.

| Option | Wirkung |
| --- | --- |
| `--port <n>` | anderer Port (Standard `5080`) |
| `--fail` | startet im Fehlermodus: jede Antwort ist `500` |
| `--verbose` | gibt zusätzlich das komplette JSON aus |
| `--require-header Name=Wert` | ohne passenden Header Antwort `401` – testet den Header aus den Einstellungen |

Optionen stehen nach `--`, z. B. `dotnet run --project tools/MockServer -- --require-header X-Key=geheim`.

Tasten zur Laufzeit: **F** Fehlermodus an/aus · **V** ausführlich an/aus · **Q** beenden.

## Ausgabe

```text
[15:37:44] #3 POST /sync (1397 Bytes)
  X-Key: gehe**
  1 Scheiben · 1 Serien · 3 Treffer
    #1 · Max Mustermann · KK 50m liegend 60 Schuss · Ringe 27 · 2026-11-18T10:05:00
  -> 200 OK
```

- Je Scheibe eine Zeile – nur mit den Feldern, die laut Feldauswahl gesendet werden.
- Header-Werte mit `auth`, `key` oder `token` im Namen (und der erwartete Header) werden maskiert.
- Antworten: `200 {"ok":true,"empfangen":{…}}`, `400` bei ungültigem JSON, `401` bei falschem Header,
  `500` im Fehlermodus.

## „Sync neu starten" ausprobieren

1. Test-Server starten, eine [Testdatenbank](./schnellstart#testdatenbanken) in ShotPost eintragen.
2. Im Server **F** drücken (Fehlermodus).
3. In ShotPost „Jetzt synchronisieren" bzw. unter „Sync manuell triggern" einen Tag senden
   → die Startseite zeigt „Fehlgeschlagen" und den Button **Sync neu starten**.
4. Im Server wieder **F** drücken, in ShotPost **Sync neu starten** → die offenen Scheiben kommen an.

::: tip Testdaten
Die Testdatenbanken enthalten Scheiben vom **18.11.2026** – im Reiter „Sync manuell triggern"
diesen Tag wählen. Der automatische Sync sendet nur den heutigen Tag.
:::
