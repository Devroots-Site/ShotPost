#!/usr/bin/env bash
# Runs INSIDE the container (mcr.microsoft.com/dotnet/sdk), called by build-docker.ps1/.sh.
# Repository at /src (read-only), output to /out. Builds .deb and .rpm.
set -euo pipefail

# Install rpmbuild (the SDK image is based on Debian).
apt-get update -qq >/dev/null
apt-get install -y -qq --no-install-recommends rpm >/dev/null

# Copy without bin/obj so the Linux restore does not overwrite the host's build output.
mkdir -p /build
tar -C /src --exclude=bin --exclude=obj --exclude=./src/ShotPost/installer/out \
  --exclude=./artifacts --exclude=./publish --exclude=./docs/node_modules --exclude=./.git \
  -cf - . | tar -C /build -xf -
cd /build

bash src/ShotPost/installer/linux/build-deb.sh "${VERSION:-}"
SKIP_PUBLISH=1 bash src/ShotPost/installer/linux/build-rpm.sh "${VERSION:-}"
cp src/ShotPost/installer/out/*.deb src/ShotPost/installer/out/*.rpm /out/
