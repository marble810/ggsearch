#!/usr/bin/env pwsh
# ⚠️ PowerShell 7 (pwsh) or later is required — this script uses Join-Path
# with -AdditionalChildPath which is unavailable in Windows PowerShell 5.1.
<#
.SYNOPSIS
    Install or upgrade searchub from GitHub Release assets into a
    user-scoped location.  No credentials or secrets are collected during
    installation.

.DESCRIPTION
    Downloads a specified version (or the latest stable release) of the
    searchub binary for the current Windows platform, verifies its
    SHA-256 checksum, and places it under $LocalAppData\searchub\bin.

    After installation, set up credentials by running:
        searchub auth login

.PARAMETER Version
    The semantic version to install, including the leading "v" (e.g., "v1.0.0").
    If omitted, the latest stable release is fetched from GitHub.

.PARAMETER InstallDir
    The directory where searchub should be installed.
    Default: $env:LOCALAPPDATA\searchub\bin

.PARAMETER Repo
    GitHub repository in "owner/repo" format.
    Default: marble810/searchub-cli

.PARAMETER AssetDir
    Optional local directory containing release-like archives and checksum files.
    When provided, the installer resolves assets from disk instead of GitHub Releases.
    Requires -Version.

.EXAMPLE
    .\install.ps1

.EXAMPLE
    .\install.ps1 -Version v1.0.0

.EXAMPLE
    .\install.ps1 -Version v1.0.0 -InstallDir D:\tools\searchub

.EXAMPLE
    .\install.ps1 -Version v1.0.0 -AssetDir .\artifacts -InstallDir D:\tools\searchub
#>

[CmdletBinding()]
param(
    [string]$Version,
    [string]$InstallDir,
    [string]$Repo = "marble810/searchub-cli",
    [string]$AssetDir
)

$ErrorActionPreference = "Stop"

# ---------------------------------------------------------------------------
# Helper functions
# ---------------------------------------------------------------------------

function Get-TempDir {
    $tmp = Join-Path ([System.IO.Path]::GetTempPath()) "searchub-install"
    if (-not (Test-Path $tmp)) { New-Item -ItemType Directory -Path $tmp -Force | Out-Null }
    return $tmp
}

function Get-PlatformRid {
    $arch = $env:PROCESSOR_ARCHITECTURE
    if ($arch -eq "AMD64") { return "win-x64" }
    if ($arch -eq "ARM64") {
        Write-Warning "win-arm64 is not a supported build target yet; falling back to win-x64 — the binary may not run natively on this host."
        return "win-x64"
    }
    throw "Unsupported architecture: $arch. searchub supports AMD64 (and ARM64 via x64 emulation)."
}

function Get-LatestVersion {
    param([string]$Repo)
    $url = "https://api.github.com/repos/$Repo/releases/latest"
    Write-Host "Fetching latest release info from $url ..."
    try {
        $release = Invoke-RestMethod -Uri $url -Headers @{ Accept = "application/vnd.github.v3+json" }
        return $release.tag_name
    }
    catch {
        throw "Failed to resolve latest release: $_"
    }
}

function Get-DownloadUrls {
    param([string]$Repo, [string]$Version, [string]$Rid)
    $base = "https://github.com/$Repo/releases/download/$Version"
    $archiveName = "searchub_${Version}_${Rid}.zip"
    $checksumName = "searchub_${Version}_${Rid}.sha256"
    $combinedChecksumName = "checksums_${Version}.txt"
    return @{
        Archive          = "$base/$archiveName"
        Checksum         = "$base/$checksumName"
        CombinedChecksum = "$base/$combinedChecksumName"
    }
}

function Get-LocalAssetPaths {
    param([string]$AssetDir, [string]$Version, [string]$Rid)

    if (-not (Test-Path -LiteralPath $AssetDir -PathType Container)) {
        throw "Local asset directory not found: $AssetDir"
    }

    $resolvedDir = (Resolve-Path -LiteralPath $AssetDir).Path
    $archiveName = "searchub_${Version}_${Rid}.zip"
    $checksumName = "searchub_${Version}_${Rid}.sha256"
    $combinedChecksumName = "checksums_${Version}.txt"
    $archivePath = Join-Path $resolvedDir $archiveName
    $checksumPath = Join-Path $resolvedDir $checksumName
    $combinedChecksumPath = Join-Path $resolvedDir $combinedChecksumName

    if (-not (Test-Path -LiteralPath $archivePath -PathType Leaf)) {
        throw "Missing local asset '$archiveName' in $resolvedDir"
    }

    $hasDirectChecksum = Test-Path -LiteralPath $checksumPath -PathType Leaf
    $hasCombinedChecksum = Test-Path -LiteralPath $combinedChecksumPath -PathType Leaf
    if (-not $hasDirectChecksum -and -not $hasCombinedChecksum) {
        throw "Missing local asset '$checksumName' or '$combinedChecksumName' in $resolvedDir"
    }

    return @{
        AssetDir = $resolvedDir
        Archive = $archivePath
        Checksum = if ($hasDirectChecksum) { $checksumPath } else { $null }
        CombinedChecksum = if ($hasCombinedChecksum) { $combinedChecksumPath } else { $null }
    }
}

function Get-BinaryName { return "searchub.exe" }

function Invoke-DownloadWithRetry {
    param(
        [string]$Uri,
        [string]$OutFile,
        [string]$Description,
        [int]$MaxAttempts = 3
    )

    for ($attempt = 1; $attempt -le $MaxAttempts; $attempt++) {
        try {
            if (Test-Path -LiteralPath $OutFile) {
                Remove-Item -LiteralPath $OutFile -Force
            }

            Invoke-WebRequest -Uri $Uri -OutFile $OutFile -UseBasicParsing
            return
        }
        catch {
            if ($attempt -eq $MaxAttempts) {
                throw "Failed to download $Description from $Uri after $MaxAttempts attempts: $_"
            }

            Write-Warning "Download attempt $attempt/$MaxAttempts failed for $Description from $Uri. Retrying..."
        }
    }
}

function Resolve-ExpectedHashFromChecksumFile {
    param(
        [string]$ChecksumPath,
        [string]$ArchiveName
    )

    $lines = Get-Content -LiteralPath $ChecksumPath | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
    foreach ($line in $lines) {
        if ($line -match '^(?<hash>[A-Fa-f0-9]{64})\s+[* ]?(?<name>.+)$') {
            $name = Split-Path $Matches.name.Trim() -Leaf
            if ($name -eq $ArchiveName) {
                return $Matches.hash.ToLower()
            }
        }
    }

    throw "Checksum entry for '$ArchiveName' not found in $ChecksumPath"
}

function Add-SearchubToUserPath {
    param([string]$InstallDir)

    $userPath = [Environment]::GetEnvironmentVariable("Path", "User")
    $normalizedDir = $InstallDir.TrimEnd('\')

    if ($userPath) {
        $entries = $userPath.Split(';', [System.StringSplitOptions]::RemoveEmptyEntries)
        $normalizedEntries = $entries | ForEach-Object { $_.Trim().TrimEnd('\') }
        if ($normalizedDir -in $normalizedEntries) {
            Write-Host "Install directory is already in your User PATH." -ForegroundColor Green
            return
        }
        $newPath = "$userPath;$normalizedDir"
    }
    else {
        $newPath = $normalizedDir
    }

    [Environment]::SetEnvironmentVariable("Path", $newPath, "User")
    Write-Host "Added searchub to User PATH." -ForegroundColor Green
}

# ---------------------------------------------------------------------------
# Main
# ---------------------------------------------------------------------------

Write-Host "=== searchub Installer ===" -ForegroundColor Cyan
Write-Host ""

# 1. Resolve version
if ($AssetDir -and -not $Version) {
    throw "Local asset installs require -Version so the expected archive name is deterministic."
}

if (-not $Version) {
    $Version = Get-LatestVersion -Repo $Repo
    Write-Host "Latest release: $Version" -ForegroundColor Green
}
else {
    Write-Host "Requested version: $Version" -ForegroundColor Green
}

# 2. Resolve install directory
if (-not $InstallDir) {
    $InstallDir = Join-Path (Join-Path $env:LOCALAPPDATA "searchub") "bin"
}
Write-Host "Install target: $InstallDir" -ForegroundColor Green

# 2b. Version check — skip if same version already installed
$binaryPath = Join-Path $InstallDir "searchub.exe"
if (Test-Path -LiteralPath $binaryPath) {
    try {
        $installedOutput = & $binaryPath --version 2>&1
        # Only trust output matching "searchub <version>" (old binaries lack --version)
        if ($installedOutput -match '^searchub\s+([\d.]+)') {
            $installedVersion = $Matches[1]
            if ($installedVersion -eq $Version) {
                Write-Host "searchub $Version is already installed. Nothing to do." -ForegroundColor Green
                exit 0
            }
            Write-Host "Upgrading searchub $installedVersion → $Version..." -ForegroundColor Yellow
        }
    }
    catch { }
}

# 3. Detect platform
$Rid = Get-PlatformRid
Write-Host "Platform RID: $Rid" -ForegroundColor Green

# 4. Resolve asset source
$localAssets = $null
if ($AssetDir) {
    $localAssets = Get-LocalAssetPaths -AssetDir $AssetDir -Version $Version -Rid $Rid
    Write-Host "Asset source: local directory $($localAssets.AssetDir)" -ForegroundColor Green
}
else {
    $urls = Get-DownloadUrls -Repo $Repo -Version $Version -Rid $Rid
    $archiveUrl = $urls.Archive
    $checksumUrl = $urls.Checksum
    $combinedChecksumUrl = $urls.CombinedChecksum
    Write-Host "Asset source: GitHub Releases ($Repo)" -ForegroundColor Green
}

# 5. Download
$tmpDir = Get-TempDir
$archiveName = "searchub_${Version}_${Rid}.zip"
$archivePath = Join-Path $tmpDir $archiveName
$checksumPath = Join-Path $tmpDir "searchub_${Version}_${Rid}.sha256"
$checksumSource = $null

Write-Host ""
if ($localAssets) {
    Write-Host "Copying local archive..."
    Copy-Item -LiteralPath $localAssets.Archive -Destination $archivePath -Force

    if ($localAssets.Checksum) {
        Write-Host "Copying local checksum..."
        Copy-Item -LiteralPath $localAssets.Checksum -Destination $checksumPath -Force
        $checksumSource = "direct checksum"
    }
    else {
        Write-Host "Copying combined checksum manifest..."
        Copy-Item -LiteralPath $localAssets.CombinedChecksum -Destination $checksumPath -Force
        $checksumSource = "combined checksum manifest"
    }
}
else {
    Write-Host "Downloading archive..."
    Invoke-DownloadWithRetry -Uri $archiveUrl -OutFile $archivePath -Description "archive"

    Write-Host "Downloading checksum..."
    try {
        Invoke-DownloadWithRetry -Uri $checksumUrl -OutFile $checksumPath -Description "checksum"
        $checksumSource = "direct checksum"
    }
    catch {
        Write-Warning "Direct checksum download failed. Falling back to combined checksum manifest..."
        Invoke-DownloadWithRetry -Uri $combinedChecksumUrl -OutFile $checksumPath -Description "combined checksum manifest"
        $checksumSource = "combined checksum manifest"
    }
}

# 6. Verify checksum
Write-Host "Verifying checksum..."
$expectedHash = Resolve-ExpectedHashFromChecksumFile -ChecksumPath $checksumPath -ArchiveName $archiveName
$actualHash = (Get-FileHash $archivePath -Algorithm SHA256).Hash.ToLower()
if ($expectedHash -ne $actualHash) {
    throw "Checksum mismatch! Expected: $expectedHash, Actual: $actualHash"
}
Write-Host "Checksum verified using $checksumSource." -ForegroundColor Green

# 7. Extract binary
Write-Host "Extracting..."
if (-not (Test-Path $InstallDir)) {
    New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
}
$binaryName = Get-BinaryName
try {
    Expand-Archive -Path $archivePath -DestinationPath $tmpDir -Force
    # The archive contains a single binary; resolve it regardless of subfolder
    $extracted = Get-ChildItem -Path $tmpDir -Filter $binaryName -Recurse -File
    if ($extracted.Count -eq 0) { throw "Binary '$binaryName' not found in archive." }
    Copy-Item -Path $extracted[0].FullName -Destination (Join-Path $InstallDir $binaryName) -Force
}
catch {
    throw "Failed to extract binary: $_"
}

# 8. Report and PATH configuration
Write-Host ""
Write-Host "searchub $Version installed to: $InstallDir" -ForegroundColor Cyan
Add-SearchubToUserPath -InstallDir $InstallDir

# 9. Credential setup handoff (no secrets collected during install)
Write-Host ""
Write-Host "=== Next Steps: Credential Setup ===" -ForegroundColor Cyan
Write-Host "searchub does NOT collect API keys during installation." -ForegroundColor Yellow
Write-Host "To set up API keys, run the following command after installation:" -ForegroundColor Yellow
Write-Host ""
Write-Host "  searchub auth login --provider <id>" -ForegroundColor White
Write-Host ""
Write-Host "Available providers: grok, gemini, exa, tavily, bocha" -ForegroundColor Yellow
Write-Host ""
Write-Host "Credentials are stored in a platform-specific config.json:" -ForegroundColor Yellow
Write-Host "  Windows: %APPDATA%\searchub\config.json" -ForegroundColor Yellow
Write-Host "  macOS:   ~/Library/Application Support/searchub/config.json" -ForegroundColor Yellow
Write-Host "  Linux:   ~/.config/searchub/config.json" -ForegroundColor Yellow
Write-Host ""
Write-Host "Alternatively, place a config.json in your project directory" -ForegroundColor Yellow
Write-Host "(see https://github.com/marble810/searchub-cli/blob/main/config.example.json)" -ForegroundColor Yellow
Write-Host "or set the provider's environment variable (e.g., GEMINI_API_KEY)." -ForegroundColor Yellow
Write-Host ""
Write-Host "Installation complete!" -ForegroundColor Cyan
