# Synchronisation

Der Sync sendet Scheiben samt Serien und Treffern an den Server aus den Einstellungen. Automatisch
läuft er für **heute** (plus verpasste Vortage, siehe [Automatik](#automatik)), manuell (Seite „Tag nachsenden") für **einen beliebigen Tag**.

| Klasse | Aufgabe |
| --- | --- |
| `Services/SyncService` | Abgleich (`PlanAsync`) und Lauf (`RunAsync`, `RetryLastAsync`) |
| `Services/SyncScheduler` | startet den automatischen Lauf im Intervall, kennt `NextRunAt` |
| `Services/ServerClient` | `POST` an `ServerUrl`, optionaler Header, Erfolg = HTTP 2xx |
| `Data/SyncStore` | lokaler SQLite-Store: gesendete Scheiben + Protokoll der Läufe |
| `Data/SsmdbReader.ReadDayAsync` | liest alle Scheiben eines Tages mit Serien und Treffern |

## Ablauf eines Laufs

```text
RunAsync(days, trigger, resendAll)
  je Tag:  ReadDayAsync → Hash je Scheibe → Abgleich mit SyncStore → Zustand
  dann:    neue + geänderte Scheiben in Batches à 25 senden
           nach jedem 2xx: Batch im SyncStore markieren
  zum Schluss: Lauf in SyncRuns protokollieren, Event RunCompleted
```

- **Einheit ist die Scheibe** mit ihren Serien und Treffern. Der Tag richtet sich nach
  `Scheiben.Zeitstempel` (leer → `Startzeit`), abgefragt als Bereich `[Tag 00:00, Tag+1)`.
- **Hash:** SHA-256 über genau das JSON, das für die Scheibe gesendet würde. Ändern sich Daten in
  Meyton *oder* die Feldauswahl, ändert sich der Hash → die Scheibe geht automatisch erneut raus.
- **Ruhezeit 60 s** (`SyncService.QuietPeriod`): Ist `Zeitstempel` der Scheibe oder ihres jüngsten Treffers jünger, wird sie
  zurückgestellt (der Schütze schießt vermutlich noch).
- **Fehler:** Der Lauf bricht beim ersten fehlgeschlagenen Batch ab. Was schon angekommen ist, ist
  markiert; der Rest bleibt „offen" und geht beim nächsten Lauf oder mit „Sync neu starten" raus.
  Dadurch kann ein Lauf jederzeit wiederholt werden, ohne doppelt zu senden.
- **Nur ein Lauf gleichzeitig** (`SemaphoreSlim`). Startet man währenddessen einen weiteren,
  liefert `RunAsync` `null`.
- `RunAsync` wirft nicht: Fehler (DB, HTTP, Zeitüberschreitung, auch unerwartete wie ein
  Mapping-Fehler) stehen im zurückgegebenen `SyncRun`. Der Lock wird auch dann freigegeben, wenn
  das Protokollieren des Laufs scheitert.
- **Ohne Einrichtung kein Lauf:** `CheckConfiguration` verlangt Datenbank, eine gültige
  Server-Adresse und mindestens eine eingeschaltete Tabelle (sonst gingen nur leere `{}` raus).
- Lesen, Hashen und Abgleichen (`PlanAsync`) laufen per `Task.Run` abseits des UI-Threads.

### Zustände einer Scheibe

| `SyncItemState` | Bedeutung | wird gesendet |
| --- | --- | --- |
| `New` | noch nie gesendet | ja |
| `Changed` | Hash weicht vom gesendeten ab | ja |
| `Unchanged` | Hash gleich | nur mit „Alles neu senden" |
| `Deferred` | jünger als die Ruhezeit | beim nächsten Lauf |

In der Oberfläche heißen sie „Neu", „Geändert", „Bereits gesendet" und „Zurückgestellt" (`SyncItem.TextOf`).

Erneut gesendete unveränderte Scheiben („Alles neu senden") zählen im Protokoll als „aktualisiert".

## Automatik

`SyncScheduler` läuft ab dem Ende des Ladebildschirms:

- erster Lauf 10 s nach dem Start, danach alle `SyncIntervalMinutes`,
- liegt der letzte erfolgreiche automatische Lauf vor heute, werden zusätzlich **die Tage ab
  diesem Lauf** mitgenommen (Nachzügler vom Abend, Tage, an denen ShotPost aus war), höchstens
  7 Tage zurück,
- als „heute erledigt" gilt ein Lauf erst, wenn er nach Ablauf der Ruhezeit seit Mitternacht
  gestartet ist – vorher könnten Scheiben vom Vortag noch zurückgestellt sein. Dieselbe Regel gilt
  beim Programmstart für den letzten erfolgreichen Lauf aus dem Sync-Store,
- ist der Sync nicht eingerichtet, wird der Termin still ausgelassen,
- ein Fehler in einem Durchlauf beendet die Automatik nicht; der nächste Termin folgt normal,
- `SettingsService.Saved` → `Reschedule()`: Intervall und Schalter `AutoSyncEnabled` gelten sofort.

## Was gesendet wird

`POST {ServerUrl}` mit JSON aus [`PayloadBuilder.BuildBatch`](./payload) – also genau der Aufbau
der Vorschau in den Einstellungen, mit bis zu 25 Scheiben je Request:

```json
{ "Scheiben": [ … ], "Serien": [ … ], "Treffer": [ … ] }
```

Optional wird ein Header mitgeschickt (`ServerHeaderName`/`ServerHeaderValue`, z. B.
`Authorization: Bearer …`). Lässt sich der Header nicht setzen (ungültiger Name, Content-Header),
scheitert der Lauf mit einer Meldung, statt ohne Header zu senden. Zeitlimit je Request: 30 s.

Umleitungen (`3xx`) werden **nicht** verfolgt, sondern sind ein Fehler: .NET würde aus dem POST
ein GET ohne Body machen, und eine `2xx`-Antwort der Zielseite sähe wie ein erfolgreicher Sync aus.
Die Server-Adresse muss also direkt stimmen (z. B. `https://` statt `http://`). Der Server sollte Datensätze über die
[Schlüsselfelder](./payload#schlusselfelder) **upserten**, denn geänderte Scheiben kommen erneut.

Fehlerantworten werden in verständliche Meldungen übersetzt (401/403 Zugang abgelehnt, 404 Adresse
falsch, 5xx Serverfehler), dahinter stehen Status und höchstens 200 Zeichen der Antwort; HTML-Fehlerseiten
werden weggelassen. Netzwerk- und MySQL-Fehler übersetzt `Services/ErrorText` (z. B. falsches
Passwort, Datenbank unbekannt, Host nicht erreichbar) und hängt die Originalmeldung als Detail an.

Zum lokalen Ausprobieren gibt es den [Test-Server](/getStarted/testserver).

## Lokaler Store (SQLite)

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

## Ausblick

Das manuelle „Updates senden" im Dashboard kann auf `PlanAsync` aufsetzen: Scheiben im Zustand
`Changed` anzeigen und gezielt senden.
