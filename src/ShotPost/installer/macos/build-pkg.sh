#!/usr/bin/env bash
# Builds the macOS installer: src/ShotPost/installer/out/ShotPost-<version>-<rid>.pkg
# Runs on macOS only (pkgbuild, sips, codesign).
#
#   ./src/ShotPost/installer/macos/build-pkg.sh                       # version from ShotPost.Desktop.csproj, osx-arm64
#   RID=osx-x64 ./src/ShotPost/installer/macos/build-pkg.sh 1.2.0     # Intel Macs
set -euo pipefail

# installer/ sits next to the ShotPost projects (src/ShotPost/installer).
INSTALLER="$(cd "$(dirname "$0")/.." && pwd)"
PROJECT="$INSTALLER/../ShotPost.Desktop/ShotPost.Desktop.csproj"
RID="${RID:-osx-arm64}"
VERSION="${1:-$(dotnet msbuild "$PROJECT" -getProperty:Version | tr -d '[:space:]')}"
# CFBundleVersion allows only digits and dots.
BUNDLE_VERSION="${VERSION%%-*}"
echo "ShotPost $VERSION ($RID)"

PUBLISH="$INSTALLER/obj/publish/$RID"
rm -rf "$PUBLISH"
dotnet publish "$PROJECT" -c Release -r "$RID" -o "$PUBLISH" "-p:Version=$VERSION"
find "$PUBLISH" -name '*.pdb' -delete

# User data must never end up in the package.
if find "$PUBLISH" \( -name settings.json -o -name '*.db' -o -name install.id \) | grep -q .; then
  echo "Benutzerdaten im Publish-Ordner gefunden" >&2
  exit 1
fi

WORK="$INSTALLER/obj/macos/$RID"
PAYLOAD="$WORK/payload"
APP="$PAYLOAD/ShotPost.app"
rm -rf "$WORK"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$PUBLISH/." "$APP/Contents/MacOS/"
sips -s format icns "$INSTALLER/assets/shotpost.png" --out "$APP/Contents/Resources/ShotPost.icns" >/dev/null

cat > "$APP/Contents/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>ShotPost</string>
  <key>CFBundleDisplayName</key><string>ShotPost</string>
  <key>CFBundleIdentifier</key><string>de.devroots.shotpost</string>
  <key>CFBundleExecutable</key><string>ShotPost</string>
  <key>CFBundleIconFile</key><string>ShotPost</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$BUNDLE_VERSION</string>
  <key>CFBundleVersion</key><string>$BUNDLE_VERSION</string>
  <key>LSMinimumSystemVersion</key><string>12.0</string>
  <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
EOF

# Ad-hoc signature: Apple Silicon only launches signed programs. Distribution without a
# Gatekeeper warning requires a Developer ID and notarization instead.
codesign --force --deep --sign - "$APP"

# Bundle not "relocatable": otherwise macOS installs over a copy at another location.
COMPONENT="$WORK/component.plist"
pkgbuild --analyze --root "$PAYLOAD" "$COMPONENT"
plutil -replace 0.BundleIsRelocatable -bool NO "$COMPONENT"

OUT="$INSTALLER/out"
mkdir -p "$OUT"
pkgbuild --root "$PAYLOAD" \
  --component-plist "$COMPONENT" \
  --identifier de.devroots.shotpost \
  --version "$BUNDLE_VERSION" \
  --install-location /Applications \
  --scripts "$INSTALLER/macos/scripts" \
  "$OUT/ShotPost-$VERSION-$RID.pkg"
echo "Fertig: $OUT/ShotPost-$VERSION-$RID.pkg"
