param(
    [string]$Version = "1.0.0",
    [string]$PublishedFileId = "0"
)

$OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::InputEncoding  = [System.Text.Encoding]::UTF8
chcp 65001 > $null

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$ModSource = Join-Path $RepoRoot "mods\L1nkO MoD"
$ReleaseRoot = Join-Path $RepoRoot "release"
$StageDir = Join-Path $ReleaseRoot "AistalT_GO"
$ZipPath = Join-Path $ReleaseRoot ("AistalT_GO_v" + $Version + ".zip")
$VdfPath = Join-Path $ReleaseRoot "workshop_item.vdf"

# 1. Rebuild latest DLL first
& (Join-Path $PSScriptRoot "build_and_sync.ps1")
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

# 2. Prepare clean public release staging folder (no .gitkeep, no dev Day8 placeholder)
if (Test-Path $StageDir) { Remove-Item -Recurse -Force $StageDir }
New-Item -ItemType Directory -Path $StageDir -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $StageDir "Data") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $StageDir "Plugins\lib") -Force | Out-Null

Copy-Item (Join-Path $ModSource "mod.json") (Join-Path $StageDir "mod.json") -Force
Copy-Item (Join-Path $ModSource "image.png") (Join-Path $StageDir "image.png") -Force
Copy-Item (Join-Path $ModSource "language.csv") (Join-Path $StageDir "language.csv") -Force
Copy-Item (Join-Path $ModSource "Data\story_graph.json") (Join-Path $StageDir "Data\story_graph.json") -Force
Copy-Item (Join-Path $ModSource "Plugins\L1nkO.PersonaRenamer.dll") (Join-Path $StageDir "Plugins\L1nkO.PersonaRenamer.dll") -Force
Copy-Item (Join-Path $ModSource "Plugins\lib\0Harmony.dll") (Join-Path $StageDir "Plugins\lib\0Harmony.dll") -Force

# 3. Create GitHub Release ZIP
if (Test-Path $ZipPath) { Remove-Item -Force $ZipPath }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$ZipTempParent = Join-Path $ReleaseRoot "_zip_stage"
if (Test-Path $ZipTempParent) { Remove-Item -Recurse -Force $ZipTempParent }
$ZipModFolder = Join-Path $ZipTempParent "L1nkO MoD"
Copy-Item -Recurse -Force $StageDir $ZipModFolder
[System.IO.Compression.ZipFile]::CreateFromDirectory($ZipTempParent, $ZipPath)
Remove-Item -Recurse -Force $ZipTempParent

# 4. Generate Steam Workshop VDF for Infant God Demo (AppID 5141740)
$contentPathVdf = $StageDir.Replace("\", "\\")
$previewPathVdf = (Join-Path $StageDir "image.png").Replace("\", "\\")
$vdfContent = @"
"workshopitem"
{
    "appid"            "5141740"
    "publishedfileid"  "$PublishedFileId"
    "contentfolder"    "$contentPathVdf"
    "previewfile"      "$previewPathVdf"
    "visibility"       "0"
    "title"            "AistalT GO"
    "description"      "用剧情树查看分支，独立回放剧情且不改变存档进度，自定义四个人格名称。包含直播界面优化，支持 11 种语言。\n\n[核心功能]\n• 剧情树与分支速览（左下角开始菜单入口 / F8）：按主要人物与次要人物整理全部 806 个可玩节点，支持可拖动小地图与按当前存档进度防剧透。\n• 独立直播回放浮窗（MishioLive.exe）：跳转剧情不计入存档历史、不污染存档进度；再次跳转自动原地刷新窗口，支持 Space / Enter 步进与 ← 回退。\n• 四人格名称自定义：设置界面直接改名，实时同步全 UI 与台词。\n• 11 语言全量适配与本地化修复（含 Mod 管理器多语言描述）。\n\n---\nExplore story branches with the flowchart, replay scenes without changing save progress, and rename all four personas. Includes streamer UI improvements and support for 11 languages."
    "changenote"       "v$Version initial release: Flowchart (806 nodes), save-safe MishioLive replay window with Space/Enter stepping, custom persona naming, and 11-language localization."
}
"@
[System.IO.File]::WriteAllText($VdfPath, $vdfContent, (New-Object System.Text.UTF8Encoding($false)))

Write-Host "[OK] Release staging folder : $StageDir"
Write-Host "[OK] GitHub Release ZIP     : $ZipPath ($((Get-Item $ZipPath).Length) bytes)"
Write-Host "[OK] Steam Workshop VDF     : $VdfPath"
Get-ChildItem $StageDir -Recurse -File | Select-Object FullName, Length