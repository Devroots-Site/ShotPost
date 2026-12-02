---
code:
  - text: Ansicht
    path: src/ShotPost/ShotPost.Desktop/Views/SyncView.axaml
  - text: Logik der Seite
    path: src/ShotPost/ShotPost.Desktop/ViewModels/SyncViewModel.cs
  - text: Zustand je Scheibe
    path: src/ShotPost/ShotPost.Core/Models/SyncItem.cs
---

# Tag nachsenden

Hier lässt sich ein beliebiger Tag prüfen und senden, etwa nach einem Wettkampf, bei dem
ShotPost nicht lief, oder wenn der Server Daten verloren hat.

![Tag nachsenden mit Vorschau](/screenshots/sync.png)

## Ablauf

1. Im Datumsfeld den Tag wählen. Die Vorschau lädt automatisch, „Vorschau laden“ lädt sie neu.
2. Die Tabelle prüfen: Sie zeigt jede Scheibe des Tages und ihren Zustand.
3. Auf **„Tag synchronisieren“** klicken. Gesendet werden die neuen und geänderten Scheiben.
4. Die Meldung unter den Schaltflächen nennt das Ergebnis, z. B.
   „Sync erfolgreich: 3 gesendet · 7 unverändert.“

Beim Senden wird nichts in der Meyton-Datenbank verändert. Die Vorschau sendet nichts.

## Zustände in der Tabelle

| Zustand | Bedeutung | Wird gesendet? |
| --- | --- | --- |
| Neu | Noch nie gesendet | ja |
| Geändert | Schon gesendet, seitdem aber geändert | ja |
| Bereits gesendet | Genau dieser Stand ist schon beim Server | nur mit „Alles neu senden“ |
| Zurückgestellt | Vor weniger als einer Minute wurde noch geschossen | nein, kommt beim nächsten Sync |

Die Tabelle hat die Spalten ScheibenID, Name, Disziplin, Zeitstempel (letzte Änderung laut
Meyton), Zustand und Zuletzt gesendet (wann die Scheibe zuletzt beim Server angekommen ist). Ein
Klick auf einen Spaltenkopf sortiert danach.
Über der Tabelle steht die Zusammenfassung, z. B.
„10 Scheiben · 1 neu · 1 geändert · 7 bereits gesendet · 1 zurückgestellt“.

## Alles neu senden

Ist der Schalter **„Alles neu senden“** an, gehen auch bereits gesendete, unveränderte Scheiben
noch einmal an den Server. Das ist nur nötig, wenn der Server Daten verloren hat oder der
Server-Betreiber darum bittet.

## Hinweise

- „Gerade läuft ein Sync – bitte kurz warten.“: Ein automatischer Sync läuft schon. Nach dessen
  Ende lässt sich der Tag senden.
- „Für diesen Tag gibt es keine Scheiben.“: In der Meyton-Datenbank gibt es an diesem Tag keine
  Ergebnisse.
- Fehlt die Einrichtung oder ist die Datenbank nicht erreichbar, steht die Meldung rot unter den
  Schaltflächen, daneben „Zu den Einstellungen“. Erklärungen: [Fehlermeldungen](../help/messages).
