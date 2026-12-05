#!/usr/bin/env bash
# Builds the package for openSUSE (and Fedora): src/ShotPost/installer/out/shotpost-<version>-1.<arch>.rpm
# Runs on Linux (needs rpmbuild and the .NET SDK). On Windows: build-docker.ps1.
#   openSUSE: sudo zypper install rpm-build   Debian/Ubuntu: sudo apt install rpm
#
#   ./src/ShotPost/installer/linux/build-rpm.sh                      # version from ShotPost.Desktop.csproj, linux-x64
#   RID=linux-arm64 ./src/ShotPost/installer/linux/build-rpm.sh 1.2.0
set -euo pipefail
source "$(dirname "$0")/common.sh"

publish_app

TOP="$INSTALLER/obj/rpm"
STAGE="$TOP/stage"
rm -rf "$TOP"
mkdir -p "$TOP/SPECS" "$TOP/RPMS"
stage_files "$STAGE"

# Dependencies by library name (sonames) instead of package name: package names differ between
# openSUSE (libX11-6, libicu-suse65_1, ...) and Fedora (libX11, libicu).
# AutoReqProv is off, because rpm would otherwise treat every bundled .so as a dependency.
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
# Fallback for libe_sqlite3.so on systems with glibc < 2.34 (e.g. openSUSE Leap 15.5).
Requires:       libsqlite3.so.0()(64bit)
Requires:       (libssl.so.3()(64bit) or libssl.so.1.1()(64bit))
Requires:       (libicuuc.so.78()(64bit) or libicuuc.so.77()(64bit) or libicuuc.so.76()(64bit) or libicuuc.so.75()(64bit) or libicuuc.so.74()(64bit) or libicuuc.so.73()(64bit) or libicuuc.so.72()(64bit) or libicuuc.so.71()(64bit) or libicuuc.so.70()(64bit) or libicuuc.so.69()(64bit) or libicuuc.so.68()(64bit) or libicuuc.so.67()(64bit) or libicuuc.so.66()(64bit) or libicuuc.so.65()(64bit))

# Prebuilt .NET binaries: do not strip, no debug packages.
%global debug_package %{nil}
%global __os_install_post %{nil}
%global _build_id_links none

%description
Liest Ergebnisse aus der Meyton-Datenbank (SSMDB2) und sendet sie an einen Server.

%install
cp -a "$STAGE/." %{buildroot}/

# \$1: 1 = first install, 2 = update. Create install.id only if it is missing.
%post
if [ ! -s /opt/shotpost/install.id ]; then
  cat /proc/sys/kernel/random/uuid > /opt/shotpost/install.id
  chmod 644 /opt/shotpost/install.id
fi
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database -q || true
exit 0

# \$1: 0 = removed (not on update): delete the marker, the next install is a fresh one.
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
