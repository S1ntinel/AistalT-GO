# Plan: PersonaRenamer MainMenu and OS Settings UI Injection

> **Status**: Done
> **Created**: 20261216-2351
> **Completed**: 2026-12-20 00:08
> **Slug**: persona-renamer-settings-ui
> **Planning Source**: codex-plan-or-waza-think
> **Orchestration Kind**: host-plan
> **Source Ref**: (none)
> **Spec**: `docs/spec.md`
> **Research**: See `docs/researches/`
> **Task Contract**: `tasks/contracts/20261216-2351-persona-renamer-settings-ui.contract.md`
> **Task Review**: `tasks/reviews/20261216-2351-persona-renamer-settings-ui.review.md`
> **Implementation Notes**: `tasks/notes/20261216-2351-persona-renamer-settings-ui.notes.md`

## Agentic Routing
- Selected route: planning
- Routing reason: Captured from codex-plan-or-waza-think planning output.
- Source ref: (none)
- Due diligence:
  - P1 map: See captured planning output below.
  - P2 trace: See captured planning output below.
  - P3 decision rationale: See captured planning output below.

## Workflow Inventory
Complete this inventory before implementation. If any line is unknown, keep the plan in Draft and fill it before projection.

- Active plan: `plans/plan-20261216-2351-persona-renamer-settings-ui.md`
- Sprint contract: `tasks/contracts/20261216-2351-persona-renamer-settings-ui.contract.md`
- Sprint review: `tasks/reviews/20261216-2351-persona-renamer-settings-ui.review.md`
- Implementation notes: `tasks/notes/20261216-2351-persona-renamer-settings-ui.notes.md`
- Deferred-goal ledger: `tasks/todos.md`
- Current checks: `.ai/harness/checks/latest.json`
- Run snapshots: `.ai/harness/runs/`
- Scope authority: `tasks/contracts/20261216-2351-persona-renamer-settings-ui.contract.md` `allowed_paths`
- Concurrency rule: `.ai/harness/active-plan` selects the active plan for this worktree when present; `.ai/harness/active-worktree` records the owning worktree; `.claude/.active-plan` is a legacy fallback during transition. If another worktree already owns active work, open or switch to the matching worktree instead of serializing unrelated plans.
- Execution isolation: approved contract-level work projects through `scripts/plan-to-todo.sh --plan plans/plan-20261216-2351-persona-renamer-settings-ui.md` and may start `scripts/contract-worktree.sh start --plan plans/plan-20261216-2351-persona-renamer-settings-ui.md`.

## Approach
### Strategy
Use the captured planning output below as the execution source of truth.

### Trade-offs
| Option | Pros | Cons | Decision |
|--------|------|------|----------|
| Captured plan | Preserves the approved Codex Plan or Waza think decision | Requires the captured text to be concrete enough to execute | Use |

## Detailed Design
### File Changes
| File | Action | Description |
|------|--------|-------------|
| See captured planning output | Follow | Implement only the approved scope named below |

### Code Snippets
See captured planning output.

### Data Flow
See captured planning output.

## Risk Assessment
| Risk | Likelihood | Impact | Mitigation |
|------|------------|--------|------------|
| Captured plan lacks enough detail | Medium | Execution may need clarification | Stop before implementation if the captured output contradicts repo rules or lacks concrete file targets |

## Task Contracts
- Contract file: `tasks/contracts/20261216-2351-persona-renamer-settings-ui.contract.md`
- Review file: `tasks/reviews/20261216-2351-persona-renamer-settings-ui.review.md`
- Implementation notes file: `tasks/notes/20261216-2351-persona-renamer-settings-ui.notes.md`
- Template: `.claude/templates/contract.template.md`
- Verification command: `bash scripts/verify-contract.sh --contract tasks/contracts/20261216-2351-persona-renamer-settings-ui.contract.md --strict`
- Active plan rule: this captured plan is written to `.ai/harness/active-plan`, the owning worktree is written to `.ai/harness/active-worktree`, and the plan is mirrored to `.claude/.active-plan` unless --no-active is used. Do not infer active execution from the latest non-archived plan.

## Handoff

- Checks file: `.ai/harness/checks/latest.json`
- Session handoff: `.ai/harness/handoff/current.md`

## Evidence Contract

- **State/progress path**: `plans/plan-20261216-2351-persona-renamer-settings-ui.md` task breakdown, `tasks/todos.md` deferred-goal ledger, `tasks/contracts/20261216-2351-persona-renamer-settings-ui.contract.md`, `tasks/reviews/20261216-2351-persona-renamer-settings-ui.review.md`, and `tasks/notes/20261216-2351-persona-renamer-settings-ui.notes.md`
- **Verification evidence**: `.ai/harness/checks/latest.json`, `.ai/harness/runs/`, and the commands named in the captured planning output
- **Evaluator rubric**: `tasks/reviews/20261216-2351-persona-renamer-settings-ui.review.md` must record a passing Waza /check style recommendation
- **Stop condition**: all task breakdown items are complete, sprint verification passes, and the review recommends pass
- **Rollback surface**: before execution remove `plans/plan-20261216-2351-persona-renamer-settings-ui.md`; after execution revert branch `codex/persona-renamer-settings-ui` or the generated task artifacts

## Captured Planning Output

# PersonaRenamer Settings UI Injection Plan

## Goal
Inject the custom 4-persona rename bar into both MainMenu (`FGUIMainMenuController`) and in-game desktop (`SettingsPanelRuntimeBinder`) settings panels, above `Btn_StreamerOption` and below `Btn_SwitchStreamer`.

## Steps
1. Update `src/Plugin/PersonaRenamerPlugin.cs` to patch `FGUIMainMenuController.SetupModButtonsAndController` alongside `SettingsPanelRuntimeBinder.Bind`, plus inject existing MainMenu controller on hot-load.
2. Update `src/Plugin/SettingsPanelInjector.cs` to attach the injected row to the `Gameplay` `GGroup`, place it below `Panel_ModManager` in z-order, and shift only `Gameplay`-grouped controls at/below `Btn_StreamerOption`.
3. Build and sync with `tools/build_and_sync.ps1` and verify exit code 0 + DLL output.

## Annotations
<!-- [NOTE]: prefixed inline. Claude processes all and revises. -->

## Task Breakdown
- [x] Execute captured plan: PersonaRenamer MainMenu and OS Settings UI Injection
- [x] Multi-display primary monitor alignment (`PrimaryDisplayAligner`) & Day1 persona card / Option D tagline / 11-language support (`StaticUiTextRewriter`, `PersonaNameStore`)
- [x] Protect workstation / non-persona I2 & dialogue prose from accidental replacement
- [x] 11-language localization fixes (DayN overlay, RTMPE/loading/save/settings/quest/songs/French Hangul/Yarn wrong-language lines, English `Godfriend` -> `Doomer`, MindMap right-hand initial persona tag, `line:0e22b70` heartwarming localization)
- [x] Runtime stability & asset restoration (mid-game language switch save/back recovery, 0-selectable-option soft-lock guard, SODefines null prefab/icon/album/CG/CutScene/Hardware recovery, exclusive decoration buff reconciliation, Quest list item layer & seam fix)
- [x] Build, sync to game build, and pass 933/933 automated verification assertions (`FAIL=0`)
- [x] Round 7: 11-language automated audit & P0/P1 full cleanup (`YarnLineOverrides`, `I2CleanupOverrides`, speaker/state/CG alias hooks; `FullRuntimePipelineVerify` 270k+ strings `EX=0`)
- [x] Round 8: 11-language FGUI static UI localization (`FguiLocalizationOverrides`, layout overflow protection) and Start Menu Yuzusoft-style 3-pane Story Tree (`generate_story_graph.py`, `StoryTreeModels`, `StoryTreeRuntime`, `StoryTreeWindow`, `StartMenuInjector`) verified in-game
