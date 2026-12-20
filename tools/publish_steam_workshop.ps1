param(
    [Parameter(Mandatory = $true)]
    [string]$SteamUser,
    [string]$SteamCmdPath = "C:\steamcmd\steamcmd.exe",
    [string]$Version = "1.0.0",
    [string]$PublishedFileId = "0"
)

$OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::InputEncoding  = [System.Text.Encoding]::UTF8
chcp 65001 > $null

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$VdfPath = Join-Path $RepoRoot "release\workshop_item.vdf"

if (-not (Test-Path $SteamCmdPath)) {
    Write-Host "[INFO] steamcmd.exe not found at $SteamCmdPath"
    Write-Host "       Download official Valve SteamCMD: https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip"
    Write-Host "       Extract to C:\steamcmd\ and re-run this script."
    exit 1
}

& (Join-Path $PSScriptRoot "package_release.ps1") -Version $Version -PublishedFileId $PublishedFileId
if ($LASTEXITCODE -ne 0) { throw "Packaging failed." }

Write-Host "[INFO] Launching SteamCMD Workshop upload for AppID 5141740 (Infant God Demo)..."
Write-Host "       You will be prompted for your Steam password & Steam Guard code interactively."
& $SteamCmdPath +login $SteamUser +workshop_build_item $VdfPath +quit
if ($LASTEXITCODE -ne 0) {
    throw "SteamCMD exited with code $LASTEXITCODE"
}

Write-Host "[OK] Workshop upload finished! Record the returned publishedfileid into mod.json for future updates."