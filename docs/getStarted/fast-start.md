# Schnelleinstieg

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

`docker-compose.yml` startet je SSMDB2-Version einen MariaDB-Container, befüllt aus `database/*.sql`.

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

## Sync ausprobieren

Einen Server zum Empfangen liefert das Repo mit: `dotnet run --project tools/ShotPost.MockServer` und in
den Einstellungen `http://localhost:5080/sync` eintragen – Details unter [Test-Server](./testserver).

### Testdaten für den Sync

Die Grunddumps enthalten nur eine Scheibe vom 18.11.2026. Für den Sync gibt es zusätzliche
Testdaten, deren Zeitstempel relativ zum Einspielzeitpunkt sind (also immer „heute"). Das Skript
lässt sich beliebig oft einspielen; vorhandene Testscheiben (ID ≥ 100) werden vorher gelöscht.

```bash
# in alle vier Testdatenbanken (PowerShell: Get-Content … | docker exec -i …)
for v in 5 7 8 9; do
  docker exec -i shotpost-ssmdb-v$v mariadb -ushotpost -pshotpost ssmdb2_v$v < database/testdaten-sync.sql
done
```

::: tip Wo liegen die Einstellungen?
In `%AppData%\ShotPost\settings.json`. Datei löschen = Standardwerte.
Mehr dazu unter [Einstellungen & Theme](/development/architektur/einstellungen).
:::
