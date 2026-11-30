# Schemaversionen

Die Versionsnummer steht nicht in der SSMDB2. Deshalb prüft `SsmdbSchemaDetector`, **welche Spalten
existieren** (Feature-Erkennung statt Versionsnummer):

| Spalte | vorhanden ab |
| --- | --- |
| `Scheiben.StandNrText` | V8 |
| `Treffer.Serie` | V8 |
| `Scheiben.BesterTeiler001` | V9 |

Fehlt eine Spalte, schreibt `SsmdbQueries` stattdessen `NULL AS Spalte` ins `SELECT`. Dadurch
liefert jede Version **dieselben Spaltennamen**, und dieselben [Modelle](./models) passen für alle Versionen.

```sql
-- V5: StandNrText fehlt
SELECT `ScheibenID`, …, NULL AS `StandNrText`, … FROM `Scheiben` ORDER BY ScheibenID
```

`VersionLabel` ist nur eine grobe Einordnung für die Anzeige: `V5/V7`, `V8` oder `V9 oder neuer`
(V5 und V7 lassen sich an den Spalten nicht unterscheiden).

## Eine Spalte ergänzen

Zwei Stellen:

1. Property im Modell (`Core/Models/`)
2. Spaltenname in der Liste in `SsmdbQueries` (`ScheibenColumns`, `SerienColumns`, `TrefferColumns`)

Heißt die Property anders als die Spalte, einen Alias angeben:

```csharp
new("Serie", "SerieNr"),   // SELECT `Serie` AS `SerieNr`
```

Gibt es die Spalte erst ab einer bestimmten Version, die Property nullable machen und die Version
in die Tabelle oben eintragen.

Zum Ausprobieren mit allen Versionen: Testdatenbanken V5–V9 aus dem [Schnellstart](/getStarted/fast-start#testdatenbanken).
