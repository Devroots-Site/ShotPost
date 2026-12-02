# Benutzerhandbuch

Neben dieser Entwickler-Doku gibt es ein Handbuch für Nutzer unter `user-docs/`. Es ist ein
eigenes VitePress-Projekt ohne technische Inhalte: Installation, Ersteinrichtung, jede Seite der
App mit Screenshot, Fehlermeldungen, Logdateien und Datenordner.

```bash
cd user-docs
npm install
npm run dev      # Vorschau mit Live-Reload
npm run check    # nur den Abgleich mit der App
npm run build    # Abgleich + Build (findet tote Links)
```

## Aufbau

```text
user-docs/
├─ .vitepress/config.mts       Navigation und Sidebar
├─ .vitepress/theme/           Marken-Farben, Box „Im Quellcode“ (CodeLinks.vue)
├─ public/screenshots/         Bilder, erzeugt von tools/ShotPost.Screenshots
├─ scripts/check-ui.mjs        Abgleich Handbuch ↔ App
├─ overview.md, installation.md, setup.md, sync-explained.md
├─ guide/                      Fenster, Start, Tag nachsenden, Meyton-Daten
├─ settings/                   ein Reiter der Einstellungen = eine Seite
└─ help/                       Fehlersuche, Fehlermeldungen, Logdateien, Datenordner
```

Jede Seite nennt im Frontmatter die zugehörigen Dateien. Das Theme zeigt sie unten als Links auf
GitHub (`main`):

```yaml
---
code:
  - text: Ansicht
    path: src/ShotPost/ShotPost.Desktop/Views/HomeView.axaml
---
```

Welche Code-Datei zu welcher Handbuchseite gehört, steht in `CLAUDE.md` (Abschnitt
„Benutzerhandbuch“).

## Prüfung

`scripts/check-ui.mjs` läuft vor jedem `npm run build` und im CI-Job `user-docs`. Er bricht ab,
wenn

| Prüfung | Was dann zu tun ist |
| --- | --- |
| ein `code:`-Pfad nicht existiert | Pfad korrigieren (Datei umbenannt/verschoben) |
| eine `*.axaml` unter `Desktop/Views/` von keiner Seite verlinkt wird | Seite für die neue Ansicht schreiben oder ergänzen |
| eine Beschriftung (`Content`, `Header`, `TextBlock` mit Klasse `pageTitle`/`cardTitle`/`label`) im Handbuch nicht vorkommt | Neue/umbenannte Bedienelemente im Handbuch beschreiben |
| ein verwendeter Screenshot fehlt oder ein vorhandener nirgends verwendet wird | Screenshot erzeugen bzw. einbinden |

Die Ausgabe nennt Datei und Zeile. Ausnahmen (z. B. „An“/„Aus“) stehen in `IGNORED_LABELS`.

## Screenshots

`tools/ShotPost.Screenshots` startet die echten Fenster der App headless
([Avalonia.Headless](https://www.nuget.org/packages/Avalonia.Headless) mit Skia), füllt sie mit
Testdaten und speichert je Seite/Zustand ein PNG.

```bash
docker compose up -d                               # braucht die V9-Testdatenbank (Port 3309)
dotnet run --project tools/ShotPost.Screenshots    # schreibt nach user-docs/public/screenshots/
dotnet run --project tools/ShotPost.Screenshots -- <ordner>   # anderer Ausgabeordner
```

Ablauf (`ScreenshotRun.cs`): Einstellungen, `sync.db` und Log in einem Temp-Ordner, ein
`FakeServer` (lokaler `HttpListener`) als Sync-Ziel. Die TestKit-Scheiben (ID ≥ 1000) der
Testdatenbank werden gelöscht und neu angelegt, dann folgen Sync-Läufe (auch ein absichtlich
fehlgeschlagener) und je Seite ein Bild. Helles Design, 1100 × 720 Pixel, schmales Layout mit
700 Pixel. Die echten Nutzerdaten bleiben unberührt.

Neuer Zustand oder neue Seite: in `ScreenshotRun.RunAsync` einen Schritt mit `CaptureAsync`
ergänzen und das Bild im Handbuch einbinden (sonst schlägt die Prüfung fehl).

### Automatisch auf `main`

`.github/workflows/user-docs-screenshots.yml` läuft bei Pushes nach `main`, die Views,
ViewModels, `App.axaml`, `ThemeService` oder das Tool ändern (oder manuell). Er startet die
V9-Testdatenbank, rendert die Bilder unter Linux und öffnet mit
[create-pull-request](https://github.com/peter-evans/create-pull-request) einen PR auf dem Branch
`auto/user-docs-screenshots`.

::: warning Einstellungen im Repository
Damit der Workflow PRs anlegen darf: Settings › Actions › General › „Allow GitHub Actions to
create and approve pull requests“ aktivieren. PRs, die mit dem `GITHUB_TOKEN` angelegt werden,
starten keine weiteren Workflows; die CI läuft dort erst nach einem weiteren Push oder manuell.
:::
