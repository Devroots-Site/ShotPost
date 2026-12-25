# Payload

`Core/Services/PayloadBuilder.cs` baut aus den Modellen das Objekt, das an den Server geht – nur mit
den in den Einstellungen ausgewählten Tabellen und Feldern. Dieselbe Methode (`BuildBatch`) liefert
die Vorschau in den Einstellungen und den Body beim [Sync](../sync/), beides sieht also gleich aus.

## Funktionen

| Methode | Aufgabe |
| --- | --- |
| `GetFieldNames(Type)` | alle sendbaren Felder eines Modells, in Deklarationsreihenfolge |
| `IsKeyField(Type, string)` | ist das Feld ein Schlüsselfeld? |
| `Build<T>(item, selectedFields)` | Dictionary aus Feldname → Wert; `null` = alle Felder |
| `BuildBatch(scheiben, serien, treffer, settings)` | `{ "Scheiben", "Serien", "Treffer" }`, nur eingeschaltete Tabellen |
| `FilterTreffer(treffer, settings)` | lässt Probeschüsse weg, wenn `SendProbeschuesse` aus ist |

Beim Senden ergänzt der Sync noch [`Quelle`](../sync/server-requests#quelle); das Feld ist nicht Teil
von `BuildBatch` und fehlt deshalb in der Vorschau.

Der Sync bildet außerdem je Scheibe einen SHA-256 über ihr `BuildBatch`-JSON. Ändert man die
Feldauswahl, ändern sich deshalb alle Hashes und die Scheiben werden erneut gesendet.

## Schlüsselfelder

Schlüsselfelder werden **immer** gesendet, sonst ließen sich Datensätze nicht zuordnen.
In der Oberfläche sind sie nicht abwählbar.

| Modell | Schlüsselfelder |
| --- | --- |
| `Scheibe` | `ScheibenID` |
| `Serie` | `ScheibenID`, `Stellung`, `SerieNr` |
| `Treffer` | `ScheibenID`, `Stellung`, `TrefferNr` |

## Zusammenspiel mit den Einstellungen

- `DataTableViewModel` (Desktop) stellt je Tabelle die Feldliste mit Häkchen dar
  (`FieldOptionViewModel` je Feld).
- Jede Änderung löst `SettingsViewModel.UpdatePayloadPreview` aus.
- Die Vorschau nutzt leere Beispieldatensätze (der Treffer mit `Stellung = 1`, damit er nicht als
  Probeschuss herausgefiltert wird) und zeigt damit die **Struktur**:

```json
{
  "Scheiben": [{ "ScheibenID": 0, "Nachname": null }],
  "Serien": [{ "ScheibenID": 0, "Stellung": 0, "SerieNr": 0 }]
}
```

Ein neues Modell-Feld erscheint ohne weiteres Zutun in Auswahl und Vorschau –
siehe [Modelle](./models).
