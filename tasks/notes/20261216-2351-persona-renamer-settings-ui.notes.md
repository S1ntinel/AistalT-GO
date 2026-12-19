# Implementation Notes: PersonaRenamer, Multi-Display Alignment, 11-Language Localization & Stability Fixes

> **Plan**: `plans/plan-20261216-2351-persona-renamer-settings-ui.md`
> **Updated**: 2026-12-20
> **Branch**: `main`

## Scope Delivered

1. **Settings UI Injection & Custom Persona Naming (`SettingsPanelInjector.cs`, `PersonaNameStore.cs`, `PersonaRenamerPlugin.cs`, `StaticUiTextRewriter.cs`)**
   - Injected 4-persona rename bar into both MainMenu (`FGUIMainMenuController`) and in-game OS settings (`SettingsPanelRuntimeBinder`), preserving `Gameplay` group visibility and z-order below `Panel_ModManager`.
   - Localized UI labels, Day1 initial persona cards (including `n32_sy51` gray sub-labels and Option D taglines across all 11 languages), SkillCheck banners, dialogue speaker/module-activation lines, and MindMap (`AISTALT.exe`) headers (`<CustomName> // <LocalizedInitialPersonaTag>`).
   - Guarded workstation tooltips (`InteractItem_*`, `Deco_*`), news, and ordinary Chinese `"技术"` compounds (`技术人员`, `技术上`, etc.) from false replacement.

2. **Multi-Display Alignment (`PrimaryDisplayAligner.cs`)**
   - Aligned startup and `DisplaySettingsManager.ApplySavedSettings` window placement to the primary display, preventing launch onto secondary monitors.

3. **11-Language Localization & Layout Polish (`LocalizedText.cs`, `LocalizationAndLayoutFixer.cs`)**
   - Localized DayN overlay (non-zh/en), RTMPE connect/exit transitions, `[点击投掷]`, `加载中`, Save/Load panels, Settings (`tvri3lejfh6u1l`) untranslated Chinese labels, Desktop shortcuts (`ShortCut_Quest_Name`/`ShortCut_Map_Name`), 10 missing `Song_*_Name` keys, French Hangul-corrupted I2 entries (40+ explicit overrides + English fallback), `Quest_92`, English `Godfriend` -> `Doomer`, and wrong-language Yarn lines (JA Ruka, RU Cassidy/Portuguese leaks, EN/PT-BR/BG leftovers, EN/KO `line:0e22b70` heartwarming localization).
   - Fixed layout clipping/overlap in `Nanodrome.exe` (`Now Playing`), `Version_Info` / Credits, `Settings` dropdowns, `ClockOut`, `MishioLive` state indicator, and `Quest_Item` (`remzh9nwqc8o4`) row height, z-order, and 1px seam.

4. **Runtime Stability & Vanilla Asset Recovery (`SaveLoadStabilityFix.cs`)**
   - Fixed mid-game language switching (MainMenu/OS save loading and Back button event cleanup & workspace rebind).
   - Prevented LiveStream 0-selectable-option soft-locks (`LiveStreamOptionManager` + `OptionAvailabilityEvaluator`).
   - Normalized Cassidy Salute state aliases (`Salute01`/`Salute02`).
   - Restored vanilla Addressables references wiped to `null` by `SODefines` JSON overrides: `Decoration.backgroundPrefab`, `CharacterState.backgroundPrefab`, `CharacterDefinition.targetSpinePrefab` & `initialCharacterStates`, `CGDefinition.targetSpinePrefab`, `CutSceneDefinition.Prefab`, `Hardware`/`HardwarePart` prefabs, `Song.image`/`Song.album`, and `Goods.targetObject`/`Goods.icon` (fixing shop album cover + album unlock + retroactive save reconciliation).
   - Reconciled mutually exclusive `Decoration` special effects across equip/unequip/load/UI refresh.

5. **Round 7 — 11-Language Automated Audit & P0+P1 Full Cleanup (`YarnLineOverrides.cs`, `YarnLineOverrides.Generated.cs`, `I2CleanupOverrides.cs`, `LocalizedText.cs`, `SaveLoadStabilityFix.cs`)**
   - **P0 Functional & Script Fixes**:
     - Passed `sourceLineID` (`__0`) from `BuiltinLocalisedLineProvider.GetLocalizedString` into `LocalizedText.YarnLineWithId` so corrupted/hallucinated CSV lines are fixed deterministically by `(lang, lineId)`.
     - Repaired all 94 broken `Speaker:` prefixes (`zh-TW` `Mas.turbator:`, `en`/`de`/`es-US` 27 `(NEEDS UPDATE)` prefixes, `ru`/`fr`/`bg` translated prefixes, 39 hallucinated `bg` `Masturbator_2_SheAsk` lines) plus 313 French `Speaker :` space-before-colon prefixes -> **0** speaker-prefix mismatches across all 11 languages.
     - Fixed `[state var="Funny" /]` -> `[state value="Funny" /]` globally (all 11 languages, `Soldier_1_WeAsk.yarn:190`).
     - Expanded `ResolveCharacterStateAlias` for `Surprise`/`Suprise` -> `Suprised`, `Greta_Anger_1`/`2` -> `Greta_Angry_1`/`2`, `Vomit_1..6` -> `Greta_Vomit_1..3`, `Tired` -> `Sad`.
     - Hooked `CGDefinitionRegistry.Get` & `TryGet` with `ResolveCGTechNameAlias` (`Protest` -> `CG_Protest`) so `<<RemoveCG Protest>>` (`News_P1.yarn:94`) cleanly unloads `CG_Protest`.
   - **P1 Full Localization Cleanup**:
     - Added `I2CleanupOverrides.cs` stripping 151 `de` `"中文 -> German"` Danmaku leaks and translating all remaining Hanzi leaks in `ko` (53), `bg` (51, incl. Day 1 Welcome Email & Review UI), `pt-BR` (7, incl. `Audience_Nerd_Name` leaked AI note), `es-US` (6), `fr` (4), `ru` (4) -> **0** residual `I2_ZH` across all 11 languages.
     - Added 1,004 validated per-line Yarn overrides in `YarnLineOverrides.Generated.cs` (`ko` 585, `fr` 162, `es-US` 106, `bg` 70, `pt-BR` 52, `de` 23, `en` 5, `ru` 1), preserving exact speaker prefixes, `{0}` placeholders, and Yarn markup tags while leaving intentional meta-jokes (`锟斤拷`, `咱/汝/尔`, Japanese furigana) intact.

## Verification

- Build & sync: `powershell -NoProfile -ExecutionPolicy Bypass -File "D:\L1nkO_Mod_Dev\tools\build_and_sync.ps1"` -> Exit `0`, deployed `L1nkO.PersonaRenamer.dll` (`434,176` bytes).
- Automated regression suite (`VerifyPlugin.cs`): `VERIFY SUMMARY: PASS=933, FAIL=0`.
- Full 11-language runtime pipeline verification (`FullRuntimePipelineVerify.exe`, 270,000+ strings): `P0 Alias Checks: PASS`, `Y_SPK=0`, `Y_SVAR=0`, `Y_UPD=0`, `I2_ZH=0`, `I2_KO=0`, `I2_DQ=0`, `MM=OK`, `EX=0` across all 11 languages.
- Deployed DLL Harmony target signature check (`InfantGod.dll`, `YarnSpinner.Unity.dll`): all hook targets (`CGDefinitionRegistry.Get/TryGet`, `BuiltinLocalisedLineProvider.GetLocalizedString(String)`) verified `True`.


## Round 8 (2026-12-20): 11-Language FGUI Localization + Yuzusoft-Style Story Tree (Flowchart)

- **11-Language FGUI Static UI & Overflow Fixes**:
  - Added `src/Plugin/FguiLocalizationOverrides.cs` covering all 10 non-zh-CN languages (`zh-TW`, `en`, `ja`, `ko`, `ru`, `de`, `fr`, `es-US`, `pt-BR`, `bg`) for remaining untranslated FairyGUI resources: Day 2 Election Email banner (`0jrajasl937pg`), Version Demo notice (`awwv4e3pwyo60`), Game End / Layoff / Hacker / Demo End panels (`b4ubvdvuj2oxhq`, `b4ubvdvuqr824j`), Epilogue (`b4ubvdvujyrn8d`), MindMap / Protocol Synthesis & Fragment panels (`h1qoan9romv66*`, `h1qoan9rmmcwt`), Buff effect default (`halgk11ummcwb`), Save header (`tvri3lej8buz2i`), Color Theme name (`tvri3lejf43g2l`/`2n`), Settings tooltips (`tvri3lejfh6u1l` `n53`/`n55`), Mod Manager UI (`tvri3lejpi3y20`/`21`/`r5812p`), and Error dialog header (`ylh3z341kfeq5`).
  - Fixed `LocalizedText.Label` so `zh-TW` receives Traditional Chinese Save UI strings.
  - Extended `LocalizationAndLayoutFixer` with `AutoSizeType.Shrink` overflow protection for Game End, MindMap filter/synthesis, Save/Load dialogs, and Start Menu items.
- **Yuzusoft-Style 3-Pane Story Tree (Flowchart)**:
  - Added `tools/generate_story_graph.py` to parse all 211 `.yarn` files into `mods/L1nkO MoD/Data/story_graph.json` (`1,231` nodes across `8` routes, `262` choice nodes, `1,445` choices with `#line:` IDs & skill-check tags, `1,187` edges, `0` broken edges, precomputed layered DAG layout).
  - Added `src/Plugin/StoryTreeModels.cs` (graph loader/indices + full 11-language UI dictionary).
  - Added `src/Plugin/StoryTreeRuntime.cs` (Harmony postfix on `AistaltVariableStorage.MarkNodeAsVisitedOnEntry`/`MarkNodeAsVisited`, live save sync + cross-session `visited.json`, automatic throttled `RewindService.SaveSnapshot` into isolated `StoryTree/Snapshots/` directory, `RewindService.LoadRoutine` full-state Scene Jump + opt-in Debug Force Jump, live 11-language Yarn line & `CharacterDefinitionRegistry` portrait resolution).
  - Added `src/Plugin/StoryTreeWindow.cs` (full-screen retro pixel OS 3-pane FairyGUI Flowchart: Left detail card with portrait/excerpt/clickable branch choices/Scene Jump CTA, Center interactive pan/zoom directed branch graph + sub-group pill bar + vertical nav track + Overview route grid, Right route tabs + interactive Mini-Map + Return button; default `???` spoiler mask + toggles).
  - Added `src/Plugin/StartMenuInjector.cs` (injects native-styled localized `剧情树 / Flowchart` button with 16x16 pixel tree icon into bottom-left `Start` popup `m_TaskBar_Menu.m_Menu_List` + `F8`/`Esc` hotkey runner).
- **Verification**:
  - `build_and_sync.ps1`: exit `0`, synced `L1nkO.PersonaRenamer.dll` (`545,280` bytes) + `Data/story_graph.json` (`702.5 KB`).
  - `run_verify.ps1`: `PASS=933, FAIL=0`.
  - `VerifyFgui.exe`: `0` visible untranslated Chinese UI strings across all 10 non-zh-CN languages.
  - `FullRuntimePipelineVerify.exe`: 11 languages, 270,000+ strings, `0` exceptions.
  - Deployed JSON & DLL Hook verification: `nodes=1231, broken_edges=0`, `PASS=13, FAIL=0`.
  - Live in-game smoke test (user screenshots): Overview tab (`164 / 1231 (13%)` live save sync, all 8 route progress cards, sidebar tabs) and Election → Greta (`12/161`) interactive flowchart + minimap viewport box verified working with zero crash.
- **Follow-up Polish Candidates (Round 9, deferred per user request to commit first)**:
  - Preserve sprite aspect ratio in `_detailPortraitImg` (avoid horizontal stretching on square/tall portraits & icon fallbacks).
  - Hide or separate `*.VariableDeclare` / `ForShot` / `Logic` / `Function` utility nodes from character sub-group tabs so story routes stay narrative-focused.
  - Display human-readable localized scene titles / first-line excerpts on node pills instead of raw Yarn IDs, and refine edge routing for dense character subgraphs (e.g. Greta 161 nodes).
