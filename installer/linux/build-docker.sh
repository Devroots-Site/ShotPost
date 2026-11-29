#!/usr/bin/env bash
# Baut die Linux-Pakete (.deb und .rpm) unter macOS oder Linux in einem Linux-Container.
# Voraussetzung: Docker. Ausgabe: artifacts/installer/
#
#   ./installer/linux/build-docker.sh                  # Version aus ShotPost.csproj
#   ./installer/linux/build-docker.sh 1.2.0
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
mkdir -p "$ROOT/artifacts/installer"

# --platform: auch auf Apple Silicon ein x64-Paket bauen.
docker run --rm --platform linux/amd64 \
  -e "VERSION=${1:-}" \
  -v "$ROOT:/src:ro" \
  -v "$ROOT/artifacts/installer:/out" \
  mcr.microsoft.com/dotnet/sdk:10.0 \
  bash /src/installer/linux/docker-build.sh

echo "Fertig: $ROOT/artifacts/installer"
