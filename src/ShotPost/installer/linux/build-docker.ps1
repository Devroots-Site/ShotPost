# Builds the Linux packages (.deb and .rpm) on Windows in a Linux container.
# Requires: Docker. Output: src/ShotPost/installer/out/
#
#   ./src/ShotPost/installer/linux/build-docker.ps1                 # version from ShotPost.Desktop.csproj
#   ./src/ShotPost/installer/linux/build-docker.ps1 -Version 1.2.0
param([string]$Version)

$ErrorActionPreference = 'Stop'
# Mount the whole repository: the build needs global.json and Directory.Build.props from the root.
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path
$out = Join-Path $root 'src\ShotPost\installer\out'
New-Item -ItemType Directory -Force $out | Out-Null

# Docker writes progress to stderr; Windows PowerShell would otherwise treat that as an error.
$ErrorActionPreference = 'Continue'
docker run --rm `
    -e "VERSION=$Version" `
    -v "${root}:/src:ro" `
    -v "${out}:/out" `
    mcr.microsoft.com/dotnet/sdk:10.0 `
    bash /src/src/ShotPost/installer/linux/docker-build.sh
if ($LASTEXITCODE -ne 0) { throw 'Linux-Build im Container fehlgeschlagen' }

Write-Host "Fertig: $out"
