# Lessons Learned (Self-Improvement Loop)

> Capture correction-derived prevention rules here.
> Promote repeated patterns into durable project rules during spa day.

## Template
- Date:
- Triggered by correction:
- Mistake pattern:
- Prevention rule:
- Where to apply next time:

## Lessons

- Date: 2026-12-19
- Triggered by correction: `SODefines` JSON overrides caused black backgrounds (`Decoration`/`CharacterState`), missing Alva/Ruka Spine/CG portraits, missing shop album icons, and album purchases not unlocking tracks.
- Mistake pattern: Assuming `SODefines` only alters text/numbers when Unity JSON deserialization actually overwrites serialized `UnityEngine.Object` asset fields (`targetSpinePrefab`, `backgroundPrefab`, `targetObject`, `icon`, `image`) with `null`.
- Prevention rule: Audit every `Define/*` Addressables registry overridden by `SODefines` and restore missing non-null vanilla asset references via `SaveLoadStabilityFix`, plus reconcile existing save states on load.
- Where to apply next time: Any new `Define/*` mod override or content expansion (e.g., Day8 content).

- Date: 2026-12-19
- Triggered by correction: `Quest_Item` (`remzh9nwqc8o4`) highlight bar drifted over adjacent rows and covered title text after switching `title` to `AutoSizeType.Shrink`.
- Mistake pattern: Modifying a FairyGUI child's `autoSize`/`height` without checking parent/sibling `relations` (`middle-middle`, `rotation=180`) and `displayList` draw order.
- Prevention rule: Inspect the `.fui` binary/XML `relations`, `pivot`, `rotation`, and child order before resizing FairyGUI list items; lock row geometry and enforce z-order explicitly.
- Where to apply next time: Any FairyGUI layout fix (`LocalizationAndLayoutFixer.cs`).

- Date: 2026-12-19
- Triggered by correction: `AISTALT.exe` MindMap right-hand header (`h1qoan9rmmcwt-n10_hcrf`, e.g., `this // EMPATHY`) kept raw English uppercase suffix across all non-English languages.
- Mistake pattern: Only replacing the left-hand custom persona prefix before ` // ` and preserving the vanilla English suffix verbatim.
- Prevention rule: Localize the right-hand initial persona tag per language via `GetMindMapInitialPersonaTag(slot)` while keeping it independent of custom persona names, and run `ReplaceUiPersonaLabel` even when no custom name is configured.
- Where to apply next time: Any bilingual/technical `A // B` FairyGUI header template.

- Date: 2026-12-20
- Triggered by correction: Automated 11-language audit uncovered 39 `bg` `Masturbator_2_SheAsk` rows repeating the exact same hallucinated string, 313 `fr` `Speaker :` space-before-colon prefixes, `[state var="Funny" /]` syntax typo, and `<<RemoveCG Protest>>` silent return.
- Mistake pattern: Matching Yarn overrides purely by localized text (impossible when multiple `lineId`s share a looped hallucinated string) and running early `zh-CN`/`zh-TW` returns before universal syntax/speaker normalization.
- Prevention rule: Hook `BuiltinLocalisedLineProvider.GetLocalizedString(string sourceLineID)` with `__0` (`lineId`) for deterministic O(1) overrides, run universal syntax/speaker normalization (`[state var=`, `(NEEDS UPDATE)`, `Speaker :`, `Mas.turbator:`) before any language early-return, and always verify against all 11 languages with automated `Y_SPK=0 / Y_SVAR=0 / Y_UPD=0 / I2_ZH=0` checks.
- Where to apply next time: Any Yarn/I2 localization patch or new language/content drop.


## 2026-12-20 (Round 8): FGUI Localization & Story Tree
- **Check `InfantGod.dll` built-in systems before building custom state restoration**: `InfantGod.Core.RewindSystem.RewindService` already provides public `SaveSnapshot(name, dir)` and `LoadRoutine(name, dir, ...)` restoring Yarn VM, variables, visited nodes, speakers, backgrounds, and windows — reusing it eliminates fragile VM hacking.
- **Avoid compile-time binding to internal generated FairyGUI classes (`OS.UI_*`)**: Use `GComponent` + `AccessTools.Field` / `GetChild` fallback so the mod compiles cleanly across builds without internal-access errors.
- **FairyGUI pure-code clipping**: Use `comp.container.clipRect = new Rect(0, 0, w, h)` instead of non-public `SetupOverflow` / `overflow` setter for reliable runtime-constructed scrollable panes.
