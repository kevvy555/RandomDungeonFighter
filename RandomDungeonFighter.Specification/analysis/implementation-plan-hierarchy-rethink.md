# Implementation Plan: Object Hierarchy Rethink

> **Source document:** `analysis-hierarchy-rethink.md` (Analysis 5)
> **Diagrams:** `diagrams/rethink-layer1-interfaces.md` through `rethink-layer6-overview.md`
> **Scope:** 29-step migration order mapped to 10 implementation phases
> **Status:** Planning only -- no implementation yet
> **Decisions:** Q1-Q87, R1-R38, S1-S17, G1-G7, P1-P19, Principles 1-86
> **Gap Analysis:** Completed -- see [Final Gap Analysis](#final-gap-analysis--integration-audit) section

---

## Implementation Progress Tracker

> **Purpose:** Cross-session resilience. Update the Status column as tasks are completed. If implementation is interrupted, resume from the first non-`Done` task. Each task has a clear definition of done in its section below.
>
> **Status values:** `Not Started` | `In Progress` | `Blocked` | `Done`
>
> **How to resume after a context break:** Read this table top-to-bottom. Find the first task that is not `Done`. Read that task's section in the plan for full details. Check that all tasks in prior phases are `Done` before proceeding.

| Phase | Task | Description | Status | Notes |
|-------|------|-------------|--------|-------|
| 1 | 1.1 | Core interfaces (IPhysical, IIdentifiable, IWorldPresence, IComposite, IDamageable, IHoldable) + DamagePacket | Done | |
| 1 | 1.2 | PhysicalBase, ComponentObject abstract classes + ResourceChunkEntity IHoldable | Done | |
| 2 | 2.1 | GameTimeService + GameSettings expansion (CanCorpsesRot, decay timings, GameTimeMultiplier) | Done | |
| 2 | 2.2 | Split save files: SessionSaveDocument + WorldSaveDocument + DesktopStorageClient SemaphoreSlim | Done | |
| 2 | 2.3 | SpeciesDefinitionService + species JSON files + ISpeciesDefinitionService interface | Done | Replaces SpeciesDefinitionStore |
| 3 | 3.1 | IContainer interface + ItemDto container fields (MaxVolume, MaxWeight, IsScrap, ContainedItemIds) | Done | |
| 3 | 3.2 | AssembledItem + PlacedObject + PlacedLocationContext + PlacedObjectCategory enums | Done | Replaces FurnitureEntity |
| 3 | 3.3 | Compartment + CompartmentDto + ItemPartComponent.Compartment field | Done | |
| 3 | 3.4 | ContainerDestructionService + ScrapProcessingRecipe + ScrapCleanupService + ScrapPlacedObjectDto | Done | |
| 4 | 4.1 | HandSlot + HandSlotDto on CreatureEntity/CharacterDto/MonsterInstanceDto | Done | |
| 4 | 4.2 | DeathState + DecayStage + CorpseDecayService + MonsterInstanceDto death fields | Done | Replaces CorpseEntity |
| 4 | 4.3 | PlacedPickupService + HeldBodyPart + DroppedItemEntity evaluation | Done | See GAP-04 |
| 4 | 4.4 | PlacedExamineService + PlacedObjectDetail + DeferredContentGeneratorRegistry | Done | |
| 5 | 5.1 | OrganDefinition + BodyPartComponent organ fields + BodyPartDto organ persistence | Done | |
| 5 | 5.2 | EquipService + WornItemEntry + WornItemEntryDto + BodyPartWearCapability | Done | Replaces Equipment class |
| 6 | 6.1 | MaterialDefinition + MaterialCategoryGroup + WearLayerConfig | Done | |
| 6 | 6.2 | EquipMode enum + Separable/Inseparable equip lifecycle | Done | |
| 6 | 6.3 | Per-finger ring configuration (BodyPartWearCapability.MaxRings) | Done | |
| 6 | 6.4 | ArmourPartCoverage + ArmourPartCoverageDto + ItemPartId | Done | |
| 6 | 6.5 | Weapon penetration modifiers (WoundDepthService weapon type modifiers) | Done | |
| 7 | 7.1 | DamagePipelineService (9-step) + DamageReport + DamageReportPool + PipelineStepConfig + all step classes | Done | Replaces CombatDamageService inline logic |
| 7 | 7.2 | CombatOutcomeProcessor (consumes DamageReport, all side effects) | Done | Replaces CombatSwingOrchestrator |
| 7 | 7.3 | SeveranceService + SeveranceReport + WornItemsAsScrap/SurvivingItems split | Done | |
| 7 | 7.4 | CombatService orchestrator + CombatSource + CombatTarget (single entry point, replaces all old callers) | Done | |
| 7 | 7.5 | EnvironmentalDamageService placeholder + EnvironmentalSource value object | Done | |
| 8 | 8.1 | InjuryEffectService + InjuryEffectDefinition data files | Done | |
| 8 | 8.2 | CriticalInjuryService + DeathTimer + DeathTimerService + DeathTimerDto | Done | |
| 9 | 9.1 | MonsterArmourGenerator + character initial equipment loadout from JSON | Done | |
| 9 | 9.2 | Storage migration: ContainerService + ItemStorageService updates + InventoryDto removal + all Inventory callers | Done | |
| 10 | 10.1 | Delete Equipment.cs, EquipmentSlot, InventoryDto, Inventory.cs + migrate all callers | Done | Equipment.cs + Inventory.cs deleted; Equipment/Inventory properties removed from CreatureEntity; all callers migrated to MainHandItemId/TryHoldItem/TryReleaseItem/OwnedItemIds |
| 10 | 10.2 | Delete CombatDamageService.cs, CombatSwingOrchestrator.cs, SeveredLimbInfo.cs + migrate all callers | Done (partial) | CombatDamageService deleted; mining methods migrated to MiningDamageService. CombatSwingOrchestrator renamed to MiningSwingOrchestrator (mining-only use; not deleted). SeveredLimbInfo retained -- it is a rendering-layer value struct (PartType/Mass/DamageDealt) consumed by severed limb projectile VFX; SeveranceReport is a different concept and cannot replace it. |
| 10 | 10.3 | Delete CorpseEntity (if exists), FurnitureEntity (if exists) + CelestialBodyStateDto cleanup | Deferred | CorpseEntity is an active runtime entity used in 8+ files (MonsterService, CelestialBodyState, CollisionService, MonsterRenderer). Full migration to dead-MonsterInstance pattern requires a dedicated phase. |
| 10 | 10.4 | PlacedObject persistence: runtime proxy reconstitution from all typed lists | Not Started | |
| 10 | 10.5 | CreatureEntity detach from PhysicalBase (IComposite composition) | Done (partial) | ItemInstance now implements IComposite<ItemPartComponent>. BodyPartTissueExtensions.ToMaterialId() added (Skin->mat_skin, Flesh->mat_flesh, Bone->mat_bone). CreatureEntity detach from PhysicalBase deferred -- large structural change. |
| 10 | 10.6 | Composition refinements: interface wiring, DI registration, ICombatSwingOrchestrator retirement | Done | ICombatSwingOrchestrator retired; renamed to IMiningSwingOrchestrator. All callers (MiningSwingHandler, DungeonGameScene, ItemSystemFacadeFactory) updated. Build clean. |
| 11 | 11.1 | Multi-material composition -- DEFERRED INDEFINITELY | Blocked | Q3: not in scope |

---

## How to Read This Plan

Each **phase** groups related migration steps that share dependencies and can be developed, tested, and merged together. Within each phase, **tasks** describe what to create, modify, or delete. Each task lists:

- **Files to create** -- new classes, interfaces, enums, value objects, DTOs, data files
- **Files to modify** -- existing code that changes, with field-level detail
- **Files to delete** -- retired code that is removed
- **Key decisions** -- which Q/R/S/P/G references apply
- **Acceptance criteria** -- what "done" looks like

Phases are ordered -- each phase depends on all previous phases being complete. Within a phase, tasks can often be parallelised.

### Diagram-to-Plan Traceability

Every class, interface, service, enum, and value object in the 6 layer diagrams is mapped to a specific task below. This table shows where each diagram element appears in the plan:

| Diagram Element | Layer | Plan Task |
|----------------|-------|-----------|
| `IPhysical` | 1 | 1.1 |
| `IIdentifiable` | 1 | 1.1 |
| `IWorldPresence` | 1 | 1.1 |
| `IComposite<T>` | 1 | 1.1 |
| `IDamageable` | 1 | 1.1 |
| `IContainer` | 1 | 3.1 |
| `IHoldable` | 1 | 1.1 |
| `PhysicalBase` | 2 | 1.2 |
| `ComponentObject` | 2 | 1.2 |
| `BodyPartComponent` (new fields) | 2,3 | 5.1, 5.2, 7.2 |
| `ItemPartComponent` (Compartment) | 2 | 3.3 |
| `HeldBodyPart` | 2 | 4.3 |
| `ResourceChunkEntity` (IHoldable) | 2 | 1.2 |
| `DamagePacket` | 2 | 1.1 |
| `CreatureEntity` (HandSlots, DeathState) | 3 | 4.1, 4.2 |
| `Character` | 3 | 4.1, 9.2 |
| `MonsterInstance` | 3 | 4.1, 4.2 |
| `AssembledItem` (flags, IWorldPresence) | 3 | 3.2 |
| `LifecycleState` enum | 3 | 3.2 |
| `HandSlot` | 3 | 4.1 |
| `WornItemEntry` | 3 | 5.2 |
| `Compartment` | 3 | 3.3 |
| `OrganDefinition` | 3 | 2.3 |
| `DeathState` | 3 | 4.2 |
| `DecayStage` enum | 3 | 4.2 |
| `EquipMode` enum | 3 | 6.2 |
| `GameTimeService` | 3 | 2.1 |
| `GameTimeSettings` | 3 | 2.1 |
| `CorpseDecayService` | 3 | 4.2 |
| `SpeciesDefinitionService` | 3,4 | 2.3 |
| `BodyPartWearCapability` | 4 | 2.3 |
| `MaterialDefinition` | 4 | 6.1 |
| `MaterialCategoryGroup` | 4 | 6.1 |
| `WearLayerConfig` | 4 | 6.1 |
| `ArmourPartCoverage` | 4 | 6.4 |
| `EquipService` | 4 | 5.2 |
| `ContainerDestructionService` | 4 | 3.4 |
| `ScrapProcessingRecipe` | 4 | 3.4 |
| `PlacedObject` | 5 | 3.2 |
| `PlacedLocationContext` enum | 5 | 3.2 |
| `PlacedObjectCategory` enum | 5 | 3.2 |
| `PlacedPickupService` | 5 | 4.3 |
| `PlacedExamineService` | 5 | 4.4 |
| `PlacedObjectDetail` | 5 | 4.4 |
| `ItemStorageService` (modifications) | 5 | 9.2 |
| `ContainerService` | 5 | 9.2 |
| `ScrapCleanupService` | 5 | 3.4 |
| `DeferredContentGeneratorRegistry` | 5 | 4.4 |
| `IDeferredContentGenerator` | 5 | 4.4 |
| `CombatService` | 6 | 7.4 |
| `CombatSource` | 6 | 7.4 |
| `CombatTarget` | 6 | 7.4 |
| `DamagePipelineService` | 6 | 7.1 |
| `DamageReport` | 6 | 7.1 |
| `DamageReportPool` | 6 | 7.1 |
| `PipelineStepConfig` | 6 | 7.1 |
| `ArmourBreakEntry` | 6 | 7.1 |
| Pipeline step classes (9 steps) | 6 | 7.1 |
| `ArmourResolutionService` | 6 | 7.1 |
| `TissueDepthService` | 6 | 7.1 |
| `WoundDepthService` | 6 | 7.1 |
| `CombatOutcomeProcessor` | 6 | 7.2 |
| `SeveranceService` | 6 | 7.3 |
| `SeveranceReport` | 6 | 7.3 |
| `OrganDestroyedEntry` | 6 | 7.3 |
| `ScrapEntry` | 6 | 7.3 |
| `WornItemSurvivedEntry` | 6 | 7.3 |
| `InjuryEffectService` | 6 | 8.1 |
| `InjuryEffectDefinition` | 6 | 8.1 |
| `CriticalInjuryService` | 6 | 8.2 |
| `DeathTimer` | 6 | 8.2 |
| `DeathTimerService` | 6 | 8.2 |
| `EnvironmentalDamageService` | 6 | 7.5 |
| `EnvironmentalSource` | 6 | 7.5 |
| `AimedStrikePenalty` | 3,6 | 2.3, 7.4 |
| `SeveranceBleedRate` | 3,6 | 2.3, 7.3 |

### Existing Codebase Key Files

These are the files most frequently referenced in this plan:

| Area | Key Files |
|------|-----------|
| **Physical** | `CreatureEntity.cs`, `PhysicalBase.cs`, `ComponentObject.cs` |
| **Body Parts** | `BodyPartComponent.cs`, `BodyPartType.cs`, `BodyPartTissue.cs`, `JointType.cs` |
| **Species** | `SpeciesDefinition.cs`, `SpeciesDefinitionStore.cs`, `SpeciesBodyGenerator.cs` |
| **Body Services** | `WoundService.cs`, `BleedService.cs`, `HitLocationService.cs` |
| **Combat** | `CombatDamageService.cs`, `CombatSwingOrchestrator.cs`, `CombatSwingModels.cs`, `CombatTuning.cs`, `IDamageable.cs`, `DamageModels.cs` |
| **Items** | `ItemInstance.cs`, `MaterialDef.cs`, `PartDef.cs`, `ItemPartComponent.cs` |
| **DTOs** | `ItemDto.cs`, `CharacterDto.cs`, `SessionDto.cs`, `MonsterInstanceDto` (in MonsterInstance.cs), `ResourceChunkEntityDto.cs`, `BodyPartDto.cs`, `PartDto.cs`, `DroppedItemEntityDto.cs` |
| **Models** | `Character.cs`, `Equipment.cs` (to be retired), `Inventory.cs` (to be eliminated), `GameSettings.cs`, `SaveGameDocument.cs`, `GameEntity.cs` |
| **Monsters** | `MonsterInstance.cs`, `MonsterService.cs`, `MonsterWeaponGenerator.cs`, `MonsterSpawner.cs` |
| **World Objects** | `DroppedItemEntity.cs`, `ResourceChunkEntity.cs`, `WorldObjectBase.cs`, `PlaceholderEntity.cs` |
| **Commands** | `EquipmentCommands.cs`, `InventoryCommands.cs` + handlers |
| **Persistence** | `GameSaveService.cs`, `ItemStorageService.cs`, `CharacterService.cs`, `DesktopStorageClient.cs` |

### Persistence Impact Summary (P1-P19)

Every persistence gap from the analysis is tracked to a specific task:

| Gap | Description | Plan Task |
|-----|-------------|-----------|
| P1 | Corpse DTO consolidation (CorpseEntityDto eliminated) | 4.2, 10.3 |
| P2 | TotalGameSeconds in SaveGameDocument | 2.1 |
| P3 | HandSlotDto creation | 4.1 |
| P4 | InventoryDto removal, container contents | 9.2 |
| P5 | ItemDto container fields | 3.1 |
| P6 | IsScrap flag on ItemDto | 3.4 |
| P7 | PlacedObject persistence (runtime proxy) | 10.4 |
| P8 | FurnitureEntityDto elimination | 3.2, 10.3 |
| P9 | MonsterInstanceDto death/decay expansion | 4.2 |
| P10 | EquipmentDto restructure to WornItemEntryDto | 5.2 |
| P11 | GameSettings expansion | 2.1 |
| P12 | Container nesting in persistence | 3.1 |
| P13 | Scrap auto-cleanup tracking | 3.4 |
| P14 | Split save files | 2.2 |
| P15 | Organ persistence on BodyPartDto | 5.1 |
| P16 | WornItemEntryDto creation | 5.2 |
| P17 | CompartmentDto creation | 3.3 |
| P18 | ArmourPartCoverageDto creation | 6.4 |
| P19 | DeathTimerDto creation | 8.2 |

### File Deletion Tracking

All files to be retired/deleted are listed here with their replacement and the task where deletion happens:

| File to Delete | Replacement | Deleted In |
|---------------|-------------|------------|
| `Equipment.cs` | `EquipService.cs` + `WornItemEntry` on `BodyPartComponent` | Task 10.1 |
| `EquipmentSlot` enum | Body-part-based equipment via `BodyPartWearCapability` | Task 10.1 |
| `EquipmentDto` | `WornItemEntryDto` on `BodyPartDto` | Task 10.1 |
| `Inventory.cs` | Container-based storage via `IContainer` + `HandSlot` | Task 10.1 |
| `InventoryDto` | `CompartmentDto.ContentIds` + `HandSlotDto` | Task 10.1 |
| `CorpseEntity` (if exists) | Dead creature = `MonsterInstance` with `DeathState.IsDead` | Task 10.3 |
| `CorpseEntityDto` | `MonsterInstanceDto` with death/decay fields | Task 10.3 |
| `FurnitureEntity` (if exists) | `AssembledItem` with `IsPlaceable = true` | Task 10.3 |
| `FurnitureEntityDto` (if exists) | `ItemDto` with `IsPlaceable = true` | Task 10.3 |
| `SeveredLimbInfo.cs` | `SeveranceReport` + `SeveranceService` | Task 10.2 |
| `CombatDamageService.cs` | `DamagePipelineService` + `CombatOutcomeProcessor` (mining methods → `MiningDamageService`) | Task 10.2 |
| `CombatSwingOrchestrator.cs` | `CombatService` orchestrator | Task 10.2 |
| `ICombatSwingOrchestrator.cs` | `ICombatService` (if interface retained) or deleted outright | Task 10.2 |
| `SpeciesDefinitionStore.cs` | `SpeciesDefinitionService` (repository-backed lookup) | Task 10.6 |
| `WorldObjects/DroppedItemEntity.cs` | `AssembledItem` with `IHoldable` + world-presence; evaluate against `Monsters/WorldEntity.DroppedItemEntity` | Task 10.3 |

---

## Phase 1 -- Interfaces and Foundation Types

**Migration steps covered:** Foundational (prerequisites for steps 1-3)
**Theme:** Create all new interfaces, enums, and value object types that the rest of the architecture depends on. These are pure abstractions with no dependencies on existing code.
**Risk:** Low. Additive only -- no existing code changes.

---

### Task 1.1 -- Core Interfaces + DamagePacket Value Object

**Overview:** Create or update all Layer 1 behavioural interfaces and the `DamagePacket` input model used by `IDamageable.ApplyDamage()`.

**Files to create:**
- `CoreGameEngine/Physical/Interfaces/IPhysical.cs` -- `double Mass`, `double Volume`, `double Density`
- `CoreGameEngine/Physical/Interfaces/IIdentifiable.cs` -- `EntityId Id`, `string Name`, `bool IsActive`
- `CoreGameEngine/Physical/Interfaces/IWorldPresence.cs` -- `SpatialCoordinate Position`, `float Rotation`, `float Scale`, `bool IsVisible`
- `CoreGameEngine/Physical/Interfaces/IComposite.cs` -- `IReadOnlyList<T> Components` where `T : IPhysical`
- `CoreGameEngine/Physical/Interfaces/IHoldable.cs` -- composes `IPhysical` + `IIdentifiable`. Fields: `EntityId ObjectId`, `string DisplayName`, `double Mass`, `double Width`, `double Height`, `double Depth`
- `CoreGameEngine/Combat/DamagePacket.cs` -- value object input to `IDamageable.ApplyDamage()`. Fields TBD at implementation but this is the contract referenced by Layer 1 diagrams.

**Files to modify:**
- `CoreGameEngine/Physical/IDamageable.cs` -- update `ApplyDamage` signature to accept `DamagePacket` if not already. Fields: `double SurfaceHardness`, `double CurrentHealth`, `ApplyDamage(DamagePacket)`
- `CoreGameEngine/Items/Containers/IContainer.cs` -- if it already exists, verify it matches Layer 1: `double MaxVolume`, `double MaxWeight`, `double CurrentVolume`, `double CurrentWeight`, `bool TryAdd(EntityId)`, `bool Remove(EntityId)`, `IReadOnlyList<EntityId> Contents`. No `NestingDepth` property (Q15).

**Notes:**
- If `IPhysical`, `IIdentifiable`, `IWorldPresence`, `IComposite` already exist, update them to match Layer 1 diagram signatures exactly. If they don't exist, create them.
- `IHoldable` inherits from both `IPhysical` and `IIdentifiable` -- this is a new interface not in the current codebase.
- `DamagePacket` is referenced in Layer 2 by `IDamageable.ApplyDamage(DamagePacket)` but its exact fields will be determined during combat pipeline implementation (Phase 7). Create with minimal fields now, expand later.

**Key decisions:** Layer 1 diagram, Q15 (no NestingDepth on IContainer)

**Acceptance criteria:**
- All 7 interfaces from Layer 1 diagram exist with correct signatures
- `IHoldable` correctly extends `IPhysical` + `IIdentifiable`
- `DamagePacket` value object exists (can be minimal, expanded in Phase 7)
- `IContainer` has no `NestingDepth` property
- All interfaces compile without errors

---

### Task 1.2 -- PhysicalBase / ComponentObject Interface Wiring + ResourceChunkEntity IHoldable

**Overview:** Wire existing `PhysicalBase`, `ComponentObject`, and `ResourceChunkEntity` to implement the new interfaces per Layer 2 diagram.

**Files to modify:**
- `CoreGameEngine/Physical/PhysicalBase.cs` -- implement `IPhysical` if not already. Verify fields: `Width`, `Height`, `Depth`, `MaterialId`, `Mass`, `Volume`, `Density`
- `CoreGameEngine/Physical/ComponentObject.cs` -- verify extends `PhysicalBase`. Fields: `ComponentId`, `DefinitionId`, `Durability`, `Instability`, `Transform3D`
- `CoreGameEngine/Physical/ResourceChunkEntity.cs` -- implement `IDamageable`, `IHoldable`, `IWorldPresence` per Layer 2 diagram. Currently goes through `GameEntity -> WorldEntity` -- it should implement these interfaces directly as an atomic physical object.

**Key decisions:** Layer 2 diagram (ResourceChunkEntity interface wiring)

**Acceptance criteria:**
- `PhysicalBase` implements `IPhysical`
- `ResourceChunkEntity` extends `PhysicalBase` and implements `IDamageable`, `IHoldable`, `IWorldPresence`
- All compile without errors

---

## Phase 2 -- Foundational Services: Time, Species, Save Structure

**Migration steps covered:** 1, 2, 3
**Theme:** Build the foundational services that everything else depends on -- game time tracking, split save file architecture, and the species definition data system.
**Risk:** Low. Additive changes with minimal existing code disruption.

---

### Task 2.1 -- GameTimeService + GameTimeSettings + CorpseSettings + SaveGameDocument.TotalGameSeconds + GameSettings Expansion

**Migration step:** 1 (Q13, P2, P11)

**Overview:** Create `GameTimeService` that tracks elapsed game time with a configurable speed multiplier. Create `GameTimeSettings` and `CorpseSettings` configuration classes. Extend `SaveGameDocument` and `GameSettings`.

**Files to create:**
- `CoreGameEngine/Services/GameTimeService.cs` -- tracks `double TotalGameSeconds` (accumulated since world creation), `double GameTimeMultiplier` (default 10.0, configurable), `double DeltaGameTime` (realDelta * multiplier per frame). Methods: `Update(double realDeltaSeconds)`, `double ToGameDays(double gameSeconds)`, `double ToGameMonths(double gameSeconds)` (1 game-month = 30 game-days), `bool HasElapsed(double startGameSeconds, double durationGameDays)`, `bool IsPaused` property. Resume-on-load support. 1 game-day = 86400 game-seconds.
- `CoreGameEngine/Models/GameTimeSettings.cs` -- `double GameTimeMultiplier` (default 10.0)
- `CoreGameEngine/Models/CorpseSettings.cs` -- `bool CanCorpsesRot` (default false), `double FreshToRottenGameDays` (default 3), `double RottenToSkeletonGameDays` (default 60), `bool EnvironmentAffectsDecay` (future flag, default false)

**Files to modify:**
- `CoreGameEngine/Models/SaveGameDocument.cs` -- add `double TotalGameSeconds` field (P2)
- `CoreGameEngine/Models/GameSettings.cs` -- add `CorpseSettings CorpseSettings` property, `GameTimeSettings GameTimeSettings` property, `double ScrapCleanupGameSeconds` (default 86400) (P11)
- `CoreGameEngine/Services/GameSaveService.cs` -- persist/restore `TotalGameSeconds` from save file

**Key decisions:** Q13 (decay timing), Q16 (resume on load, no offline time), P2 (TotalGameSeconds persistence), P11 (GameSettings expansion)

**Acceptance criteria:**
- `GameTimeService.Update(realDelta)` advances `TotalGameSeconds` by `realDelta * multiplier`
- Helper methods `ToGameDays`, `ToGameMonths`, `HasElapsed`, `IsPaused` work correctly
- `TotalGameSeconds` persists across save/load
- `CorpseSettings` and `GameTimeSettings` accessible from `GameSettings`
- All existing tests still pass

---

### Task 2.2 -- Split Save Files + DesktopStorageClient SemaphoreSlim Gates

**Migration step:** 2 (Q22, P14)

**Overview:** Split the monolithic `savegame.json` into `savegame-session.json` (player state, config, TotalGameSeconds) and `savegame-world.json` (CelestialBodyStates). Atomic save with write-then-rename pattern. Update `DesktopStorageClient` with SemaphoreSlim gates for each file.

**Files to create:**
- `CoreGameEngine/Models/SessionSaveDocument.cs` -- `string CharacterId`, `string SessionConfigJson`, `double TotalGameSeconds`, `int MinRadius`, `int MaxRadius`, `SpatialManagerDto SpatialManager`, `PlayerPositionDto PlayerPosition`
- `CoreGameEngine/Models/WorldSaveDocument.cs` -- `Dictionary<string, CelestialBodyStateDto> CelestialBodyStates`

**Files to modify:**
- `CoreGameEngine/Models/SaveGameDocument.cs` -- may be retained as a facade or deprecated in favour of the two new documents
- `CoreGameEngine/Services/GameSaveService.cs` -- write two files atomically (write to temp, rename), read both on load
- DAL `DesktopStorageClient.cs` -- add new `SemaphoreSlim` gates for `savegame-session.json` and `savegame-world.json`. Update file paths. Implement write-then-rename atomic pattern for each file.

**Key decisions:** Q22 (split saves), P14 (atomic save pattern), Q7 (clean break, no migration)

**Acceptance criteria:**
- Save produces `savegame-session.json` and `savegame-world.json`
- Load reads both files and reconstitutes full state
- Write-then-rename prevents corruption on crash
- `DesktopStorageClient` has separate SemaphoreSlim gates per save file
- Old single-file saves are NOT supported (Q7 clean break)

---

### Task 2.3 -- Species Definition Files + SpeciesDefinitionService + OrganDefinition + BodyPartWearCapability

**Migration step:** 3 (Q49, S1/R22, S6/R27)

**Overview:** Create `SpeciesDefinitionService` that loads species data from JSON files in `species/` subfolder. Extend `SpeciesDefinition` with all new fields. Create `OrganDefinition` and `BodyPartWearCapability`. Validate structural coherence on load.

**Files to create:**
- `CoreGameEngine/Physical/Species/SpeciesDefinitionService.cs` -- loads from `species/{speciesId}.json`, caches in memory, read-only reference data (S1/R22). Fail-fast with descriptive errors on coherence failure (S6/R27). No JSON schema validation (Q56). Eager registration at startup (Q57).
- `CoreGameEngine/Physical/Species/OrganDefinition.cs` -- `BodyPartType OrganType`, `int Count` (species-defined -- 2 lungs, 1 brain), `BodyPartType ContainedIn` (which external part contains this organ), `bool IsVital`, `double? DeathTimerSeconds` (null = instant death, 5.0 = heart), `string? SpecialAbilityId` (Q45, R11). Extensible for monster-specific organs.
- `CoreGameEngine/Physical/Species/BodyPartWearCapability.cs` -- `bool CanWear`, `bool CanHold`, `int MaxWearSlots` (configurable per species/body part, default 6, Q63, S8/R29), `int MaxRings` (per finger body part, Q47, R19), allowed material categories. **No longer specifies MaterialCategoryGroup** (Q55) -- that moved to MaterialDefinition.
- `CoreGameEngine/Physical/Species/SpeciesDataValidator.cs` -- coherence validation: organ/body-part reference integrity (S6/R27), validates `ContainedIn` references exist, validates organ counts, fail-fast with descriptive errors.
- Species JSON data files -- at least one example (`species/humanoid.json`) containing full `SpeciesDefinition`: body part configurations, organ definitions (`List<OrganDefinition>`), `int HandCount`, `Dictionary<BodyPartType, BodyPartWearCapability> WearCapabilities` (Q48), `Dictionary<BodyPartType, float> SeveranceBleedRates` (Q72), `Dictionary<BodyPartType, float> AimedStrikePenalties` (Q84), initial equipment loadout references (Q51).

**Files to modify:**
- `CoreGameEngine/Physical/Species/SpeciesDefinition.cs` -- add fields: `int HandCount`, `List<OrganDefinition> Organs` (Q45), `Dictionary<BodyPartType, BodyPartWearCapability> WearCapabilities` (Q48), `Dictionary<BodyPartType, float> SeveranceBleedRates` (Q72), `Dictionary<BodyPartType, float> AimedStrikePenalties` (Q84), initial equipment loadout references (Q51)
- `CoreGameEngine/Physical/Species/SpeciesDefinitionStore.cs` -- may be replaced by or delegate to `SpeciesDefinitionService`
- `CoreGameEngine/Physical/Species/SpeciesBodyGenerator.cs` -- use `SpeciesDefinitionService` as data source instead of hard-coded values

**Target persistence structure change:**
```
AppData/RandomDungeonFighter/
    species/                    <-- NEW subfolder
        humanoid.json
        spider.json
        {speciesId}.json
```

**Key decisions:** Q49 (JSON per species), S1/R22 (service pattern), S6/R27 (coherence validation), Q56 (no JSON schema validation), Q57 (eager registration), Q72 (severance bleed rates), Q84 (aimed strike penalties)

**Acceptance criteria:**
- `SpeciesDefinitionService` loads species JSON and returns read-only `SpeciesDefinition`
- `OrganDefinition` captures organ type, count, containment, vitality, death timer
- `BodyPartWearCapability` defines wear slots and ring capacity per body part per species
- Coherence validation catches invalid organ/body-part references on load with descriptive errors
- `SpeciesBodyGenerator` uses the service for body generation data
- At least one species JSON file exists and loads successfully
- `species/` subfolder created in data directory

---

## Phase 3 -- Container System: IContainer, AssembledItem Unification, Compartments, Destruction

**Migration steps covered:** 4, 5, 6, 7
**Theme:** Build the unified container model -- volume/weight tracking, AssembledItem unification with placement/wearable flags, multi-compartment support, container destruction pipeline, and scrap model.
**Risk:** Medium. Requires coordinated changes across item model, DTOs, and world object system.

---

### Task 3.1 -- IContainer Interface + ItemDto Container Fields

**Migration step:** 4 (Q1, P5, P12)

**Overview:** Create (or update) the `IContainer` interface with volume/weight tracking from compartments. Add container fields to `ItemDto`.

**Files to create:**
- `CoreGameEngine/Items/Containers/IContainer.cs` -- `double TotalMaxVolume` (sum of compartments), `double TotalMaxWeight` (sum of compartments), `double CurrentVolume`, `double CurrentWeight`, `bool TryAdd(EntityId, double volume, double weight)` (rejects when volume/weight exceeded or nesting depth > 10, Q6), `bool Remove(EntityId)`, `IReadOnlyList<EntityId> Contents`. **No `NestingDepth` property** on the interface (Q15). Nesting depth computed internally and validated on `TryAdd` (max 10 levels).

**Files to modify:**
- `CoreGameEngine/Items/Persistence/Dto/ItemDto.cs` -- add `double? MaxVolume`, `double? MaxWeight`, `bool IsScrap` (P6), `List<Guid>? ContainedItemIds` (P5), `double? GameSecondsCreated` (P13), `bool IsPlaceable` (Q28), `bool IsWearable` (Q28), `string? EquipMode` (Q43)
- `CoreGameEngine/Items/Instances/ItemInstance.cs` -- consider implementing `IContainer` or adding container capability for items with compartments

**Key decisions:** Q1 (volume + weight), Q6 (nesting depth 10), Q15 (no nested modification -- snapshot weight), P5 (ItemDto container fields), P12 (nesting implicit in persistence)

**Acceptance criteria:**
- `IContainer.TryAdd` rejects when volume/weight exceeded or nesting depth > 10
- `TryAdd` rejects adding items to a container that is itself inside another container (Q15)
- Weight is snapshot-at-insertion
- `ItemDto` round-trips container fields through serialisation
- No `NestingDepth` property on `IContainer` interface

---

### Task 3.2 -- AssembledItem Unification + PlacedObject + Enums

**Migration step:** 5 (Q24, Q25, Q27, Q28, Q41, Q42)

**Overview:** Unify `AssembledItem` with placement/wearable flags and `IWorldPresence`. Create `PlacedObject` as a runtime proxy. Create `PlacedLocationContext` and `PlacedObjectCategory` enums. Create `LifecycleState` enum. Rename all FloorObject references to PlacedObject.

**Files to create:**
- `CoreGameEngine/WorldObjects/PlacedObject.cs` -- lightweight runtime proxy (NOT persisted directly, R8). Fields from Layer 5 diagram: `Guid ObjectId`, `PlacedObjectCategory Category`, `PlacedLocationContext Location`, `Vector2 Position`, `int DepthLevel`, `int DungeonIndex`, `float Mass`, `float VisualScale`, `string DisplayName`, `bool IsActive`, `bool IsScrap`, `bool IsDeferredContent` (Q42), `double GameSecondsCreated`, `Guid MaterialId`, `string PartType`, `Guid SpeciesId`, `Guid LinkedItemId`, `Guid LinkedContainerId`
- `CoreGameEngine/WorldObjects/PlacedLocationContext.cs` -- enum: `Dungeon`, `Surface`, `Space`, `Interior`
- `CoreGameEngine/WorldObjects/PlacedObjectCategory.cs` -- enum: `Material`, `BodyPart`, `Item`, `Container`, `Debris` (Q28 -- Furniture replaced by Container)
- `CoreGameEngine/Items/LifecycleState.cs` -- enum: `Active`, `Damaged`, `Destroyed` (Q1)

**Files to modify:**
- `CoreGameEngine/Items/Instances/ItemInstance.cs` (or `AssembledItem` if separate) -- add `bool IsPlaceable`, `bool IsWearable` (Q28, Q41), `IWorldPresence? WorldPresence` (populated only when placed in world, null when carried -- Q28 note), `LifecycleState` property, `bool IsScrap` (Q11)
- `CoreGameEngine/WorldObjects/DroppedItemEntity.cs` -- evaluate replacement with PlacedObject model
- All references to "FloorObject" or "Floor" in the placed-object context -- rename to "Placed" (Q24)

**Key decisions:** Q24 (Floor to Placed rename), Q25/Q28 (FurnitureEntity eliminated), Q27 (backpack is both wearable and placeable), Q41 (flags over class hierarchy), Q42 (deferred content flag)

**Acceptance criteria:**
- `PlacedObject` exists with all 15+ fields from Layer 5 diagram
- `PlacedLocationContext` and `PlacedObjectCategory` enums exist
- `LifecycleState` enum exists (Active, Damaged, Destroyed)
- `AssembledItem` with `IsPlaceable = true` can represent furniture
- `AssembledItem.WorldPresence` is null when carried, populated when placed
- All FloorObject references renamed to PlacedObject
- No `FurnitureEntity` class exists

---

### Task 3.3 -- Multi-Compartment Containers + CompartmentDto

**Migration step:** 6 (Q26, Q29, Q30, Q31, Q52, P17)

**Overview:** Add the `Compartment` model to `ItemPartComponent`. Each container-capable part owns a compartment with independent volume, weight, access speed, and detachability. Create `CompartmentDto` for persistence.

**Files to create:**
- `CoreGameEngine/Items/Containers/Compartment.cs` -- `EntityId SourcePartId` (which ItemPartComponent provides this compartment), `string DisplayName` (e.g. "Main Pouch", "Left Side Pocket" -- suppressed in UI when single compartment Q52), `double MaxVolume`, `double MaxWeight`, `double CurrentVolume`, `double CurrentWeight`, `List<EntityId> Contents`, `bool IsDetachable` (Q31 -- requires advanced crafting skill to create), `float AccessSpeed` (Q30)
- `CoreGameEngine/Items/Persistence/Dto/CompartmentDto.cs` -- `double MaxVolume`, `double MaxWeight`, `double CurrentVolume`, `double CurrentWeight`, `float AccessSpeed`, `bool IsDetachable`, `List<string> ContentIds` (P17)

**Files to modify:**
- `CoreGameEngine/Physical/Components/ItemPartComponent.cs` -- add optional `Compartment? Compartment` property for container-capable parts
- `CoreGameEngine/Items/Persistence/Dto/PartDto.cs` -- add `CompartmentDto? Compartment` for container-capable parts (P17)

**Key decisions:** Q26 (compartment per part), Q29 (detached compartment becomes PlacedObject), Q30 (access speed per compartment), Q31 (UI shows labelled compartments), Q52 (suppress label when single compartment), P17 (CompartmentDto)

**Acceptance criteria:**
- `Compartment` has `SourcePartId` and `DisplayName` fields
- A chest with 2 drawers has 2 `ItemPartComponent` entries each with a `Compartment`
- Total container capacity = sum of compartments
- `CompartmentDto` serialises/deserialises correctly on `PartDto`
- Detaching a compartment creates a standalone container item

---

### Task 3.4 -- Container Destruction Pipeline + Scrap Model + ScrapCleanupService + ScrapPlacedObjectDto

**Migration step:** 7 (Q1, Q2, Q11, Q23, R1, R7, R10, P6, P13)

**Overview:** Build `ContainerDestructionService` for overweight/damage destruction. Create scrap model. Build `ScrapCleanupService` for auto-cleanup after 1 game-day. Create `ScrapPlacedObjectDto` for non-item debris. Create `ScrapProcessingRecipe` for material recovery.

**Files to create:**
- `CoreGameEngine/Items/Containers/ContainerDestructionService.cs` -- marks container destroyed, ejects contents as PlacedObjects from all compartments, creates scrap (same material, `IsScrap = true`, weight halved) (R1). Cascades to nested containers.
- `CoreGameEngine/Items/Processing/ScrapCleanupService.cs` -- removes scrap from floor after 86400 game-seconds (Q23, P13). Checks `GameSecondsCreated` against `GameTimeService.TotalGameSeconds`. Uses `GameTimeService` for time tracking.
- `CoreGameEngine/Items/Processing/ScrapProcessingRecipe.cs` -- auto-generated from material. `YieldFactor = 0.9` (90%). Full recovery chain = 55% (Q11). Converts scrap back to usable material.
- `CoreGameEngine/Items/Persistence/Dto/ScrapPlacedObjectDto.cs` -- DTO for non-item scrap debris: `Vector2 Position`, `Guid MaterialId`, `double Mass`, `double GameSecondsCreated` (Q20, Q24)

**Files to modify:**
- `CoreGameEngine/Models/GameSettings.cs` -- reference `ScrapCleanupGameSeconds` (already added in Task 2.1)
- `CoreGameEngine/Items/Persistence/Dto/ItemDto.cs` -- `IsScrap` and `GameSecondsCreated` already added in Task 3.1

**Key decisions:** Q1 (overweight triggers destruction), Q2 (furniture destruction spills contents), Q11 (scrap model -- weight halved, 90% yield), Q23 (1 game-day cleanup), R1 (destruction event pipeline), R7 (scrap reprocessing), R10 (container scrap saves as ItemDto with IsScrap), P6 (IsScrap flag), P13 (scrap cleanup tracking)

**Acceptance criteria:**
- Overweight container is destroyed, contents ejected from all compartments, scrap created
- Scrap has `IsScrap = true`, same `MaterialId`, weight = 50% of original
- Scrap auto-cleaned after 86400 game-seconds via `ScrapCleanupService`
- `ScrapProcessingRecipe` yields 90% material recovery
- `ScrapPlacedObjectDto` exists for non-item debris
- Nested container destruction cascades weight changes to parent (at insertion time only, Q15)

---

## Phase 4 -- Creature Model: Hand Slots, Corpse System, PlacedObject Services

**Migration steps covered:** 8, 9, 10
**Theme:** Rework how creatures carry items (hand slots), how death works (corpse = dead creature), how objects exist in the world (PlacedObject with deferred content), and the pickup service.
**Risk:** Medium. Touches creature model, monster DTOs, and world object system.

---

### Task 4.1 -- Hand Slots + HandSlotDto

**Migration step:** 8 (Q5, Q12, Q18, P3, P10)

**Overview:** Replace the body-container concept with hand slots. Each creature has N hand slots (species-driven). A hand holds either an equipped item or a held item, never both. Create `HandSlotDto` for persistence.

**Files to create:**
- `CoreGameEngine/Physical/HandSlot.cs` -- `int SlotIndex`, `EntityId? EquippedItemId` (weapon/tool), `EntityId? HeldItemId` (loose item being carried), validation (cannot have both simultaneously)
- `CoreGameEngine/Items/Persistence/Dto/HandSlotDto.cs` -- `int SlotIndex`, `string? EquippedItemId`, `string? HeldItemId` (P3)

**Files to modify:**
- `CoreGameEngine/Physical/CreatureEntity.cs` -- add `List<HandSlot> HandSlots` (count = `SpeciesDefinition.HandCount`)
- `CoreGameEngine/Items/Persistence/Dto/CharacterDto.cs` -- add `HandSlotDto[] HandSlots` (P3)
- `CoreGameEngine/Models/Character.cs` -- integrate hand slot access
- `CoreGameEngine/Monsters/MonsterInstance.cs` -- add hand slots for monsters. Monster DTO gains `HandSlotDto[]` (P3).

**Key decisions:** Q5 (hands only, no pockets), Q12 (species-driven count), Q18 (hand slot model -- 0 hands = cannot hold anything), P3 (HandSlotDto persistence), P10 (hand slot DTO structure)

**Acceptance criteria:**
- Creature hand count matches `SpeciesDefinition.HandCount`
- A hand slot rejects simultaneous equip + hold
- Species with 0 hands cannot hold/equip anything
- Hand slots persist through save/load via `HandSlotDto`
- Both `CharacterDto` and `MonsterInstanceDto` include `HandSlotDto[]`

---

### Task 4.2 -- Corpse = Dead Creature + DeathState + DecayStage + CorpseDecayService + MonsterInstanceDto Expansion

**Migration step:** 9 (Q9, Q13, Q85, P1, P9)

**Overview:** Corpses become dead creatures -- no separate `CorpseEntity`. Add death and decay state to creature model. Create `CorpseDecayService`. `MonsterInstanceDto` gains death/decay fields. `CorpseEntityDto` will be eliminated later (Task 10.3).

**Files to create:**
- `CoreGameEngine/Physical/DeathState.cs` -- `bool IsDead`, `double DeathGameTime` (game-seconds when died, from `GameTimeService.TotalGameSeconds` -- NOT `TimeSinceDeathGameSeconds`), `DecayStage Stage` (Fresh/Rotten/Skeleton), `float FacingAngleAtDeath`, `uint BloodColorPacked`, `string? CauseOfDeath` (Q85 -- persisted for death screen, obituary, post-mortem review)
- `CoreGameEngine/Physical/DecayStage.cs` -- enum: `Fresh`, `Rotten`, `Skeleton`
- `CoreGameEngine/Services/CorpseDecayService.cs` -- advances `DecayStage` based on game time elapsed since `DeathGameTime`, gated behind `CanCorpsesRot` setting (Q9). Timing: Fresh->Rotten = 3 game-days, Rotten->Skeleton = 60 game-days (Q13). Uses `GameTimeService` for elapsed time (not real time).

**Files to modify:**
- `CoreGameEngine/Physical/CreatureEntity.cs` -- add `DeathState? DeathState` property
- `CoreGameEngine/Monsters/MonsterInstance.cs` -- add death/decay fields, remove any separate corpse concept (P1)
- Monster DTO (in `MonsterInstance.cs` or separate) -- add `bool IsDead`, `double? DeathGameTime`, `int? DecayStage` (0=Fresh, 1=Rotten, 2=Skeleton), `float? FacingAngleAtDeath`, `uint? BloodColorPacked`, `string? CauseOfDeath` (P9)
- `CoreGameEngine/Monsters/MonsterService.cs` -- add `IsDead` filter to all active-creature queries so dead monsters (corpses) are excluded from AI, spawning counts, and targeting logic (GAP-12)

**Key decisions:** Q9 (corpses decay), Q13 (Fresh-3d-Rotten-60d-Skeleton), Q85 (persist cause-of-death), P1 (corpse = dead creature DTO), P9 (MonsterInstanceDto expansion)

**Acceptance criteria:**
- A dead monster is still a `MonsterInstance` with `DeathState.IsDead = true`
- `DeathState.DeathGameTime` stores the absolute game-second of death (not elapsed time)
- `DeathState.CauseOfDeath` stores attribution string for death screen
- `CorpseDecayService` advances stages when `CanCorpsesRot = true`
- No separate `CorpseEntity` concept in new code
- `MonsterInstanceDto` round-trips death/decay fields

---

### Task 4.3 -- PlacedPickupService + HeldBodyPart

**Migration step:** 10 (partial) (Q14, Q17)

**Overview:** Create `PlacedPickupService` as the single entry point for picking up placed objects. Create `HeldBodyPart` -- the type that a severed body-part PlacedObject converts to when picked up.

**Files to create:**
- `CoreGameEngine/Services/PlacedPickupService.cs` -- `bool CanPickup(PlacedObject, CreatureEntity creature)` (validates hands available, weight limit), `bool TryPickup(PlacedObject, CreatureEntity creature)` (converts PlacedObject to `IHoldable`, places into best available container or hand slot via `ItemStorageService`). Single pickup entry point.
- `CoreGameEngine/Physical/HeldBodyPart.cs` -- extends `PhysicalBase`, implements `IHoldable`. Created on pickup when a BodyPart-category `PlacedObject` is picked up. Fields: `BodyPartType PartType`, `string SpeciesId`, `DefinitionId PrimaryMaterialId`, `double SurfaceHardness`. Per Layer 2 diagram -- this converts a PlacedObject to a full held type.

**Files to evaluate:**
- `CoreGameEngine/WorldObjects/DroppedItemEntity.cs` -- full `IDamageable` dropped item class. Evaluate whether this survives as a PlacedObject-category type or is superseded by `AssembledItem` + `IHoldable`. A second lightweight `DroppedItemEntity` also exists inside `CoreGameEngine/Monsters/WorldEntity.cs` (EntityId only). Consolidate both into the `PlacedObject` model during this task (GAP-02). See also Task 10.3.

**Key decisions:** Layer 5 diagram (PlacedPickupService), Layer 2 diagram (HeldBodyPart)

**Acceptance criteria:**
- `PlacedPickupService.CanPickup` validates creature has available hands
- `PlacedPickupService.TryPickup` converts PlacedObject to appropriate held type
- `HeldBodyPart` implements `IHoldable` and extends `PhysicalBase`
- Picking up a severed limb PlacedObject creates a `HeldBodyPart`

---

### Task 4.4 -- PlacedExamineService + PlacedObjectDetail + DeferredContentGeneratorRegistry + IDeferredContentGenerator

**Migration step:** 10 (Q14, Q17, Q19, Q42, Q50, Q57, P7, R17, S4/R25)

**Overview:** Build `PlacedExamineService` for read-only examination. Build deferred content system with `DeferredContentGeneratorRegistry` and `IDeferredContentGenerator` interface.

**Files to create:**
- `CoreGameEngine/Services/PlacedExamineService.cs` -- `PlacedObjectDetail Examine(PlacedObject)` returns read-only detail (name, weight, material -- Q14). `void HydrateDeferred(PlacedObject)` -- delegates to `DeferredContentGeneratorRegistry` for first-interaction hydration (Q42). After hydration, `IsDeferredContent = false` and contents persist normally (Q50).
- `CoreGameEngine/WorldObjects/PlacedObjectDetail.cs` -- value object: `string FullName`, `double Weight`, `string MaterialName`. Feature-driven expansion (Q14, Q19).
- `CoreGameEngine/WorldObjects/DeferredContentGeneratorRegistry.cs` -- registry mapping container type to `IDeferredContentGenerator`. All generators register eagerly at application startup (Q57) -- fail-fast if a required generator is missing. Extensible for new container types.
- `CoreGameEngine/WorldObjects/IDeferredContentGenerator.cs` -- interface: `void GenerateContents(PlacedObject container)`. Implemented by specific content generators (dungeon chests, etc.). Generates context-appropriate contents (dungeon level, difficulty, loot tables).

**Files to modify:**
- `CoreGameEngine/WorldObjects/PlacedObject.cs` -- ensure `IsDeferredContent` flag is functional, link to generator for first-interaction hydration (Q42, Q50)
- Persistence layer -- `IsDeferredContent` saved as boolean on `ItemDto`, no pre-generated contents (Q50)

**Key decisions:** Q14 (examine shows name/weight/material), Q17 (scrap red X overlay), Q19 (deferred item detail), Q42 (deferred hydration), Q50 (save flag only), Q57 (eager registration), S4/R25 (deferred content pattern), R17 (dungeon containers are lightweight)

**Acceptance criteria:**
- `PlacedExamineService.Examine()` returns name, weight, material
- Deferred containers generate contents on first interaction, not at creation
- `DeferredContentGeneratorRegistry` fails fast if a required generator is missing at startup
- `IDeferredContentGenerator` interface exists and is extensible
- `IsDeferredContent = true` containers persist without pre-generated contents
- After hydration, contents persist normally

---

## Phase 5 -- Organ System + Body-Part Equipment

**Migration steps covered:** 11, 12
**Theme:** Add organ containment to body parts and replace the rigid `EquipmentSlot` enum with body-part-based equipment. This is the LARGEST phase.
**Risk:** HIGH. Step 12 is the single largest change in the entire migration. Equipment touches almost every gameplay system.

---

### Task 5.1 -- Organ System + BodyPartDto Expansion

**Migration step:** 11 (Q36, Q45, R11, P15)

**Overview:** Organs become child body parts. Each organ has a parent body part and species-specific definitions. Update `BodyPartDto` with organ persistence fields.

**Files to modify:**
- `CoreGameEngine/Physical/Components/BodyPartComponent.cs` -- add:
  - `Guid? ParentBodyPartId` (null for root parts like Head, Torso)
  - `List<Guid> ChildOrganIds` (organs contained within this part)
  - `float? OrganHealth` (for organ body parts)
  - `string? OrganType` (for organ body parts -- "Heart", "Brain", etc.)
- `CoreGameEngine/Physical/Species/SpeciesDefinition.cs` -- already gains `List<OrganDefinition>` in Task 2.3
- `CoreGameEngine/Physical/Species/SpeciesBodyGenerator.cs` -- generate organ body parts as children during body assembly. e.g. Head -> [Brain, Eyes], Torso -> [Heart, Lungs x2, Liver, Kidneys x2, Stomach]. Organ count is species-defined.
- `CoreGameEngine/Items/Persistence/Dto/BodyPartDto.cs` -- add `string? ParentBodyPartId` (P15), `List<string>? ChildOrganIds` (P15), `float? OrganHealth` (P15), `string? OrganType` (P15). Organs are stored as additional entries in the body parts list with `ParentBodyPartId` linking to containing body part.

**Key decisions:** Q36 (both containment + wound depth), Q45 (species-defined organ count), R11 (organ system design), P15 (organ persistence)

**Acceptance criteria:**
- Organs are `BodyPartComponent` instances with `ParentBodyPartId` pointing to their containing body part
- `ChildOrganIds` on a body part lists its contained organs
- Species body generator creates organs per `OrganDefinition`
- Organ hierarchy validates correctly via `SpeciesDataValidator`
- `BodyPartDto` round-trips organ fields through serialisation
- Organ body parts appear in the same body parts list as external parts

---

### Task 5.2 -- Body-Part Equipment System + WornItemEntry + WornItemEntryDto + EquipService + EquipResult

**Migration step:** 12 (Q32, Q48, G7, R21, P10, P16)

**Overview:** Replace `EquipmentSlot` enum with body-part-based equipment. `BodyPartComponent` gains `WornItems` and `HeldItemId`. Create `EquipService`, `WornItemEntry`, `WornItemEntryDto`, `EquipResult`.

**Files to create:**
- `CoreGameEngine/Physical/Equipment/WornItemEntry.cs` -- `EntityId ItemId` (the worn item's ID), `EntityId ItemPartId` (the specific armour part covering this body part -- S3/R24 for intact-check), `int LayerIndex` (0 = innermost, higher = outermost), `string MaterialCategory` (Cloth, Leather, Metal, etc.)
- `CoreGameEngine/Physical/Equipment/EquipService.cs` -- equip/unequip logic using body part wear capabilities. Validates layer slots. Manages hand slot equipped items. Three equip modes (Individual, Separable, Inseparable -- added in Task 6.2). Full wear layer validation (added in Task 6.1).
- `CoreGameEngine/Physical/Equipment/EquipResult.cs` -- result value object for equip/unequip operations (success, failure reason, etc.)
- `CoreGameEngine/Items/Persistence/Dto/WornItemEntryDto.cs` -- `string ItemId`, `string ItemPartId`, `int LayerIndex`, `string MaterialCategory` (P16). Replaces `EquipmentDto` for body-part equipment.

**Files to modify:**
- `CoreGameEngine/Physical/Components/BodyPartComponent.cs` -- add:
  - `List<WornItemEntry> WornItems` (items currently worn on this body part -- Q32)
  - `EntityId? HeldItemId` (only for holdable body parts -- Hand)
  - `float AimedStrikePenalty` (Q84 -- penalty data lives on BodyPartComponent definition)
- `CoreGameEngine/Items/Persistence/Dto/BodyPartDto.cs` -- add `List<WornItemEntryDto>? WornItems` (P16)
- All callers of `Equipment.Equip(slot, item)` -- migrate to `EquipService.Equip(bodyPart, item)`
- `CoreGameEngine/Commands/EquipmentCommands.cs` + handlers -- update to use `EquipService` and body part targeting

**Key decisions:** Q32 (WornItems on body part), Q48 (data-driven wear capabilities), Q84 (AimedStrikePenalty on BodyPartComponent), G7 (EquipmentSlot too rigid), R21 (body-part binding), P10 (EquipmentDto restructure), P16 (WornItemEntryDto)

**Acceptance criteria:**
- Equipment binds to `BodyPartComponent` instances, not abstract slots
- `WornItemEntry` includes `ItemPartId` for per-part intact-check
- `EquipService` enforces wear capabilities from species definition
- `BodyPartComponent.AimedStrikePenalty` is populated from species data
- `WornItemEntryDto` correctly serialises/deserialises on `BodyPartDto`
- All existing equip/unequip flows use the new system
- `EquipmentSlot` enum is no longer used in gameplay code (may still exist temporarily)

---

## Phase 6 -- Wear Layers, Equip Modes, Rings, Armour Coverage, Weapon Penetration

**Migration steps covered:** 13, 14, 15, 16, 17
**Theme:** Build the full equipment layering system, equip modes, ring configuration, armour coverage model, and weapon penetration modifiers.
**Risk:** Medium-High. Complex rule interactions between wear layers, equip modes, and armour coverage.

---

### Task 6.1 -- Wear Layer System + MaterialDefinition + MaterialCategoryGroup + WearLayerConfig

**Migration step:** 13 (Q34, Q38, Q46, Q55, Q59, Q61, Q63, S5/R26, S8/R29, S10/R31)

**Overview:** Build the wear layer system with fixed slot costs (Light=1, Medium=2, Heavy=3), configurable `MaxWearSlots`, and equip/unequip ordering rules. Create `MaterialDefinition` with `MaterialCategoryGroup`.

**Files to create:**
- `CoreGameEngine/Items/Materials/MaterialCategoryGroup.cs` -- enum: `LightLayer` (SlotCost=1, LayerOrder=1), `MediumLayer` (SlotCost=2, LayerOrder=2), `HeavyLayer` (SlotCost=3, LayerOrder=3). No "all remaining" concept (Q59). `int LayerOrder` for data-driven ordering (S10).
- `CoreGameEngine/Items/Materials/MaterialDefinition.cs` -- each material declares its `MaterialCategoryGroup` and fixed `SlotsConsumed` (1/2/3). `int LayerOrder` for data-driven equip/unequip ordering (S10). **This is the new Layer 4 class** (Q55, Q59, S10).
- `CoreGameEngine/Physical/Equipment/WearLayerConfig.cs` -- per-material wear layer configuration. LightLayer (cloth)=1 slot, MediumLayer (leather)=2, HeavyLayer (metal)=3. Fixed costs (Q59). Moved to MaterialDefinition (Q55).

**Files to modify:**
- `CoreGameEngine/Items/Definitions/MaterialDef.cs` -- add `MaterialCategoryGroup CategoryGroup` with `SlotsConsumed` and `LayerOrder`
- `CoreGameEngine/Physical/Equipment/EquipService.cs` -- enforce innermost-first equip order (S5), strict reverse unequip (Q61 -- outermost-first, no auto-cascade, player removes manually), slot cost calculation, `LayerOrder` integer comparison (S10). Severance exception bypasses equip order (Q61).
- `CoreGameEngine/Physical/Species/BodyPartWearCapability.cs` -- `MaxWearSlots` already configurable per species/body part (Q63, S8)

**Key decisions:** Q55 (material-based categories), Q59 (fixed costs 1/2/3, MaxWearSlots=6), Q61 (strict reverse unequip), Q63 (configurable MaxWearSlots), S5/R26 (innermost-first), S10/R31 (LayerOrder integer)

**Acceptance criteria:**
- `MaterialDefinition` exists with `MaterialCategoryGroup` and `LayerOrder`
- Cloth (1) + Leather (2) + Metal (3) = 6 slots consumed (full for default MaxWearSlots=6)
- EquipService rejects equipping lighter layer on top of heavier
- Unequip rejects removing inner layer while outer layer is present
- Severance exception bypasses equip order (Q61)
- Dragon torso can have MaxWearSlots=9, fairy arm=3

---

### Task 6.2 -- Three Equip Modes + EquipMode Enum

**Migration step:** 14 (Q43, Q53, R16)

**Overview:** Add `EquipMode` enum and lifecycle rules for Individual, Separable, and Inseparable items.

**Files to create:**
- `CoreGameEngine/Physical/Equipment/EquipMode.cs` -- enum: `Individual` (equip each part separately), `Separable` (equip as one action, can unstrap individual parts later), `Inseparable` (equip as one action, cannot separate without breaking -- severing rips the item)

**Files to modify:**
- `CoreGameEngine/Items/Instances/ItemInstance.cs` -- add `EquipMode EquipMode` property. The equip mode is defined on the item's assembly, not per-part.
- `CoreGameEngine/Physical/Equipment/EquipService.cs` -- handle equip mode rules:
  - Individual: equip each part one-by-one
  - Separable: equip as one action, parts can be individually removed later
  - Inseparable: equip as one action, parts cannot be separated without breaking. Inseparable with missing parts still equippable (Q53). Severing rips the item -- severed section detaches, remainder stays but item is damaged (Q43).

**Key decisions:** Q43 (three modes), Q53 (inseparable with missing parts still equippable), R16 (lifecycle rules)

**Acceptance criteria:**
- `EquipMode` enum exists with all three values
- Inseparable armour with destroyed parts can still be equipped (Q53)
- Separable items can be broken down into individual parts
- Individual items are equipped one-by-one
- `EquipMode` persisted on `ItemDto` (already added in Task 3.1)

---

### Task 6.3 -- Per-Finger Ring Configuration

**Migration step:** 15 (Q47, R19)

**Overview:** Fingers are `BodyPartComponent` instances with `MaxRings` in their wear capability.

**Files to modify:**
- `CoreGameEngine/Physical/Species/BodyPartWearCapability.cs` -- `MaxRings` already present from Task 2.3. Ensure per-finger body part configuration works.
- `CoreGameEngine/Physical/Equipment/EquipService.cs` -- ring equip logic targeting finger body parts
- Species JSON data -- define finger body parts with ring capabilities

**Key decisions:** Q47 (per-finger rings), R19 (finger body parts with MaxRings)

**Acceptance criteria:**
- Rings equip to finger body parts, not a generic "ring slot"
- Species definition controls how many rings per finger
- EquipService validates ring capacity per finger

---

### Task 6.4 -- Armour Coverage Model + ArmourPartCoverage + ArmourPartCoverageDto

**Migration step:** 16 (Q33, Q35, Q39, G2, G6, R15, S3/R24, P18)

**Overview:** Build `ArmourPartCoverage` mapping armour item parts to body parts. Create `ArmourPartCoverageDto` for persistence. Per-part degradation to scrap.

**Files to create:**
- `CoreGameEngine/Physical/Equipment/ArmourPartCoverage.cs` -- `EntityId ItemPartId` (S3/R24 for intact-check), `EntityId BodyPartId`, `float CoveragePercent`, `float ThicknessAtPart`, `float Durability`, `float MaxDurability`. Per-part degradation: zero durability = destroyed = scrap (G6).
- `CoreGameEngine/Items/Persistence/Dto/ArmourPartCoverageDto.cs` -- `string BodyPartId`, `float CoveragePercent`, `float ThicknessAtPart`, `float CurrentDurability`, `float MaxDurability` (P18). Nested in `ItemDto`.

**Files to modify:**
- `CoreGameEngine/Items/Instances/ItemInstance.cs` -- add `List<ArmourPartCoverage>? ArmourCoverage` for armour items
- `CoreGameEngine/Physical/Equipment/EquipService.cs` -- apply armour coverage entries when equipped, detect held shields (Q35 -- shields are held, not worn)
- `CoreGameEngine/Items/Persistence/Dto/ItemDto.cs` -- add `List<ArmourPartCoverageDto>? ArmourCoverage` (P18)

**Key decisions:** Q33 (multi-part coverage), Q35 (shields are held), Q39 (multi-part armour per-part degradation), G2 (armour system minimal), G6 (armour degradation to scrap), R15 (per-part durability), S3/R24 (ItemPartId for intact-check), P18 (ArmourPartCoverageDto)

**Acceptance criteria:**
- Chainmail covers torso + arms with different `CoveragePercent` per body part
- Per-part durability: zero durability = destroyed = scrap (G6)
- Inseparable armour with destroyed parts has coverage gaps but remains equippable (Q53)
- Held shields provide `ArmourPartCoverage` entries (Q35)
- `ArmourPartCoverageDto` serialises correctly on `ItemDto`

---

### Task 6.5 -- Weapon Penetration Modifiers

**Migration step:** 17 (Q44, R14, R20)

**Overview:** Add weapon type depth modifiers for wound depth calculations.

**Files to modify:**
- Weapon definition or `AttackDefinition` -- add `float PenetrationModifier`, `float BoneDamageModifier`
- Species/material data -- ensure tissue hardness values exist for penetration calculations

**Key decisions:** Q44 (weapon type affects organ targeting), R14 (depth modifiers), R20 (per-weapon-type data-driven)

**Acceptance criteria:**
- Spear (piercing) has positive depth modifier -- easier to reach organs
- Sword (slashing) has negative depth modifier -- harder to reach deep
- Mace (blunt) has bone damage bonus
- Modifiers are data-driven per weapon type, not hard-coded

---

## Phase 7 -- Combat Pipeline: The 4-Service Architecture

**Migration steps covered:** 18, 19, 20, 21, 22
**Theme:** Build the entire combat resolution system -- the 9-step damage pipeline with standalone calculation services, outcome processor, severance cascade, combat orchestrator, and environmental damage placeholder.
**Risk:** HIGH. This is the second-largest phase. Replaces the existing combat calculation system entirely.

---

### Task 7.1 -- DamagePipelineService + DamageReport + Standalone Calculation Services + Pipeline Steps

**Migration step:** 18 (Q62, Q64, Q67, Q73, G5, R18, S2/R23, S7/R28, S9/R30)

**Overview:** Build the 9-step damage pipeline as a pure calculation service. Create standalone calculation services (`ArmourResolutionService`, `TissueDepthService`, `WoundDepthService`) as independent services used as pipeline steps. Returns `DamageReport` value object with full field list. Object pooling for DamageReport. Configurable step chain via `PipelineStepConfig`.

**Files to create:**
- `CoreGameEngine/Combat/Pipeline/DamagePipelineService.cs` -- orchestrates 9 steps, pure calculation (Q62, S9/R30), reads live state directly (Q67, no pre-snapshot), returns `DamageReport`. No side effects. Single-threaded (Q64).
- `CoreGameEngine/Combat/Pipeline/DamageReport.cs` -- value object capturing ALL pipeline step outcomes. **Full field list from analysis Section 3.9:**
  - `BodyPartComponent HitBodyPart` (from HitLocation step)
  - `double DamageAfterArmour` (from ArmourResolution step)
  - `WoundSeverity WoundSeverityResult` (from Wound step)
  - `double PenetrationDepth` (from TissueDepth step -- surface/flesh/bone/organ-reach)
  - `List<BodyPartComponent> OrgansHit` (from OrganDamage step)
  - `List<InjuryEffect> InjuryEffectsTriggered` (from InjuryEffect step)
  - `bool IsLethal` (from CriticalInjury step)
  - `List<DeathTimer> DeathTimersStarted` (from CriticalInjury step)
  - `List<ArmourBreakEntry> ArmourBreakEntries` (from ArmourResolution step -- S7/R28)
  - `double BleedRateChange` (from Bleed step)
  Pooled via `Stack<DamageReport>` (Q58, Q64). Enables combat log, damage preview, unit testing.
- `CoreGameEngine/Combat/Pipeline/DamageReportPool.cs` -- `Stack<DamageReport>` pool, single-threaded (Q64). `Acquire()` / `Return()` methods.
- `CoreGameEngine/Combat/Pipeline/PipelineStepConfig.cs` -- boolean flags per step. Fields: `bool SkipHitLocation` (default false), `bool SkipArmourResolution` (default false), `BodyPartComponent? TargetPart` (explicit target when HitLocation skipped). Static factories: `PipelineStepConfig.CombatDefault` (all 9 enabled), `PipelineStepConfig.Environmental(targetPart)` (skip HitLocation + ArmourResolution).
- `CoreGameEngine/Combat/Pipeline/ArmourBreakEntry.cs` -- `EntityId BrokenPartId`, `EntityId ArmourItemId`, `Guid MaterialId`, `List<EntityId> ExposedBodyParts` (which body parts are now exposed -- S7/R28). Does NOT create scrap -- that is CombatOutcomeProcessor's job.
- **Standalone calculation services (each is its own service, not just a pipeline step class):**
  - `CoreGameEngine/Combat/Pipeline/ArmourResolutionService.cs` -- **pure calculation (Q62), reads live state (Q67).** Resolves worn armour at hit location, calculates damage reduction and durability loss, reports breaks via `ArmourBreakEntry`. Does NOT create scrap or update equipment -- just reports.
  - `CoreGameEngine/Combat/Pipeline/TissueDepthService.cs` -- resolves tissue layer penetration using tissue-material mapping (Q4). `ResolvePenetration(BodyPartComponent part, WoundSeverity severity, WeaponType weaponType)` -> `PenetrationDepth` (surface, flesh, bone, organ-reach). Weapon type modifier (Q44): piercing = high bonus, slashing = moderate, blunt = low but fracture chance.
  - `CoreGameEngine/Combat/Pipeline/WoundDepthService.cs` -- determines penetration depth with weapon-type modifiers (Q44, R14, R20). `RollOrganHit(BodyPartComponent externalPart, PenetrationDepth depth)` -> `BodyPartComponent?` (organ hit or null). Uses `ChildOrganIds`, organ size factor, weapon penetration bonus.
- **Pipeline step implementations (one class per step, each wraps/delegates to a service):**
  - `CoreGameEngine/Combat/Pipeline/Steps/HitLocationStep.cs` -- integrates existing `HitLocationService`
  - `CoreGameEngine/Combat/Pipeline/Steps/ArmourResolutionStep.cs` -- delegates to `ArmourResolutionService`
  - `CoreGameEngine/Combat/Pipeline/Steps/WoundStep.cs` -- integrates existing `WoundService`
  - `CoreGameEngine/Combat/Pipeline/Steps/TissueDepthStep.cs` -- delegates to `TissueDepthService`
  - `CoreGameEngine/Combat/Pipeline/Steps/WoundDepthStep.cs` -- delegates to `WoundDepthService`
  - `CoreGameEngine/Combat/Pipeline/Steps/OrganDamageStep.cs` -- organ targeting via wound depth and `ChildOrganIds`
  - `CoreGameEngine/Combat/Pipeline/Steps/InjuryEffectStep.cs` -- lookup injury effects (delegates to `InjuryEffectService` created in Phase 8)
  - `CoreGameEngine/Combat/Pipeline/Steps/CriticalInjuryStep.cs` -- delegates to `CriticalInjuryService` (created in Phase 8)
  - `CoreGameEngine/Combat/Pipeline/Steps/BleedStep.cs` -- integrates existing `BleedService`

**Files to modify:**
- `CoreGameEngine/Physical/Body/HitLocationService.cs` -- adapt to be callable as pipeline step
- `CoreGameEngine/Physical/Body/WoundService.cs` -- adapt to be callable as pipeline step
- `CoreGameEngine/Physical/Body/BleedService.cs` -- adapt to be callable as pipeline step

**Key decisions:** Q62 (pipeline is pure calculation), Q64 (single-threaded pool), Q67 (live state reads, no snapshot), Q73 (configurable steps), G5 (full pipeline needed), S2/R23 (DamageReport captures all results), S7/R28 (ArmourBreakEntry), S9/R30 (pipeline has zero side effects)

**Acceptance criteria:**
- `ResolveDamage` returns a `DamageReport` with NO side effects
- `DamageReport` has all 10+ fields from the analysis
- `ArmourResolutionService`, `TissueDepthService`, `WoundDepthService` exist as standalone services
- All 9 steps execute for combat, reduced set for environmental via `PipelineStepConfig`
- `PipelineStepConfig` controls which steps run with static factories
- DamageReport pool acquires/returns without allocation in steady state
- Pipeline is independently testable

---

### Task 7.2 -- CombatOutcomeProcessor

**Migration step:** 19 (Q62, Q65, Q66, S9/R30, S13/R34, S14/R35)

**Overview:** Build the service that consumes `DamageReport` and performs ALL side effects. Supports single and batch processing.

**Files to create:**
- `CoreGameEngine/Combat/CombatOutcomeProcessor.cs` -- `ProcessOutcome(CreatureEntity target, DamageReport report, CombatSource source)` and `ProcessBatch(CreatureEntity target, List<DamageReport> reports, CombatSource source)`. **Side effects performed:**
  - Applies armour durability changes from `DamageReport`
  - Creates scrap PlacedObjects from `ArmourBreakEntry` list
  - Removes broken worn items via `EquipService`
  - Applies wounds and injury effects to creature
  - Starts death timers from `DamageReport.DeathTimersStarted`
  - Fires UI events with `CombatSource` attribution (S13)
  - Delegates severance to `SeveranceService` when `DamageReport.WoundSeverityResult = Severed` (Q65, S11)
  - Consumes `SeveranceReport` (S14) for UI event consolidation
  - Routes scrap from `SeveranceReport.WornItemsAsScrap` to `ScrapCleanupService`
  - Batch processing consolidates UI events: single status update, summary log, batched notifications (Q66)

**Key decisions:** Q62 (outcome processor owns side effects), Q66 (batch processing with consolidated UI), S9/R30 (calculation vs mutation separation), S13/R34 (CombatSource attribution), S14/R35 (SeveranceReport consumption)

**Acceptance criteria:**
- Single DamageReport processing applies all side effects correctly
- Batch processing consolidates UI events (single status update, summary log)
- Severance is delegated to SeveranceService (not inline)
- CombatSource flows through for attribution
- Scrap from armour breaks is created as PlacedObjects

---

### Task 7.3 -- SeveranceService + SeveranceReport + Supporting Value Objects

**Migration step:** 20 (Q65, Q69, Q72, Q75, Q76, S11/R32, S14/R35, S16/R37, Q81)

**Overview:** Build the severance cascade service. Create all supporting value objects: `SeveranceReport`, `OrganDestroyedEntry`, `ScrapEntry`, `WornItemSurvivedEntry`.

**Files to create:**
- `CoreGameEngine/Combat/SeveranceService.cs` -- `SeveranceReport ProcessSeverance(CreatureEntity target, BodyPartComponent severedPart)`. **4-step algorithm from analysis Section 3.9:**
  1. Detach all worn items on severed part (bypasses unequip-order Q61). For Separable: parts below sever point detach with limb, parts above stay on body (Q39). For Inseparable: severing rips the item (Q43). Armour converted to scrap via ContainerDestructionService pattern (Q75 -- same material, IsScrap, weight halved). Non-armour items (rings, amulets) survive intact (S16).
  2. Destroy child organs of severed part (cascades through `ChildOrganIds`). Each destroyed organ triggers its own consequences (death timer, stat loss).
  3. Apply bleed rate spike (data-driven per species and body part type, Q72). Defined in `SpeciesDefinition.SeveranceBleedRates`. Zero bleed rate skip (Q76 -- golem stone arm, `SeveranceReport.BleedRateApplied = 0`).
  4. Convert severed limb to single PlacedObject (Q69). Category: BodyPart. Limb and attached worn items stay together. Scrap is reprocessable in processing scene (Q81) -- same path as container scrap (R7).
- `CoreGameEngine/Combat/SeveranceReport.cs` -- value object:
  - `BodyPartComponent SeveredPart` (which body part was severed)
  - `List<OrganDestroyedEntry> OrgansDestroyed` (which organs cascaded, consequences)
  - `List<ScrapEntry> WornItemsAsScrap` (armour items converted to scrap -- S16)
  - `List<WornItemSurvivedEntry> SurvivingItems` (non-armour items intact -- S16)
  - `double BleedRateApplied` (magnitude of bleed spike, 0 if skipped Q76)
  - `PlacedObject CreatedPlacedObject` (the severed limb on the floor)
- `CoreGameEngine/Combat/OrganDestroyedEntry.cs` -- `BodyPartComponent Organ`, `string OrganType`, `bool TriggersInstantDeath`, `double? DeathTimerSeconds`
- `CoreGameEngine/Combat/ScrapEntry.cs` -- `Guid MaterialId`, `double ScrapMass` (original mass * 0.5), `bool IsScrap = true`. Same pattern as ContainerDestructionService scrap (Q75).
- `CoreGameEngine/Combat/WornItemSurvivedEntry.cs` -- `EntityId ItemId`, `string ItemName`. Non-armour items that survived severance (rings, amulets -- S16).

**Key decisions:** Q65 (separate service), Q69 (single PlacedObject), Q72 (data-driven bleed per species/body part), Q75 (armour to scrap), Q76 (zero bleed skip), Q81 (scrap reprocessable), S11/R32 (SeveranceService isolation), S14/R35 (SeveranceReport pattern), S16/R37 (scrap/surviving split)

**Acceptance criteria:**
- Severing an arm creates one PlacedObject containing the arm + attached items
- Armour on severed limb becomes scrap (weight halved)
- Rings/amulets survive intact on the PlacedObject
- Bleed spike uses species-specific `SeveranceBleedRate` (zero = no bleed)
- `SeveranceReport` contains all cascade outcomes including `OrganDestroyedEntry` list
- `ScrapEntry` and `WornItemSurvivedEntry` value objects exist

---

### Task 7.4 -- CombatService Orchestrator + CombatSource + CombatTarget

**Migration step:** 21 (Q68, Q70, Q71, Q74, Q77, Q79, Q80, Q82, Q84, Q86, S12/R33, S13/R34, S15/R36)

**Overview:** Build the thin CombatService orchestrator -- single entry point for all combat. Create `CombatSource` and `CombatTarget` value objects.

**Files to create:**
- `CoreGameEngine/Combat/CombatService.cs` -- thin orchestrator. **Two public methods:**
  - `ResolveCombat(CombatTarget target, CombatSource source)` -- single hit. Flow: `DamageReport report = DamagePipelineService.ResolveDamage(target, attack)` -> `CombatOutcomeProcessor.ProcessOutcome(target, report, source)` -> `DamageReportPool.Return(report)`
  - `ResolveCombatBatch(List<CombatTarget> targets, CombatSource source)` -- multi-target AoE (Q71). For each target: collect `List<DamageReport>`, call `CombatOutcomeProcessor.ProcessBatch`, return reports to pool. Cross-target UI consolidation.
  Combat only (Q70) -- no fall/poison/environmental. Manages DamageReport pool lifecycle.
- `CoreGameEngine/Combat/CombatSource.cs` -- enum or tagged union: `CreatureSource` (attacker entity), `TrapSource` (trap entity), `EnvironmentalCombatSource` (spike pit -- still combat). Self-inflicted support (Q77 -- `CombatSource.Attacker = target`). AI self-target guard prevents self-retaliation. XP attribution skipped for self-damage. No special AI behaviour on self-damage (Q82).
- `CoreGameEngine/Combat/CombatTarget.cs` -- value object: `CreatureEntity Target`, `AttackDefinition Attack`, `BodyPartComponent? ForcedHitLocation` (optional aimed strike -- S15). One entry per attack instance. Multiple entries per creature = multiple attacks (Q74, e.g. dual-wielding). Aimed strike penalty from `BodyPartComponent.AimedStrikePenalty` field (Q84). Spell attacks use `CombatTarget` with spell's `AttackDefinition` (Q80 -- spells can miss, no separate path). Spell `AttackDefinition` shape deferred (Q86).

**Files to modify:**
- Monster AI (`MonsterAI.cs` or similar) -- call `CombatService` instead of `CombatDamageService`/`CombatSwingOrchestrator`. Add self-target retaliation guard (Q77). No special AI behaviour on self-damage (Q82).
- Player combat commands -- route through `CombatService`

**Key decisions:** Q68 (thin orchestrator), Q70 (combat only), Q71 (multi-target), Q74 (multiple attacks per creature), Q77 (self-inflicted), Q79 (aimed strike penalty), Q80 (spells via CombatTarget), Q82 (no special AI self-damage), Q84 (penalty on BodyPartComponent), Q86 (spell shape deferred), S12/R33 (CombatService pattern), S13/R34 (CombatSource), S15/R36 (CombatTarget)

**Acceptance criteria:**
- All combat routes through `CombatService` (AI, player, traps)
- CombatSource identifies attacker for attribution, XP, retaliation
- CombatTarget supports aimed strikes with per-body-part accuracy penalty
- Multi-target batch produces consolidated UI events
- Self-inflicted damage: no AI retaliation, no special behaviour
- Spell attacks flow through CombatTarget with AttackDefinition
- Old `CombatDamageService`/`CombatSwingOrchestrator` no longer called (deleted in Task 10.2)

---

### Task 7.5 -- EnvironmentalDamageService (Placeholder) + EnvironmentalSource

**Migration step:** 22 (Q78, Q83, Q85, Q87, S17/R38)

**Overview:** Create the placeholder service interface and `EnvironmentalSource` value object. NOT implemented -- reserves the concept for future scope.

**Files to create:**
- `CoreGameEngine/Combat/EnvironmentalDamageService.cs` -- interface only (or placeholder class with `NotImplementedException`). **Two method signatures (Q83):**
  - `ApplyInstantDamage(CreatureEntity target, DamagePacket damagePacket, BodyPartComponent targetPart, EnvironmentalSource source)` -- for one-shot damage (fall, spike trap, single lava tick)
  - `ApplyOverTimeDamage(CreatureEntity target, DamagePacket damagePacket, BodyPartComponent targetPart, EnvironmentalSource source, double tickRateGameSeconds)` -- for sustained damage (poison, lava immersion, drowning). Tick lifecycle deferred (Q87).
  Both would call `DamagePipelineService` with reduced `PipelineStepConfig.Environmental(targetPart)`.
- `CoreGameEngine/Combat/EnvironmentalSource.cs` -- value object: `string DamageTypeName` (e.g. "Lava", "Fall", "Poison", "Drowning"), `string? SourceDescription` (optional -- e.g. "the pit trap on level 3"). Used for death log and cause-of-death persistence (Q85). No attacker entity. No XP for environmental deaths. Separate from CombatSource.

**Key decisions:** Q78 (EnvironmentalSource), Q83 (two methods -- instant + over-time), Q85 (cause-of-death persistence), Q87 (tick lifecycle deferred), S17/R38 (placeholder to prevent scope creep)

**Acceptance criteria:**
- Interface/placeholder exists with correct method signatures
- `EnvironmentalSource` value object is complete and usable
- Neither method is implemented -- throws `NotImplementedException` or equivalent
- Cause-of-death persistence path exists (used by `DeathState.CauseOfDeath`)
- Placeholder prevents future CombatService scope creep

---

## Phase 8 -- Injury and Death Systems

**Migration steps covered:** 23, 24
**Theme:** Build the injury effect system and death timer system that give combat consequences meaning.
**Risk:** Medium. Depends on organ system (Phase 5) and combat pipeline (Phase 7).

---

### Task 8.1 -- Injury Effect System + InjuryEffectDefinition + InjuryEffectService

**Migration step:** 23 (Q37, Q40, G3, R12)

**Overview:** Build data-driven `InjuryEffectDefinition` and `InjuryEffectService`. Both immediate and over-time effects. Species-specific effects supported. This service is called by the `InjuryEffectStep` pipeline step (created in Task 7.1).

**Files to create:**
- `CoreGameEngine/Combat/Injuries/InjuryEffectDefinition.cs` -- data-driven per species (Q40). Fields: `string SpeciesId`, plus `List<BodyPartInjuryEffect>` where each entry has: `BodyPartType PartType`, `WoundSeverity MinSeverity` (threshold to trigger effect), `string AffectedStat` (Speed, Strength, Accuracy, etc.), `double Multiplier` (e.g. 0.7 = 30% reduction), `bool Cumulative` (stacks across multiple parts), `string? SpecialEffect` (e.g. "DropHeldItem", "CannotWalk", "InstantDeath", "DeathTimer:5").
- `CoreGameEngine/Combat/Injuries/InjuryEffectService.cs` -- `StatModifierSet ComputeEffects(CreatureEntity creature)`. Loads `InjuryEffectDefinition` for creature's SpeciesId. Scans all body parts and their wound states. Aggregates modifiers: `SpeedMultiplier`, `StrengthMultiplier`, `AccuracyMultiplier`, `AwarenessMultiplier`, `AttackSpeedMultiplier`. Cumulative: both legs injured = worse than one. Severity scaling: scratch = minor, deep wound = major. Special cases: all eyes lost = near-blind (0.1x accuracy). Death effects delegated to `CriticalInjuryService` (Task 8.2).
- Injury effect data files -- JSON definitions for standard injury effects per species

**Key decisions:** Q37 (generic + species-specific), Q40 (immediate + timed effects), G3 (injury effects not implemented), R12 (data-driven effects)

**Acceptance criteria:**
- Destroying a brain triggers immediate death effect via `SpecialEffect`
- Destroying a heart triggers timed death effect via `SpecialEffect`
- Species-specific effects (dragon fire gland) only apply to matching species
- Over-time effects advance with game time
- Effects are cumulative across multiple injured parts
- `InjuryEffectStep` in the pipeline delegates to this service

---

### Task 8.2 -- Death Timer System + DeathTimerDto + CriticalInjuryService

**Migration step:** 24 (Q54, G4, R13, P19)

**Overview:** Build per-vital-organ death timers. Create `CriticalInjuryService`. Create `DeathTimerDto` for persistence. Multiple concurrent timers, shortest wins. Healing deferred.

**Files to create:**
- `CoreGameEngine/Combat/DeathTimer.cs` -- `string OrganType` (e.g. "Heart", "Lungs"), `string Cause` (e.g. "Heart failure", "Lung collapse"), `double RemainingGameSeconds` (countdown to death), `bool IsExpired` (when reaches 0). Updated per tick by `GameTimeService`.
- `CoreGameEngine/Combat/DeathTimerService.cs` -- manages concurrent timers per creature. Brain = 0 (instant death). Heart = configurable minutes (from `OrganDefinition.DeathTimerSeconds`). Updates with game time. Triggers death when any timer expires. Shortest active timer wins.
- `CoreGameEngine/Combat/CriticalInjuryService.cs` -- `void CheckDeathConditions(CreatureEntity creature)`. **Separate from `InjuryEffectService`**. Checks: head severed -> instant death. Brain deep wound or severed -> instant death. Heart destroyed -> death timer from `OrganDefinition.DeathTimerSeconds`. All lungs destroyed -> death timer. Vital organ damage -> death timer or instant based on `IsVital` + `DeathTimerSeconds`. Multiple organ damage -> cumulative effect. Sets `creature.DeathState.IsDead` or starts `DeathTimer` on creature.
- `CoreGameEngine/Items/Persistence/Dto/DeathTimerDto.cs` -- `string OrganType`, `double RemainingGameSeconds`, `bool IsPaused` (P19). Nested in `MonsterInstanceDto` for creatures with active death timers. Only present when vital organs destroyed, null/empty for healthy creatures.

**Files to modify:**
- `CoreGameEngine/Physical/DeathState.cs` -- add `List<DeathTimer> ActiveTimers`
- `CoreGameEngine/Physical/CreatureEntity.cs` -- death check integrates with timer service
- Monster DTO -- add optional `List<DeathTimerDto>? ActiveTimers` (P19)

**Key decisions:** Q54 (healing deferred -- timers run to completion), G4 (death conditions incomplete), R13 (per-vital-organ timers), P19 (DeathTimerDto)

**Acceptance criteria:**
- Destroying a creature's brain = instant death (timer = 0)
- Destroying a creature's heart = timed death (configurable seconds from `OrganDefinition`)
- Multiple concurrent timers -- shortest wins
- No healing/intervention mechanism (Q54 deferred)
- `CriticalInjuryService` is separate from `InjuryEffectService`
- `DeathTimerDto` serialises correctly on `MonsterInstanceDto`
- `CriticalInjuryStep` in the pipeline delegates to this service

---

## Phase 9 -- Equipment Loadouts + Storage Migration + Container Service

**Migration steps covered:** 25, 26
**Theme:** Generate initial equipment for characters and monsters. Migrate item storage from Inventory to containers. Create the higher-level `ContainerService`.
**Risk:** Medium-High. Inventory elimination is a large refactor touching many systems.

---

### Task 9.1 -- Character Initial Equipment + Monster Loadout Generation

**Migration step:** 25 (Q51, Q60)

**Overview:** Players get basic clothes from character JSON. Monsters get randomly generated armour sets at dungeon creation time.

**Files to create:**
- `CoreGameEngine/Monsters/MonsterArmourGenerator.cs` -- generates random armour sets from available materials. Same pattern as existing `MonsterWeaponGenerator`. Generated at dungeon creation, stored per dungeon.
- Character JSON loadout data -- basic clothes definition per character type

**Files to modify:**
- `CoreGameEngine/Monsters/MonsterSpawner.cs` -- call `MonsterArmourGenerator` during dungeon generation
- `CoreGameEngine/Models/Character.cs` -- load initial equipment from JSON data
- `CoreGameEngine/Physical/Species/SpeciesDefinition.cs` -- initial equipment loadout references used here

**Key decisions:** Q51 (players = JSON, monsters = random), Q60 (monster armour at dungeon creation)

**Acceptance criteria:**
- New characters start with basic clothes appropriate to their species
- Each spawned monster has randomly generated armour stored with the dungeon
- Monster armour generation follows the pattern of `MonsterWeaponGenerator`

---

### Task 9.2 -- Storage on Containers + ContainerService + ItemStorageService Updates + InventoryDto Removal

**Migration step:** 26 (Q15, Q21, P4, R9)

**Overview:** Items are owned by container AssembledItems via `CompartmentDto.ContentIds`. Hand-held items tracked by `HandSlotDto`. Create `ContainerService` for higher-level container logic. Update `ItemStorageService`. `Inventory` class and `InventoryDto` will be deleted in Task 10.1.

**Files to create:**
- `CoreGameEngine/Items/Containers/ContainerService.cs` -- higher-level container logic from Layer 5 diagram: `List<IHoldable> GetAllContents(IContainer container)`, `IContainer FindBestContainer(CreatureEntity creature)` (finds best container for a new item), `bool TransferItem(IContainer from, IContainer to, EntityId itemId)`. Search, transfer, and inventory query operations.

**Files to modify:**
- `CoreGameEngine/Models/Character.cs` -- remove `Inventory` property, items accessed through containers and hand slots
- `CoreGameEngine/Items/Persistence/Dto/CharacterDto.cs` -- remove `InventoryDto` reference (Q21)
- `CoreGameEngine/Commands/InventoryCommands.cs` + handlers -- rewrite to use container model
- `CoreGameEngine/Services/ItemStorageService.cs` -- update to container-based storage. Methods: `Store(IContainer, item)`, `TryGet(IContainer, Guid) item`, `Remove(IContainer, Guid) bool` (from Layer 5 diagram).
- `CoreGameEngine/Items/Instances/CharacterItemState.cs` -- remove `InventoryState Inventory` property; migrate any state tracking that used the inventory to container/hand-slot equivalents (GAP-03)
- All systems that access `character.Inventory` -- migrate to container/hand slot queries
- `CoreGameEngine/Items/Persistence/Dto/DroppedItemEntityDto.cs` -- add `double? GameSecondsDropped` for scrap cleanup tracking (P13). Also used for placed furniture position (Q28).

**Material/ResourceChunk storage migration:**
- Materials and ResourceChunks currently live in `InventoryDto`. They need a new home -- either as proper items or as fields on a processing-related container. This is flagged as "TBD" in the analysis (Q21 note) and must be resolved during implementation.

**Key decisions:** Q15 (no nested modification), Q21 (eliminate InventoryDto), P4 (InventoryDto removal), R9 (CompartmentDto.ContentIds pattern)

**Acceptance criteria:**
- `ContainerService` exists with `GetAllContents`, `FindBestContainer`, `TransferItem`
- `ItemStorageService` updated with container-based `Store`/`TryGet`/`Remove`
- All item ownership goes through `IContainer` implementations and hand slots
- Materials/ResourceChunks have a new storage home
- `DroppedItemEntityDto` gains `GameSecondsDropped`
- Save/load works without inventory concept

---

## Phase 10 -- Cleanup: Deletions, Persistence Completion, Composition Refinements

**Migration steps covered:** 27, 28, 29 + all file deletions + persistence completion
**Theme:** Delete all retired code, complete all persistence changes, refine composition model, and do the final hierarchy detachment.
**Risk:** Medium. Large number of deletions but by this point all systems are on the new model.

---

### Task 10.1 -- Delete Retired Equipment and Inventory Code

**Overview:** Delete all retired files that have been replaced by earlier phases. This is the cleanup task.

**Files to delete:**
- `CoreGameEngine/Models/Equipment.cs` -- replaced by `EquipService` + `WornItemEntry` on `BodyPartComponent` (Phase 5). **Note:** `EquipmentSlot` enum is defined inside this same file (not a separate file); deleting `Equipment.cs` removes both (GAP-06).
- `EquipmentDto` (wherever it lives) -- replaced by `WornItemEntryDto` on `BodyPartDto`
- `CoreGameEngine/Models/Inventory.cs` -- replaced by container-based storage (Phase 9). **Note:** `InventoryDto` is a nested class inside `CoreGameEngine/Items/Persistence/Dto/CharacterDto.cs` (not a separate file); it must be removed from `CharacterDto.cs` rather than deleted as a standalone file (GAP-06).

**Files to modify:**
- `CoreGameEngine/Physical/CreatureEntity.cs` -- remove `public Inventory Inventory` and `public Equipment Equipment` properties; these were directly on `CreatureEntity` and must be excised without breaking the hand-slot and container-based replacements already wired in earlier phases (GAP-07)
- `CoreGameEngine/Items/Persistence/Dto/CharacterDto.cs` -- remove the nested `InventoryDto` class and its usages (GAP-06)

**Acceptance criteria:**
- `Equipment.cs` deleted (removes both `Equipment` class and `EquipmentSlot` enum which is nested in the same file)
- Nested `InventoryDto` class removed from `CharacterDto.cs` (it is not a standalone file)
- No `Inventory` class or `InventoryDto` exists
- `CreatureEntity.Inventory` and `CreatureEntity.Equipment` properties removed with no callers remaining
- No compile errors -- all references have been migrated in earlier phases
- All tests pass

---

### Task 10.2 -- Delete Retired Combat Code + SeveredLimbInfo

**Overview:** Delete all old combat code that has been replaced by the 4-service architecture (Phase 7).

**Files to delete:**
- `CoreGameEngine/Services/CombatDamageService.cs` -- **AUDIT REQUIRED before deletion** (GAP-04): this file contains mining-specific methods (`ComputeOreResistance`, `ComputeSwingDamage`, `ComputeSwingInterval`, `GetOreHardness`) that are NOT replaced by `DamagePipelineService`. These mining methods must be migrated to a `MiningDamageService` or the mining scene equivalent before this file is deleted. The creature-combat methods are replaced by `DamagePipelineService` + `CombatOutcomeProcessor`.
- `CoreGameEngine/Services/CombatSwingOrchestrator.cs` -- replaced by `CombatService` orchestrator
- `CoreGameEngine/Services/ICombatSwingOrchestrator.cs` -- interface for the old orchestrator; replaced by `ICombatService` or deleted outright if no interface is retained (GAP-05)
- `CoreGameEngine/Physical/SeveredLimbInfo.cs` -- replaced by `SeveranceReport` + `SeveranceService`

**Acceptance criteria:**
- No `CombatDamageService`, `CombatSwingOrchestrator`, `ICombatSwingOrchestrator`, or `SeveredLimbInfo` exists
- Mining damage methods (`ComputeOreResistance`, `ComputeSwingDamage` etc.) exist in a new `MiningDamageService` or equivalent before `CombatDamageService` is deleted
- All creature-combat flows through the new 4-service architecture
- All tests pass

---

### Task 10.3 -- Delete Retired Entity DTOs + CelestialBodyStateDto Modifications

**Overview:** Delete retired entity classes and DTOs. Update `CelestialBodyStateDto` to reflect eliminated entity types and add scrap list.

**Files to delete:**
- `CorpseEntity` (if exists as separate class) -- replaced by dead creature = `MonsterInstance` with `DeathState.IsDead`
- `CorpseEntityDto` (if exists) -- replaced by `MonsterInstanceDto` with death/decay fields (P1)
- `FurnitureEntity` (if exists as separate class) -- replaced by `AssembledItem` with `IsPlaceable = true`
- `FurnitureEntityDto` (if exists) -- replaced by `ItemDto` with `IsPlaceable = true` (P8)

**Files to modify:**
- `CelestialBodyStateDto` (wherever it lives) -- **remove** `List<CorpseEntityDto>` (P1), **remove** `List<FurnitureEntityDto>` (P8), **add** `List<ScrapPlacedObjectDto> ScrapItems` (Q20, Q24). Dead creatures remain in `List<MonsterInstanceDto>` with `IsDead = true`. Placed furniture position tracked via `DroppedItemEntityDto` referencing `ItemDto` with `IsPlaceable`.

**Acceptance criteria:**
- No `CorpseEntity`, `CorpseEntityDto`, `FurnitureEntity`, or `FurnitureEntityDto` exists
- `CelestialBodyStateDto` has `ScrapItems` list and no corpse/furniture lists
- Dead creatures persist in the Monsters list with `IsDead = true`
- Placed furniture persists as `ItemDto` with `IsPlaceable = true`

---

### Task 10.4 -- PlacedObject Reconstitution at Load Time + Persistence Completion

**Overview:** Build the load-time reconstitution logic that creates `PlacedObject` runtime proxies from the split persistence data. Complete any remaining persistence gaps.

**Files to modify:**
- Load logic (in `GameSaveService.cs` or equivalent) -- at load time, reconstitute `PlacedObject` proxies by scanning all world-positioned entity lists:
  - `DroppedItemEntityDto` -> `PlacedObject` with Category = Item or Container
  - `ResourceChunkEntityDto` -> `PlacedObject` with Category = Material
  - Dead `MonsterInstanceDto` (with `IsDead`) -> `PlacedObject` with Category = BodyPart (corpse)
  - `ScrapPlacedObjectDto` -> `PlacedObject` with Category = Debris
  Build the containment tree by matching `CompartmentDto.ContentIds` (R9). The "split" means no monolithic `PlacedObjectDto` -- `PlacedObject` is runtime proxy, NOT a persistence concept (R8).

**Key decisions:** R8 (split persistence, not unified PlacedObjectDto), R9 (CompartmentDto.ContentIds), P7 (PlacedObject is runtime proxy)

**Acceptance criteria:**
- All placed objects reconstitute correctly from typed persistence lists
- `PlacedObject` proxies created at load time match what was saved
- Container nesting tree rebuilt from `ContentIds`
- No `PlacedObjectDto` exists -- persistence is through typed entity lists
- Round-trip save/load preserves all world state

---

### Task 10.5 -- ItemInstance : IComposite + Tissue-Material Mapping

**Migration step:** 27 (Q4)

**Overview:** Small enhancements -- `ItemInstance` implements `IComposite`. `BodyPartTissue` values map to `MaterialDef` entries.

**Files to modify:**
- `CoreGameEngine/Items/Instances/ItemInstance.cs` -- implement `IComposite<ItemPartComponent>` (if not already)
- `CoreGameEngine/Physical/Components/BodyPartTissue.cs` -- add `MaterialDef` mapping: Skin -> mat_skin, Flesh -> mat_flesh, Bone -> mat_bone
- Damage calculation layer -- use tissue-material mapping for hardness resolution

**Key decisions:** Q4 (tissue maps to material for damage)

**Acceptance criteria:**
- `BodyPartTissue.Skin` resolves to a `MaterialDef` with hardness properties
- Damage calculations use tissue material properties
- `ItemInstance` conforms to `IComposite`

---

### Task 10.6 -- Detach CreatureEntity from PhysicalBase

**Migration step:** 28

**Overview:** Major hierarchy restructure -- `CreatureEntity` no longer inherits from `PhysicalBase`. Creature physical properties are composed, not inherited.

**Files to modify:**
- `CoreGameEngine/Physical/CreatureEntity.cs` -- change from `class CreatureEntity : PhysicalBase` to composition (has-a `PhysicalBase` or inline physical properties)
- `CoreGameEngine/Physical/PhysicalBase.cs` -- may become an interface or standalone component
- All callers that cast or access `CreatureEntity` via `PhysicalBase` base class -- migrate to new access pattern

**Acceptance criteria:**
- `CreatureEntity` does not inherit from `PhysicalBase`
- Physical properties accessed through composition
- All existing creature functionality preserved
- No breakage in body part, equipment, or combat systems

---

## Phase 11 -- Future / Deferred Indefinitely

**Migration step covered:** 29
**Theme:** Multi-material composition -- deferred indefinitely per Q3.

---

### Task 11.1 -- Multi-Material Composition

**Migration step:** 29 (Q3)

**Overview:** Add `MaterialComposition` to allow items with multiple materials. **DEFERRED INDEFINITELY.** Current purity-as-proxy approach is sufficient.

**Status:** NOT PLANNED. Architecture supports future addition as an additive change. No action required.

---

## Cross-Cutting Concerns

These concerns span multiple phases and must be tracked throughout:

### Persistence (P1-P19) Complete Tracking

| Gap | Phase | Task | Status |
|-----|-------|------|--------|
| P1 -- Corpse DTO consolidation | 4, 10 | 4.2 (create), 10.3 (delete old) | CorpseEntityDto eliminated |
| P2 -- TotalGameSeconds | 2 | 2.1 | Added to SaveGameDocument |
| P3 -- HandSlotDto | 4 | 4.1 | New DTO for hand slots |
| P4 -- InventoryDto removal | 9, 10 | 9.2 (migrate), 10.1 (delete) | Eliminated with Inventory |
| P5 -- ItemDto container fields | 3 | 3.1 | Volume, weight, IsScrap, ContainedItemIds |
| P6 -- IsScrap flag | 3 | 3.4 | On ItemDto |
| P7 -- PlacedObject persistence | 10 | 10.4 | Runtime proxy reconstitution |
| P8 -- FurnitureEntityDto elimination | 3, 10 | 3.2 (replace), 10.3 (delete) | Eliminated |
| P9 -- MonsterInstanceDto expansion | 4 | 4.2 | Death/decay fields added |
| P10 -- EquipmentDto restructure | 5, 10 | 5.2 (replace), 10.1 (delete) | Replaced by WornItemEntryDto |
| P11 -- GameSettings expansion | 2 | 2.1 | CorpseSettings, GameTimeSettings, ScrapCleanup |
| P12 -- Container nesting | 3 | 3.1 | Implicit in ContainedItemIds |
| P13 -- Scrap cleanup tracking | 3 | 3.4 | GameSecondsCreated per scrap |
| P14 -- Split save files | 2 | 2.2 | Session + World split |
| P15 -- Organ persistence | 5 | 5.1 | BodyPartDto gains organ fields |
| P16 -- WornItemEntryDto | 5 | 5.2 | New DTO on BodyPartDto |
| P17 -- CompartmentDto | 3 | 3.3 | New DTO on PartDto |
| P18 -- ArmourPartCoverageDto | 6 | 6.4 | New DTO on ItemDto |
| P19 -- DeathTimerDto | 8 | 8.2 | New DTO on MonsterInstanceDto |

### DTO Modification Summary

All DTO modifications consolidated in one place:

| DTO | Fields Added | Task |
|-----|-------------|------|
| `ItemDto` | `MaxVolume?`, `MaxWeight?`, `IsScrap`, `ContainedItemIds?`, `GameSecondsCreated?`, `IsPlaceable`, `IsWearable`, `EquipMode?`, `List<ArmourPartCoverageDto>?` | 3.1, 6.4 |
| `PartDto` | `CompartmentDto?` | 3.3 |
| `CharacterDto` | `HandSlotDto[]`, remove `InventoryDto` | 4.1, 9.2 |
| `MonsterInstanceDto` | `IsDead`, `DeathGameTime?`, `DecayStage?`, `FacingAngleAtDeath?`, `BloodColorPacked?`, `CauseOfDeath?`, `HandSlotDto[]`, `List<DeathTimerDto>?` | 4.1, 4.2, 8.2 |
| `BodyPartDto` | `ParentBodyPartId?`, `ChildOrganIds?`, `OrganHealth?`, `OrganType?`, `List<WornItemEntryDto>?` | 5.1, 5.2 |
| `DroppedItemEntityDto` | `GameSecondsDropped?` | 9.2 |
| `CelestialBodyStateDto` | `List<ScrapPlacedObjectDto>`, remove `CorpseEntityDto` list, remove `FurnitureEntityDto` list | 10.3 |

### New DTO Summary

| DTO | Location | Task |
|-----|----------|------|
| `HandSlotDto` | Standalone | 4.1 |
| `CompartmentDto` | Nested in PartDto | 3.3 |
| `ScrapPlacedObjectDto` | Standalone | 3.4 |
| `WornItemEntryDto` | Nested in BodyPartDto | 5.2 |
| `ArmourPartCoverageDto` | Nested in ItemDto | 6.4 |
| `DeathTimerDto` | Nested in MonsterInstanceDto | 8.2 |
| `SessionSaveDocument` | Standalone (split save) | 2.2 |
| `WorldSaveDocument` | Standalone (split save) | 2.2 |

### Testing Strategy

Each phase should include:
1. **Unit tests** for new services and value objects
2. **Integration tests** for service interactions (e.g. container destruction -> scrap creation, combat pipeline -> outcome processor -> severance)
3. **Round-trip serialisation tests** for all new/modified DTOs
4. **Regression tests** ensuring existing gameplay is not broken

### UI Impact (GraphicsEngine)

Each phase that changes gameplay models will need corresponding GraphicsEngine updates:

- **Phase 3:** Container UI, compartment display (labelled when multiple Q31, suppressed when single Q52), scrap visual overlay (Q17 red X)
- **Phase 4:** Hand slot UI replacing inventory slots, corpse visual stages (Fresh/Rotten/Skeleton)
- **Phase 5:** Body-part equipment UI replacing slot-based equipment, organ display
- **Phase 6:** Layer display, ring management, armour coverage visualisation, equip mode UI
- **Phase 7:** Combat log with CombatSource attribution, damage report display, severance visual effects
- **Phase 8:** Injury status display, death timer indicators
- **Phase 9:** Container-based inventory UI replacing flat inventory

> **Note:** UI changes are tracked here for awareness but should be planned as companion tasks within each phase. Per project rules, all UI/rendering work belongs in `GraphicsEngine` -- no MonoGame/Nez code in `CoreGameEngine`.

### DAL Impact

- **Phase 2:** Split save file I/O, new file paths, `DesktopStorageClient` SemaphoreSlim gates, species/ subfolder, write-then-rename atomic pattern
- **Phase 3:** Container field serialisation, `ScrapPlacedObjectDto`, `CompartmentDto` on `PartDto`
- **Phase 4:** `HandSlotDto`, `MonsterInstanceDto` expansion, `DeathState` fields
- **Phase 5:** `BodyPartDto` organ fields, `WornItemEntryDto` on `BodyPartDto`
- **Phase 6:** `ArmourPartCoverageDto` on `ItemDto`, `MaterialDefinition` data
- **Phase 7:** DamageReport (transient, not persisted), cause-of-death persistence
- **Phase 8:** `DeathTimerDto` on `MonsterInstanceDto`
- **Phase 9:** `InventoryDto` removal, container-based storage, `DroppedItemEntityDto.GameSecondsDropped`
- **Phase 10:** `CelestialBodyStateDto` modifications, PlacedObject reconstitution logic, file deletions

---

## Phase Dependency Graph

```
Phase 1  -- Interfaces + Foundation Types (IPhysical, IHoldable, DamagePacket)
  |
  v
Phase 2  -- Foundational Services (GameTimeService, Split Saves, Species)
  |
  v
Phase 3  -- Container System (IContainer, AssembledItem, Compartments, Destruction)
  |
  v
Phase 4  -- Creature Model (Hand Slots, Corpse/DeathState, PlacedPickup, Deferred Content)
  |
  v
Phase 5  -- Organs + Body-Part Equipment  *** LARGEST ***
  |
  v
Phase 6  -- Wear Layers, Equip Modes, Armour Coverage, Weapon Penetration
  |
  v
Phase 7  -- Combat Pipeline (4-Service Architecture)  *** HIGH RISK ***
  |
  v
Phase 8  -- Injury + Death Systems (InjuryEffectService, CriticalInjuryService, DeathTimers)
  |
  v
Phase 9  -- Equipment Loadouts + Storage Migration + ContainerService
  |
  v
Phase 10 -- Cleanup: Deletions + Persistence Completion + Composition Refinements
  |
  v
Phase 11 -- Multi-Material (DEFERRED INDEFINITELY)
```

---

## Estimated Effort Summary

| Phase | Steps | Tasks | Risk | Relative Size | Description |
|-------|-------|-------|------|---------------|-------------|
| 1 | Foundation | 2 | Low | Small | Interfaces, DamagePacket, interface wiring |
| 2 | 1-3 | 3 | Low | Medium | Time, saves, species data |
| 3 | 4-7 | 4 | Medium | Medium-Large | Container system, PlacedObject, compartments, destruction |
| 4 | 8-10 | 4 | Medium | Medium-Large | Hand slots, corpse, PlacedPickup, deferred content |
| 5 | 11-12 | 2 | **HIGH** | **Large** | Organs + equipment overhaul |
| 6 | 13-17 | 5 | Medium-High | Large | Wear layers, modes, rings, armour, penetration |
| 7 | 18-22 | 5 | **HIGH** | **Very Large** | Combat pipeline (4 services, 9 steps, 3 standalone calc services) |
| 8 | 23-24 | 2 | Medium | Medium | Injuries + death timers |
| 9 | 25-26 | 2 | Medium-High | Medium | Loadouts + inventory elimination + ContainerService |
| 10 | 27-28 + cleanup | 6 | Medium | Large | Deletions, persistence completion, composition |
| 11 | 29 | 1 | N/A | N/A | Deferred indefinitely |

**Totals:** 11 phases, 36 tasks, covering every class, interface, service, enum, value object, and DTO from all 6 layer diagrams and the analysis document.

---

## Artifact Inventory

Total unique artifacts tracked in this plan:

| Category | Count | Examples |
|----------|-------|---------|
| **Interfaces** | 7 | IPhysical, IIdentifiable, IWorldPresence, IComposite, IDamageable, IContainer, IHoldable |
| **New classes/services** | 30+ | GameTimeService, SpeciesDefinitionService, ContainerDestructionService, PlacedPickupService, ContainerService, EquipService, DamagePipelineService, ArmourResolutionService, TissueDepthService, WoundDepthService, CombatOutcomeProcessor, SeveranceService, CombatService, CriticalInjuryService, DeathTimerService, InjuryEffectService, CorpseDecayService, PlacedExamineService, ScrapCleanupService, DeferredContentGeneratorRegistry, MonsterArmourGenerator, etc. |
| **Value objects** | 15+ | DamagePacket, DamageReport, SeveranceReport, CombatSource, CombatTarget, EnvironmentalSource, PipelineStepConfig, ArmourBreakEntry, OrganDestroyedEntry, ScrapEntry, WornItemSurvivedEntry, PlacedObjectDetail, WornItemEntry, Compartment, ArmourPartCoverage, HandSlot, DeathState, DeathTimer, EquipResult, HeldBodyPart |
| **Enums** | 6+ | DecayStage, EquipMode, LifecycleState, PlacedLocationContext, PlacedObjectCategory, MaterialCategoryGroup |
| **New DTOs** | 8 | HandSlotDto, CompartmentDto, ScrapPlacedObjectDto, WornItemEntryDto, ArmourPartCoverageDto, DeathTimerDto, SessionSaveDocument, WorldSaveDocument |
| **Modified DTOs** | 7 | ItemDto, PartDto, CharacterDto, MonsterInstanceDto, BodyPartDto, DroppedItemEntityDto, CelestialBodyStateDto |
| **Deleted files** | 11+ | Equipment, EquipmentSlot, EquipmentDto, Inventory, InventoryDto, CorpseEntity, CorpseEntityDto, FurnitureEntity, FurnitureEntityDto, SeveredLimbInfo, CombatDamageService, CombatSwingOrchestrator |
| **Pipeline steps** | 9 | HitLocationStep, ArmourResolutionStep, WoundStep, TissueDepthStep, WoundDepthStep, OrganDamageStep, InjuryEffectStep, CriticalInjuryStep, BleedStep |
| **Data files** | 3+ | species/humanoid.json, injury effect JSON files, character loadout JSON |

---

## Final Gap Analysis & Integration Audit

> **Performed:** After full read of implementation plan, all 6 layer diagrams, navigation index, and all key sections of `analysis-hierarchy-rethink.md` (migration table, persistence recommendations, Q1-Q87, R1-R38, S1-S17, G1-G7, P1-P19, 86 principles).
>
> **Goal:** Verify (a) every diagram/analysis artifact is covered by the plan, (b) new code fully replaces old code rather than coexisting with it, and (c) all existing callers of retired APIs are migrated -- not orphaned.
>
> **Result:** The plan is structurally complete and covers all 102 diagram elements. The gaps identified below are integration gaps -- places where the plan specifies a new artifact but does not explicitly name every existing file that must be updated or deleted. These are documented here and added to the relevant tasks.

### Completeness Check -- Diagram Elements vs Plan

All 102 diagram elements in the traceability table (lines 27-102 of the plan) are covered by a named task. No diagram element is unaccounted for.

All 29 migration steps from `analysis-hierarchy-rethink.md Section 4` are mapped to phases. No migration step is skipped.

All P1-P19 persistence gaps are tracked in the Persistence Impact Summary table and assigned to specific tasks. No persistence gap is unresolved.

All Q1-Q87, R1-R38, S1-S17, G1-G7 decisions are referenced by at least one plan task. No decision is floating without implementation coverage.

**Verdict: The plan is complete in terms of artifact coverage.**

---

### Integration Gap Register

Each gap below identifies existing code that must be replaced or migrated -- not left running alongside the new architecture. These gaps are the key risk to the stated goal of "a stable architectural state with no duplicated unnecessary architecture."

#### GAP-01 -- SpeciesDefinitionStore Must Be Fully Replaced

**File:** `CoreGameEngine/Physical/Species/SpeciesDefinitionStore.cs`

**Issue:** The plan creates `SpeciesDefinitionService` (Task 2.3) but does not explicitly list `SpeciesDefinitionStore.cs` in the File Deletion Tracking table, nor does it name all callers that must switch from `SpeciesDefinitionStore` to `ISpeciesDefinitionService`.

**Resolution:**
- Add `SpeciesDefinitionStore.cs` to the File Deletion Tracking table, replaced by `SpeciesDefinitionService` / `ISpeciesDefinitionService`, deleted in Task 10.6.
- Task 2.3 must include: "all callers of `SpeciesDefinitionStore` are updated to consume `ISpeciesDefinitionService` before `SpeciesDefinitionStore` is deleted."
- Key callers to audit: `MonsterSpawner.cs`, `SpeciesBodyGenerator.cs`, `CharacterService.cs`, any dungeon generation services that resolve species data.

**Plan task affected:** 2.3, 10.6

---

#### GAP-02 -- Two DroppedItemEntity Classes Exist

**Files:**
- `CoreGameEngine/WorldObjects/DroppedItemEntity.cs` -- full `ItemInstance` + `IDamageable`, used for items dropped in the game world with per-part durability
- `CoreGameEngine/Monsters/WorldEntity.cs` -- lightweight `DroppedItemEntity` (just `EntityId ItemId` + position), used by monster drop system

**Issue:** The plan does not mention `DroppedItemEntity` in the File Deletion Tracking table. The new `PlacedObject` model (Task 3.2) is intended to replace the floor-object concept. However, these two classes serve overlapping but distinct purposes and both need evaluation.

**Resolution:**
- `WorldObjects/DroppedItemEntity.cs` -- this class represents a dropped item as a fully damageable world entity. With the new architecture, dropped items are represented as `PlacedObject` (Category: Item) referencing an `AssembledItem` via `LinkedItemId`. The `IDamageable` behaviour on dropped items should migrate to the `AssembledItem` itself. **Evaluate for deletion in Task 4.3.** If deleted, the file deletion table must be updated.
- `Monsters/WorldEntity.cs DroppedItemEntity` -- this is a lightweight runtime proxy for monster drops. It should be replaced by `PlacedObject` with `Category = Item`. **Evaluate for consolidation in Task 4.3.**
- Task 4.3 (`PlacedPickupService`) must explicitly cover how dropped items previously represented by `DroppedItemEntity` become `PlacedObject` instances.

**Plan task affected:** 4.3, 10.3 (add to deletion tracking after evaluation)

---

#### GAP-03 -- CharacterItemState.cs Has InventoryState Reference

**File:** `CoreGameEngine/Items/Instances/CharacterItemState.cs`

**Issue:** `CharacterItemState` has a property `InventoryState Inventory`. When `InventoryDto` and `Inventory` are eliminated (Tasks 9.2, 10.1), this file must also be updated. The plan's Tasks 9.2 and 10.1 reference `CharacterDto` and `Inventory.cs` but do not explicitly name `CharacterItemState.cs`.

**Resolution:**
- Add `CharacterItemState.cs` to the "Files to modify" list in Task 9.2 and Task 10.1.
- `InventoryState` field must be replaced with hand slot + container references consistent with the new architecture.

**Plan task affected:** 9.2, 10.1

---

#### GAP-04 -- CombatDamageService Is Used by CombatSwingOrchestrator Only

**File:** `CoreGameEngine/Services/CombatDamageService.cs`

**Issue:** `CombatDamageService` is a dependency of `CombatSwingOrchestrator` only (confirmed via symbol search). Its methods (`ComputeOreResistance`, `ComputeSwingDamage`, `ComputeSwingInterval`, `GetOreHardness`) are mining/swing damage calculations that are partially overlapping with the new `DamagePipelineService`.

**Important distinction:** `CombatDamageService.ComputeOreResistance` and related mining-specific methods are for voxel/ore damage (world mining), not creature combat. These are NOT fully replaced by the new creature combat pipeline.

**Resolution:**
- Task 10.2 (delete `CombatDamageService.cs`) must include a careful audit: the mining/ore-resistance calculation methods may need to survive in a renamed `MiningDamageService` or similar, because `DamagePipelineService` is for creature combat only (Q70).
- Alternatively the ore damage methods migrate into the relevant mining scene/service. The key point: do not delete `CombatDamageService` without first verifying which of its methods are mining-only vs creature-combat.
- Add an explicit note to Task 10.2: "Audit `CombatDamageService` methods before deletion -- ore/mining calculation methods (`ComputeOreResistance`, `GetOreHardness`) may not be replaced by the creature combat pipeline and may need migration to a `MiningDamageService`."

**Plan task affected:** 10.2

---

#### GAP-05 -- ICombatSwingOrchestrator Interface Must Be Retired

**File:** `CoreGameEngine/Services/ICombatSwingOrchestrator.cs`

**Issue:** The File Deletion Tracking table lists `CombatSwingOrchestrator.cs` for deletion but does not list its interface `ICombatSwingOrchestrator.cs`. All DI registrations and callers of `ICombatSwingOrchestrator` must be updated to use `ICombatService` (the new entry point).

**Resolution:**
- Add `ICombatSwingOrchestrator.cs` to the File Deletion Tracking table alongside `CombatSwingOrchestrator.cs` in Task 10.2.
- Task 10.2 must include: "All DI registrations of `ICombatSwingOrchestrator` replaced with `ICombatService`. All callers (monster AI, player combat commands, scene orchestrators) updated to call `ICombatService.ResolveCombatBatch`."

**Plan task affected:** 10.2

---

#### GAP-06 -- EquipmentSlot Enum and EquipmentDto Are Defined Inside Equipment.cs / CharacterDto.cs

**Files:**
- `EquipmentSlot` enum: defined inside `CoreGameEngine/Models/Equipment.cs` (not a separate file)
- `InventoryDto` class: defined inside `CoreGameEngine/Items/Persistence/Dto/CharacterDto.cs` (not a separate file)

**Issue:** The File Deletion Tracking table lists these as if they are separate files (`EquipmentSlot` enum, `EquipmentDto`, `InventoryDto`). In reality, deleting `Equipment.cs` removes both `Equipment` and `EquipmentSlot`. Similarly, `InventoryDto` is a nested class inside `CharacterDto.cs` -- it cannot be "deleted" without modifying `CharacterDto.cs`.

**Resolution:**
- Update the File Deletion Tracking table notes for `EquipmentSlot` to: "defined inside `Equipment.cs` -- removed when `Equipment.cs` is deleted (Task 10.1)."
- Update the File Deletion Tracking table notes for `InventoryDto` to: "nested class inside `CharacterDto.cs` -- remove the class definition and the `Inventory` property from `CharacterDto` (Task 10.1)."
- Update Task 10.1 "Files to modify" to include `CharacterDto.cs` (remove `InventoryDto` nested class + `Inventory` property).

**Plan task affected:** 10.1

---

#### GAP-07 -- CreatureEntity.Inventory and CreatureEntity.Equipment Properties Must Be Removed

**File:** `CoreGameEngine/Physical/CreatureEntity.cs`

**Issue:** `CreatureEntity` currently has `public Inventory Inventory { get; }` and `public Equipment Equipment { get; }` properties. The plan correctly identifies these for replacement (Hand slots replace Inventory, EquipService replaces Equipment), but the plan does not explicitly list `CreatureEntity.cs` in the "Files to modify" for the deletion tasks. All callers that access `creature.Inventory` and `creature.Equipment` must be identified and migrated.

**Resolution:**
- Add `CreatureEntity.cs` to "Files to modify" in Task 10.1 with explicit note: "Remove `Inventory` property (replaced by `HandSlot[]`), remove `Equipment` property (replaced by `WornItems` on `BodyPartComponent` via `EquipService`)."
- Task 10.1 must include a caller audit for `creature.Inventory.*` and `creature.Equipment.*` across the entire codebase. Key files to check: `EquipmentCommands.cs`, `InventoryCommands.cs`, `MonsterService.cs`, `CharacterService.cs`, `ItemStorageService.cs`, `GameSaveService.cs`.

**Plan task affected:** 10.1

---

#### GAP-08 -- EquipmentCommands and InventoryCommands Must Be Fully Rewritten

**Files:** `CoreGameEngine/Commands/EquipmentCommands.cs`, `CoreGameEngine/Commands/InventoryCommands.cs`

**Issue:** The plan lists these in the "Existing Codebase Key Files" table but does not assign them to a specific task for migration. When `Equipment` and `Inventory` are deleted (Task 10.1), all command handlers that call `Equipment.Equip`, `Equipment.Unequip`, `Inventory.Add`, `Inventory.Remove` will be broken. These need to be rewritten to call `EquipService` and the container/hand-slot model.

**Resolution:**
- Assign `EquipmentCommands.cs` rewrite to Task 5.2 (when `EquipService` is created -- callers should be updated as the new service is built, not left for a later cleanup).
- Assign `InventoryCommands.cs` rewrite to Task 9.2 (when container-based storage is implemented).
- Add both files to "Files to modify" in their respective tasks.

**Plan task affected:** 5.2, 9.2

---

#### GAP-09 -- MonsterSpawner Must Call MonsterArmourGenerator

**File:** `CoreGameEngine/Monsters/MonsterSpawner.cs`

**Issue:** The plan creates `MonsterArmourGenerator` in Task 9.1 (monster armour at dungeon generation, Q60), following the existing `MonsterWeaponGenerator` pattern. However, the plan does not list `MonsterSpawner.cs` as a "File to modify" in Task 9.1. The spawner must be updated to call the new armour generator at spawn time.

**Resolution:**
- Add `MonsterSpawner.cs` to "Files to modify" in Task 9.1 with note: "Call `MonsterArmourGenerator` at monster spawn, following existing `MonsterWeaponGenerator` call pattern."

**Plan task affected:** 9.1

---

#### GAP-10 -- GameSaveService Must Be Updated for Split Save Files

**File:** `CoreGameEngine/Services/GameSaveService.cs`

**Issue:** Task 2.2 creates split save files (`SessionSaveDocument` + `WorldSaveDocument`) and updates `DesktopStorageClient`. However, `GameSaveService.cs` (the service that orchestrates save/load) is not listed in Task 2.2's "Files to modify." It currently works with a single `SaveGameDocument` and must be updated to write and read both files.

**Resolution:**
- Add `GameSaveService.cs` to "Files to modify" in Task 2.2 with note: "Update to write `savegame-session.json` and `savegame-world.json` separately. Update load path to read both files and compose the runtime state. Add atomic write (write-then-rename pattern, Q22)."

**Plan task affected:** 2.2

---

#### GAP-11 -- SpeciesBodyGenerator Must Be Updated or Replaced

**File:** `CoreGameEngine/Physical/Species/SpeciesBodyGenerator.cs`

**Issue:** `SpeciesBodyGenerator` currently builds body part compositions for creatures. When `SpeciesDefinitionService` is introduced (Task 2.3), body part configurations come from species JSON files. `SpeciesBodyGenerator` either needs to be updated to consume `ISpeciesDefinitionService` or its logic folds into the service itself.

**Resolution:**
- Add `SpeciesBodyGenerator.cs` to "Files to modify" in Task 2.3 with note: "Evaluate whether `SpeciesBodyGenerator` is replaced entirely by `SpeciesDefinitionService` body-part loading, or whether it is updated to use `ISpeciesDefinitionService` as its data source instead of hard-coded definitions."

**Plan task affected:** 2.3

---

#### GAP-12 -- MonsterService Must Filter Dead Creatures in AI Queries

**File:** `CoreGameEngine/Monsters/MonsterService.cs`

**Issue:** When corpses become dead `CreatureEntity` instances (Task 4.2, analysis section 1.3), `MonsterService` must filter `IsDead` creatures out of all AI queries (pathfinding targets, attack targets, movement queries). The plan correctly describes this requirement but does not list `MonsterService.cs` in Task 4.2's "Files to modify."

**Resolution:**
- Add `MonsterService.cs` to "Files to modify" in Task 4.2 with note: "Add `IsDead` filter to all AI target-selection, pathfinding, and detection queries. Remove any code that creates `CorpseEntity` instances -- dead creatures remain as `MonsterInstance` with `IsDead = true`."

**Plan task affected:** 4.2

---

#### GAP-13 -- Cause-of-Death Persistence (Q85) Not Explicitly Tracked in P1-P19

**Analysis reference:** Q85 -- on creature death, the killing `CombatSource` or `EnvironmentalSource` is persisted as cause of death on `DeathState`.

**Issue:** `Q85` specifies that cause-of-death (`CombatSource` or `EnvironmentalSource`) must be persisted alongside `DeathState`. This is covered by the plan's DTO table which shows `MonsterInstanceDto` gains `CauseOfDeath?` (Task 4.2), but this persistence requirement is NOT in the P1-P19 tracking table, making it invisible to the implementer looking only at the persistence table.

**Resolution:**
- This is a documentation gap only -- the DTO table does capture it. Add a note to the P1-P19 table in the "DAL Impact" section: "CauseOfDeath field on MonsterInstanceDto covered by Task 4.2 -- Q85, not assigned a P-number since it emerged post-P19 definition."

**Plan task affected:** Cross-Cutting Concerns (DAL Impact section note)

---

#### GAP-14 -- AimedStrikePenalty Field on BodyPartComponent Definition (Q84) Not in Traceability Table

**Analysis reference:** Q84 -- each body part type declares `AimedStrikePenalty` in the species definition. Used by hit-chance calculation when `CombatTarget.ForcedHitLocation` is set.

**Issue:** `AimedStrikePenalty` is a field on the `BodyPartComponent` definition (or its type config in species definition), confirmed in Q84 and referenced in Q79. It is not listed in the Diagram-to-Plan traceability table as a distinct entry, though it is implicitly covered by Task 2.3 (species definition) and Task 7.4 (CombatTarget aimed strike). The implementer might miss adding this field.

**Resolution:**
- Add `AimedStrikePenalty` as an explicit field to include in Task 2.3 species data structure, and in Task 7.4's CombatTarget aimed-strike implementation.
- Update the traceability table with: `AimedStrikePenalty (on BodyPartComponent type def)` | 3 | 2.3, 7.4 |

**Plan task affected:** 2.3, 7.4

---

#### GAP-15 -- SeveranceBleedRate in Species Definition Not in Traceability Table

**Analysis reference:** Q72 -- `SeveranceBleedRate` per body-part type in species JSON, loaded by `SpeciesDefinitionService`.

**Issue:** `SeveranceBleedRate` is a field in the species definition JSON that `SpeciesDefinitionService` loads and `SeveranceService` consumes. It is not listed as a distinct entry in the Diagram-to-Plan traceability table, though it is implicitly covered by Tasks 2.3 and 7.3.

**Resolution:**
- Update the traceability table with: `SeveranceBleedRate (per body part in species def)` | 3 | 2.3, 7.3 |
- Ensure Task 2.3 explicitly includes `SeveranceBleedRate` as a field in the species definition data structure.

**Plan task affected:** 2.3, 7.3

---

### Integration Checklist -- "Replace, Not Coexist" Verification

The following table verifies that every major old API being retired has a clear replacement chain and that the old code is explicitly scheduled for deletion. This is the direct answer to the concern: **"check that we are fully integrating the new changes with the existing code and not just building new items without replacing/updating all the existing functionality."**

| Old API / File | New Replacement | Migration Task | Deletion Task | Status |
|---------------|-----------------|----------------|---------------|--------|
| `Equipment.cs` + `EquipmentSlot` enum | `EquipService` + `WornItemEntry` on `BodyPartComponent` | 5.2 | 10.1 | Planned |
| `Inventory.cs` | `HandSlot[]` + `IContainer` compartments | 9.2 | 10.1 | Planned |
| `InventoryDto` (in CharacterDto.cs) | `HandSlotDto[]` + `CompartmentDto.ContentIds` | 9.2 | 10.1 | Planned -- see GAP-06 |
| `EquipmentCommands.cs` callers | `EquipService.Equip/Unequip` | 5.2 | -- (rewritten, not deleted) | Planned -- see GAP-08 |
| `InventoryCommands.cs` callers | Container + HandSlot model | 9.2 | -- (rewritten, not deleted) | Planned -- see GAP-08 |
| `CombatDamageService.cs` (creature combat logic) | `DamagePipelineService` | 7.1 | 10.2 | Planned -- see GAP-04 (mining methods need audit) |
| `CombatSwingOrchestrator.cs` | `CombatService` orchestrator | 7.4 | 10.2 | Planned |
| `ICombatSwingOrchestrator.cs` | `ICombatService` | 7.4 | 10.2 | Planned -- see GAP-05 |
| `SeveredLimbInfo.cs` | `SeveranceReport` + `SeveranceService` | 7.3 | 10.2 | Planned |
| `CorpseEntity` (if exists) | `MonsterInstance` with `DeathState.IsDead` | 4.2 | 10.3 | Planned |
| `CorpseEntityDto` (if exists) | `MonsterInstanceDto` death/decay fields | 4.2 | 10.3 | Planned |
| `FurnitureEntity` (if exists) | `AssembledItem` with `IsPlaceable = true` | 3.2 | 10.3 | Planned |
| `FurnitureEntityDto` (if exists) | `ItemDto` with `IsPlaceable = true` | 3.2 | 10.3 | Planned |
| `SpeciesDefinitionStore.cs` | `SpeciesDefinitionService` / `ISpeciesDefinitionService` | 2.3 | 10.6 | GAP-01 -- add to deletion table |
| `DroppedItemEntity` (WorldObjects) | `PlacedObject` + `AssembledItem` via `LinkedItemId` | 4.3 | 10.3 | GAP-02 -- evaluate in 4.3 |
| `DroppedItemEntity` (Monsters/WorldEntity.cs) | `PlacedObject` (Category: Item) | 4.3 | 10.3 | GAP-02 -- evaluate in 4.3 |
| `CharacterItemState.InventoryState` | HandSlot + container references | 9.2 | -- (field removed) | GAP-03 -- add to 9.2 |
| `CreatureEntity.Inventory` property | `CreatureEntity.HandSlots` | 9.2 | 10.1 | GAP-07 -- add to 10.1 |
| `CreatureEntity.Equipment` property | `EquipService` + `BodyPartComponent.WornItems` | 5.2 | 10.1 | GAP-07 -- add to 10.1 |
| `MonsterSpawner.cs` (no armour generation) | Call `MonsterArmourGenerator` at spawn | 9.1 | -- (modified, not deleted) | GAP-09 -- add to 9.1 |
| `GameSaveService.cs` (single file save) | Split save file write/read | 2.2 | -- (updated, not deleted) | GAP-10 -- add to 2.2 |
| `SpeciesBodyGenerator.cs` | `SpeciesDefinitionService` body-part loading | 2.3 | TBD | GAP-11 -- evaluate in 2.3 |
| `MonsterService.cs` (no IsDead filter) | Add `IsDead` filter to all AI queries | 4.2 | -- (updated, not deleted) | GAP-12 -- add to 4.2 |

---

### Updated File Deletion Tracking

The following files are **added** to the File Deletion Tracking table based on the gap analysis above (additions only -- existing entries remain valid):

| File to Delete | Replacement | Deleted In | Gap Reference |
|---------------|-------------|------------|---------------|
| `SpeciesDefinitionStore.cs` | `SpeciesDefinitionService` + `ISpeciesDefinitionService` | Task 10.6 | GAP-01 |
| `ICombatSwingOrchestrator.cs` | `ICombatService` interface | Task 10.2 | GAP-05 |
| `WorldObjects/DroppedItemEntity.cs` | `PlacedObject` + `AssembledItem` (evaluate in 4.3) | Task 10.3 (if confirmed) | GAP-02 |

---

### Diagram Coverage Verification

All 6 layer diagrams verified for plan coverage:

| Diagram | Elements Defined | All in Traceability Table | Notes |
|---------|-----------------|--------------------------|-------|
| Layer 1 -- Interfaces | 7 (IPhysical, IIdentifiable, IWorldPresence, IComposite, IDamageable, IContainer, IHoldable) | Yes | All -> Task 1.1 or 3.1 |
| Layer 2 -- Physical | 6 (PhysicalBase, ComponentObject, BodyPartComponent, ItemPartComponent, HeldBodyPart, ResourceChunkEntity) | Yes | All -> Tasks 1.2, 3.3, 4.3, 5.1 |
| Layer 3 -- Composites | 15 (CreatureEntity, Character, MonsterInstance, AssembledItem, HandSlot, WornItemEntry, Compartment, OrganDefinition, DeathState, DecayStage, EquipMode, GameTimeService, CorpseDecayService, SpeciesDefinitionService, plus GameTimeSettings) | Yes | All -> Tasks 2.1, 2.3, 3.2, 3.3, 4.1, 4.2, 5.1, 5.2, 6.2 |
| Layer 4 -- Equipment/Containers | 12 (IContainer, AssembledItem flags, BodyPartComponent WornItems, BodyPartWearCapability, WearLayerConfig, MaterialDefinition, MaterialCategoryGroup, WornItemEntry, ArmourPartCoverage, EquipService, ContainerDestructionService, ScrapProcessingRecipe, SpeciesDefinitionService, EquipMode) | Yes | All -> Tasks 2.3, 3.1, 3.4, 5.2, 6.1-6.4 |
| Layer 5 -- Placed Objects | 9 (PlacedObject, PlacedLocationContext, PlacedObjectCategory, PlacedPickupService, PlacedExamineService, PlacedObjectDetail, ItemStorageService, ContainerService, ScrapCleanupService, DeferredContentGeneratorRegistry) | Yes | All -> Tasks 3.2, 3.4, 4.3, 4.4, 9.2 |
| Layer 6 -- Overview/Combat | 27+ (all combat services + cross-layer relationships) | Yes | All -> Tasks 7.1-7.5, 8.1-8.2 |

**Missing from traceability table (added by gap analysis):**
- `AimedStrikePenalty` field -- Tasks 2.3, 7.4 (GAP-14)
- `SeveranceBleedRate` field -- Tasks 2.3, 7.3 (GAP-15)

---

### Analysis Document Migration Step Verification

All 29 migration steps from `analysis-hierarchy-rethink.md` verified against plan phases:

| Step | Description | Plan Phase(s) |
|------|-------------|--------------|
| 1 | GameTimeService + SaveGameDocument.TotalGameSeconds + GameSettings expansion | 2 (Task 2.1) |
| 2 | Split save files | 2 (Task 2.2) |
| 3 | Species definition files + SpeciesDefinitionService | 2 (Task 2.3) |
| 4 | IContainer + ItemDto container fields | 3 (Task 3.1) |
| 5 | AssembledItem unification + PlacedObject rename | 3 (Task 3.2) |
| 6 | Multi-compartment containers | 3 (Task 3.3) |
| 7 | Container destruction + Scrap model + ScrapCleanupService | 3 (Task 3.4) |
| 8 | Hand slots + HandSlotDto | 4 (Task 4.1) |
| 9 | Corpse = dead creature + MonsterInstanceDto expansion | 4 (Task 4.2) |
| 10 | PlacedObject + PlacedExamineService + Deferred content + DeferredContentGeneratorRegistry | 4 (Tasks 4.3, 4.4) |
| 11 | Organ system | 5 (Task 5.1) |
| 12 | Body-part equipment system + EquipmentSlot retirement | 5 (Task 5.2) |
| 13 | Wear layer system + Material categories + Equip-order + LayerOrder | 6 (Task 6.1) |
| 14 | Three equip modes | 6 (Task 6.2) |
| 15 | Per-finger ring configuration | 6 (Task 6.3) |
| 16 | Armour coverage model + ItemPartId | 6 (Task 6.4) |
| 17 | Weapon penetration modifiers | 6 (Task 6.5) |
| 18 | Combat Damage Pipeline + DamageReport + PipelineStepConfig | 7 (Task 7.1) |
| 19 | CombatOutcomeProcessor | 7 (Task 7.2) |
| 20 | SeveranceService + SeveranceReport | 7 (Task 7.3) |
| 21 | CombatService + CombatSource + CombatTarget | 7 (Task 7.4) |
| 22 | EnvironmentalDamageService placeholder + EnvironmentalSource | 7 (Task 7.5) |
| 23 | Injury effect system | 8 (Task 8.1) |
| 24 | Death timer system | 8 (Task 8.2) |
| 25 | Character initial equipment + monster loadout generation | 9 (Task 9.1) |
| 26 | Storage on containers + InventoryDto removal | 9 (Task 9.2) |
| 27 | ItemInstance : IComposite + Tissue-material mapping | 10 (Task 10.5) |
| 28 | Detach CreatureEntity from PhysicalBase | 10 (Task 10.5) |
| 29 | Multi-material composition | 11 (Task 11.1 -- DEFERRED) |

**All 29 migration steps are covered. No gaps.**

---

### Gap Analysis Summary

| Gap ID | Severity | Resolved By | Status |
|--------|----------|-------------|--------|
| GAP-01 | High -- SpeciesDefinitionStore not in deletion table | Added to deletion table + Task 2.3, 10.6 | Documented |
| GAP-02 | High -- Two DroppedItemEntity classes not evaluated | Added evaluation requirement to Task 4.3, 10.3 | Documented |
| GAP-03 | Medium -- CharacterItemState not in migration list | Added to Task 9.2, 10.1 | Documented |
| GAP-04 | High -- CombatDamageService has mining methods not replaced by creature pipeline | Audit required in Task 10.2 -- may need MiningDamageService | Documented |
| GAP-05 | Medium -- ICombatSwingOrchestrator not in deletion table | Added to deletion table + Task 10.2 | Documented |
| GAP-06 | Low -- EquipmentSlot/InventoryDto are nested, not separate files | Clarification added to deletion table + Task 10.1 | Documented |
| GAP-07 | High -- CreatureEntity.Inventory and .Equipment properties not in migration list | Added to Task 10.1 | Documented |
| GAP-08 | High -- EquipmentCommands and InventoryCommands not assigned to tasks | Assigned to Tasks 5.2, 9.2 | Documented |
| GAP-09 | Medium -- MonsterSpawner not in Task 9.1 | Added to Task 9.1 | Documented |
| GAP-10 | High -- GameSaveService not in Task 2.2 | Added to Task 2.2 | Documented |
| GAP-11 | Medium -- SpeciesBodyGenerator evaluation missing | Added to Task 2.3 | Documented |
| GAP-12 | High -- MonsterService IsDead filter not in Task 4.2 | Added to Task 4.2 | Documented |
| GAP-13 | Low -- Q85 cause-of-death not in P1-P19 table | Documentation note added | Documented |
| GAP-14 | Low -- AimedStrikePenalty not in traceability table | Added to traceability table + Tasks 2.3, 7.4 | Documented |
| GAP-15 | Low -- SeveranceBleedRate not in traceability table | Added to traceability table + Tasks 2.3, 7.3 | Documented |

**High-severity gaps:** 6 (GAP-01, 02, 04, 07, 08, 10, 12)
**All gaps are documentation/planning gaps -- no design decisions needed. The architecture is sound.**

---

## Document References

- **Analysis document:** `analysis-hierarchy-rethink.md` -- Q1-Q87, R1-R38, S1-S17, G1-G7, P1-P19, 86 principles, 29-step migration order
- **Diagrams:** `diagrams/diagram-proposed-hierarchy-rethink.md` (navigation index) + layers 1-6
  - Layer 1: `rethink-layer1-interfaces.md` -- 7 interfaces
  - Layer 2: `rethink-layer2-physical.md` -- PhysicalBase, ComponentObject, HeldBodyPart, ResourceChunkEntity
  - Layer 3: `rethink-layer3-composites.md` -- CreatureEntity, AssembledItem, all value objects and services
  - Layer 4: `rethink-layer4-containers.md` -- Equipment, armour, containers, MaterialDefinition
  - Layer 5: `rethink-layer5-floor.md` -- PlacedObject, PlacedPickupService, ContainerService, deferred content
  - Layer 6: `rethink-layer6-overview.md` -- Cross-layer overview, 4-service combat architecture, all services
- **Project instructions:** `.github/copilot-instructions.md`, `Core.instructions.md`, `GraphicsEngine.instructions.md`, `DataAccess.instructions.md`
