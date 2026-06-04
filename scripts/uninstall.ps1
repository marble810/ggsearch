#!/usr/bin/env pwsh
# ⚠️ PowerShell 7 (pwsh) or later is required — this script uses Join-Path
# with -AdditionalChildPath which is unavailable in Windows PowerShell 5.1.
<#
.SYNOPSIS
    Uninstall searchub from a user-scoped location without requiring
    administrator privileges.

.DESCRIPTION
    Removes the installer-managed searchub binary from the default or
    caller-specified install directory. The script removes only managed CLI
    files, prunes the install directory when it is empty, and reports any
    remaining manual PATH cleanup the user may need.

    Credential configuration via XAI_API_KEY, .env files, or auth-managed
    storage is not modified.

.PARAMETER InstallDir
    The directory where searchub was installed.
    Default: $env:LOCALAPPDATA\searchub\bin

.EXAMPLE
    .\uninstall.ps1

.EXAMPLE
    .\uninstall.ps1 -InstallDir D:\tools\searchub
#>

[CmdletBinding()]
param(
    [string]$InstallDir
)

$ErrorActionPreference = "Stop"

function Get-ManagedPaths {
    param([string]$TargetDir)

    return @(
        (Join-Path $TargetDir "searchub.exe")
    )
}

function Test-DirectoryEmpty {
    param([string]$TargetDir)

    if (-not (Test-Path $TargetDir -PathType Container)) {
        return $false
    }

    return (Get-ChildItem -Path $TargetDir -Force | Measure-Object).Count -eq 0
}

function Remove-SearchubFromUserPath {
    param([string]$InstallDir)

    $userPath = [Environment]::GetEnvironmentVariable("Path", "User")
    if (-not $userPath) {
        Write-Host "No current User PATH entry was detected for the install directory." -ForegroundColor Green
        return
    }

    $normalizedDir = $InstallDir.TrimEnd('\')
    $entries = $userPath.Split(';', [System.StringSplitOptions]::RemoveEmptyEntries)
    $filtered = $entries | Where-Object { $_.Trim().TrimEnd('\') -ne $normalizedDir }

    if ($filtered.Count -eq $entries.Count) {
        Write-Host "No current User PATH entry was detected for the install directory." -ForegroundColor Green
        return
    }

    $newPath = if ($filtered.Count -gt 0) { $filtered -join ';' } else { $null }
    [Environment]::SetEnvironmentVariable("Path", $newPath, "User")
    Write-Host "Removed searchub from User PATH." -ForegroundColor Cyan

    $currentPath = [Environment]::GetEnvironmentVariable("Path", "Process")
    if ($currentPath -and $currentPath.Contains($InstallDir)) {
        Write-Host "NOTE: The install directory may still be present in your User PATH." -ForegroundColor Yellow
    }
}

Write-Host "=== searchub Uninstaller ===" -ForegroundColor Cyan
Write-Host ""

if (-not $InstallDir) {
    $InstallDir = Join-Path (Join-Path $env:LOCALAPPDATA "searchub") "bin"
}

Write-Host "Install target: $InstallDir" -ForegroundColor Green

$removedPaths = @()
$removedDirectory = $false

if (Test-Path $InstallDir -PathType Container) {
    foreach ($managedPath in Get-ManagedPaths -TargetDir $InstallDir) {
        if (Test-Path $managedPath -PathType Leaf) {
            Remove-Item -Path $managedPath -Force
            $removedPaths += $managedPath
        }
    }

    if (Test-DirectoryEmpty -TargetDir $InstallDir) {
        Remove-Item -Path $InstallDir -Force
        $removedDirectory = $true
    }
}

Write-Host ""
if ($removedPaths.Count -gt 0) {
    Write-Host "Removed managed searchub files:" -ForegroundColor Cyan
    foreach ($removedPath in $removedPaths) {
        Write-Host "  $removedPath" -ForegroundColor White
    }
}
else {
    Write-Host "No managed searchub files were present to remove." -ForegroundColor Yellow
}

if ($removedDirectory) {
    Write-Host "Removed empty install directory: $InstallDir" -ForegroundColor Green
}
elseif (Test-Path $InstallDir -PathType Container) {
    Write-Host "Install directory left in place because it still contains non-managed files." -ForegroundColor Yellow
}

Write-Host ""
Remove-SearchubFromUserPath -InstallDir $InstallDir
Write-Host "Credential configuration via XAI_API_KEY, .env files, or auth-managed storage was not modified." -ForegroundColor Yellow
Write-Host ""
Write-Host "Uninstall complete!" -ForegroundColor Cyan