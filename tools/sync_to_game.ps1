param(
    [string]$SourceDir = (Join-Path $PSScriptRoot "..\mods\L1nkO MoD"),
    [string]$GameModsDir = "E:\steam\steamapps\common\幼神 Demo\Build\Aistalt_Data\StreamingAssets\Mods",
    [switch]$Mirror
)

$OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::InputEncoding  = [System.Text.Encoding]::UTF8
chcp 65001 > $null

$ErrorActionPreference = "Stop"
$SourceDir = (Resolve-Path -LiteralPath $SourceDir).Path
$TargetDir = Join-Path $GameModsDir "L1nkO MoD"

if (-not (Test-Path -LiteralPath $GameModsDir)) {
    throw "Game Mods directory not found: $GameModsDir"
}

if (-not (Test-Path -LiteralPath $TargetDir)) {
    New-Item -ItemType Directory -Force -Path $TargetDir | Out-Null
}

$modeArgs = if ($Mirror) { @("/MIR") } else { @("/E") }
$robocopyArgs = @(
    $SourceDir,
    $TargetDir
) + $modeArgs + @(
    "/R:1", "/W:1",
    "/XF", ".gitkeep", "*.bak", "*.tmp",
    "/NFL", "/NDL", "/NJH", "/NJS", "/NC", "/NS"
)

& robocopy @robocopyArgs | Out-Null
$code = $LASTEXITCODE
if ($code -ge 8) {
    throw "robocopy sync failed (exit=$code) - if Aistalt.exe is running, close the game first and retry."
}

Write-Host "[OK] Synced L1nkO MoD -> $TargetDir (robocopy code=$code)"
exit 0
