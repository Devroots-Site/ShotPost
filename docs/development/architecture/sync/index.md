# Synchronisation

Der Sync sendet Scheiben samt Serien und Treffern an den Server aus den Einstellungen. Automatisch
läuft er für **heute** (plus verpasste Vortage, siehe [Automatik](./scheduler)), manuell (Seite
[„Tag nachsenden“](../desktop/pages#tag-nachsenden)) für **einen beliebigen Tag**.

| Klasse | Aufgabe |
| --- | --- |
| `Services/SyncService` | Abgleich (`PlanAsync`) und Lauf (`RunAsync`, `RetryLastAsync`) |
| `Services/SyncScheduler` | startet den automatischen Lauf im Intervall, kennt `NextRunAt` – siehe [Automatik](./scheduler) |
| `Services/SourceAnchors` | Stichprobe bekannter Scheiben, an der der Server die Meyton-Datenbank wiedererkennt – siehe [Was gesendet wird](./server-requests#quelle) |
| `Services/ServerClient` | `POST` an `ServerUrl`, optionaler Header, Erfolg = HTTP 2xx – siehe [Was gesendet wird](./server-requests) |
| `Data/SyncStore` | lokaler SQLite-Store: gesendete Scheiben + Protokoll der Läufe – siehe [Lokaler Store](./store) |
| `Data/SsmdbReader.ReadDayAsync` | liest alle Scheiben eines Tages mit Serien und Treffern – siehe [Datenzugriff](../core/data-access) |

Alle Klassen liegen in [ShotPost.Core](../core/).

## Ablauf eines Laufs

```text
RunAsync(days, trigger, resendAll)
  je Tag:  ReadDayAsync → Hash je Scheibe → Abgleich mit SyncStore → Zustand
  dann:    Stichprobe der Scheiben lesen (SourceAnchors), nur wenn etwas zu senden ist
           neue + geänderte Scheiben in Batches à 25 senden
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
- **Logdatei:** Nach jedem Lauf schreibt `LogRun` eine Zeile (Auslöser, Tage, Status, Ergebnis,
  Dauer, Fehlertext) in die [Logdatei](../core/#logdatei-applog); bei „Unerwarteter Fehler“ mit
  Stacktrace. Scheitert das Speichern in `sync.db`, steht auch das dort.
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
