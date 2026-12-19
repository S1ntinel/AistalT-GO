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
    throw "未找到游戏 Mods 目录: $GameModsDir"
}

if (-not (Test-Path -LiteralPath $TargetDir)) {
    New-Item -ItemType Directory -Force -Path $TargetDir | Out-Null
}

# 使用 robocopy 同步，排除 .gitkeep 等开发占位文件
$modeArgs = if ($Mirror) { @("/MIR") } else { @("/E") }
$args = @(
    $SourceDir,
    $TargetDir
) + $modeArgs + @(
    "/R:1", "/W:1",
    "/XF", ".gitkeep", "*.bak", "*.tmp",
    "/NFL", "/NDL", "/NJH", "/NJS", "/NC", "/NS"
)

& robocopy @args | Out-Null
$code = $LASTEXITCODE
if ($code -ge 8) {
    throw "robocopy 同步失败，退出码: $code（如游戏 Aistalt.exe 正在运行，请先关闭游戏再同步）"
}

Write-Host "[OK] 已同步 L1nkO MoD -> $TargetDir (robocopy code=$code)"
exit 0
