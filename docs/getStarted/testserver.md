# Test-Server

`tools/ShotPost.MockServer` ist ein kleiner lokaler Server zum Ausprobieren des [Syncs](/development/architektur/sync).
Er nimmt die POSTs von ShotPost an, gibt sie lesbar in der Konsole aus und kann Fehler simulieren.
Technisch eine ASP.NET-Core-Minimal-API ohne Zusatzpakete.

## Starten

```bash
dotnet run --project tools/ShotPost.MockServer
```

Dann in ShotPost unter **Einstellungen → Server** eintragen: `http://localhost:5080/sync`
(jeder Pfad funktioniert) und speichern.

| Option | Wirkung |
| --- | --- |
| `--port <n>` | anderer Port (Standard `5080`) |
| `--fail` | startet im Fehlermodus: jede Antwort ist `500` |
| `--verbose` | gibt zusätzlich das komplette JSON aus |
| `--require-header Name=Wert` | ohne passenden Header Antwort `401` – testet den Header aus den Einstellungen |

Optionen stehen nach `--`, z. B. `dotnet run --project tools/ShotPost.MockServer -- --require-header X-Key=geheim`.

Tasten zur Laufzeit: **F** Fehlermodus an/aus · **V** ausführlich an/aus · **Q** beenden.

::: tip Ohne Oberfläche testen
Mit dem [TestKit](./testkit) lassen sich Testdaten anlegen und direkt an den Test-Server senden.
:::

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
- Die Größe in der Kopfzeile sind UTF-8-Bytes; im ausführlichen Modus stehen Umlaute lesbar im JSON.
- Antworten: `200 {"ok":true,"empfangen":{…}}`, `400` bei ungültigem JSON oder wenn kein
  JSON-Objekt ankommt, `401` bei fehlendem oder falschem Header, `500` im Fehlermodus.
- Ist der Port belegt (z. B. läuft schon ein Test-Server), endet der Start mit einer kurzen
  Meldung – dann mit `--port <n>` einen anderen wählen.

## „Sync neu starten" ausprobieren

1. Test-Server starten, eine [Testdatenbank](./fast-start#testdatenbanken) in ShotPost eintragen.
2. Im Server **F** drücken (Fehlermodus).
3. In ShotPost unter „Sync manuell triggern" den **18.11.2026** wählen und senden. Wurde der Tag
   schon gesendet, „Alles neu senden" einschalten
   → die Startseite zeigt „Fehlgeschlagen" und den Button **Sync neu starten**.
4. Im Server wieder **F** drücken, in ShotPost **Sync neu starten** → die offenen Scheiben kommen an.

Gibt es nichts zu senden, geht kein Request raus und der Lauf bleibt erfolgreich – auch im
Fehlermodus.

::: tip Testdaten
Die Testdatenbanken enthalten Scheiben vom **18.11.2026** – im Reiter „Sync manuell triggern"
diesen Tag wählen. Der automatische Sync und „Jetzt synchronisieren" senden nur den heutigen Tag
(der automatische zusätzlich verpasste Vortage, höchstens 7 Tage zurück).
:::
