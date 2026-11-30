#!/usr/bin/env bash
# Baut das Paket fuer Debian/Ubuntu: src/ShotPost/installer/out/shotpost_<Version>_<arch>.deb
# Laeuft unter Linux (braucht dpkg-deb und das .NET-SDK). Unter Windows: build-docker.ps1.
#
#   ./src/ShotPost/installer/linux/build-deb.sh                      # Version aus ShotPost.Desktop.csproj, linux-x64
#   RID=linux-arm64 ./src/ShotPost/installer/linux/build-deb.sh 1.2.0
set -euo pipefail
source "$(dirname "$0")/common.sh"

publish_app

PKG="$INSTALLER/obj/deb/shotpost_${PKG_VERSION}_${DEB_ARCH}"
rm -rf "$PKG"
stage_files "$PKG"
mkdir -p "$PKG/DEBIAN"

# Bibliotheken, die .NET bzw. Avalonia zur Laufzeit nachladen (ICU, OpenSSL fuer HTTPS, X11).
cat > "$PKG/DEBIAN/control" <<EOF
Package: shotpost
Version: $PKG_VERSION
Section: utils
Priority: optional
Architecture: $DEB_ARCH
Maintainer: Devroots <noreply@github.com>
Homepage: https://github.com/Devroots-Site/ShotPost
Depends: libc6, libgcc-s1, libstdc++6, libfontconfig1, libx11-6, libice6, libsm6, libssl3t64 | libssl3 | libssl1.1, libicu78 | libicu77 | libicu76 | libicu74 | libicu72 | libicu71 | libicu70 | libicu67
Description: Meyton-Ergebnisse an einen Server senden
 Liest Ergebnisse aus der Meyton-Datenbank (SSMDB2) und sendet sie an einen Server.
EOF

# install.id nur bei der Erstinstallation anlegen (Update: bleibt, Einstellungen bleiben).
cat > "$PKG/DEBIAN/postinst" <<'EOF'
#!/bin/sh
set -e
if [ "$1" = "configure" ] && [ ! -s /opt/shotpost/install.id ]; then
  cat /proc/sys/kernel/random/uuid > /opt/shotpost/install.id
  chmod 644 /opt/shotpost/install.id
fi
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database -q || true
exit 0
EOF

# Beim Entfernen (nicht beim Update) den Marker loeschen: naechste Installation ist frisch.
cat > "$PKG/DEBIAN/postrm" <<'EOF'
#!/bin/sh
set -e
if [ "$1" = "remove" ] || [ "$1" = "purge" ]; then
  rm -f /opt/shotpost/install.id
  rmdir /opt/shotpost 2>/dev/null || true
fi
exit 0
EOF
chmod 755 "$PKG/DEBIAN/postinst" "$PKG/DEBIAN/postrm"

mkdir -p "$OUT"
dpkg-deb --build --root-owner-group "$PKG" "$OUT/shotpost_${PKG_VERSION}_${DEB_ARCH}.deb"
echo "Fertig: $OUT/shotpost_${PKG_VERSION}_${DEB_ARCH}.deb"
