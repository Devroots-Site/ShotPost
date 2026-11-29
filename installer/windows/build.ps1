# Baut den Windows-Installer: artifacts/installer/ShotPost-<Version>-win-x64-setup.exe
# Voraussetzung: Inno Setup 6 (https://jrsoftware.org/isinfo.php), z.B. `winget install JRSoftware.InnoSetup`.
#
#   ./installer/windows/build.ps1                 # Version aus ShotPost.csproj
#   ./installer/windows/build.ps1 -Version 1.2.0
param([string]$Version)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$project = Join-Path $root 'ShotPost.csproj'

if (-not $Version) {
    $Version = (dotnet msbuild $project -getProperty:Version).Trim()
}
Write-Host "ShotPost $Version (win-x64)"

$publish = Join-Path $root 'artifacts\publish\win-x64'
if (Test-Path $publish) { Remove-Item -Recurse -Force $publish }

dotnet publish $project -c Release -r win-x64 -o $publish "-p:Version=$Version"
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish fehlgeschlagen' }

# Native Symbole aus NuGet-Paketen (z.B. libSkiaSharp.pdb) braucht der Benutzer nicht.
Get-ChildItem $publish -Recurse -Filter *.pdb | Remove-Item -Force

# Benutzerdaten duerfen nie im Installer landen.
$forbidden = Get-ChildItem $publish -Recurse -File |
    Where-Object { $_.Name -in 'settings.json', 'install.id' -or $_.Extension -eq '.db' }
if ($forbidden) { throw "Benutzerdaten im Publish-Ordner: $($forbidden.FullName -join ', ')" }

$iscc = (Get-Command iscc.exe -ErrorAction SilentlyContinue).Source
if (-not $iscc) {
    $iscc = @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $iscc) { throw 'Inno Setup 6 (ISCC.exe) nicht gefunden.' }

$output = Join-Path $root 'artifacts\installer'
& $iscc "/DAppVersion=$Version" "/DSourceDir=$publish" "/DOutputDir=$output" (Join-Path $PSScriptRoot 'ShotPost.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup fehlgeschlagen' }

Write-Host "Fertig: $output"
