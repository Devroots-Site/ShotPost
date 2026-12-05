---
code:
  - text: Windows-Installer
    path: src/ShotPost/installer/windows/ShotPost.iss
  - text: Erkennung einer Neuinstallation
    path: src/ShotPost/ShotPost.Core/Services/InstallationService.cs
  - text: SQLite auf älteren Linux-Systemen
    path: src/ShotPost/ShotPost.Core/Data/SqliteNativeLibrary.cs
---

# Installieren & aktualisieren

ShotPost bringt alles mit, was zum Laufen nötig ist. Eine zusätzliche .NET-Installation ist nicht
erforderlich.

## Download

Die Installer stehen auf der
[Release-Seite des Projekts](https://github.com/Devroots-Site/ShotPost/releases).
Die Vorab-Version mit dem neuesten Entwicklungsstand heißt
[`main-latest`](https://github.com/Devroots-Site/ShotPost/releases/tag/main-latest).

| System | Datei |
| --- | --- |
| Windows (64 Bit) | `ShotPost-<Version>-win-x64-setup.exe` |
| Debian, Ubuntu | `shotpost_<Version>_amd64.deb` |
| openSUSE, Fedora | `shotpost-<Version>-1.x86_64.rpm` |
| macOS mit Apple-Chip | `ShotPost-<Version>-osx-arm64.pkg` |
| macOS mit Intel-Chip | `ShotPost-<Version>-osx-x64.pkg` |

## Installieren

| System | Vorgehen |
| --- | --- |
| Windows | Setup-Datei doppelklicken. Administratorrechte sind nicht nötig. |
| Debian / Ubuntu | `sudo apt install ./shotpost_<Version>_amd64.deb` |
| openSUSE | `sudo zypper install --allow-unsigned-rpm ./shotpost-<Version>-1.x86_64.rpm` |
| Fedora | `sudo dnf install ./shotpost-<Version>-1.x86_64.rpm` |
| macOS | `.pkg`-Datei doppelklicken |

Gestartet wird ShotPost über das Startmenü bzw. den Programme-Ordner, unter Linux auch mit
`shotpost` im Terminal.

Auf älteren Linux-Systemen (z.B. openSUSE Leap 15.5) verwendet ShotPost die SQLite-Bibliothek des
Systems. Das geschieht automatisch und steht einmal als Hinweis in der Logdatei.

::: warning Hinweis beim ersten Start
Die Installer sind nicht signiert. Windows SmartScreen zeigt deshalb eine Warnung
(„Weitere Informationen“ › „Trotzdem ausführen“). Unter macOS ShotPost beim ersten Mal per
Rechtsklick › „Öffnen“ starten.
:::

## Aktualisieren

Ein Update wird genauso installiert wie die erste Version, nur mit der neueren Datei.
**Einstellungen und Sync-Verlauf bleiben dabei erhalten.**

## Neu installieren und deinstallieren

| Fall | Einstellungen & Verlauf |
| --- | --- |
| Update über eine vorhandene Installation | bleiben erhalten |
| Erstinstallation oder erneute Installation nach dem Deinstallieren | werden zurückgesetzt |

Deinstallieren:

- **Windows:** Einstellungen › Apps › ShotPost › Deinstallieren. Der Deinstaller fragt, ob der
  [Datenordner](./help/data-folder) mit Einstellungen, Verlauf und Logdateien ebenfalls gelöscht
  werden soll.
- **Debian / Ubuntu:** `sudo apt remove shotpost`
- **openSUSE:** `sudo zypper remove shotpost`, **Fedora:** `sudo dnf remove shotpost`
- **macOS:** `ShotPost.app` aus dem Programme-Ordner in den Papierkorb legen.

Nach der Installation geht es weiter mit der [Ersteinrichtung](./setup).
