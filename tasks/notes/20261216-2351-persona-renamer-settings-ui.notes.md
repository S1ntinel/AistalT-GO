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

## Verification

- Build & sync: `powershell -NoProfile -ExecutionPolicy Bypass -File "D:\L1nkO_Mod_Dev\tools\build_and_sync.ps1"` -> Exit `0`, deployed `L1nkO.PersonaRenamer.dll` (`180,736` bytes).
- Automated regression suite (`VerifyPlugin.cs`): `VERIFY SUMMARY: PASS=933, FAIL=0`.
- In-game manual verification: All Round 1–5 issues confirmed resolved by user; Round 6 MindMap header tag and `line:0e22b70` localization verified via unit assertions across all 11 languages.
