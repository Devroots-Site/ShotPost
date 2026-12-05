# Installer & Release

ShotPost wird als eigenständige App ausgeliefert (`dotnet publish --self-contained`, keine
.NET-Installation beim Benutzer nötig). Je Plattform gibt es einen Installer:

| Für | Datei | Gebaut mit | Installiert nach |
| --- | --- | --- | --- |
| Windows x64 | `ShotPost-<Version>-win-x64-setup.exe` | [Inno Setup 6](https://jrsoftware.org/isinfo.php) | `%LocalAppData%\Programs\ShotPost` (ohne Admin-Rechte) |
| Debian / Ubuntu x64 | `shotpost_<Version>_amd64.deb` | `dpkg-deb` | `/opt/shotpost` |
| openSUSE / Fedora x64 | `shotpost-<Version>-1.x86_64.rpm` | `rpmbuild` | `/opt/shotpost` |
| macOS Apple Silicon / Intel | `ShotPost-<Version>-osx-arm64.pkg` / `-osx-x64.pkg` | `pkgbuild` | `/Applications/ShotPost.app` |

Unter Linux startet ShotPost über das Menü oder mit `shotpost` im Terminal. Die Skripte liegen
beim Produkt unter `src/ShotPost/installer/`, die fertigen Installer landen in
`src/ShotPost/installer/out/`, Zwischenstände (Publish, Paket-Bäume) in `installer/obj/`
(beides nicht eingecheckt).

## Wo lässt sich was bauen?

| Build-Rechner | `.exe` (Windows) | `.deb` / `.rpm` (Linux) | `.pkg` (macOS) |
| --- | --- | --- | --- |
| Windows | ✅ `build.ps1` | ✅ über Docker | ❌ |
| Linux | ❌ | ✅ direkt oder über Docker | ❌ |
| macOS | ❌ | ✅ über Docker | ✅ `build-pkg.sh` |
| GitHub Actions | ✅ | ✅ | ✅ – alles auf einmal, siehe [Release](#release-uber-github) |

Ohne Argument kommt die Version aus `<Version>` in `ShotPost.Desktop.csproj`. Eine andere Version gibt
man als Argument mit (`-Version 1.2.0` bei PowerShell, `1.2.0` bei den Shell-Skripten).

### Unter Windows

Voraussetzungen: .NET-SDK, [Inno Setup 6](https://jrsoftware.org/isinfo.php)
(`winget install JRSoftware.InnoSetup`) und für die Linux-Pakete Docker Desktop.

```powershell
./src/ShotPost/installer/windows/build.ps1        # Windows-Installer (.exe)
./src/ShotPost/installer/linux/build-docker.ps1   # Linux-Pakete (.deb und .rpm) im Container
```

Der Container (`mcr.microsoft.com/dotnet/sdk:10.0`) bekommt das ganze Repository (wegen
`global.json` und `Directory.Build.props`) und baut auf einer Kopie ohne `bin/` und `obj/`; die
Ausgaben des Windows-Builds bleiben unberührt.

### Unter Linux

Voraussetzungen: .NET-SDK, dazu `dpkg-deb` für das `.deb` und `rpmbuild` für das `.rpm`:

| Distribution | `.deb` bauen | `.rpm` bauen |
| --- | --- | --- |
| Debian / Ubuntu | vorhanden | `sudo apt install rpm` |
| openSUSE | `sudo zypper install dpkg` | `sudo zypper install rpm-build` |
| Fedora | `sudo dnf install dpkg` | `sudo dnf install rpm-build` |

```bash
./src/ShotPost/installer/linux/build-deb.sh                  # .deb
./src/ShotPost/installer/linux/build-rpm.sh                  # .rpm
SKIP_PUBLISH=1 ./src/ShotPost/installer/linux/build-rpm.sh   # .rpm aus dem Publish des .deb-Builds (schneller)
RID=linux-arm64 ./src/ShotPost/installer/linux/build-deb.sh  # für ARM64 (z.B. Raspberry Pi)
```

Alternativ ohne zusätzliche Pakete über Docker: `./src/ShotPost/installer/linux/build-docker.sh`.
Gemeinsame Schritte beider Pakete (Publish, Dateibaum, Menüeintrag) stehen in
`src/ShotPost/installer/linux/common.sh`.

### Unter macOS

Voraussetzungen: .NET-SDK und die Xcode Command Line Tools (`xcode-select --install`, liefert
`pkgbuild` und `codesign`).

```bash
./src/ShotPost/installer/macos/build-pkg.sh               # Apple Silicon (osx-arm64)
RID=osx-x64 ./src/ShotPost/installer/macos/build-pkg.sh   # Intel
./src/ShotPost/installer/linux/build-docker.sh            # Linux-Pakete über Docker Desktop
```

## Installieren (für Benutzer)

| System | Befehl / Vorgehen |
| --- | --- |
| Windows | Setup-Datei doppelklicken |
| Debian / Ubuntu | `sudo apt install ./shotpost_<Version>_amd64.deb` |
| openSUSE | `sudo zypper install --allow-unsigned-rpm ./shotpost-<Version>-1.x86_64.rpm` |
| Fedora | `sudo dnf install ./shotpost-<Version>-1.x86_64.rpm` |
| macOS | `.pkg` doppelklicken |

Ein Update installiert man genauso, nur mit der neueren Datei. Deinstallieren geht unter Windows
über „Apps“, unter Linux mit `sudo apt remove shotpost` bzw. `sudo zypper remove shotpost` und
unter macOS, indem man `ShotPost.app` in den Papierkorb legt.

Die Pakete hängen von Bibliotheken ab, die der Paketmanager automatisch nachinstalliert (ICU,
OpenSSL, fontconfig, X11, SQLite). Die System-SQLite wird nur genutzt, wenn die mitgelieferte
`libe_sqlite3.so` wegen zu altem glibc (< 2.34) nicht lädt, siehe [Lokaler Store](../development/architecture/sync/store.md). Das `.rpm` nennt sie über Bibliotheksnamen (z.B. `libX11.so.6`) statt
Paketnamen, weil diese bei openSUSE und Fedora unterschiedlich heißen. Getestet mit Ubuntu 24.04,
Debian 12, openSUSE Leap 15.5 und 15.6, openSUSE Tumbleweed und Fedora 41.

## Release über GitHub

`.github/workflows/release.yml` baut alle Installer parallel (Windows, Linux `.deb` + `.rpm`,
macOS ARM64 + Intel):

- **Merge/Push nach `main`**: Version = `<Version aus csproj>-main.<Laufnummer>` (z.B.
  `0.1.0-main.42`). Die Installer ersetzen die Vorab-Version **`main-latest`** – der Link
  `https://github.com/Devroots-Site/ShotPost/releases/tag/main-latest` bleibt gleich und zeigt
  immer auf den neuesten Stand von `main`. Zum Testen einfach diesen Link (oder eine einzelne
  Datei daraus) verschicken; die Seite enthält auch die Installationsbefehle. Weil die Laufnummer
  steigt, gilt ein neuerer Build als Update (Einstellungen bleiben erhalten), und die spätere
  Version `0.1.0` ist neuer als alle `0.1.0-main.*`.
- **Tag pushen** (`git tag v1.2.0 && git push origin v1.2.0`): Version = Tag ohne `v`, die
  Installer werden als [GitHub-Release](https://docs.github.com/repositories/releasing-projects-on-github)
  veröffentlicht.
- **Manuell starten** (Actions → Release → „Run workflow"): Installer nur als Artefakte des Laufs.

## Was nie im Installer landet

Einstellungen (`settings.json`) und Sync-Store (`sync.db`) gehören dem Benutzer und liegen nicht
im Programmordner, sondern im Datenordner (`%AppData%\ShotPost` bzw. `~/.config/ShotPost`).
Doppelt abgesichert:

- `ShotPost.Desktop.csproj` schließt `settings.json` und `*.db` aus; beim Publish gibt es keine
  `.pdb`- und XML-Doku-Dateien. Der Installer-Ordner liegt neben dem Projekt und wird gar nicht
  erst vom Build erfasst.
- Jedes Build-Skript bricht ab, wenn im Publish-Ordner `settings.json`, `*.db` oder `install.id`
  auftaucht.

## Einstellungen bei Neuinstallation und Update

| Fall | Einstellungen & Sync-Verlauf |
| --- | --- |
| Erstinstallation (oder nach Deinstallation erneut installiert) | zurückgesetzt |
| Update über eine vorhandene Installation | bleiben erhalten |

So funktioniert es: Der Installer legt **nur bei der Erstinstallation** eine Datei `install.id`
mit einer zufälligen Kennung an. Ein Update lässt sie stehen, die Deinstallation löscht sie.

| Paket | Ort von `install.id` | Erstinstallation erkannt an |
| --- | --- | --- |
| Windows | Programmordner | Datei fehlt im Installationsordner (`[Code]` in `ShotPost.iss`) |
| `.deb` | `/opt/shotpost` | Datei fehlt (`postinst`); `postrm` löscht sie bei `remove`/`purge`, nicht beim Update |
| `.rpm` | `/opt/shotpost` | Datei fehlt (`%post`); `%postun` löscht sie nur bei `$1 = 0` (entfernt, kein Update) |
| macOS | `/Library/Application Support/ShotPost` | `ShotPost.app` war vorher nicht da (`preinstall`) |

Beim Start vergleicht `InstallationService.ResetIfFreshInstall()` die Kennung mit der Kopie im
Datenordner. Weicht sie ab, löscht es `settings.json`, `sync.db` (samt Neben- und
Sicherungsdateien) und merkt sich die neue Kennung. Ohne `install.id` – etwa bei `dotnet run` –
passiert nichts.

Der Windows-Deinstaller fragt zusätzlich, ob der Datenordner gleich mitgelöscht werden soll.

::: warning Nicht signiert
Keiner der Installer ist signiert. Windows SmartScreen und macOS Gatekeeper warnen deshalb beim
ersten Start (macOS: Rechtsklick → „Öffnen"), zypper braucht `--allow-unsigned-rpm`. Für eine
Verteilung ohne Warnung braucht es ein Code-Signing-Zertifikat bzw. eine Apple-Developer-ID mit
[Notarisierung](https://developer.apple.com/documentation/security/notarizing-macos-software-before-distribution).
:::
