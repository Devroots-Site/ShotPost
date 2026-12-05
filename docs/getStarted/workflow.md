# Entwicklungs-Workflow

## Vor jedem Commit

```bash
dotnet csharpier format .   # Code formatieren
dotnet build                # Build inkl. Analyzer und Stilregeln
```

Die CI führt dieselben Prüfungen aus – wer sie lokal laufen lässt, erlebt keine Überraschungen.

## Was die CI prüft

`.github/workflows/ci.yml` läuft bei jedem Pull Request und bei Pushes auf `main`:

1. `dotnet tool restore`
2. `dotnet csharpier check .` – schlägt fehl, wenn etwas nicht formatiert ist
3. `dotnet build ShotPost.slnx --configuration Release` – baut alle Projekte: App
   (`ShotPost.Core`, `ShotPost.Desktop`), [Test-Server](./testserver), [TestKit](./testkit) und
   das [Screenshot-Tool](./user-docs#screenshots)
4. Job `user-docs`: `npm run build` im Benutzerhandbuch – gleicht das Handbuch mit der App ab und
   findet tote Links (siehe [Benutzerhandbuch](./user-docs#prufung))

`.github/workflows/user-docs-screenshots.yml` erzeugt nach Änderungen an der Oberfläche auf
`main` die Handbuch-Screenshots neu und öffnet dafür einen Pull Request.

::: warning Warnungen brechen den Build in der CI
Auf GitHub ist `CI=true` gesetzt. Dadurch gilt `TreatWarningsAsErrors` (siehe `Directory.Build.props`):
Compiler-, Nullable-, Analyzer- und `.editorconfig`-Warnungen sind dort Fehler.
Lokal nachstellen: `CI=true dotnet build` (PowerShell: `$env:CI = 'true'; dotnet build`).
:::

## Installer bauen

`.github/workflows/release.yml` baut bei jedem Merge nach `main`, bei einem Tag `v*` (oder manuell)
die Installer für Windows, Linux (`.deb`, `.rpm` für openSUSE/Fedora) und macOS. Builds von `main`
landen in der Vorab-Version `main-latest`, Tags als richtiges GitHub-Release – siehe [Installer & Release](./installer).

## Code-Stil in Kürze

- Formatierung macht **CSharpier** – nicht von Hand diskutieren.
- Regeln stehen in `.editorconfig` (u.a. file-scoped Namespaces, max. 100 Zeichen je Zeile).
- `Nullable` ist aktiviert: `null` muss im Typ sichtbar sein (`string?`).
- Kommentare und Bezeichner im Code sind **englisch**. Deutsch bleiben Meyton-Fachbegriffe, die an
  Datenbank-Spalten, den JSON-Payload, die `settings.json` oder den `sync.db` gebunden sind (`Scheibe`,
  `Serie`, `Treffer` mit ihren Feldern, `AppSettings`), sowie alle Texte für Nutzer (Oberfläche, Meldungen).
