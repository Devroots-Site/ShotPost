# ShotPost

Avalonia-Desktop-App (.NET 10, MVVM mit CommunityToolkit.Mvvm): liest Meyton-Ergebnisse aus der
SSMDB2 (nur lesend) und sendet sie an einen Server: automatisch fuer heute, manuell fuer einen
beliebigen Tag. Was gesendet wurde, steht im lokalen SQLite-Store (`sync.db`).

## Befehle

- Formatieren: `dotnet csharpier format .` (CI prueft mit `dotnet csharpier check .`)
- Bauen: `dotnet build` (baut `ShotPost.slnx` mit allen Projekten) – in der CI (`CI=true`) sind Warnungen Fehler
- Testdatenbanken: `docker compose up -d` (Ports 3306–3309, siehe `docker-compose.yml`)
- Doku: `cd docs && npm install && npm run dev` / `npm run build`
- Benutzerhandbuch: `cd user-docs && npm install && npm run dev` / `npm run build` (vorher `npm run check`: Abgleich mit der App)
- Handbuch-Screenshots: `docker compose up -d`, dann `dotnet run --project tools/ShotPost.Screenshots` (schreibt nach `user-docs/public/screenshots/`)
- Test-Server fuer den Sync: `dotnet run --project tools/ShotPost.MockServer` (URL `http://localhost:5080/sync`)
- Installer (unter `src/ShotPost/installer/`): `windows/build.ps1`, `linux/build-deb.sh` + `build-rpm.sh` (unter Windows: `linux/build-docker.ps1`), `macos/build-pkg.sh`
  (Ausgabe `src/ShotPost/installer/out/`); Release per Tag `v*`
- Testdaten + Sync ohne GUI: `dotnet run --project tools/ShotPost.TestKit -- generate|change|clear|plan|sync`

## Aufbau

- `src/ShotPost/` = alles zum Produkt: `ShotPost.Core` (ohne Avalonia: `Data/`, `Models/`, `Services/`),
  `ShotPost.Desktop` (Avalonia-App: `Views/`, `ViewModels/`, `ThemeService`), `installer/`.
- `tools/` = Entwickler-Hilfen (`ShotPost.MockServer`, `ShotPost.TestKit` -> referenziert Core,
  `ShotPost.Screenshots` -> rendert die App headless fuer das Handbuch).
- `docs/` = Entwickler-Doku, `user-docs/` = Benutzerhandbuch (zwei getrennte VitePress-Projekte).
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
| `Core/Data/Ssmdb*` | `docs/development/architecture/core/data-access.md`, `docs/development/architecture/core/schema-versions.md` |
| `Core/Models/Scheibe.cs`, `Serie.cs`, `Treffer.cs` | `docs/development/architecture/core/models.md` |
| `Core/Models/AppSettings.cs`, `Core/Services/SettingsService.cs` | `docs/development/architecture/core/settings.md` |
| `Desktop/Services/ThemeService.cs`, `Desktop/ViewModels/SettingsViewModel.cs`, `Views/SettingsView.axaml` | `docs/development/architecture/desktop/settings-theme.md` |
| `Core/Services/PayloadBuilder.cs`, `Desktop/ViewModels/DataTableViewModel.cs` | `docs/development/architecture/core/payload.md` |
| `Core/Services/SyncService.cs`, `Core/Models/SyncItem.cs` | `docs/development/architecture/sync/index.md` |
| `Core/Services/SyncScheduler.cs` | `docs/development/architecture/sync/scheduler.md` |
| `Core/Services/ServerClient.cs`, `ErrorText.cs` | `docs/development/architecture/sync/server-requests.md` |
| `Core/Data/SyncStore.cs`, `Core/Models/SyncRun.cs` | `docs/development/architecture/sync/store.md` |
| `Desktop/ViewModels/MainViewModel.cs` | `docs/development/architecture/desktop/navigation.md` |
| uebrige `Desktop/Views/` + `Desktop/ViewModels/` | `docs/development/architecture/desktop/pages.md` (Seitenliste: `docs/development/architecture/desktop/index.md`) |
| `App.axaml`, `Desktop/Views/MainWindow.axaml(.cs)` | `docs/development/architecture/desktop/layout-styles.md` |
| `Desktop/Program.cs`, `App.axaml.cs`, `ViewLocator.cs` | `docs/development/architecture/desktop/index.md` |
| neue Projekte/Schichten/Ordner, `ShotPost.slnx` | `docs/development/architecture/index.md` (+ `core/index.md` bzw. `desktop/index.md`), `docs/getStarted/project-structure.md` |
| `docker-compose.yml`, `database/`, `global.json` | `docs/getStarted/fast-start.md` |
| `tools/ShotPost.MockServer/` | `docs/getStarted/testserver.md` |
| `tools/ShotPost.TestKit/` | `docs/getStarted/testkit.md` |
| `tools/ShotPost.Screenshots/`, `user-docs/` (Aufbau, Pruefung), `.github/workflows/user-docs-screenshots.yml` | `docs/getStarted/user-docs.md` |
| `Core/Services/AppLog.cs` | `docs/development/architecture/core/index.md` |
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

## Benutzerhandbuch

`user-docs/` ist das Handbuch fuer Nutzer (eigenes VitePress-Projekt, keine Technik-Doku).
**Aendert sich, was Nutzer sehen oder bedienen (Ansichten, Beschriftungen, Meldungen, Einstellungen,
Ablauf des Syncs, Logdatei, Datenordner), wird die passende Seite im selben Arbeitsschritt
angepasst.** Der Stop-Hook erinnert auch daran.

| Geaenderter Code | Handbuch-Seite |
| --- | --- |
| `Desktop/Views/MainWindow.axaml`, `LoadingView.axaml`, `MainViewModel.cs` | `user-docs/guide/window.md` |
| `HomeView.axaml`, `HomeViewModel.cs` | `user-docs/guide/home.md` |
| `SyncView.axaml`, `SyncViewModel.cs`, `Core/Models/SyncItem.cs` | `user-docs/guide/resend-day.md` |
| `DatabaseView.axaml`, `DatabaseViewModel.cs` | `user-docs/guide/meyton-data.md` |
| `SettingsView.axaml`, `SettingsViewModel.cs`, `DataTableViewModel.cs`, `ThemeService.cs`, `Core/Models/AppSettings.cs` | `user-docs/settings/*.md` (ein Reiter = eine Seite) |
| `Core/Services/SyncService.cs`, `SyncScheduler.cs` | `user-docs/sync-explained.md` |
| `Core/Services/ErrorText.cs`, `ServerClient.cs`, Meldungstexte in ViewModels | `user-docs/help/messages.md` |
| `Core/Services/AppLog.cs`, Log-Aufrufe | `user-docs/help/logs.md` |
| `SettingsService.cs`, `SyncStore.cs`, `InstallationService.cs`, `installer/` | `user-docs/help/data-folder.md`, `user-docs/installation.md` |

Regeln:

- Neutral und sachlich, ohne Werbesprache; Anleitungen im Infinitiv („Auf „Speichern“ klicken“).
  Beschriftungen genau so schreiben wie in der App, in „…“.
- Jede Seite listet im Frontmatter unter `code:` die zugehoerigen Dateien (werden als Links zu
  GitHub angezeigt).
- Neue Seiten in `user-docs/.vitepress/config.mts` eintragen.
- Geaendertes Aussehen: Screenshots mit `tools/ShotPost.Screenshots` neu erzeugen; ein neuer
  Zustand/Reiter bekommt dort einen eigenen Schritt. Auf `main` erzeugt
  `.github/workflows/user-docs-screenshots.yml` die Bilder automatisch und oeffnet einen PR.
- `npm run build` in `user-docs/` muss durchlaufen. `scripts/check-ui.mjs` prueft: Code-Links
  existieren, jede View ist verlinkt, jede Beschriftung (Content/Header, Titel, Feldnamen) kommt
  im Handbuch vor, jeder Screenshot existiert und wird verwendet.
