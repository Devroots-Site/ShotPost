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

::: warning Linux mit altem glibc
Die mitgelieferte `libe_sqlite3.so` (SQLitePCLRaw 3) braucht glibc 2.34. Auf älteren Systemen
(z.B. openSUSE Leap 15.5 mit glibc 2.31) lässt sie sich nicht laden, und `SqliteConnection` wirft
„The type initializer … threw an exception“. `Core/Data/SqliteNativeLibrary.cs` hängt sich deshalb
unter Linux per [`NativeLibrary.SetDllImportResolver`](https://learn.microsoft.com/dotnet/api/system.runtime.interopservices.nativelibrary.setdllimportresolver)
vor den SQLitePCLRaw-Provider: zuerst die mitgelieferte Bibliothek, sonst `libsqlite3.so.0` des
Systems (ein Eintrag im Log). `SyncStore` registriert das im statischen Konstruktor, also vor der
ersten Verbindung. Die Linux-Pakete hängen deshalb von `libsqlite3` ab.
:::
