# Baut die Linux-Pakete (.deb und .rpm) unter Windows in einem Linux-Container.
# Voraussetzung: Docker. Ausgabe: artifacts/installer/
#
#   ./installer/linux/build-docker.ps1                 # Version aus ShotPost.csproj
#   ./installer/linux/build-docker.ps1 -Version 1.2.0
param([string]$Version)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$out = Join-Path $root 'artifacts\installer'
New-Item -ItemType Directory -Force $out | Out-Null

# Docker schreibt Fortschritt auf stderr; Windows PowerShell wuerde das sonst als Fehler werten.
$ErrorActionPreference = 'Continue'
docker run --rm `
    -e "VERSION=$Version" `
    -v "${root}:/src:ro" `
    -v "${out}:/out" `
    mcr.microsoft.com/dotnet/sdk:10.0 `
    bash /src/installer/linux/docker-build.sh
if ($LASTEXITCODE -ne 0) { throw 'Linux-Build im Container fehlgeschlagen' }

Write-Host "Fertig: $out"
