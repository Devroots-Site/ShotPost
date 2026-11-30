# Baut die Linux-Pakete (.deb und .rpm) unter Windows in einem Linux-Container.
# Voraussetzung: Docker. Ausgabe: src/ShotPost/installer/out/
#
#   ./src/ShotPost/installer/linux/build-docker.ps1                 # Version aus ShotPost.Desktop.csproj
#   ./src/ShotPost/installer/linux/build-docker.ps1 -Version 1.2.0
param([string]$Version)

$ErrorActionPreference = 'Stop'
# Ganzes Repository einbinden: der Build braucht global.json und Directory.Build.props aus dem Root.
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path
$out = Join-Path $root 'src\ShotPost\installer\out'
New-Item -ItemType Directory -Force $out | Out-Null

# Docker schreibt Fortschritt auf stderr; Windows PowerShell wuerde das sonst als Fehler werten.
$ErrorActionPreference = 'Continue'
docker run --rm `
    -e "VERSION=$Version" `
    -v "${root}:/src:ro" `
    -v "${out}:/out" `
    mcr.microsoft.com/dotnet/sdk:10.0 `
    bash /src/src/ShotPost/installer/linux/docker-build.sh
if ($LASTEXITCODE -ne 0) { throw 'Linux-Build im Container fehlgeschlagen' }

Write-Host "Fertig: $out"
