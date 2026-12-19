$OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::InputEncoding  = [System.Text.Encoding]::UTF8
chcp 65001 > $null

$ErrorActionPreference = "Stop"

$repoRoot  = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$srcDir    = Join-Path $repoRoot "src\Plugin"
$sourceMod = Join-Path $repoRoot "mods\L1nkO MoD"
$outDir    = Join-Path $sourceMod "Plugins"
$outLibDir = Join-Path $outDir "lib"
$outDll    = Join-Path $outDir "L1nkO.PersonaRenamer.dll"

$gameName  = "$([char]0x5E7C)$([char]0x795E) Demo"
$gameBuild = "E:\steam\steamapps\common\$gameName\Build"
$managed   = Join-Path $gameBuild "Aistalt_Data\Managed"
$harmony   = Join-Path $gameBuild "BepInEx\core\0Harmony.dll"
$targetMod = Join-Path $gameBuild "Aistalt_Data\StreamingAssets\Mods\L1nkO MoD"

$cscCandidates = @(
    "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe",
    "C:\Program Files (x86)\Microsoft Visual Studio\2019\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe"
)
$csc = $cscCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) {
    throw "Roslyn csc.exe not found."
}

New-Item -ItemType Directory -Force -Path $outDir, $outLibDir | Out-Null

$csFiles = Get-ChildItem -LiteralPath $srcDir -Filter "*.cs" | ForEach-Object { $_.FullName }
if ($csFiles.Count -eq 0) {
    throw "No .cs source files found under $srcDir"
}

$refs = @(
    (Join-Path $managed "mscorlib.dll"),
    (Join-Path $managed "netstandard.dll"),
    (Join-Path $managed "System.dll"),
    (Join-Path $managed "System.Core.dll"),
    (Join-Path $managed "Aistalt.PluginAPI.dll"),
    (Join-Path $managed "InfantGod.dll"),
    (Join-Path $managed "FairyGUI.dll"),
    (Join-Path $managed "I2.Localization.dll"),
    (Join-Path $managed "Newtonsoft.Json.dll"),
    (Join-Path $managed "YarnSpinner.Unity.dll"),
    (Join-Path $managed "UnityEngine.CoreModule.dll"),
    (Join-Path $managed "UnityEngine.ImageConversionModule.dll"),
    (Join-Path $managed "UnityEngine.InputLegacyModule.dll"),
    $harmony
)

foreach ($r in $refs) {
    if (-not (Test-Path -LiteralPath $r)) {
        throw "Missing reference DLL: $r"
    }
}

$cscArgs = @(
    "/nologo",
    "/nostdlib+",
    "/target:library",
    "/optimize+",
    "/langversion:latest",
    "/utf8output",
    "/out:$outDll"
)
foreach ($r in $refs) { $cscArgs += "/reference:$r" }
$cscArgs += $csFiles

Write-Host "[1/3] Compiling L1nkO.PersonaRenamer.dll via Roslyn csc..."
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) {
    throw "csc compilation failed (exit=$LASTEXITCODE)"
}

Write-Host "[2/3] Copying 0Harmony.dll fallback into Plugins\lib..."
Copy-Item -LiteralPath $harmony -Destination (Join-Path $outLibDir "0Harmony.dll") -Force

Write-Host "[3/3] Syncing mods\L1nkO MoD -> $targetMod"
New-Item -ItemType Directory -Force -Path $targetMod | Out-Null
& robocopy $sourceMod $targetMod /E /R:1 /W:1 /XF ".gitkeep" "*.bak" "*.tmp" /NFL /NDL /NJH /NJS /NC /NS | Out-Null
if ($LASTEXITCODE -ge 8) {
    throw "robocopy failed (exit=$LASTEXITCODE) — if Aistalt.exe is running, close the game first and re-run."
}

Write-Host "[OK] Build & sync succeeded:"
Get-ChildItem -LiteralPath (Join-Path $targetMod "Plugins") -Recurse -File |
    Select-Object FullName, Length, LastWriteTime |
    Format-Table -AutoSize
exit 0
