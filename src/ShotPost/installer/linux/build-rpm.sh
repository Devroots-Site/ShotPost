#!/usr/bin/env bash
# Baut das Paket fuer openSUSE (und Fedora): src/ShotPost/installer/out/shotpost-<Version>-1.<arch>.rpm
# Laeuft unter Linux (braucht rpmbuild und das .NET-SDK). Unter Windows: build-docker.ps1.
#   openSUSE: sudo zypper install rpm-build   Debian/Ubuntu: sudo apt install rpm
#
#   ./src/ShotPost/installer/linux/build-rpm.sh                      # Version aus ShotPost.Desktop.csproj, linux-x64
#   RID=linux-arm64 ./src/ShotPost/installer/linux/build-rpm.sh 1.2.0
set -euo pipefail
source "$(dirname "$0")/common.sh"

publish_app

TOP="$INSTALLER/obj/rpm"
STAGE="$TOP/stage"
rm -rf "$TOP"
mkdir -p "$TOP/SPECS" "$TOP/RPMS"
stage_files "$STAGE"

# Abhaengigkeiten ueber Bibliotheksnamen (sonames) statt Paketnamen: die heissen unter openSUSE
# (libX11-6, libicu-suse65_1, ...) und Fedora (libX11, libicu) unterschiedlich.
# AutoReqProv ist aus, weil rpm sonst jede mitgelieferte .so als Abhaengigkeit auswertet.
cat > "$TOP/SPECS/shotpost.spec" <<EOF
Name:           shotpost
Version:        $PKG_VERSION
Release:        1
Summary:        Meyton-Ergebnisse an einen Server senden
License:        Apache-2.0
URL:            https://github.com/Devroots-Site/ShotPost
BuildArch:      $RPM_ARCH
AutoReqProv:    no
Requires:       libfontconfig.so.1()(64bit)
Requires:       libX11.so.6()(64bit)
Requires:       libICE.so.6()(64bit)
Requires:       libSM.so.6()(64bit)
Requires:       (libssl.so.3()(64bit) or libssl.so.1.1()(64bit))
Requires:       (libicuuc.so.78()(64bit) or libicuuc.so.77()(64bit) or libicuuc.so.76()(64bit) or libicuuc.so.75()(64bit) or libicuuc.so.74()(64bit) or libicuuc.so.73()(64bit) or libicuuc.so.72()(64bit) or libicuuc.so.71()(64bit) or libicuuc.so.70()(64bit) or libicuuc.so.69()(64bit) or libicuuc.so.68()(64bit) or libicuuc.so.67()(64bit) or libicuuc.so.66()(64bit) or libicuuc.so.65()(64bit))

# Fertige .NET-Binaries: nicht strippen, keine Debug-Pakete.
%global debug_package %{nil}
%global __os_install_post %{nil}
%global _build_id_links none

%description
Liest Ergebnisse aus der Meyton-Datenbank (SSMDB2) und sendet sie an einen Server.

%install
cp -a "$STAGE/." %{buildroot}/

# \$1: 1 = Erstinstallation, 2 = Update. install.id nur anlegen, wenn sie fehlt.
%post
if [ ! -s /opt/shotpost/install.id ]; then
  cat /proc/sys/kernel/random/uuid > /opt/shotpost/install.id
  chmod 644 /opt/shotpost/install.id
fi
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database -q || true
exit 0

# \$1: 0 = entfernt (nicht beim Update): Marker loeschen, naechste Installation ist frisch.
%postun
if [ "\$1" -eq 0 ]; then
  rm -f /opt/shotpost/install.id
  rmdir /opt/shotpost 2>/dev/null || true
fi
exit 0

%files
%defattr(-,root,root,-)
/opt/shotpost
/usr/bin/shotpost
/usr/share/applications/shotpost.desktop
/usr/share/icons/hicolor/128x128/apps/shotpost.png
EOF

rpmbuild -bb --nodeps --target "$RPM_ARCH" \
  --define "_topdir $TOP" \
  --define "_rpmdir $TOP/RPMS" \
  "$TOP/SPECS/shotpost.spec"

mkdir -p "$OUT"
RPM="$(find "$TOP/RPMS" -name '*.rpm' | head -1)"
cp "$RPM" "$OUT/"
echo "Fertig: $OUT/$(basename "$RPM")"
