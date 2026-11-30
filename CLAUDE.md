# ShotPost

Avalonia-Desktop-App (.NET 10, MVVM mit CommunityToolkit.Mvvm): liest Meyton-Ergebnisse aus der
SSMDB2 (nur lesend) und sendet sie an einen Server: automatisch fuer heute, manuell fuer einen
beliebigen Tag. Was gesendet wurde, steht im lokalen SQLite-Store (`sync.db`).

## Befehle

- Formatieren: `dotnet csharpier format .` (CI prueft mit `dotnet csharpier check .`)
- Bauen: `dotnet build` (baut `ShotPost.slnx` mit allen Projekten) – in der CI (`CI=true`) sind Warnungen Fehler
- Testdatenbanken: `docker compose up -d` (Ports 3306–3309, siehe `docker-compose.yml`)
- Doku: `cd docs && npm install && npm run dev` / `npm run build`
- Test-Server fuer den Sync: `dotnet run --project tools/ShotPost.MockServer` (URL `http://localhost:5080/sync`)
- Installer (unter `src/ShotPost/installer/`): `windows/build.ps1`, `linux/build-deb.sh` + `build-rpm.sh` (unter Windows: `linux/build-docker.ps1`), `macos/build-pkg.sh`
  (Ausgabe `src/ShotPost/installer/out/`); Release per Tag `v*`
- Testdaten + Sync ohne GUI: `dotnet run --project tools/ShotPost.TestKit -- generate|change|clear|plan|sync`

## Aufbau

- `src/ShotPost/` = alles zum Produkt: `ShotPost.Core` (ohne Avalonia: `Data/`, `Models/`, `Services/`),
  `ShotPost.Desktop` (Avalonia-App: `Views/`, `ViewModels/`, `ThemeService`), `installer/`.
- `tools/` = Entwickler-Hilfen (`ShotPost.MockServer`, `ShotPost.TestKit` -> referenziert Core).
- Gemeinsame Build-Einstellungen in `Directory.Build.props`. Namespaces bleiben `ShotPost.*`.
- Neuer Code ohne UI-Bezug gehoert nach Core; Core darf kein Avalonia referenzieren.

## Konventionen

- Code-Kommentare und Bezeichner englisch. Ausnahmen: Meyton-Fachbegriffe, die an DB-Spalten,
  JSON-Payload, `settings.json` oder `sync.db` gebunden sind (`Scheibe`, `Serie`, `Treffer` samt Feldern,
  `AppSettings`-Properties, SQL-Spalten). Texte fuer Nutzer (UI, Meldungen, Konsolenausgabe) bleiben deutsch.
- Doku-Texte unter `docs/` deutsch mit Umlauten.
- `XyzViewModel` gehoert zu `Views/XyzView` (ViewLocator arbeitet ueber den Namen).
- Brand-Farben in XAML immer als `DynamicResource`.

## Dokumentation

Die Entwickler-Doku liegt unter `docs/` (VitePress). **Aendert sich Code, wird die passende Seite
im selben Arbeitsschritt mit aktualisiert.** Ein Stop-Hook (`.claude/hooks/docs-sync.mjs`) erinnert
daran, falls Code ohne Doku-Aenderung bearbeitet wurde.

| Geaenderter Code | Doku-Seite |
| --- | --- |
| `Core/Data/` | `docs/development/architektur/datenzugriff.md` |
| `Core/Models/Scheibe.cs`, `Serie.cs`, `Treffer.cs` | `docs/development/architektur/modelle.md` |
| `Core/Models/AppSettings.cs`, `Core/Services/SettingsService.cs`, `Desktop/Services/ThemeService.cs`, `Desktop/ViewModels/SettingsViewModel.cs` | `docs/development/architektur/einstellungen.md` |
| `Core/Services/PayloadBuilder.cs`, `Desktop/ViewModels/DataTableViewModel.cs` | `docs/development/architektur/payload.md` |
| `Core/Services/SyncService.cs`, `SyncScheduler.cs`, `ServerClient.cs`, `Core/Data/SyncStore.cs`, `Core/Models/SyncRun.cs`, `SyncItem.cs` | `docs/development/architektur/sync.md` |
| `Desktop/Views/`, uebrige `Desktop/ViewModels/`, `App.axaml`, `ViewLocator.cs` | `docs/development/architektur/oberflaeche.md` |
| `Desktop/Program.cs`, `App.axaml.cs`, neue Projekte/Schichten/Ordner, `ShotPost.slnx` | `docs/development/architektur/index.md`, `docs/getStarted/projektstruktur.md` |
| `docker-compose.yml`, `database/`, `global.json` | `docs/getStarted/fast-start.md` |
| `tools/ShotPost.MockServer/` | `docs/getStarted/testserver.md` |
| `tools/ShotPost.TestKit/` | `docs/getStarted/testkit.md` |
| `.github/workflows/`, `.editorconfig`, `Directory.Build.props`, `*.csproj`, `dotnet-tools.json` | `docs/getStarted/workflow.md` |
| `src/ShotPost/installer/`, `.github/workflows/release.yml`, `Core/Services/InstallationService.cs` | `docs/getStarted/installer.md` |
| Neue Features / Status (z.B. Sync) | `docs/getStarted/index.md` |
| Neue Avalonia-/Toolkit-Muster | `docs/framework/` |

`Core/` = `src/ShotPost/ShotPost.Core/`, `Desktop/` = `src/ShotPost/ShotPost.Desktop/`.

Regeln fuer die Doku:

- Kurz halten: zum schnellen Nachschlagen, keine vollstaendige API-Referenz. Fuer Details auf die
  offiziellen Dokus verlinken.
- Nur beschreiben, was im Code tatsaechlich so ist; veraltete Aussagen entfernen statt ergaenzen.
- Neue Seiten in `docs/.vitepress/config.mts` (Sidebar) eintragen.
- Nach Doku-Aenderungen `npm run build` in `docs/` ausfuehren (findet tote Links).
