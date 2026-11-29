# Überblick

ShotPost ist eine Desktop-App, die Schießergebnisse aus einer **Meyton-Datenbank (SSMDB2)** liest
und an einen frei einstellbaren Server überträgt.

## Aktueller Stand

| Bereich | Status |
| --- | --- |
| Startseite als Sync-Dashboard, Ladebildschirm, Navigation | vorhanden |
| Einstellungen (Server, Daten, Darstellung, Synchronisation, Datenbank) | vorhanden |
| Datenbank-Ansicht (nur lesend, mit Seitenwechsel) | vorhanden |
| Payload-Vorschau in den Einstellungen | vorhanden |
| [Synchronisation](/architektur/sync): automatisch (heute) und manuell (beliebiger Tag) | vorhanden |
| [Installer](./installer) für Windows, Linux (.deb, .rpm) und macOS (.pkg) | vorhanden |
| Manuelles „Updates senden" im Dashboard | geplant |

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

## Wo weiterlesen?

- Erste Schritte: [Schnellstart](./schnellstart)
- Wo liegt was: [Projektstruktur](./projektstruktur)
- Vor dem ersten Commit: [Entwicklungs-Workflow](./workflow)
- Neu in Avalonia: [Framework](/framework/)
