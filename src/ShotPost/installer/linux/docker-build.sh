#!/usr/bin/env bash
# Laeuft IM Container (mcr.microsoft.com/dotnet/sdk), aufgerufen von build-docker.ps1/.sh.
# Repository unter /src (nur lesend), Ausgabe nach /out. Baut .deb und .rpm.
set -euo pipefail

# rpmbuild nachinstallieren (das SDK-Image basiert auf Debian).
apt-get update -qq >/dev/null
apt-get install -y -qq --no-install-recommends rpm >/dev/null

# Kopie ohne bin/obj, damit der Linux-Restore die Build-Ausgaben des Hosts nicht ueberschreibt.
mkdir -p /build
tar -C /src --exclude=bin --exclude=obj --exclude=./src/ShotPost/installer/out \
  --exclude=./artifacts --exclude=./publish --exclude=./docs/node_modules --exclude=./.git \
  -cf - . | tar -C /build -xf -
cd /build

bash src/ShotPost/installer/linux/build-deb.sh "${VERSION:-}"
SKIP_PUBLISH=1 bash src/ShotPost/installer/linux/build-rpm.sh "${VERSION:-}"
cp src/ShotPost/installer/out/*.deb src/ShotPost/installer/out/*.rpm /out/
