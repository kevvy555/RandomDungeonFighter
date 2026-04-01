# Assembly Canvas — Gap Analysis & Implementation Plan

> **Analysis date**: Cross-reference of `AssemblyCanvasScene.cs` (GraphicsEngine) against all Core Engine services.  
> **Scope**: Feature gaps, user-reported bugs, missing integrations, and detailed implementation plans.

---

## 1. User-Reported Bugs & Missing Features

### 1.1 — Delete Parts After Adding (MISSING)

**Current behaviour**: Parts can be added to the canvas and dragged/snapped, but there is no UI or hotkey to remove a part once placed.

**Core Engine support**: `IItemAssemblyService.Detach(item, partId, defs, validation, ctx)` already exists and handles:
- Removing all connections to the part
- BFS to detect orphaned sub-trees (`AssemblyGraphUtils.GetDetachedRootsAfterConnectionRemoval`)
- Removing detached parts from the item
- Re-validating the remaining graph
- Emitting `PARTS_DETACHED` events

**Implementation plan**:
1. Add `Delete` key handler in `HandleMouseInput` — when pressed with a valid `_selectedPartId` (not root):
   - Call `_assemblyService.Detach(_item, _selectedPartId, _definitionStore, _validationService, _validationContext)`
   - The `DetachResult` returns `RemovedPartIds` — remove those CanvasElement sprites
   - If the selected part was unconnected (loose, not in any connection), manually remove it from `_item.Parts`
   - If material refund is enabled (§1.3), call `_character.AddMaterial(...)` to return the part's material
2. Reset `_selectedPartId` to `_item.RootPartId` (or deselect)
3. Call `RefreshSummary()` and update finalize button state
4. Prevent deletion of the root part (show status message "Cannot delete root part")
5. Collect `DetachResult.Events` for the event log (§2.7)

**Files modified**: `AssemblyCanvasScene.cs` (HandleMouseInput, new DeleteSelectedPart method)

---

### 1.2 — Material Restrictions Per Part Category (MISSING)

**Current behaviour**: The material picker shows every material in `_character.MaterialBag` regardless of what part is being created. You can make a Handle out of Gravel, Sand, Dirt, Slag, etc.

**Core Engine support**: Neither `PartAuthoringDefinition`, `PartDef`, nor `MaterialDef` currently have an `AllowedMaterials` or `MaterialCategory` field. There is no material-suitability concept anywhere in the Core Engine.

**Implementation plan** (two phases):

**Phase A — Core Engine (new concept)**:
1. Add `MaterialCategory` enum to `Enums.cs`: `Raw`, `RefinedMetal`, `Organic`, `Crystal`, `Rock`, `Waste`, `Intermediate`, `Exotic`
2. Add `MaterialCategory Category` property to `MaterialDef` record
3. Add `IReadOnlySet<MaterialCategory> AllowedMaterialCategories` to `PartAuthoringDefinition` and propagate to `PartDef` via `ToPartDef()`
4. Update `StubPartDefinitionService` to assign categories to all 42 materials and allowed categories to all part definitions
5. Add a validation rule in `ValidationService.ValidateCraftRequest` that rejects materials outside the allowed set

**Phase B — GraphicsEngine (filter the picker)**:
6. In `ShowPartPickerInline`, filter `_character.MaterialBag` to only show materials whose `Category` is in the selected part's `AllowedMaterialCategories`
7. Show "No compatible materials" message if the filtered list is empty

**Suggested restrictions** (design intent):
| Part Type | Allowed Material Categories |
|---|---|
| Handle, Pole (Structural) | RefinedMetal, Organic (wood, bone, leather) |
| Blade, Axe Head (Finishing) | RefinedMetal, Crystal, Exotic |
| Augments | Crystal, Exotic, RefinedMetal |

Waste materials (Slag, Iron Impurities), Intermediate (Crushed ores, Powders), and raw unprocessed materials (Sand, Gravel, Dirt, Clay, Coal) should generally not be usable for part creation.

**Files modified**: `Enums.cs`, `MaterialDef.cs`, `PartAuthoringDefinition.cs`, `PartDef.cs`, `StubPartDefinitionService.cs`, `ValidationService.cs`, `AssemblyCanvasScene.cs`

---

### 1.3 — Material Consumed on Part Creation (MISSING)

**Current behaviour**: When "Add Part" is clicked, a `PartInstance` is created with the selected `MaterialId`, but the material is never deducted from `_character.MaterialBag`. Materials are infinite.

**Core Engine support**: `Character.RemoveMaterial(int index)` exists to remove a stack, and `AddMaterial` can add partial stacks back. `MaterialStack.Quantity` tracks amounts.

**Implementation plan**:
1. Define material cost per part — use `PartAuthoringDefinition.DefaultWidth × DefaultHeight` as a simple volume proxy (or add a `MaterialCost` field to `PartAuthoringDefinition`)
2. In `AddPartToCanvas`, before creating the part:
   - Check `_selectedMaterialStack.Quantity >= requiredCost`
   - If insufficient: show error in `_partPickerErrorLabel`, abort
   - If sufficient: deduct quantity from the stack. If `MaterialStack` is immutable (record), replace it in `_character.MaterialBag` with a new stack with reduced quantity
   - Remove 0-quantity stacks from the bag
3. Refresh the material picker table after deduction
4. On part deletion (§1.1): return material to the bag (full refund of the part's cost)
5. On item finalize: no refund (materials are consumed permanently)

**Files modified**: `AssemblyCanvasScene.cs` (AddPartToCanvas, DeleteSelectedPart), possibly `PartAuthoringDefinition.cs` (add MaterialCost field)

---

### 1.4 — Part Rotation (MISSING)

**Current behaviour**: Parts are always placed at `RotationDeg = 0`. `Transform2D` supports rotation, `CanvasElement.DrawRotatedRect` renders rotated parts. But there is no user-initiated rotation.

**Core Engine support**: `Transform2D.RotationDeg` is fully supported. `ComputeSnappedTransform` already calculates rotated positions.

**Implementation plan**:
1. Add `R` key handler in `HandleMouseInput`: rotate selected part +90°. `Shift+R` for -90°
2. When rotating:
   - Get the selected part's current `Transform2D`
   - Create new `Transform2D` with `RotationDeg += 90` (mod 360)
   - If the part is connected, use `_queryService.GetConnectedParts` to find the connected subtree and rotate all parts in the group around the selected part's origin
3. After rotation, re-check snap validity (rotation may invalidate an existing snap)
4. Call `RefreshSummary()` (rotation affects COM, rotational inertia)

**Files modified**: `AssemblyCanvasScene.cs` (HandleMouseInput, new RotateSelectedPart method)

---

### 1.6 — Augments Not Snapping to Augment Points (BUG)

**Current behaviour**: Augment parts (e.g. Small Gem, Spike, Rune Slot) don't snap to the augment anchor points on structural/finishing parts.

**Root cause analysis**: The stub augment parts (aug_gem_small, aug_spike) are created with `majorAnchors: 0, augmentAnchors: 0` — they have **no anchors at all**. The snap system in `AssemblyQueryService.GetSnapCandidates` lines 121-127 does:

```
var childAnchors = childPartDef.Anchors.Where(a => a.Kind == query.AnchorKind).ToList();
if (childAnchors.Count == 0)
    return Array.Empty<SnapCandidate>(); // Child has no anchors of this kind
```

Since augment parts have zero Augment anchors on themselves, the snap system returns no candidates. **This is the root cause.**

The scene's `GetAnchorKindForPart` correctly returns `AnchorKind.Augment` for augment-category parts, but the child augment part needs at least one `AnchorKind.Augment` anchor on itself for the snap system to match parent ↔ child.

**Implementation plan**:
1. In `StubPartDefinitionService.InitializeSampleParts()`, update augment part definitions:
   - `aug_gem_small`: change to `augmentAnchors: 1` (one augment anchor at center — this is the "attach point" on the gem itself)
   - `aug_spike`: change to `augmentAnchors: 1`
   - `aug_rune_slot`: already has `augmentAnchors: 1` — verify it works
2. The `CreateDefaultPart` helper generates `AnchorAuthoringDef` entries for each anchor count, so changing the number is sufficient
3. Verify snap works: the snap algorithm matches parent augment slots to child augment anchors, then `CanAttach` checks slot capacity
4. **Optional improvement**: Consider modifying `GetSnapCandidates` to treat augment parts with 0 anchors as "whole-origin" snapping (implicit center anchor). This would be more robust but is a bigger change — defer to later

**Files modified**: `StubPartDefinitionService.cs`

---

## 2. Core Engine Features Not Wired Into Assembly Canvas

### 2.1 — Part Fabrication Service (NOT USED)

**Core Engine**: `IPartFabricationService.Craft(CraftPartRequest, IDefinitionStore)` exists as an interface to create parts through a proper crafting pipeline with MQ, build parameters, and magic infusion.

**Canvas currently**: Creates `PartInstance` directly with hardcoded `MQ: 0, AQ: 0` (lines 578-586). Bypasses fabrication entirely.

**Key finding**: No implementation of `IPartFabricationService` exists yet — only the interface. An implementation must be created.

**Implementation plan**:

1. **Create `PartFabricationService.cs`** in `CoreGameEngine\Items\Crafting\`:
   - Implement `IPartFabricationService.Craft(CraftPartRequest, IDefinitionStore)`
   - Generate a new `EntityId` for the part
   - Look up `PartDef` from `defs.GetPart(request.PartDefId)`
   - Set `MQ` from `request.MaterialMQ` (the material's quality)
   - Compute `AQ` from crafter skill: derive from `request.CrafterId` → character's `CraftingSkill` stat. Since this service doesn't have a character reference, AQ calculation should use a formula based on `MaterialMQ` and a `CraftingSkillLevel` parameter added to `CraftPartRequest`, or simply pass AQ through `PartBuildParameters`
   - Apply `BuildParameters.DefaultTransform` to the part's transform
   - Apply any `AnchorOverrides` from `BuildParameters`
   - Return `CraftPartResult(part, events)` with an `PART_CRAFTED` event

2. **Wire into Game1.cs**:
   - Instantiate `PartFabricationService` in `Initialize()`
   - Pass to `AssemblyCanvasScene` constructor

3. **Update `AssemblyCanvasScene.AddPartToCanvas`**:
   - Replace manual `PartInstance` construction with:
     ```
     var request = new CraftPartRequest(
         CrafterId: _character.ToItemsCharacter().CharacterId,
         PartDefId: partDef.DefinitionId,
         PrimaryMaterialId: _selectedMaterialStack.MaterialId,
         MaterialMQ: _selectedMaterialStack.MQ,
         AdditionalMaterials: Array.Empty<MaterialStack>(),
         StationItemId: null,
         OptionalMagicInfusionAmount: 0.0,
         BuildParameters: new PartBuildParameters(transform, Array.Empty<AnchorDefOverride>()));
     var result = _fabricationService.Craft(request, _definitionStore);
     ```
   - Use `result.Part` instead of manually constructed `PartInstance`
   - Collect `result.Events` for event log (§2.7)

**Files modified**: New `PartFabricationService.cs`, `Game1.cs` (instantiation + injection), `AssemblyCanvasScene.cs` (constructor, AddPartToCanvas)

**Design question ❓**: Should `CraftPartRequest` include a `CraftingSkillLevel` double for AQ computation, or should the fabrication service take a `CharacterInstance` parameter? Adding skill level to the request is more decoupled.

---

### 2.2 — Magic Dependency & Reinforcement Preview (NOT SHOWN)

**Core Engine**: The runtime magic system works like this:
- `MagicalReinforcementService.ReinforceJointIfNeeded()` — called during combat stress resolution. When `stressTotalOnJoint > physicalTolerance`, it computes a lifeforce cost based on the deficit, the parent+child material `MagicalConductivity` and `MagicalAffinity`, and drains lifeforce to reinforce the joint.
- `MagicDependencyService.MarkMagicDependentJoint()` — marks connections as magic-dependent after reinforcement.
- `MagicCollapseService.TickPassiveMagic()` — runtime tick that drains lifeforce proportional to the number of magic-dependent joints. If lifeforce hits 0, it detaches all magic-dependent connections (item falls apart).

**Canvas currently**: Summary panel shows `MagicState` values (energy, instability, dependent joints, passive drain) but they are all default zeroes from `ItemMagicState`.

**The challenge**: These services are **runtime/combat-time** — they respond to actual impacts and drain actual lifeforce. At assembly/design time, we don't have impacts. We need a **static design-time analysis** that estimates magic dependency without simulating combat.

**Implementation plan**:

1. **Create `IAssemblyAnalysisService` interface** in `CoreGameEngine\Items\Derived\`:
   ```
   public interface IAssemblyAnalysisService
   {
       AssemblyAnalysisResult AnalyzeAssembly(ItemInstance item, CharacterInstance wielder, IDefinitionStore defs);
   }
   ```

2. **Create `AssemblyAnalysisService.cs`** implementing the interface:
   - For each `ConnectionInstance` in the item:
     - Get parent + child `PartInstance`
     - Compute physical tolerance per joint from averaged `StructuralStrength` of parent + child materials (using `MaterialAggregationService`)
     - Estimate potential stress per joint using a heuristic: `mass_of_child_subtree × leverage_distance × gravity_constant` (static load analysis — how much weight hangs off this joint)
     - If `estimatedStress > physicalTolerance`: this joint **would need reinforcement**
       - Mark it as magic-dependent in the preview
       - Compute the reinforcement cost using the same formula as `MagicalReinforcementService`: `deficit / efficiency` where `efficiency = 1 + (conductivity × 0.75) + (affinity × 0.25)`
       - Sum up passive drain estimate using the same formula as `MagicCollapseService`: `MaxPassiveDrainFractionPerMinute × wielder.LifeforceMax × min(1.0, 0.10 × dependentJointCount)`
   - Return `AssemblyAnalysisResult` containing:
     - `int MagicDependentJointCount`
     - `bool IsMagicDependent`
     - `double EstimatedPassiveDrainPerMinute`
     - `double EstimatedReinforcementCostPerHit`
     - `double MaxToleranceEstimate` (sum of per-connection tolerances with reinforcement)
     - `IReadOnlyList<JointAnalysis> JointDetails` (per-joint breakdown for future visual display)

3. **Wire into the canvas**:
   - Instantiate `AssemblyAnalysisService` in `Game1.cs`, inject into `AssemblyCanvasScene`
   - In `RefreshSummary()`, call `_analysisService.AnalyzeAssembly(_item, charInstance, _definitionStore)`
   - Update `_item.MagicState` with the results: `MagicDependentJoints`, `IsMagicDependent`, `PassiveDrainPerMinuteEstimate`
   - Update `_item.StressState.MaxTolerance` with the computed max tolerance
   - The existing summary labels already display these values — they'll show real numbers now

**Files modified**: New `IAssemblyAnalysisService.cs`, new `AssemblyAnalysisService.cs`, `Game1.cs`, `AssemblyCanvasScene.cs` (constructor, RefreshSummary)

**Design question ❓**: The static stress heuristic (`mass × leverage`) is a simplification of what happens in combat. Should we use a single "design load" constant (e.g. "what would happen if the item received a medium-strength hit") instead of gravity-based static analysis? The gravity approach works well for items held at rest but not for combat stress projections.

---

### 2.3 — Instability Engine Preview (NOT USED)

**Core Engine**: `IInstabilityEngine.Apply(InstabilityContext, IDefinitionStore)` accumulates instability on `ItemMagicState.InstabilityLevel` per impact. Thresholds: `700 = critical`, `900 = collapse`, `1000 = max`. It requires a `ContactPartId` and `AddedInstability` — both are per-impact runtime values.

**Canvas currently**: Every part has `InstabilityState(0)` and `MagicState.InstabilityLevel = 0`. Never recomputed.

**The challenge**: Like §2.2, the instability engine is **per-impact runtime**. At design time, we need a **risk estimate** rather than accumulated instability.

**Implementation plan**:

This is best folded into the `AssemblyAnalysisService` from §2.2 rather than a separate service, since instability risk depends on the same structural analysis.

1. **Add instability risk calculation to `AssemblyAnalysisService.AnalyzeAssembly()`**:
   - For each part, compute a local instability risk factor from:
     - Material `Stability` property (higher = lower risk)
     - Number of connections to this part (more connections = more load paths = lower risk)
     - Whether any connection to this part is magic-dependent (magic dependency increases instability risk)
     - Part's position relative to center of mass (peripheral parts have higher instability risk)
   - Formula: `partRisk = (1 - stability) × magicFactor × leverageFactor / connectionCount`
   - Aggregate item-level instability risk: `sum(partRisk) / partCount`
   - Map to a 0-1000 scale matching the engine's thresholds for display consistency

2. **Add to `AssemblyAnalysisResult`**:
   - `double InstabilityRiskEstimate` (0-1000 scale)
   - `string InstabilityRiskLabel` ("Low" / "Moderate" / "High" / "Critical" based on thresholds)

3. **Wire into RefreshSummary()**:
   - Set `_item.MagicState.InstabilityLevel` from the analysis result (normalized to 0-1 range for the existing display)
   - The existing `_sumInstabilityLevel` label already displays this as a percentage

**Note**: `DerivedStatsService` already computes a rough `InstabilityRiskIndicator` from complexity and mass (line 124). This new calculation replaces that rough proxy with a material-aware estimate. We could either update `DerivedStatsService` directly or keep the separate analysis service — the analysis service approach is cleaner since it co-locates all the magic/stress/instability preview logic.

**Files modified**: `AssemblyAnalysisService.cs` (extend from §2.2), `AssemblyCanvasScene.cs` (RefreshSummary)

---

### 2.4 — Stress Preview (NOT USED)

**Core Engine**: `IStressSolver` wraps `StructuralStressService.ApplyImpact()` — a combat-time service with heavy dependencies (`IImpactResolver`, `IDerivedStatsService`, `IMaterialAggregationService`, `IDetachmentService`, `IMagicalReinforcementService`, `IMagicDependencyService`). It resolves a specific impact against a specific contact part.

**Canvas currently**: `ItemStressState` shows defaults (`CurrentStress: 0, MaxTolerance: 100`).

**The challenge**: The full `StructuralStressService` pipeline is designed for a runtime impact with a wielder who pays lifeforce. At design time, we don't want to simulate an actual hit — we want to show the item's **structural capacity** (how much stress it can take before things break).

**Implementation plan**:

This is also folded into the `AssemblyAnalysisService` from §2.2, which already computes per-joint physical tolerance.

1. **Add stress capacity calculation to `AssemblyAnalysisService.AnalyzeAssembly()`**:
   - Per-joint physical tolerance is already computed in §2.2 (`StructuralStrength` average of parent + child)
   - `MaxTolerance` = sum of all per-joint physical tolerances (the item's total structural budget)
   - `EffectiveTolerance` = `MaxTolerance` + total magic reinforcement capacity (from §2.2)
   - `WeakestJoint` = the connection with the lowest physical tolerance (the item's bottleneck)
   - `OverallStructuralRating` = min(per-joint tolerance) / max(per-joint estimated load) — a simple safety factor

2. **Add to `AssemblyAnalysisResult`**:
   - `double MaxPhysicalTolerance`
   - `double MaxEffectiveTolerance` (with magic reinforcement)
   - `string WeakestJointDescription` (e.g. "Handle ↔ Blade: tolerance 12.5")
   - `double StructuralSafetyFactor` (>1 = good, <1 = at risk)

3. **Wire into RefreshSummary()**:
   - Set `_item.StressState.MaxTolerance` from the analysis result
   - The existing `_sumMaxTolerance` label already displays this

**Files modified**: `AssemblyAnalysisService.cs` (extend from §2.2), `AssemblyCanvasScene.cs` (RefreshSummary)

---

### 2.5 — MQ/AQ on Part Creation (HARDCODED)

**Canvas currently**: Every added part gets `MQ: 0, AQ: 0`. The MQ from `_selectedMaterialStack.MQ` is available but never used.

**Implementation plan**:
1. **Immediate fix** (before §2.1 is done): In `AddPartToCanvas`, change `MQ: 0` to `MQ: _selectedMaterialStack.MQ`
2. **For AQ**: Use a simple formula based on character's crafting skill: `AQ = CraftingSkill / 10.0` (normalized to 0-10 range). This will be superseded when §2.1 wires in `IPartFabricationService`
3. Refresh summary after adding (already done)

**Files modified**: `AssemblyCanvasScene.cs` (AddPartToCanvas — one-line change for MQ, one-line change for AQ)

---

### 2.6 — Item Lifecycle State Management (PARTIAL)

**Core Engine**: `ItemLifecycleState` enum: `Draft → Finalized → Invalid → Broken`. `Detach` sets `Invalid` if graph fails validation post-detach. `Finalize` sets `Finalized`.

**Canvas currently**: Never reads or displays `LifecycleState`. Once finalized, returns to callback.

**Implementation plan**:
1. Add a `_sumLifecycleState` label to the summary panel (in the "General Info" section)
2. In `RefreshSummary()`, display `_item.LifecycleState.ToString()`
3. Color-code: `Draft` = white, `Finalized` = green, `Invalid` = orange, `Broken` = red
4. In `OnFinalizeItem()`: already checks validation before finalizing — add a guard that also checks `LifecycleState != Invalid`
5. After `Detach` calls that may set `Invalid`: refresh the lifecycle display and show a warning in the status label

**Files modified**: `AssemblyCanvasScene.cs` (BuildSummaryPanel, RefreshSummary, OnFinalizeItem)

---

### 2.7 — Game Events Surfaced (NOT SHOWN)

**Core Engine**: Every assembly/detach/finalize operation returns `IReadOnlyList<IGameEvent>`. Events include `ITEM_CREATED`, `PART_ATTACHED`, `PARTS_DETACHED`, `ITEM_FINALIZED`, `MAGIC_PASSIVE_DRAIN`, etc.

**Canvas currently**: Events are silently discarded.

**Implementation plan**:
1. Add a `List<string> _eventLog` field to `AssemblyCanvasScene`
2. Create a helper `CollectEvents(IReadOnlyList<IGameEvent> events)` that formats each event as a short string and appends to `_eventLog` (cap at 50 entries, FIFO)
3. Call `CollectEvents` after every `_assemblyService.Attach`, `_assemblyService.Detach`, `_snapFacade.TryAttachAtBestSnap`, `_assemblyService.Finalize`, and `_fabricationService.Craft` (§2.1)
4. Add a collapsible "Activity Log" section at the bottom of the summary panel
5. Display the last 10 events as labels in the section, refreshed on each operation

**Files modified**: `AssemblyCanvasScene.cs` (new field, new helper, BuildSummaryPanel, all operation call sites)

---

### 2.8 — CraftPartRequest Validation (NOT USED)

**Core Engine**: `IValidationService.ValidateCraftRequest(ICraftRequest, ValidationContext)` validates MQ ranges, scale bounds, anchor overrides, and magic infusion amounts.

**Canvas currently**: Bypasses entirely by constructing `PartInstance` directly.

**Implementation plan**:
1. This is **coupled with §2.1** — once `IPartFabricationService` is wired in, the fabrication service should call `ValidateCraftRequest` internally before crafting
2. In `PartFabricationService.Craft()`:
   - Call `_validationService.ValidateCraftRequest(request, ctx)` before creating the part
   - If validation fails, return a failed result (or throw — decide on error handling pattern)
3. In `AssemblyCanvasScene.AddPartToCanvas`:
   - Check the `CraftPartResult` for validation failures
   - Display validation errors in `_partPickerErrorLabel`

**Files modified**: `PartFabricationService.cs` (§2.1), `AssemblyCanvasScene.cs` (error handling in AddPartToCanvas)

**Note**: This item is essentially a sub-task of §2.1 and will be implemented together with it.

---

### 2.9 — Character Inventory Integration ✅ ALREADY COMPLETE

**Verified**: `Game1.OnItemComplete` (lines 580-605) already:
1. Dispatches `StoreItemCommand` which adds the finalized item to the character's inventory
2. Saves the character to storage
3. Returns to the crafting hub

No additional work needed.

---

## 3. UI/UX Gaps (Not Core-Engine Related)

### 3.1 — No Undo/Redo
No undo stack exists. All operations are permanent until you back out. Consider a simple command history (memento pattern on `ItemInstance` state after each operation).

### 3.2 — No Pan (Canvas Navigation)
Mouse scroll does zoom, but there's no panning. Right-click drag to pan would be standard for canvas UIs.

**Implementation plan**:
1. Track `_isPanning` state and `_panOffset` vector
2. On right-click drag: accumulate delta into `_panOffset`
3. Apply `_panOffset` in `ScreenToCanvas` / `CanvasToScreen` coordinate transforms
4. Apply in `CanvasElement` rendering (offset all draw positions by `_panOffset`)

**Files modified**: `AssemblyCanvasScene.cs` (HandleMouseInput, ScreenToCanvas), `CanvasElement.cs` (render offset)

### 3.3 — No Part Selection Highlighting in Picker
When a part on the canvas is selected, the left panel doesn't show its properties or material. A "selected part info" section would help.

### 3.4 — Save Button Disabled
The "Save" button exists but is always disabled. Template saving (`TemplateStorageService`) exists in the GraphicsEngine. Wire it up to save in-progress assemblies.

### 3.5 — No Visual Connection Lines
Connected parts show green circles on parent anchors, but there are no lines drawn between connected parts. Drawing connection lines would make the graph structure clearer.

---

## 4. Priority Summary

| # | Issue | Type | Priority | Effort |
|---|---|---|---|---|
| 1.6 | Augment snapping broken | Bug | **Critical** | Low (stub data fix) |
| 1.1 | Delete parts | Missing Feature | **High** | Low |
| 1.4 | Part rotation | Missing Feature | **High** | Low |
| 1.3 | Material consumed on use | Missing Feature | **High** | Low-Medium |
| 2.5 | MQ from material stack | Integration Gap | **High** | Low (one-line fix) |
| 1.2 | Material restrictions | Missing Feature | **High** | Medium (Core + UI) |
| 3.2 | Canvas panning | UX | **Medium** | Low |
| 2.1 | Part fabrication service | Integration Gap | **Medium** | Medium (new service) |
| 2.8 | Craft validation | Integration Gap | **Medium** | Low (part of 2.1) |
| 2.6 | Lifecycle state display | Integration Gap | **Medium** | Low |
| 2.7 | Game events surfaced | Integration Gap | **Low-Medium** | Low |
| 2.2 | Magic dependency preview | Integration Gap | **Low-Medium** | Medium (new analysis service) |
| 2.3 | Instability risk preview | Integration Gap | **Low-Medium** | Low (extends 2.2) |
| 2.4 | Stress capacity preview | Integration Gap | **Low-Medium** | Low (extends 2.2) |
| 2.9 | Inventory integration | Integration Gap | ✅ **Done** | — |
| 3.1 | Undo/Redo | UX | Low | High |
| 3.3 | Selected part info panel | UX | Low | Low |
| 3.4 | Save template button | UX | Low | Low |
| 3.5 | Connection lines | UX | Low | Low |

---

## 5. Implementation Order (Phased)

### Phase 1 — Critical Fixes & Core Assembly (§1.x)
1. **1.6** — Fix augment snapping (add anchors to stub augment definitions)
2. **1.1** — Delete parts (wire `Detach`, `Delete` key handler)
3. **2.5** — Pass MQ from material stack (one-line fix, immediate improvement)
4. **1.4** — Part rotation (`R` / `Shift+R` key handling)
5. **1.3** — Material consumption (deduct from `MaterialBag`)
6. **1.2** — Material restrictions (Core `MaterialCategory` + UI filtering)

### Phase 2 — Fabrication Pipeline (§2.1, §2.8, §2.6)
7. **2.1 + 2.8** — Create `PartFabricationService`, wire into canvas, add craft validation
8. **2.6** — Lifecycle state display in summary panel

### Phase 3 — Analysis Preview System (§2.2, §2.3, §2.4)
9. **2.2** — Create `AssemblyAnalysisService` with magic dependency/reinforcement preview
10. **2.3** — Extend with instability risk estimation
11. **2.4** — Extend with stress capacity preview

### Phase 4 — UX Polish (§2.7, §3.x)
12. **2.7** — Event log in summary panel
13. **3.2** — Canvas panning
14. **3.3** — Selected part info panel
15. **3.4** — Save template wiring
16. **3.5** — Connection lines
17. **3.1** — Undo/Redo (largest effort, last)

---

## 6. Prerequisite: Game1.cs Service Wiring

Multiple items in Phase 2 and Phase 3 require new service instantiation in `Game1.cs`. Currently, `Game1.Initialize()` does **not** instantiate:
- `IPartFabricationService` (needed for §2.1)
- `IAssemblyAnalysisService` (needed for §2.2/2.3/2.4 — new service)

These must be created in `Game1.Initialize()` and passed to `AssemblyCanvasScene` via its constructor. The `AssemblyCanvasScene` constructor will grow to accept these new parameters.

The following runtime services exist but are **not needed at design-time** (only the `AssemblyAnalysisService` preview replaces their function during assembly):
- `IStructuralStressService` — combat-time only
- `IMagicDependencyService` — combat-time only
- `IMagicalReinforcementService` — combat-time only  
- `IMagicCollapseService` — combat-time only
- `IInstabilityEngine` — combat-time only
- `IStressSolver` — combat-time only
- `IMagicFlowSolver` — combat-time only
- `ILifeforceService` — combat-time only

---

## 7. Open Design Questions

**Q1 (§2.1)**: Should `CraftPartRequest` include a `CraftingSkillLevel` double for AQ computation, or should `PartFabricationService` take a `CharacterInstance` parameter? Adding skill level to the request is simpler and more decoupled, but less extensible.

**Q2 (§2.2)**: For the static stress heuristic in `AssemblyAnalysisService`, should we use:
- **Option A**: Gravity-based static analysis (`mass × leverage_distance`) — good for items at rest
- **Option B**: A "design load" constant (e.g. "medium combat hit" = 50 stress) applied to the weakest joint — better for combat weapon projections
- **Option C**: Both, displayed separately (structural capacity vs. combat resilience)

**Q3 (§1.3)**: Material refund on part deletion — should it be:
- **Option A**: Full refund (100% material returned)
- **Option B**: Partial refund (e.g. 75% — some material lost to "waste")
- **Option C**: No refund (materials consumed permanently on creation)

**Q4 (§1.2)**: The suggested material category assignments — should we go with the table above, or do you want to specify different categories/restrictions?

**Q5 (§2.2/2.3/2.4)**: The `AssemblyAnalysisService` is a new service that doesn't exist yet. Should it live in `CoreGameEngine\Items\Derived\` (alongside `DerivedStatsService`) or `CoreGameEngine\Items\Simulation\` (alongside the runtime simulation services)?
