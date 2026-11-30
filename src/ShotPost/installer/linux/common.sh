#!/usr/bin/env bash
# Gemeinsame Schritte fuer build-deb.sh und build-rpm.sh (wird per `source` eingebunden).
#   Eingaben: $1 = Version (optional), RID (Standard linux-x64), SKIP_PUBLISH=1 (Publish wiederverwenden)
set -euo pipefail

# installer/ liegt neben den Projekten von ShotPost (src/ShotPost/installer).
INSTALLER="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PROJECT="$INSTALLER/../ShotPost.Desktop/ShotPost.Desktop.csproj"
RID="${RID:-linux-x64}"
VERSION="${1:-$(dotnet msbuild "$PROJECT" -getProperty:Version | tr -d '[:space:]')}"
# deb und rpm sortieren Vorabversionen mit "~" vor der finalen Version (1.0.0~beta < 1.0.0).
PKG_VERSION="${VERSION//-/\~}"
PUBLISH="$INSTALLER/obj/publish/$RID"
OUT="$INSTALLER/out"

case "$RID" in
  linux-x64) DEB_ARCH=amd64 RPM_ARCH=x86_64 ;;
  linux-arm64) DEB_ARCH=arm64 RPM_ARCH=aarch64 ;;
  *) echo "Nicht unterstuetzte RID: $RID" >&2; exit 1 ;;
esac

# dotnet publish nach $PUBLISH und pruefen, dass keine Benutzerdaten mitkommen.
publish_app() {
  if [[ "${SKIP_PUBLISH:-}" == "1" && -x "$PUBLISH/ShotPost" ]]; then
    echo "Publish wiederverwendet: $PUBLISH"
  else
    echo "ShotPost $VERSION ($RID)"
    rm -rf "$PUBLISH"
    dotnet publish "$PROJECT" -c Release -r "$RID" -o "$PUBLISH" "-p:Version=$VERSION"
    find "$PUBLISH" -name '*.pdb' -delete
  fi

  if find "$PUBLISH" \( -name settings.json -o -name '*.db' -o -name install.id \) | grep -q .; then
    echo "Benutzerdaten im Publish-Ordner gefunden" >&2
    exit 1
  fi
}

# Legt unter $1 den Dateibaum an, den beide Pakete installieren:
#   /opt/shotpost/ (App), /usr/bin/shotpost (Startskript), Menueeintrag und Icon.
stage_files() {
  local dest="$1"
  mkdir -p "$dest/opt/shotpost" "$dest/usr/bin" \
    "$dest/usr/share/applications" "$dest/usr/share/icons/hicolor/128x128/apps"

  cp -R "$PUBLISH/." "$dest/opt/shotpost/"
  # Einheitliche Rechte (z.B. bei Build aus einem Windows-Ordner): Dateien 644, Programme 755.
  find "$dest/opt/shotpost" -type d -exec chmod 755 {} +
  find "$dest/opt/shotpost" -type f -exec chmod 644 {} +
  chmod 755 "$dest/opt/shotpost/ShotPost" "$dest/opt/shotpost/createdump"

  install -m 644 "$INSTALLER/assets/shotpost.png" \
    "$dest/usr/share/icons/hicolor/128x128/apps/shotpost.png"

  cat > "$dest/usr/bin/shotpost" <<'EOF'
#!/bin/sh
exec /opt/shotpost/ShotPost "$@"
EOF
  chmod 755 "$dest/usr/bin/shotpost"

  cat > "$dest/usr/share/applications/shotpost.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=ShotPost
Comment=Meyton-Ergebnisse an einen Server senden
Exec=shotpost
Icon=shotpost
Terminal=false
Categories=Utility;
EOF
  chmod 644 "$dest/usr/share/applications/shotpost.desktop"
}
