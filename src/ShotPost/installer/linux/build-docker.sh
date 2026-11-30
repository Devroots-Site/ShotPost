#!/usr/bin/env bash
# Baut die Linux-Pakete (.deb und .rpm) unter macOS oder Linux in einem Linux-Container.
# Voraussetzung: Docker. Ausgabe: src/ShotPost/installer/out/
#
#   ./src/ShotPost/installer/linux/build-docker.sh                  # Version aus ShotPost.Desktop.csproj
#   ./src/ShotPost/installer/linux/build-docker.sh 1.2.0
set -euo pipefail

# Ganzes Repository einbinden: der Build braucht global.json und Directory.Build.props aus dem Root.
ROOT="$(cd "$(dirname "$0")/../../../.." && pwd)"
OUT="$ROOT/src/ShotPost/installer/out"
mkdir -p "$OUT"

# --platform: auch auf Apple Silicon ein x64-Paket bauen.
docker run --rm --platform linux/amd64 \
  -e "VERSION=${1:-}" \
  -v "$ROOT:/src:ro" \
  -v "$OUT:/out" \
  mcr.microsoft.com/dotnet/sdk:10.0 \
  bash /src/src/ShotPost/installer/linux/docker-build.sh

echo "Fertig: $OUT"
