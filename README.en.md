# AistalT GO

[简体中文](README.md) | English

> **All-in-one enhancement mod for *Infant God (幼神)* Demo**
> Streamer-focused optimizations · Custom persona naming · Interactive story flowchart · Save-safe LiveStream replay · Full 11-language localization

<p align="center">
  <img src="mods/L1nkO%20MoD/image.png" alt="AistalT GO Preview" width="260" />
</p>

## Key Features

| Module | Highlights |
|---|---|
| **Interactive Story Flowchart (`Flowchart`)** | Native pixel-art entry in the bottom-left **Start** menu (hotkey `F8`); organizes all **806 playable nodes / 7 routes / 46 sub-groups** around main & side characters with zero node overlap or edge collisions; includes a draggable mini-map, save-progress Spoiler Mask filtering, per-slot snapshot isolation, and Aistalt's initial outfit portrait |
| **Save-Safe Reusable LiveStream Replay (`MishioLive.exe`)** | Opens a movable floating desktop window (Left: Aistalt monitor, Right: dynamic guest monitor, Bottom: dialogue box & Right: choices/branches); **never writes to save history or mutates active save variables**; jumping again from the flowchart refreshes the existing window in-place; supports `Space` / `Enter` / `→` advance, `←` / `Backspace` rewind, and **Full Script** log view; separates Aistalt's real spoken lines ("Aistalt" + initial default portrait) from internal 4-persona discussions (custom persona IDs + native impression colors + initial persona portraits) |
| **Custom Persona Names & Tagline Optimization** | Rename all four initial personas (**Empathy / Tech / Troll / Kitsch**) directly in **Settings**, syncing live across the **Day 1 System Initialization selector**, mind map, dialogue, choices, skill checks, replay window, and static UI; also refines the initial module taglines for cleaner, streamer-friendly presentation across all 11 languages |
| **Startup, Display & Stability Optimizations** | Overlaps YarnProject, flowchart, skin PNG, and font preloading with game startup & the author logo animation (eliminating the ~3s post-logo blank pause); aligns multi-monitor startup to the primary display, keeps fullscreen non-minimizing (`FullScreenWindow`) on Alt-Tab/focus switch, freezes visuals & throttles CPU/GPU in background; fixes black-background portraits, stacked outfit descriptions on save reload, missing shop album covers & album unlocks, 0-choice soft-locks, multilingual quest layering, `Esc` exit leak, and hotkey bleed-through |
| **Full 11-Language Localization** | Covers `zh-CN` / `zh-TW` / `en` / `ja` / `ko` / `ru` / `de` / `fr` / `es-US` / `pt-BR` / `bg` (including localized Mod Manager descriptions, 64 Flowchart UI keys, French Hangul-paste fixes, and missing Yarn/I2/FGUI strings — verified across 270,000+ strings with zero exceptions) |

## Bugfix Catalog & Upstream Porting Guide

For the complete categorized bugfix list, vanilla Demo vs. **AistalT GO** comparison, and an upstream porting guide for the game's developer & coding agents (including a standardized AI handoff JSON), see:

- [docs/BUGFIX_CATALOG_AND_UPSTREAM_PORTING.md](docs/BUGFIX_CATALOG_AND_UPSTREAM_PORTING.md)

## In-Game Guide

After installation, open **Settings → Mod Manager**, enable **AistalT GO**, and click **Apply**.

| Feature | How to use |
|---|---|
| **Flowchart** | Press `F8` in-game or open **Flowchart** from the bottom-left **Start** menu. Switch routes/characters on the right, click any node to inspect details on the left, and drag the mini-map to navigate. Keep **Spoiler Mask** enabled to hide unreached nodes based on your active save. |
| **Live Replay** | Select a node in the flowchart and click **Browse Scene** to open the floating `MishioLive.exe` window. Use `Space` / `Enter` / `→` to advance, `←` / `Backspace` to step back, or toggle **Full Script**. Replay leaves save progress untouched, and jumping again refreshes the same window in-place. |
| **Persona Names** | Open **Settings**, edit the four fields under **Persona Names**, or click **Reset** to restore the default names for the current language. |

## Screenshots

### Flowchart, Branches & Spoiler Mask

Press `F8` to open the flowchart. Switch characters or routes on the right, click a node to inspect its portrait, dialogue preview, and choices on the left, and follow the lines to trace branches.

![Flowchart with a selected node, its portrait, and dialogue preview](docs/screenshots/en/flowchart-node-details.png)

![Cassidy's route with several connected story branches](docs/screenshots/en/flowchart-branches.png)

Turn on **Spoiler Mask** to hide details of unreached nodes behind `???`.

![Spoiler Mask hiding the details of unreached nodes](docs/screenshots/en/flowchart-spoiler-mask.png)

### Standalone Replay & Full Script Mode

Select a node and click **Browse Scene** to open the floating replay window. Press `Space` / `Enter` to advance and `←` / `Backspace` to go back; pick branches on the right at choice hubs. Replay never alters your save progress.

![Replay window with portraits, playback controls, and branch choices](docs/screenshots/en/live-replay-branches.png)

Choose **Full Script** to read the full scene transcript (with color-coded separation between Aistalt's spoken lines and internal 4-persona discussions), or **Line Mode** to return to the dual-monitor LiveStream view.

![Full Script view with a scene transcript and its choices](docs/screenshots/en/live-replay-full-script.png)

### Custom Persona Names & Module Description Polish

Open **Settings** and edit the fields next to the four portraits under **Persona Names**. Click **Reset** to restore default names.

![Settings with four Persona Names fields and a Reset button](docs/screenshots/en/persona-names-settings.png)

On the Day 1 **System Initialization** persona selection screen, your four custom module IDs (e.g., `this` / `is` / `A` / `TeST`) take effect immediately alongside refined, streamer-friendly module taglines (*Deep Listening, Gentle Control* / *Rational Analysis, Rigorous Fact-Check* / *Sharp Roasts, Right to the Point* / *Lighthearted Fun, Maximum Vibes*).

![System Initialization screen showing custom persona IDs and streamer-friendly module descriptions](docs/screenshots/en/persona-init-custom.png)

Your custom names also sync across the mind map, dialogue, and replay views.

![The persona interface showing the custom Technology name](docs/screenshots/en/persona-names-in-game.png)

## Hotkeys

| Key | Action |
|---|---|
| `F8` | Open / close **Flowchart** |
| `Space` / `Enter` / `→` | LiveStream replay window: next line (or continue to next scene) |
| `←` / `Backspace` | LiveStream replay window: previous line |
| `Esc` | Close Flowchart first, then replay window (never triggers game exit dialog) |

## Installation

### Option 1: Manual install

1. Download the latest `AistalT_GO_v*.zip` from [GitHub Releases](https://github.com/S1ntinel/AistalT-GO/releases) (or **Code → Download ZIP**).
2. Copy the `L1nkO MoD` folder into `<SteamLibrary>/steamapps/common/幼神 Demo/Build/Aistalt_Data/StreamingAssets/Mods/` (located under `mods/L1nkO MoD` in the repository ZIP).
3. Launch *Infant God Demo* → **Settings → Mod Manager** → enable **AistalT GO** → click **Apply**.

### Option 2: Automated pull & setup with an AI Agent (Recommended)

If you use a local coding agent (**DSH / Claude Code / Codex / Antigravity**, etc.), copy and send the prompt below to pull the latest release, detect your Steam install path, deploy the mod, and verify all required files automatically:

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

**PowerShell one-shot install command** (Windows; adjust `$GameBuild` to your Steam library drive):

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

> After installation, launch *Infant God Demo* → **Settings → Mod Manager** → enable **AistalT GO** → click **Apply**. Custom persona names are stored automatically at `%USERPROFILE%\AppData\LocalLow\Colsalley\Aistalt\PluginData\l1nko.infantgod.personarenamer\persona_names.json`.

## License & Notice

Original code, scripts, and documentation of **AistalT GO** in this repository are licensed under the [MIT License](LICENSE). Bundled third-party library `0Harmony.dll` remains under its own license (`mods/L1nkO MoD/Plugins/lib/HarmonyX-LICENSE.txt`).

The screenshots are from *Infant God Demo*. The game visuals and base game assets belong to their respective rights holders.
