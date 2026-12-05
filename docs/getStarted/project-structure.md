# Projektstruktur

Eine Solution (`ShotPost.slnx`) mit mehreren Projekten. Was zum Produkt ShotPost gehört, liegt
unter `src/ShotPost/` (App-Projekte und Installer), Hilfsprogramme zum Entwickeln unter `tools/`.
Ordner = Namespace (`ShotPost.Data`, `ShotPost.Views`, …).

```text
ShotPost/
├─ ShotPost.slnx               Solution: alle Projekte (dotnet build baut alles)
├─ Directory.Build.props       Gemeinsame Einstellungen aller Projekte (Analyzer, CI-Regeln)
├─ src/
│  └─ ShotPost/                Alles, was zum Produkt ShotPost gehört
│     ├─ ShotPost.Core/        Bibliothek ohne Oberfläche
│     │  ├─ Data/              Lesender Zugriff auf die SSMDB2, lokaler Sync-Store (SQLite)
│     │  ├─ Models/            Scheibe, Serie, Treffer, AppSettings, SyncRun, SyncItem
│     │  └─ Services/          Einstellungen, Payload, Sync, Scheduler, Server-Client, Logdatei, Installations-Erkennung
│     ├─ ShotPost.Desktop/     Avalonia-App (Programm heißt weiter ShotPost)
│     │  ├─ Program.cs         Einstiegspunkt, konfiguriert Avalonia
│     │  ├─ App.axaml(.cs)     Globale Ressourcen/Styles, baut MainWindow + MainViewModel
│     │  ├─ ViewLocator.cs     Findet zur ViewModel-Klasse die passende View
│     │  ├─ Views/             Oberfläche (XAML) – eine View je Seite
│     │  ├─ ViewModels/        Zustand und Befehle der Seiten
│     │  ├─ Services/          ThemeService (einziger Service mit Avalonia-Abhängigkeit)
│     │  └─ Assets/            Icon
│     └─ installer/            Installer-Skripte je Plattform (windows/, linux/, macos/), Ausgabe in out/
├─ tools/
│  ├─ ShotPost.MockServer/     Test-Server, der Sync-POSTs annimmt
│  ├─ ShotPost.TestKit/        Konsolen-Tool: Testdaten anlegen und ohne GUI syncen (nutzt ShotPost.Core)
│  └─ ShotPost.Screenshots/    Rendert die App headless und speichert die Bilder fürs Handbuch
├─ database/                   SQL-Dumps der Testdatenbanken (V5, V7, V8, V9) und Testdaten
├─ docker-compose.yml          Testdatenbanken
├─ docs/                       Diese Dokumentation (VitePress)
├─ user-docs/                  Benutzerhandbuch (eigenes VitePress-Projekt, siehe [Benutzerhandbuch](./user-docs))
└─ .github/workflows/          CI- und Release-Pipeline
```

Abhängigkeiten: `ShotPost.Desktop` → `ShotPost.Core` ← `ShotPost.TestKit`. Core kennt kein
Avalonia, deshalb kann das TestKit den echten Sync-Code ohne Oberfläche nutzen.
`ShotPost.Screenshots` referenziert Desktop und TestKit.

## Konfigurationsdateien

| Datei | Zweck |
| --- | --- |
| `global.json` | legt die .NET-SDK-Version fest |
| `dotnet-tools.json` | lokale Tools (CSharpier) |
| `.editorconfig` | Stilregeln; werden im Build geprüft |
| `Directory.Build.props` | gilt für alle Projekte: `net10.0`, `Nullable`, Analyzer, `TreatWarningsAsErrors` in der CI |
| `ShotPost.Desktop.csproj` | Avalonia-Pakete, `Version` und Publish-Optionen der [Installer](./installer) |
| `ShotPost.Core.csproj` | Datenbank-Pakete (Dapper, MySqlConnector, Sqlite) |
