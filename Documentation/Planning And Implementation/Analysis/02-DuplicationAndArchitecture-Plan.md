# CoreGameEngine — Duplication and Architectural Issues Plan

## Overview

Deep analysis of `RandomDungeonFighter.CoreGameEngine` identified 14 distinct duplication or architectural smell categories. This plan documents each issue with root-cause analysis, recommended action, and a phased task list.

**Important**: Complete Plan 1 (Folder Restructure) before executing Tier 3 items here, as namespace renames in flight will affect the same files.

---

## Execution Tiers

Issues are grouped into three tiers by risk, scope, and dependency:

| Tier | Description | Prerequisites |
|---|---|---|
| **Tier 1** | No-risk cleanup — empty files, typo fixes, doc moves | None |
| **Tier 2** | Safe structural fixes — dead code, wrong-placement moves, small consolidations | Tier 1 complete |
| **Tier 3** | Architectural refactors — static global state, duplicate combat systems | Plan 1 complete + sub-plans written |

---

## Tier 1 — No-Risk Cleanup

---

### Issue 1 — Empty Stub Files

**Severity**: Low — visual noise only

Five files are completely empty and serve no purpose. Two were stubs that were superseded by real implementations elsewhere; one is a C# project template leftover; one implies intent for a base class that was never written.

| File | Notes |
|---|---|
| `Class1.cs` (root) | Default C# template file, never used |
| `WorldObjects/WorldObjectBase.cs` | Implied base class for `GameEntity`/`WorldEntity` hierarchy, never implemented |
| `Spatial/RockContentProvider.cs` | Empty stub — real implementation is `Providers/RockContentProvider.cs` |
| `Spatial/SpaceContentProvider.cs` | Empty stub — real implementation is `Providers/SpaceContentProvider.cs` |
| `Dungeon/DungeonContentProvider.cs` | Empty stub — real implementation is `Providers/DungeonContentProvider.cs` |

**Open question**: Was `WorldObjectBase.cs` intended as a future base class between `GameEntity` and `WorldEntity`? If so, document the design intent before deleting. Check git history.

| # | Task | Done |
|---|---|---|
| 1.1 | Review git history of `WorldObjectBase.cs` to confirm no design intent | ☐ |
| 1.2 | Delete all 5 empty files | ☐ |

*Also tracked in Plan 1 Phase 1.*

---

### Issue 2 — `Documentation/` and `Documents/` Inside the C# Source Tree

**Severity**: Medium — pollutes IDE navigation, clutters search results, confusion about canonical doc location

`Documentation/` contains 25+ `.md` and `.json` files covering Crafting, Creatures, Dungeon, Items, Materials, Objectives, and Universe design notes. `Documents/` contains `DoorSystem.md`. Neither is a C# source file.

These documentation artefacts are inside the CoreGameEngine project folder, which means they appear in solution navigation, grep results, and IDE symbol searches. The canonical location for project documentation is `RandomDungeonFighter.Specification/`.

| # | Task | Done |
|---|---|---|
| 2.1 | Move `Documentation/` → `RandomDungeonFighter.Specification/CoreGameEngine/Documentation/` | ☐ |
| 2.2 | Move `Documents/DoorSystem.md` → `RandomDungeonFighter.Specification/CoreGameEngine/Doors/DoorSystem.md` | ☐ |
| 2.3 | Move `Items/README.txt` → `RandomDungeonFighter.Specification/CoreGameEngine/Items/README.txt` | ☐ |
| 2.4 | Confirm these files are not listed as explicit `<Content>` or `<None>` includes in the `.csproj` that would break the build | ☐ |

*Also tracked in Plan 1 Phase 1.*

---

### Issue 3 — Two Lifecycle Enums With Confusingly Similar Names

**Severity**: Medium — naming collision risk, wrong type easily substituted

**Location A**: `Items/LifecycleState.cs`
```csharp
namespace RandomDungeonFighter.CoreGameEngine.Items;

enum LifecycleState { Active, Damaged, Destroyed }
```
Purpose: **Physical runtime condition** of an item or placed object in the world.

**Location B**: `Items/Common/Enums.cs` — enum `ItemLifecycleState`
```csharp
enum ItemLifecycleState { Draft, Finalized, Invalid, Broken }
```
Purpose: **Construction workflow state** — describes where an item is in the assembly pipeline before it is finalised.

The file-level docstring on `LifecycleState` explicitly notes it is distinct from `ItemLifecycleState`, which confirms this is a known naming risk. Both enums are legitimately different; the problem is `LifecycleState` (no prefix) is too generic and easily confused with `ItemLifecycleState`.

**Action**: Rename `LifecycleState` → `ItemConditionState` to make the distinction unmistakable. Confirm name before renaming — if this value appears in any serialised JSON by name, a rename will break existing save data.

| # | Task | Done |
|---|---|---|
| 3.1 | Grep solution for any serialisation of `LifecycleState` as a string (JSON, DTO mappings) — if found, evaluate migration strategy | ☐ |
| 3.2 | Confirm rename: `LifecycleState` → `ItemConditionState` (align with team) | ☐ |
| 3.3 | Move and rename: add `ItemConditionState` to `Items/Common/Enums.cs` | ☐ |
| 3.4 | Delete `Items/LifecycleState.cs` | ☐ |
| 3.5 | Grep and update all callers across solution | ☐ |

---

### Issue 4 — `ComponentRenderMode` Render Enum in the `Input` Namespace

**Severity**: Medium — wrong domain grouping

`Input/ComponentRenderMode.cs` defines:
```csharp
enum ComponentRenderMode { FullGraphics, Debug, Invisible }
```

This is a three-state **rendering toggle**, not an input type. It is consumed by `GraphicsEngine.Rendering.ComponentRenderState` and used throughout GraphicsEngine renderers and scene logic. It has no relationship to input handling.

There is no MonoGame dependency in this file so it can legitimately stay in Core. The issue is purely namespace placement.

**Recommended target**: `Physical/Components/ComponentRenderMode.cs` alongside existing component types (`BodyPartComponent`, `ItemPartComponent`, etc.).

| # | Task | Done |
|---|---|---|
| 4.1 | Move `Input/ComponentRenderMode.cs` → `Physical/Components/ComponentRenderMode.cs` | ☐ |
| 4.2 | Update namespace: `...CoreGameEngine.Input` → `...CoreGameEngine.Physical.Components` | ☐ |
| 4.3 | Update all callers across solution | ☐ |

*Also tracked in Plan 1 Phase 9.*

---

### Issue 5 — `MaterialColorLookup` Rendering Utility in `Spatial` Namespace

**Severity**: Low — conceptual mismatch, low harm

`Spatial/MaterialColorLookup.cs` converts a `DefinitionId` to a packed ARGB tile colour. It is used by GraphicsEngine tile renderers for visual display. It uses only `IDefinitionStore` and `MaterialDef` (both in Core) and has no MonoGame dependency.

Placing it in `Spatial/` implies it is a spatial data type, which it is not. It is a rendering-support lookup table.

**Short-term action**: Move to `World/Generation/` when `Spatial/` is absorbed in Plan 1 Phase 5 (minimal change, no namespace churn beyond what Phase 5 already requires).

**Long-term question**: Should this move entirely to `GraphicsEngine`? Since it has no Core domain logic and is only used for rendering, a future GraphicsEngine cleanup pass should evaluate this.

| # | Task | Done |
|---|---|---|
| 5.1 | Move to `World/Generation/` as part of Plan 1 Phase 5 | ☐ |
| 5.2 | Document in `GraphicsEngine` planning: `MaterialColorLookup` is a candidate for moving out of Core | ☐ |

---

## Tier 2 — Safe Structural Fixes

---

### Issue 6 — `DetachmentExtractionService` Duplicated Across Two Namespaces

**Severity**: High — same class name, two implementations, one is dead code

**Location A — STUB**: `Items/Combat/DetachmentExtractionService.cs`
- Namespace: `RandomDungeonFighter.CoreGameEngine.Items.Combat`
- Contains local record `ExtractComponentResult`
- Implementation body is a stub: returns `(weapon, null)` unconditionally
- Comment in code says "replace with actual logic"

**Location B — REAL**: `Items/Crafting/DetachmentExtractionService.cs`
- Namespace: `RandomDungeonFighter.CoreGameEngine.Items.Crafting`
- Contains local record `DetachExtractResult` (richer, different signature)
- Full working implementation

**Current coupling**: `Items/Combat/DetachmentExtractionFacade.cs` wraps the **Crafting** version (imports from `Items.Crafting`), not the Combat stub. The Combat stub is currently dead code.

Additionally, there are two different result records (`ExtractComponentResult` vs `DetachExtractResult`) for conceptually the same operation. Only one should exist.

| # | Task | Done |
|---|---|---|
| 6.1 | Grep entire solution for direct references to `Items.Combat.DetachmentExtractionService` | ☐ |
| 6.2 | Confirm the Combat stub is unreferenced by any live code path | ☐ |
| 6.3 | Delete `Items/Combat/DetachmentExtractionService.cs` (stub) | ☐ |
| 6.4 | Determine canonical result record: `ExtractComponentResult` vs `DetachExtractResult` | ☐ |
| 6.5 | Consolidate to one result type, update all callers of whichever was not chosen | ☐ |

---

### Issue 7 — `SaveGameSerializer` in `Gameplay/` Instead of a Persistence Layer

**Severity**: Medium — wrong layer placement

`Gameplay/SaveGameSerializer.cs` is a large static class that serialises/deserialises the live `GameSession` to/from `SaveGameDocument`. It imports:
- `Items.Persistence.Dto`
- `Creatures.Persistance.Dto` (see also Issue typo in Plan 1)
- `Items.Persistence.Mapping`
- `Physical.Equipment`
- Multiple DTO and mapping namespaces

This is a **persistence orchestrator**, not a gameplay concern. It should not be in `Gameplay/`.

**Action**: Move to `Gameplay/Persistence/SaveGameSerializer.cs` (Plan 1 Phase 7.3). Mark for longer-term evaluation of whether a top-level `Persistence/` namespace should eventually replace `Gameplay/Persistence/`.

| # | Task | Done |
|---|---|---|
| 7.1 | Move `SaveGameSerializer.cs` → `Gameplay/Persistence/` (covered in Plan 1 Phase 7.3) | ☐ |
| 7.2 | Evaluate post-restructure: should `GameSaveService`, `SaveGameSerializer`, and `SessionConfigSerializer` form a top-level `Persistence/` namespace? Document decision. | ☐ |

---

### Issue 8 — `CombatSwingOrchestrator` Misnamed (Mining, Not Creature Combat)

**Severity**: Low-Medium — confusing name in an already ambiguous `Services/` folder

`Services/CombatSwingOrchestrator.cs` and its three companions (`CombatSwingModels`, `CombatTuning`, `ICombatSwingOrchestrator`) describe the **weapon swing pipeline for voxel/rock mining** — digging into the world. They are named "combat" but this is misleading: they handle the player striking the environment, not creatures.

The name `CombatSwing` makes them look like part of the creature-vs-creature combat system when they are actually part of the mining interaction loop.

| # | Task | Done |
|---|---|---|
| 8.1 | Move all four files to `Services/Mining/` (covered in Plan 1 Phase 6.2) | ☐ |
| 8.2 | Evaluate rename: `CombatSwingOrchestrator` → `MiningSwingOrchestrator`, `ICombatSwingOrchestrator` → `IMiningSwingOrchestrator`, `CombatSwingModels` → `MiningSwingModels`, `CombatTuning` → `MiningTuning` | ☐ |
| 8.3 | If rename confirmed: update all callers across solution | ☐ |

**Note**: The rename decision should be made before the move, so both happen in one pass.

---

### Issue 9 — `Arena/CombatLogger` is a Diagnostic Tool, Not Arena Domain Logic

**Severity**: Low

`Arena/CombatLogger.cs` and `Arena/CombatLogEntry.cs` are diagnostic tools for recording and replaying combat events. They are not arena-specific — they could log any combat interaction.

Placing them in `Arena/` implies they are arena-mode business logic, but they are purely diagnostic/debugging utilities.

| # | Task | Done |
|---|---|---|
| 9.1 | Move `Arena/CombatLogger.cs` → `Debugging/CombatLogger.cs` | ☐ |
| 9.2 | Move `Arena/CombatLogEntry.cs` → `Debugging/CombatLogEntry.cs` | ☐ |
| 9.3 | Update namespace: `...CoreGameEngine.Arena` → `...CoreGameEngine.Debugging` | ☐ |
| 9.4 | Update all callers across solution | ☐ |

---

### Issue 10 — `Items/` Sub-Namespace Over-Fragmentation

**Severity**: Medium — 19 sub-folders, two with 1–2 files each

`Items/` contains 19 sub-namespaces. Two of those sub-namespaces are extremely thin and add navigation overhead without providing meaningful grouping:

| Sub-Namespace | Files | Current Purpose |
|---|---|---|
| `Items/Events/` | 2 files: `EventTypes.cs`, `GameEvent.cs` | Generic item event types |
| `Items/Multiplayer/` | 1 file: `IMultiplayerIntegrityService.cs` | Multiplayer validation interface |

Both can be absorbed into existing sub-namespaces without loss of clarity.

| # | Task | Done |
|---|---|---|
| 10.1 | Move `Items/Events/EventTypes.cs` and `GameEvent.cs` → `Items/Common/` | ☐ |
| 10.2 | Move `Items/Multiplayer/IMultiplayerIntegrityService.cs` → `Items/Validation/` | ☐ |
| 10.3 | Update namespace declarations in moved files | ☐ |
| 10.4 | Update all callers | ☐ |
| 10.5 | Delete now-empty `Items/Events/` and `Items/Multiplayer/` folders | ☐ |

---

### Issue 11 — `Networking/` is a Thin Stub (2 files, Minimal Implementation)

**Severity**: Low — documents current state

`Networking/MultiplayerManager.cs` and `Networking/MultiplayerModels.cs` form a very thin multiplayer stub. The multiplayer feature is in early/deferred state.

No structural change needed. The folder separation is correct in principle. The issue is that these files may mislead future developers into thinking multiplayer is functional.

| # | Task | Done |
|---|---|---|
| 11.1 | Add `[Stub — multiplayer not yet implemented]` summary documentation to `MultiplayerManager.cs` | ☐ |
| 11.2 | Add equivalent summary to `MultiplayerModels.cs` | ☐ |

---

### Issue 12 — `Sound/` Architecture is Correct — Documented as Intentional

**Severity**: None — confirmed correct

`Sound/GameSoundId.cs` and `Sound/ISoundService.cs` correctly follow the three-project architecture:
- Core defines the interface (`ISoundService`) and the sound identifier enum (`GameSoundId`)
- GraphicsEngine provides the implementation (`SoundService`)

No action needed. Documented here to explicitly confirm this pattern is correct and intentional.

---

## Tier 3 — Architectural Refactors (Require Dedicated Sub-Plans)

---

### Issue 13 — `GameSessionStore.Current` is Static Mutable Global State

**Severity**: High — hidden coupling, untestable, single-instance constraint, threading risk

**Location**: `Gameplay/GameSessionStore.cs`

```csharp
public static GameSession? Current { get; set; }
```

This static property is:
- **Written** by `StartOnCelestialBody(...)`, arena builders, and save load — no separate `StartNew*` store methods
- **Read** by at least: `DungeonGameScene`, `DungeonMeleeCombatController`, `GameSessionController`, `MonsterService` constructor, `ArenaSessionBuilder`, `GameFlowController`, `CharacterService`

**Problems**:
1. Cannot run two game sessions concurrently (tests interfere with each other if they set this)
2. Callers do not declare their dependency — hidden coupling
3. Old session is silently overwritten with no lifecycle notification
4. Incompatible with dependency injection
5. Impedes unit testing — tests must set/reset a global to test anything that reads the current session

**Recommended solution**: Introduce `IGameSessionProvider` interface; inject it everywhere `GameSessionStore.Current` is read; convert `GameSessionStore` to an injectable service; remove the static property.

**This is a significant refactor** — it touches GraphicsEngine scene construction, the DI wiring, and multiple services. It requires its own sub-plan.

| # | Task | Done |
|---|---|---|
| 13.1 | Grep entire solution for all reads of `GameSessionStore.Current` — list every caller | ☐ |
| 13.2 | Grep for all writes to `GameSessionStore.Current` — list every setter | ☐ |
| 13.3 | Create dedicated sub-plan: `GameSessionStore_StaticState_Refactor_Plan.md` | ☐ |
| 13.4 | Define `IGameSessionProvider` interface with `GameSession? Current { get; }` | ☐ |
| 13.5 | Create `GameSessionProvider` class implementing `IGameSessionProvider` | ☐ |
| 13.6 | Replace each direct `GameSessionStore.Current` read with injected `IGameSessionProvider.Current` | ☐ |
| 13.7 | Convert `StartNew*` factory methods to return the session value (not set the static) | ☐ |
| 13.8 | Update DI wiring in GraphicsEngine (`Bootstrap.cs` / DI registration) | ☐ |
| 13.9 | Deprecate then remove `GameSessionStore.Current` static property | ☐ |

**Prerequisite**: Plan 1 Phase 7 (Gameplay reorganisation) should complete first so the file is in its final home before major refactoring begins.

---

### Issue 14 — `Items/Simulation/CombatResolutionService` is Combat Logic Inside the Items Namespace

**Severity**: Medium-High — domain boundary violation, parallel combat system risk

**Location**: `Items/Simulation/CombatResolutionService.cs`
Namespace: `RandomDungeonFighter.CoreGameEngine.Items.Simulation`

This class contains a **12-step combat resolution pipeline** (`ICombatResolutionService`). The actual `CombatService.cs` lives in `Combat/` namespace. Having a second combat resolution service inside `Items/Simulation/` makes it appear there are two parallel and potentially competing combat systems.

**Background**: `CombatResolutionService` was originally the item-simulation combat path, handling weapon physics, structural stress, and effects chains. It was placed in `Items.Simulation` when item simulation was a separate concern. However, it now also handles creature-vs-creature hit processing when called via `ItemSystemFacade`.

**Possible states**:
1. `CombatResolutionService` and `CombatService` handle genuinely different call paths (item simulation vs creature orchestration) — in this case they should coexist but be clearly named and placed
2. One is now redundant — consolidate into one canonical service

**This requires usage mapping before any code changes.**

| # | Task | Done |
|---|---|---|
| 14.1 | Map all callers of `CombatResolutionService` vs `CombatService` — document what each resolves | ☐ |
| 14.2 | Determine whether they serve different attack types or are functionally overlapping | ☐ |
| 14.3 | If overlapping: create `CombatSystem_Consolidation_Plan.md` as a dedicated sub-plan | ☐ |
| 14.4 | If genuinely distinct: move `CombatResolutionService` to `Combat/ItemCombat/CombatResolutionService.cs` | ☐ |
| 14.5 | Rename `Items.Simulation.ICombatResolutionService` to reflect true purpose (e.g. `IItemCombatResolutionService`) if it stays in Core | ☐ |
| 14.6 | Update namespace and all callers | ☐ |

**Prerequisite**: Plan 1 Phase 5 (World merge) and Phase 8 (Items cleanup) should complete first. Create dedicated sub-plan before starting.

---

## Verification Checkpoints

### After Tier 1

- [ ] `dotnet build` passes solution-wide
- [ ] No empty `.cs` files remain in the project
- [ ] No `Documentation/`, `Documents/` remain in the C# source tree
- [ ] `LifecycleState` is renamed to `ItemConditionState` and old name does not appear anywhere

### After Tier 2

- [ ] `dotnet build` passes solution-wide
- [ ] `dotnet test` passes all test projects — no regressions
- [ ] No `Items.Combat.DetachmentExtractionService` reference remains anywhere
- [ ] `Items/Events/` and `Items/Multiplayer/` folders do not exist
- [ ] `Arena/CombatLogger.cs` and `Arena/CombatLogEntry.cs` do not exist in `Arena/`
- [ ] `ComponentRenderMode` does not exist in the `Input` namespace

### After Tier 3

- [ ] `GameSessionStore.Current` static property does not exist
- [ ] All session reads use `IGameSessionProvider` injection
- [ ] `Items.Simulation.CombatResolutionService` either no longer exists or has been moved to `Combat/` with clear naming
- [ ] All combat callers use one canonical combat resolution entry point (or two clearly distinct ones with distinct names)
- [ ] No `dotnet test` regressions

---

## Dependency Map

```
Plan 1 Phase 1  ──► Issue 1, 2 (Tier 1)
Plan 1 Phase 9  ──► Issue 4 (Tier 1)
Plan 1 Phase 5  ──► Issue 5 (Tier 1)
Plan 1 Phase 7  ──► Issue 7 (Tier 2), Issue 13 prerequisite
Plan 1 Phase 6  ──► Issue 8 (Tier 2)
Plan 1 Phase 5+8──► Issue 14 prerequisite

Issue 3         ──► blocks Item LifecycleState move in Plan 1 Phase 8
Issue 6         ──► independent (can run after Plan 1 Phase 1)
Issue 13        ──► requires own sub-plan; run after Plan 1 is complete
Issue 14        ──► requires own sub-plan; run after Plan 1 is complete
```

---

## Sub-Plans Required Before Tier 3 Execution

The following dedicated planning documents must be written and reviewed before Tier 3 work begins:

| Sub-Plan | Trigger Condition |
|---|---|
| `GameSessionStore_StaticState_Refactor_Plan.md` | Before Issue 13 starts |
| `CombatSystem_Consolidation_Plan.md` | After Issue 14 usage mapping confirms overlap (step 14.2) |
