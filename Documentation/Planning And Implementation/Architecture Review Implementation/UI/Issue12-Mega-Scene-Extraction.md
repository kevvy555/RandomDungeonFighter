# Issue 12 — Mega-Scene Extraction

**Severity:** Medium  
**Refactor stage:** 3  
**Depends on:** Issue 11 (command pattern), Issue 15 (generation settings)  
**Related:** [DungeonGameScene refactor archive](../../Planning%20And%20Implementation/Analysis/Archive/DungeonGameScene_Refactor_Analysis_Prompt.md)

---

## 1. Deep dive — current architecture

### Large scenes (Graphics)

| Scene | ~Lines | Mixed concerns |
|-------|--------|----------------|
| `ProcessingScene.cs` | 1,950 | Stage1 processing UI + pipeline calls |
| `DungeonGenerationScene.cs` | 1,743 | Gen tuning UI + `GenerationController` + run start |
| `AssemblyCanvasScene.cs` | 1,741 | Part assembly canvas + snap facade |
| `DungeonGameScene` (partials) | 1,769 | Orchestration (acceptable direction) |

### Pattern

Nez `Scene` subclasses implement:

- `OnStart` / content load
- UI table construction
- Button handlers calling Core services directly
- State fields for wizard steps, selection indices

### Core counterparts

- `GameStartPipeline`, `CharacterSelectionController` — good Core flows for some menus
- `GenerationController` — mixed (Issue 15)

---

## 2. Problem analysis

**Why it matters**

- Untestable without Nez + content pipeline.
- Business rules in event handlers diverge from dungeon flows.
- Onboarding cost for new contributors.

**Future failure modes**

- Duplicate validation logic vs `ValidationService`
- Generation scene and runtime gen params drift

---

## 3. Target design

### Flow controllers (Core or Graphics.Services)

| Extracted type | Owns | Scene owns |
|----------------|------|------------|
| `DungeonRunSetupFlow` | Seed, scenario, character id, start pipeline invoke | Layout, buttons |
| `CraftingWorkshopFlow` | Stage transitions, validation calls | Canvas layout |
| `AssemblyCanvasFlow` | Snap operations, part library filters | Drawing controls |

Place **rules** in Core when engine-agnostic; place **Nez-specific** view state in Graphics.

### Scene size target

- Scene files **&lt; 600 lines** after extraction
- Partial classes per screen section if needed

---

## 4. Implementation plan

### Per scene (repeatable template)

1. **Inventory dependencies** — list Core services used.
2. **Extract** `XxxFlow` class with methods: `Initialize`, `OnAction`, `BuildViewModel`.
3. **Scene** calls flow; flow returns DTOs for UI binding.
4. **Tests** on flow without Nez.

### Recommended order

1. `DungeonGenerationScene` + Issue 15 settings DTO
2. `AssemblyCanvasScene`
3. `ProcessingScene`
4. `ForgeScene` / part library (smaller)

### Files to create

- `GraphicsEngine/Flows/DungeonRunSetupFlow.cs` (or Core `Gameplay/Flow/` if no Nez)
- `GraphicsEngine/Flows/AssemblyCanvasFlow.cs`
- `GraphicsEngine/Flows/ProcessingWorkshopFlow.cs`

---

## 5. Acceptance criteria

- [ ] Each listed scene ≤ 600 lines or documented exception.
- [ ] Flow classes have unit tests covering primary button paths.
- [ ] No new business rules added only in scene `.cs` files.

---

## 6. Risks

**Change size:** Large (per scene) | **Risk:** Medium
