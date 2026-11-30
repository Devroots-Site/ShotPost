# Was gesendet wird

`POST {ServerUrl}` mit JSON aus [`PayloadBuilder.BuildBatch`](../core/payload) – also genau der Aufbau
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
[Schlüsselfelder](../core/payload#schlusselfelder) **upserten**, denn geänderte Scheiben kommen erneut.

Fehlerantworten werden in verständliche Meldungen übersetzt (401/403 Zugang abgelehnt, 404 Adresse
falsch, 5xx Serverfehler), dahinter stehen Status und höchstens 200 Zeichen der Antwort; HTML-Fehlerseiten
werden weggelassen. Netzwerk- und MySQL-Fehler übersetzt `Services/ErrorText` (z. B. falsches
Passwort, Datenbank unbekannt, Host nicht erreichbar) und hängt die Originalmeldung als Detail an.

Zum lokalen Ausprobieren gibt es den [Test-Server](/getStarted/testserver).

## Ausblick

Das manuelle „Updates senden" im Dashboard kann auf `PlanAsync` aufsetzen: Scheiben im Zustand
`Changed` anzeigen und gezielt senden.
