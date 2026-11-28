# Schnellstart

## Voraussetzungen

- **.NET SDK 10** (`global.json` verlangt `10.0.100` oder ein neueres Feature-Band)
- **Docker** für die Testdatenbanken
- **Node.js** – nur für diese Dokumentation

## App starten

```bash
git clone https://github.com/Devroots-Site/ShotPost.git
cd ShotPost
dotnet tool restore      # CSharpier
dotnet run
```

## Testdatenbanken

`docker-compose.yml` startet je SSMDB2-Version einen MariaDB-Container, befüllt aus `Database/*.sql`.

```bash
docker compose up -d                           # starten
docker compose down                            # stoppen
docker compose down -v && docker compose up -d # Daten neu laden
```

| Version | Port | Datenbankname |
| --- | --- | --- |
| V5 | 3306 | `ssmdb2_v5` |
| V7 | 3307 | `ssmdb2_v7` |
| V8 | 3308 | `ssmdb2_v8` |
| V9 | 3309 | `ssmdb2_v9` |

Zugang überall: Host `localhost`, Benutzer `shotpost`, Passwort `shotpost`.
Die Container sind nur lokal erreichbar (`127.0.0.1`).

## Verbindung in der App eintragen

1. App starten → **Einstellungen** → Reiter **Datenbank**
2. Host, Port, Benutzer, Passwort und Datenbankname aus der Tabelle eintragen
3. **Verbindung testen** – die erkannte SSMDB2-Version wird angezeigt
4. **Speichern**, dann links **Datenbank** öffnen

## Sync ausprobieren

Einen Server zum Empfangen liefert das Repo mit: `dotnet run --project tools/MockServer` und in
den Einstellungen `http://localhost:5080/sync` eintragen – Details unter [Test-Server](./testserver).

### Testdaten für den Sync

Die Grunddumps enthalten nur eine Scheibe vom 18.11.2026. Für den Sync gibt es zusätzliche
Testdaten, deren Zeitstempel relativ zum Einspielzeitpunkt sind (also immer „heute"). Das Skript
lässt sich beliebig oft einspielen; vorhandene Testscheiben (ID ≥ 100) werden vorher gelöscht.

```bash
# in alle vier Testdatenbanken (PowerShell: Get-Content … | docker exec -i …)
for v in 5 7 8 9; do
  docker exec -i shotpost-ssmdb-v$v mariadb -ushotpost -pshotpost ssmdb2_v$v < Database/testdaten-sync.sql
done
```

| ScheibenID | Tag | Wofür |
| --- | --- | --- |
| 101–106 | heute | normale Scheiben → werden gesendet (103, 105 mit Probeschüssen) |
| 107 | heute, gerade eben | Schütze schießt noch → 60 s zurückgestellt, danach gesendet |
| 108 | heute, ohne `Zeitstempel` | Tag kommt aus `Startzeit` |
| 201–203 | gestern | manueller Sync bzw. Nachzügler nach Mitternacht |
| 301–302 | vor 3 Tagen | manueller Sync eines bestimmten Tages |

Beliebig viele eigene Testscheiben anlegen und ohne Oberfläche senden: [TestKit](./testkit).

Eine Änderung simulieren (Ring-Korrektur bei Scheibe 101 → wird als „Geändert" erneut gesendet):

```bash
docker exec -i shotpost-ssmdb-v9 mariadb -ushotpost -pshotpost ssmdb2_v9 < Database/testdaten-aenderung.sql
```

::: warning Kurz nach Mitternacht
Wer die Testdaten in der ersten Stunde nach Mitternacht einspielt, bekommt einen Teil der
„heutigen" Scheiben auf den Vortag – sie liegen bis zu 1,5 Stunden zurück.
:::

::: tip Wo liegen die Einstellungen?
In `%AppData%\ShotPost\settings.json`. Datei löschen = Standardwerte.
Mehr dazu unter [Einstellungen & Theme](/architektur/einstellungen).
:::
