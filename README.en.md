# AistalT GO

[简体中文](README.md) | English

A mod for **Infant God Demo**. Explore story branches, replay scenes without changing save progress, and rename all four personas. The mod also includes streamer UI improvements and support for 11 languages.

## Installation

1. Download the mod ZIP from [GitHub Releases](https://github.com/S1ntinel/AistalT-GO/releases), or choose **Code → Download ZIP** on the repository page.
2. Extract the `L1nkO MoD` folder into the game's `Build/Aistalt_Data/StreamingAssets/Mods/` directory. In the repository ZIP, the mod folder is inside `mods/`.
3. Launch the game, open **Settings → Mod Manager**, enable **AistalT GO**, and apply the change.

## Flowchart and spoiler protection

Press `F8` or select **Flowchart** from the bottom-left **Start** menu. Select a route or character on the right. Click a node to see its portrait, dialogue preview, and any choices on the left. Use the **Mini-Map** to move around the tree.

![Flowchart with a selected node, its portrait, and dialogue preview](docs/screenshots/en/flowchart-node-details.png)

Follow the connecting lines to see where a route branches.

![Cassidy's route with several connected story branches](docs/screenshots/en/flowchart-branches.png)

Turn on **Spoiler Mask** to hide details of unreached nodes behind `???`.

![Spoiler Mask hiding the details of unreached nodes](docs/screenshots/en/flowchart-spoiler-mask.png)

## Standalone replay

Select a visited node and click **Browse Scene** to open the `MishioLive.exe` replay window. Press `Space` or `Enter` to advance, and `←` or `Backspace` to go back. At a choice hub, select a branch in the **Choices** panel. Replay leaves save progress unchanged.

![Replay window with portraits, playback controls, and branch choices](docs/screenshots/en/live-replay-branches.png)

Choose **Full Script** to read the scene as a transcript. Choose **Line Mode** to return to one line at a time, or **Back to Tree** to return to the flowchart.

![Full Script view with a scene transcript and its choices](docs/screenshots/en/live-replay-full-script.png)

## Custom persona names

Open **Settings** and edit the fields next to the portraits under **Persona Names**. Click **Reset** to restore the default names for the current language.

![Settings with four Persona Names fields and a Reset button](docs/screenshots/en/persona-names-settings.png)

Your custom names also appear in the persona interface.

![The persona interface showing the custom Technology name](docs/screenshots/en/persona-names-in-game.png)

## Installation

### Option 1: Manual install

1. Download the latest `AistalT_GO_v*.zip` from [GitHub Releases](https://github.com/S1ntinel/AistalT-GO/releases) (or **Code → Download ZIP**).
2. Copy the `L1nkO MoD` folder into `<SteamLibrary>/steamapps/common/幼神 Demo/Build/Aistalt_Data/StreamingAssets/Mods/` (located under `mods/L1nkO MoD` in the repository ZIP).
3. Launch *Infant God Demo* → **Settings → Mod Manager** → enable **AistalT GO** → click **Apply**.

### Option 2: Automated pull & setup with an AI Agent

If you use a local coding agent (**Claude Code / Codex / Antigravity / Cursor**, etc.), copy and send the prompt below to pull the latest release, detect your Steam install path, deploy the mod, and verify all required files automatically:

```text
Pull the latest AistalT GO mod from https://github.com/S1ntinel/AistalT-GO and install it into my local Infant God Demo game folder:
1. Check whether Aistalt.exe is running; if so, ask me to close it instead of force-killing it.
2. Locate Infant God Demo (Steam AppID 5141740 via steamapps\appmanifest_5141740.acf) and its Build\Aistalt_Data\StreamingAssets\Mods\ directory.
3. Fetch the latest GitHub Release ZIP (or shallow-clone https://github.com/S1ntinel/AistalT-GO.git) and sync mods/L1nkO MoD into Mods\L1nkO MoD\ without touching read-only base folders (MyMod, SODefines).
4. Verify all required files exist in Mods\L1nkO MoD\:
   - mod.json (name == "AistalT GO")
   - image.png
   - language.csv
   - Data/story_graph.json
   - Plugins/L1nkO.PersonaRenamer.dll
   - Plugins/lib/0Harmony.dll
5. Report the installed path, version, and verification result.
```

**PowerShell one-shot install example** (Windows; adjust `$GameBuild` to your Steam library drive):

```powershell
$GameBuild = "E:\steam\steamapps\common\幼神 Demo\Build"
$ModsDir   = Join-Path $GameBuild "Aistalt_Data\StreamingAssets\Mods"
$TmpDir    = Join-Path $env:TEMP "AistalT-GO-install"
if (Get-Process -Name "Aistalt" -ErrorAction SilentlyContinue) { throw "Please close Aistalt.exe before installing." }
if (Test-Path $TmpDir) { Remove-Item -Recurse -Force $TmpDir }
git clone --depth 1 https://github.com/S1ntinel/AistalT-GO.git $TmpDir
robocopy (Join-Path $TmpDir "mods\L1nkO MoD") (Join-Path $ModsDir "L1nkO MoD") /MIR /NFL /NDL /NJH /NJS
Remove-Item -Recurse -Force $TmpDir
```

> After installation, open *Infant God Demo* → **Settings → Mod Manager** → enable **AistalT GO** → click **Apply**. For the full bugfix catalog and upstream porting guide, see [docs/BUGFIX_CATALOG_AND_UPSTREAM_PORTING.md](docs/BUGFIX_CATALOG_AND_UPSTREAM_PORTING.md).

## License & Notice

Original code, scripts, and documentation of **AistalT GO** in this repository are licensed under the [MIT License](LICENSE). Bundled third-party library `0Harmony.dll` remains under its own license (`mods/L1nkO MoD/Plugins/lib/HarmonyX-LICENSE.txt`).

The screenshots are from *Infant God Demo*. The game visuals and base game assets belong to their respective rights holders.
