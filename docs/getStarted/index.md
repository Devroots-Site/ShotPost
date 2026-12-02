# Überblick

ShotPost ist eine Desktop-App, die Schießergebnisse aus einer **Meyton-Datenbank (SSMDB2)** liest
und das Mangement erleichtert.

::: tip Handbuch für Nutzer
Bedienung, Einrichtung und Fehlersuche aus Sicht der Nutzer stehen im separaten
[Benutzerhandbuch](./user-docs) (`user-docs/`).
:::

## Der überblick
### Ergebnisse Syncen

Akutell ist es möglich die Ergebnisse aus der Meyton Datenbank per API anbindung zu syncen. Heist es werden in den Einstellungen festgelegt was an einen Server übermittelt werden soll + deren Interval. Im anschluss wird werden dann diese daten an den Server übertragen. 


## Technik

| Thema | Eingesetzt |
| --- | --- |
| Sprache / Laufzeit | C# auf .NET 10 (`global.json` legt das SDK fest) |
| Oberfläche | [Avalonia UI](https://docs.avaloniaui.net/) 12 mit Fluent-Theme |
| MVVM | [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) |
| Datenbank | [MySqlConnector](https://mysqlconnector.net/) gegen MariaDB/MySQL, Mapping mit [Dapper](https://www.learndapper.com/) |
| Lokaler Sync-Store | SQLite über [Microsoft.Data.Sqlite](https://learn.microsoft.com/dotnet/standard/data/sqlite/) |
| Formatierung | [CSharpier](https://csharpier.com/) als lokales dotnet-Tool |
| CI / Release | GitHub Actions (`.github/workflows/ci.yml`, `release.yml`) |
