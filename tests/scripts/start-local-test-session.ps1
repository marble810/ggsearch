#!/usr/bin/env pwsh
[CmdletBinding()]
param(
    [string]$Version = "v0.0.0"
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
$sessionRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("searchub-local-session-" + [System.Guid]::NewGuid().ToString("n"))
$assetDir = Join-Path $sessionRoot "assets"
$installDir = Join-Path $sessionRoot "bin"
$packageScript = Join-Path $repoRoot "tests/scripts/package-local-release.ps1"
$installScript = Join-Path $repoRoot "scripts/install.ps1"
$uninstallScript = Join-Path $repoRoot "scripts/uninstall.ps1"

Write-Host "Preparing local searchub test session..." -ForegroundColor Cyan
Write-Host "Session root: $sessionRoot" -ForegroundColor Green

& $packageScript -Version $Version -OutputDir $assetDir
& $installScript -Version $Version -AssetDir $assetDir -InstallDir $installDir

$pathEntries = $env:Path -split ';' | Where-Object { $_ }
if ($pathEntries -notcontains $installDir) {
    $env:Path = "$installDir;$env:Path"
}

$env:SEARCHUB_LOCAL_ROOT = $sessionRoot
$env:SEARCHUB_LOCAL_ASSET_DIR = $assetDir
$env:SEARCHUB_LOCAL_INSTALL_DIR = $installDir

Write-Host "" 
Write-Host "Local test session is ready." -ForegroundColor Cyan
Write-Host "searchub is now available in this PowerShell session from:" -ForegroundColor Green
Write-Host "  $installDir" -ForegroundColor White
Write-Host "" 
Write-Host "Current session helpers:" -ForegroundColor Yellow
Write-Host "  searchub help" -ForegroundColor White
Write-Host "  searchub auth login" -ForegroundColor White
Write-Host "  pwsh ./scripts/uninstall.ps1 -InstallDir `"$env:SEARCHUB_LOCAL_INSTALL_DIR`"" -ForegroundColor White
Write-Host "  Remove-Item -Recurse -Force `"$env:SEARCHUB_LOCAL_ROOT`"" -ForegroundColor White