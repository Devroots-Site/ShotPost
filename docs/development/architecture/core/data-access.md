# Datenzugriff (SSMDB2)

Alles unter `Core/Data/`. Der Zugriff ist **ausschließlich lesend**.

## Ablauf einer Abfrage

```text
SsmdbReader.ReadPageAsync(settings, tabelle, limit, offset)
  1. Verbindung öffnen            (MySqlConnector, Timeout 5 s)
  2. SsmdbSchemaDetector          → welche Spalten gibt es?   → SsmdbSchema
  3. SsmdbQueries                 → SELECT mit festen Spaltennamen
  4. Dapper (QueryAsync<T>)       → Zeile → Scheibe | Serie | Treffer
  5. Ergebnis: SsmdbPage(Rows, TotalCount, VersionLabel)
```

Für den Sync liest `SsmdbReader.ReadDayAsync(settings, tag)` alle Scheiben eines Tages
(`Zeitstempel`, ersatzweise `Startzeit`, im Bereich `[Tag, Tag+1)`) und danach deren Serien und
Treffer per `WHERE ScheibenID IN @ids` (Dapper expandiert die Liste; in Blöcken à 500 IDs).
Ergebnis: `SsmdbDayData(Scheiben, Serien, Treffer, VersionLabel)`.

`ReadScheibenTimesAsync(settings)` liest nur `ScheibenID`, `Startzeit` und `Zeitstempel` aller Scheiben
für die [Stichprobe der Quelle](../sync/server-requests#quelle).

::: warning Nulldaten (`0000-00-00 00:00:00`)
Meyton schreibt in manche Zeilen ein Nulldatum (gesehen in `Scheiben.Startzeit`,
`Scheiben.Zeitstempel` und `Treffer.Zeitstempel`). MySqlConnector bricht dabei standardmäßig ab.
Deshalb setzt `BuildConnectionString` [`ConvertZeroDateTime=true`](https://mysqlconnector.net/connection-options/)
(liefert `DateTime.MinValue`), und `SsmdbReader` macht daraus `null`. Im Tagesfilter zählt ein
Nulldatum in `Zeitstempel` wie `NULL`, dann entscheidet `Startzeit`.
:::

## Die Klassen

| Klasse | Aufgabe |
| --- | --- |
| `SsmdbReader` | Einstieg: baut die Verbindung, liest eine Seite einer Tabelle oder einen ganzen Tag (per Dapper) |
| `SsmdbSchemaDetector` | liest vorhandene Spalten aus `information_schema.COLUMNS` |
| `SsmdbSchema` | beantwortet `Has(tabelle, spalte)` und liefert ein `VersionLabel` |
| `SsmdbQueries` | baut die `SELECT`-Statements aus festen Spaltenlisten (`SsmdbColumn`) – siehe [Schemaversionen](./schema-versions) |
| `SyncStore` | **eigene** SQLite-Datei `sync.db`: gesendete Scheiben und Sync-Protokoll – siehe [Lokaler Store](../sync/store) |

## Mapping mit Dapper

[Dapper](https://www.learndapper.com/) ordnet jede Ergebnisspalte der gleichnamigen Property im
Modell zu (Groß-/Kleinschreibung egal, Reihenfolge egal). Unterschiedliche Zahlentypen je Version
(z.B. `SportpassID` als `INT` oder `BIGINT`) konvertiert Dapper selbst.

::: info Warum kein EF Core?
Die SSMDB2 gehört Meyton: Wir lesen nur und spielen keine Migrations ein. Außerdem fehlen je nach
Version Spalten, ein festes EF-Modell würde dort fehlschlagen. Dapper mit selbst gebautem `SELECT`
deckt das mit wenig Aufwand ab.
:::

## Sicherheit

- Tabellen- und Spaltennamen kommen aus festen Listen, nie aus Nutzereingaben.
- Werte (`LIMIT`, `OFFSET`, Datenbankname, Tagesgrenzen, ScheibenIDs) gehen als Parameter.
- Fehlt eine der drei Tabellen, wirft der Detector eine `SsmdbSchemaException`
  („Ist das eine SSMDB2?").

Weiterführend: [MySqlConnector-Dokumentation](https://mysqlconnector.net/),
[Dapper-Dokumentation](https://www.learndapper.com/)
