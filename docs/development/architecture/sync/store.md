# Lokaler Store (SQLite)

`Core/Data/SyncStore.cs` merkt sich, was schon gesendet wurde, und protokolliert jeden Lauf.

Die Meyton-Datenbank bleibt nur lesend. Markiert wird in `sync.db` neben `settings.json`
(`Environment.SpecialFolder.ApplicationData`: `%AppData%\ShotPost` unter Windows,
`~/.config/ShotPost` unter Linux, `~/Library/Application Support/ShotPost` unter macOS).

```text
SyncedScheiben  (Quelle, ScheibenID) PK, Tag, Hash, SyncedAt
SyncRuns        Id, StartedAt, FinishedAt, Ausloeser, Tage, AlleNeuSenden,
                Neu, Geaendert, Unveraendert, Zurueckgestellt, Offen, Serien, Treffer,
                Status, Fehler
```

Die Spaltennamen bleiben deutsch (bestehende `sync.db`-Dateien); im Code heißen die Properties
von `SyncRun` englisch (`Days`, `ResendAll`, `NewCount`, `ChangedCount`, …, `Error`). Das Mapping
steht in `SyncStore.SyncRunRow`.

- `Quelle` = `host:port/datenbank` – nach einem Wechsel der Meyton-DB vermischen sich ScheibenIDs nicht.
- Zeiten als ISO-8601-Text, Tage als `yyyy-MM-dd`; die Tabellen legt `SyncStore` beim ersten
  Zugriff selbst an (`CREATE TABLE IF NOT EXISTS`).
- `sync.db` löschen = alles gilt wieder als neu.

::: info Warum SQLite?
[`Microsoft.Data.Sqlite`](https://learn.microsoft.com/dotnet/standard/data/sqlite/) bringt die
native SQLite-Bibliothek für Windows, Linux und macOS mit und wird mit dem vorhandenen Dapper
abgefragt. Eine JSON-Datei wäre bei vielen Scheiben langsam und bei einem Absturz während des
Schreibens kaputt; SQLite schreibt transaktional.
:::
