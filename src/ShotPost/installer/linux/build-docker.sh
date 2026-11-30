#!/usr/bin/env bash
# Builds the Linux packages (.deb and .rpm) on macOS or Linux in a Linux container.
# Requires: Docker. Output: src/ShotPost/installer/out/
#
#   ./src/ShotPost/installer/linux/build-docker.sh                  # version from ShotPost.Desktop.csproj
#   ./src/ShotPost/installer/linux/build-docker.sh 1.2.0
set -euo pipefail

# Mount the whole repository: the build needs global.json and Directory.Build.props from the root.
ROOT="$(cd "$(dirname "$0")/../../../.." && pwd)"
OUT="$ROOT/src/ShotPost/installer/out"
mkdir -p "$OUT"

# --platform: build an x64 package even on Apple Silicon.
docker run --rm --platform linux/amd64 \
  -e "VERSION=${1:-}" \
  -v "$ROOT:/src:ro" \
  -v "$OUT:/out" \
  mcr.microsoft.com/dotnet/sdk:10.0 \
  bash /src/src/ShotPost/installer/linux/docker-build.sh

echo "Fertig: $OUT"
