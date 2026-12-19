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
