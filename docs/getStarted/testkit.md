# TestKit

`tools/ShotPost.TestKit` ist ein Konsolen-Tool zum Testen des [Syncs](/development/architecture/sync/) ohne Oberfläche:
Es legt beliebig viele Testscheiben in den [Testdatenbanken](./fast-start#testdatenbanken) an,
simuliert Änderungen und sendet einen Tag mit dem **echten** `SyncService` der App an den
[Test-Server](./testserver).

Der Sync-Code wird nicht kopiert: `ShotPost.TestKit.csproj` referenziert die Bibliothek
`src/ShotPost/ShotPost.Core` (Data, Modelle, Sync-Services – alles ohne Avalonia).

## Typischer Ablauf

```bash
docker compose up -d
dotnet run --project tools/ShotPost.MockServer          # zweites Terminal

dotnet run --project tools/ShotPost.TestKit -- generate --count 30   # 30 Scheiben für heute in V9
dotnet run --project tools/ShotPost.TestKit -- plan                  # Vorschau: 30× Neu
dotnet run --project tools/ShotPost.TestKit -- sync                  # 2 POSTs (25 + 5) am Server
dotnet run --project tools/ShotPost.TestKit -- change                # Ring-Korrektur an der neuesten Scheibe
dotnet run --project tools/ShotPost.TestKit -- sync                  # genau 1 Scheibe „Geändert"
dotnet run --project tools/ShotPost.TestKit -- clear                 # TestKit-Scheiben wieder weg
```

## Befehle

| Befehl | Wirkung |
| --- | --- |
| `generate` | neue Scheiben mit Serien und Treffern anlegen |
| `change` | 2. Treffer einer Scheibe um 1,0 Ring korrigieren (Serie und Total mit) → neuer Hash |
| `clear` | alle TestKit-Scheiben löschen |
| `plan` | Sync-Zustand je Scheibe anzeigen, nichts senden |
| `sync` | Tag senden; Exit-Code `1`, wenn der Lauf fehlschlägt |

| Option | Wirkung |
| --- | --- |
| `--v <5\|7\|8\|9>` / `--all` | Testdatenbank (Standard V9) bzw. alle vier nacheinander |
| `--day heute\|gestern\|yyyy-MM-dd` | Tag für `generate`, `plan`, `sync` (Standard heute) |
| `--count <n>`, `--schuss <n>` | `generate`: Anzahl Scheiben (5) und Schuss je Scheibe (20) |
| `--probe` | `generate`: zusätzlich 3–5 Probeschüsse (Stellung 0) |
| `--live` | `generate`: letzter Schuss der ersten Scheibe „jetzt“ → 60 s zurückgestellt |
| `--id <n>` | `change`: diese Scheibe statt der neuesten |
| `--alle-neu` | `sync`: auch unveränderte Scheiben senden |
| `--reset` | `sync`/`plan`: Test-Sync-Store vorher leeren |
| `--server <url>` | `sync`: Ziel (Standard `http://localhost:5080/sync`) |

## Was es anfasst

- **Testdatenbank**: nur Scheiben ab ID **1000**. Grunddump (ID 1) und die SQL-Testdaten
  (100–302) bleiben, `clear` löscht nur ≥ 1000. Spalten, die es erst ab V8/V9 gibt
  (`StandNrText`, `Treffer.Serie`, `BesterTeiler001`), werden per Schema-Erkennung befüllt.
- **Einstellungen**: Feldauswahl, Tabellen und Header kommen aus der App-`settings.json`;
  DB-Zugang und Server-Adresse setzt das TestKit.
- **Sync-Store**: eigener unter `%AppData%\ShotPost\testkit\` (`settings.json`, `sync.db`, `logs/`) – der
  Stand der App bleibt unberührt. Die Quelle enthält Port und DB-Name, die Versionen kommen sich
  also nicht in die Quere.
- Die Werte sind zufällig, aber stimmig: Serien- und Gesamtringe passen zu den Treffern, der
  letzte Schuss liegt mehr als 60 s zurück (außer mit `--live`).
