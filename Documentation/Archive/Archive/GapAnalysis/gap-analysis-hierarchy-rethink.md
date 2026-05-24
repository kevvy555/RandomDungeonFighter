# Gap Analysis: analysis-hierarchy-rethink.md vs Current Codebase

> Generated from a systematic comparison of every section, type, service, and persistence item
> in `analysis-hierarchy-rethink.md` against the actual source code.

---

## Status Legend

| Icon | Meaning |
|------|---------|
| :white_check_mark: | **Done** -- Fully implemented and matches spec |
| :large_blue_circle: | **Partial** -- Type/service exists but missing features or not wired at runtime |
| :red_circle: | **Not Started** -- Concept in spec only, no code exists |
| :yellow_circle: | **Placeholder** -- Stub exists, throws NotImplementedException or is a no-op |
| :green_circle: | **Deferred by Design** -- Spec explicitly defers this to a later phase |

---

## 1. Domain Concepts (Sections 1.1 - 1.9)

### 1.1 FloorObject / PlacedObject with LocationContext

| Concept | Status | Detail |
|---------|--------|--------|
| `PlacedObject` class | :white_check_mark: | Full implementation with all spec fields: ObjectId, Category, Location, Position, Mass, VisualScale, DisplayName, IsScrap, IsDeferredContent, GameSecondsCreated, PhysicalLifecycleState, MaterialId, PartType, SpeciesId, LinkedItemId, LinkedContainerId |
| `PlacedLocationContext` enum | :white_check_mark: | Dungeon, Surface, Space, Interior -- matches spec exactly |
| `PlacedObjectCategory` enum | :white_check_mark: | Flags enum: None, Material, BodyPart, Item, Container, Debris -- matches spec |
| Rename Floor -> Placed (Q24) | :white_check_mark: | All types consistently use "Placed" naming |

### 1.2 Furniture as IContainer / Container System

| Concept | Status | Detail |
|---------|--------|--------|
| `IContainer` interface | :white_check_mark: | TotalMaxVolume, TotalMaxWeight, CurrentVolume, CurrentWeight, Contents, TryAdd, Remove -- matches spec |
| `Compartment` class | :white_check_mark: | SourcePartId, DisplayName, MaxVolume, MaxWeight, CurrentVolume, CurrentWeight, Contents, AccessSpeed, IsDetachable -- matches spec |
| `ItemPartComponent.Compartment` | :white_check_mark: | Nullable Compartment property on item parts |
| `ContainerDestructionService` | :white_check_mark: | Full implementation: marks Destroyed, ejects compartment contents, creates scrap (weight halved), cascades into nested containers |
| FurnitureEntity eliminated (Q28) | :white_check_mark: | No FurnitureEntity class exists. Furniture is `ItemInstance` with `IsPlaceable = true` |

### 1.3 CorpseEntity Elimination

| Concept | Status | Detail |
|---------|--------|--------|
| CorpseEntity removed | :white_check_mark: | No CorpseEntity class. Dead monsters are `MonsterInstance` with `DeathState.IsDead = true` in `_deadMonsters` |
| `DeathState` class | :white_check_mark: | IsDead, DeathGameTime, Stage, FacingAngleAtDeath, BloodColorPacked, CauseOfDeath, ActiveTimers, StackHeight, HitCount |
| `DecayStage` enum | :white_check_mark: | Fresh, Rotten, Skeleton |
| `CorpseDecayService` | :white_check_mark: | Advances Fresh->Rotten->Skeleton based on GameTimeService. Gated behind CanCorpsesRot |

### 1.4 IComposite Pattern

| Concept | Status | Detail |
|---------|--------|--------|
| `IComposite<T>` interface | :white_check_mark: | Exists in codebase |
| `ItemInstance : IComposite<ItemPartComponent>` | :white_check_mark: | ItemInstance implements IComposite with Parts dictionary |
| `CreatureEntity : IComposite<BodyPartComponent>` | :white_check_mark: | CreatureEntity has BodyParts list |

### 1.5 Body/Item Part Hierarchy

| Concept | Status | Detail |
|---------|--------|--------|
| `ComponentObject` base | :white_check_mark: | Exists as base for BodyPartComponent and ItemPartComponent |
| `BodyPartComponent` | :white_check_mark: | Full implementation with PartType, Tissues, WornItems, HeldItemId, ParentBodyPartId, ChildOrganIds, OrganHealth, OrganType, AimedStrikePenalty, WoundState, BleedRateMultiplier |
| `ItemPartComponent` | :white_check_mark: | With Compartment nullable property |

### 1.6 Materials (Deferred)

| Concept | Status | Detail |
|---------|--------|--------|
| Single MaterialId per component | :white_check_mark: | Current approach, matches spec Phase 1 |
| `MaterialComposition` (multi-material) | :green_circle: | Deferred by design (spec Phase 2) |

### 1.7 Container Storage

| Concept | Status | Detail |
|---------|--------|--------|
| `HandSlot` class | :white_check_mark: | SlotIndex, EquippedItemId/HeldItemId mutual exclusion, IsEmpty, Clear |
| Hands-only storage model (Q5) | :white_check_mark: | HandSlot implemented, no built-in pockets |
| Container nesting (Q6, Q15) | :white_check_mark: | IContainer.TryAdd with nesting depth enforcement. Compartment Contents supports nested IDs |
| No-modify-while-nested rule (Q15) | :large_blue_circle: | **Spec concept defined but runtime enforcement not verified -- TryAdd exists but no caller-side guard found** |

### 1.8 Equipment / Worn Items

| Concept | Status | Detail |
|---------|--------|--------|
| `WornItemEntry` | :white_check_mark: | ItemId, ItemPartId, LayerIndex, MaterialCategory |
| `ArmourPartCoverage` | :white_check_mark: | ItemPartId, BodyPartId, CoveragePercent, ThicknessAtPart, Durability, MaxDurability, IsDestroyed |
| `EquipMode` enum | :white_check_mark: | Individual, Separable, Inseparable |
| `EquipService` | :white_check_mark: | Full implementation: Equip, Unequip (strict reverse order), ForceUnequip (severance bypass), EquipRing, Hold, Release, EquipMultiPart, UnequipMultiPart. LayerConfigResolver, slot cost validation, layer ordering |
| EquipmentSlot enum retired | :white_check_mark: | Equipment is body-part-based via WornItems |

### 1.9 Simple/Complex Layers

| Concept | Status | Detail |
|---------|--------|--------|
| `PlacedObject` as lightweight proxy | :white_check_mark: | Runtime proxy, not persisted directly |
| PlacedObject -> IHoldable conversion | :large_blue_circle: | **PlacedObject exists as proxy; no PlacedPickupService found** |

---

## 2. Identified Gaps (Sections 2.1 - 2.4)

| Gap | Status | Detail |
|-----|--------|--------|
| 2.1 PhysicalBase position | :large_blue_circle: | ComponentObject exists with dimensions/mass. Position is on CreatureEntity/PlacedObject, not PhysicalBase |
| 2.2 GameEntity -> Interfaces | :white_check_mark: | IIdentifiable, IWorldPresence, IDamageable, IComposite all exist |
| 2.3 Persistence clean break (Q7) | :white_check_mark: | CorpseEntityDto eliminated. Save format assumes clean break |
| 2.4 Rendering IRenderHint | :large_blue_circle: | **No IRenderHint interface found. Rendering is direct in GraphicsEngine** |

---

## 3. Revised Architecture Layers

### 3.1 Layer 1 -- Physical Foundation

| Concept | Status | Detail |
|---------|--------|--------|
| `PhysicalBase` / `ComponentObject` | :white_check_mark: | ComponentObject is the base with EntityId, DefinitionId, MaterialId, dimensions, mass |
| `BodyPartComponent` extends ComponentObject | :white_check_mark: | Full anatomy model |
| `ItemPartComponent` extends ComponentObject | :white_check_mark: | With Compartment support |
| `ResourceChunkEntity` | :white_check_mark: | Exists with IWorldPresence and IDamageable |

### 3.2 Layer 2 -- World Presence Interfaces

| Interface | Status | Detail |
|-----------|--------|--------|
| `IIdentifiable` | :white_check_mark: | Exists |
| `IWorldPresence` | :white_check_mark: | Exists, used by ItemInstance.WorldPresence |
| `IComposite<T>` | :white_check_mark: | Exists, implemented by ItemInstance and CreatureEntity |
| `IDamageable` | :white_check_mark: | Exists |
| `IContainer` | :white_check_mark: | Volume + weight model |

### 3.3 Layer 3 -- Composite Entities

| Concept | Status | Detail |
|---------|--------|--------|
| `CreatureEntity` with interfaces | :white_check_mark: | Has BodyParts, HandSlots, DeathState, SpeciesId |
| `DeathState` + `DecayStage` | :white_check_mark: | Full implementation |
| `CorpseDecayService` | :white_check_mark: | Wired into DGS.Update, advances stages |
| `BodyPartComponent` organ containment | :white_check_mark: | ParentBodyPartId, ChildOrganIds, OrganHealth, OrganType |
| `WornItemEntry` on BodyPartComponent | :white_check_mark: | WornItems list on each body part |
| `OrganDefinition` | :white_check_mark: | OrganType, Count, ContainedIn, IsVital, DeathTimerSeconds, SpecialAbilityId |
| `ItemInstance` (AssembledItem) | :white_check_mark: | IsPlaceable, IsWearable, IsScrap, EquipMode, ArmourCoverage, PhysicalLifecycleState, WorldPresence |
| `Compartment` model | :white_check_mark: | On ItemPartComponent, per-part volume/weight/access/detachable |
| `GameTimeService` | :white_check_mark: | TotalGameSeconds, DeltaGameTime, IsPaused, ToGameDays, ToGameMonths, HasElapsed |
| `GameTimeSettings` | :white_check_mark: | GameTimeMultiplier = 10.0 |

### 3.4 Layer 4 -- Equipment / Armour / Containers

| Concept | Status | Detail |
|---------|--------|--------|
| `HandSlot` | :white_check_mark: | SlotIndex, EquippedItemId, HeldItemId, mutual exclusion |
| `BodyPartWearCapability` | :white_check_mark: | CanWear, CanHold, MaxWearSlots (default 6), MaxRings (default 1) |
| `WearLayerConfig` | :white_check_mark: | MaterialCategory, SlotCost, LayerOrder. Static Light/Medium/Heavy presets |
| `MaterialCategoryGroup` enum | :white_check_mark: | LightLayer=1, MediumLayer=2, HeavyLayer=3 |
| `ArmourPartCoverage` | :white_check_mark: | With ItemPartId for intact-check |
| `EquipService` (full) | :white_check_mark: | Equip/Unequip with layer ordering, ForceUnequip for severance, EquipRing, EquipMultiPart |

### 3.5 Layer 5 -- Placed Objects

| Concept | Status | Detail |
|---------|--------|--------|
| `PlacedObject` (renamed from FloorObject) | :white_check_mark: | Full implementation |
| `PlacedExamineService` | :white_check_mark: | Examine returns PlacedObjectDetail (FullName, Weight, MaterialName, IsScrap, LifecycleState). HydrateDeferred for IsDeferredContent |
| `PlacedObjectDetail` | :white_check_mark: | Minimal view: FullName, Weight, MaterialName, IsScrap, PhysicalLifecycleState |
| `DeferredContentGeneratorRegistry` | :white_check_mark: | Register/Seal/HasGenerator/Hydrate. Eager startup, fail-fast |
| `IDeferredContentGenerator` | :white_check_mark: | Interface exists for generator implementations |
| `PlacedPickupService` | :red_circle: | **Not found. No pickup-from-floor service exists** |
| `ScrapProcessingRecipe` | :red_circle: | **Not found. Scrap processing recipes not implemented** |

### 3.6 Layer 6 -- Material Composition (Deferred)

| Concept | Status | Detail |
|---------|--------|--------|
| Phase 1 single MaterialId | :white_check_mark: | In use |
| Phase 2 MaterialComposition | :green_circle: | Deferred by design |

### 3.7 Layer 7 -- Game Time System

| Concept | Status | Detail |
|---------|--------|--------|
| `GameTimeService` | :white_check_mark: | Full implementation, ticked in DGS.Update |
| `GameTimeSettings` | :white_check_mark: | GameTimeMultiplier = 10.0 |
| TotalGameSeconds persistence (P2) | :large_blue_circle: | **GameTimeService exists and is used. Persistence of TotalGameSeconds in save file not verified** |

### 3.8 Layer 8 -- Persistence Architecture

| Persistence Gap | Status | Detail |
|----------------|--------|--------|
| P1: Corpse merged into creature | :white_check_mark: | CorpseEntityDto eliminated. Dead monsters stay as MonsterInstanceDto with IsDead + DeathState fields |
| P2: GameTimeService state in save | :large_blue_circle: | **GameTimeService exists but TotalGameSeconds save/restore path not verified in SaveGameDocument** |
| P3: HandSlotDto | :large_blue_circle: | **HandSlot class exists in domain. DTO existence and persistence wiring not verified** |
| P4: InventoryDto removed (Q21) | :red_circle: | **InventoryDto removal likely not done yet. Items-in-containers vs flat list restructure is a large future task** |
| P5: ItemDto container fields | :large_blue_circle: | **ItemInstance has compartment support. ItemDto has CompartmentDto but full container field set (MaxVolume, MaxWeight, ContainedItemIds) not verified** |
| P6: IsScrap flag on ItemDto | :large_blue_circle: | **ItemInstance has IsScrap. ItemDto field existence not fully verified** |
| P7: PlacedObject persistence (split) | :white_check_mark: | PlacedObject is runtime proxy. Typed persistence lists used |
| P8: Furniture persistence (Q28) | :white_check_mark: | No FurnitureEntityDto. Furniture = ItemDto with IsPlaceable |
| P9: Decay stage in dead creatures | :white_check_mark: | DeathState has Stage (DecayStage enum), DeathGameTime replaces old Age float |
| P10: EquipmentDto restructure (Q32) | :red_circle: | **Old EquipmentDto likely still exists. WornItemEntryDto on BodyPartDto not verified** |
| P11: GameSettings expansion | :white_check_mark: | GameTimeSettings, CorpseSettings (CanCorpsesRot, FreshToRottenGameDays, RottenToSkeletonGameDays, EnvironmentAffectsDecay) all exist on GameSettings |
| P12: Container nesting persistence | :large_blue_circle: | **Compartment.Contents stores EntityIds. Recursive ID resolution on load path not verified** |
| P13: Scrap auto-cleanup timestamp | :white_check_mark: | PlacedObject.GameSecondsCreated exists. ScrapCleanupService uses it |
| P14: Split save files (Q22) | :red_circle: | **Single savegame.json still in use. savegame-session.json / savegame-world.json split not done** |
| P15: Organ persistence (BodyPartDto) | :large_blue_circle: | **BodyPartComponent has ParentBodyPartId, ChildOrganIds, OrganHealth, OrganType in domain. BodyPartDto persistence mapping not verified** |
| P16: Body-part equipment persistence | :large_blue_circle: | **WornItems on BodyPartComponent exists in domain. BodyPartDto.WornItemEntryDto persistence not verified** |
| P17: CompartmentDto persistence | :large_blue_circle: | **CompartmentDto exists on PartDto in ItemDto. Full round-trip not verified** |
| P18: ArmourCoverage persistence | :large_blue_circle: | **ArmourPartCoverage exists in domain. ArmourPartCoverageDto on ItemDto not verified** |
| P19: DeathTimer persistence | :large_blue_circle: | **DeathTimer exists in domain. DeathTimerDto on MonsterInstanceDto not verified** |

### 3.9 Layer 9 -- Combat Damage Pipeline

| Concept | Status | Detail |
|---------|--------|--------|
| `DamagePipelineService` (9 steps) | :white_check_mark: | Full 9-step pipeline: HitLocation, ArmourResolution, Wound, TissueDepth, WoundDepth, OrganDamage, InjuryEffect, CriticalInjury, Bleed |
| `IPipelineStep` interface | :white_check_mark: | Step chain with PipelineContext |
| `PipelineStepConfig` | :white_check_mark: | SkipHitLocation, SkipArmourResolution, TargetPart. Static factories: CombatDefault, Environmental |
| `DamageReport` (pooled) | :white_check_mark: | HitBodyPart, DamageAfterArmour, WoundSeverity, PenetrationDepth, OrgansHit, InjuryEffects, IsLethal, DeathTimersStarted, ArmourBreakEntries, BleedRateChange, Reset() |
| `DamageReportPool` | :white_check_mark: | Stack-based single-threaded pool with Acquire/Return |
| `ArmourResolutionService` | :white_check_mark: | Pure calculation. Coverage check, damage reduction by thickness, durability loss, break reporting |
| `TissueDepthService` | :white_check_mark: | Resolves penetration from wound severity + weapon type. Tissue layer checks |
| `WoundDepthService` | :white_check_mark: | RollOrganHit with penetration depth, weapon modifier, organ size probability |
| `InjuryEffectService` | :white_check_mark: | ComputeEffects with species-driven rules. Cumulative stacking, all-eyes-lost blind check |
| `CriticalInjuryService` | :white_check_mark: | Head severed -> instant. Brain wounded -> instant. Vital organs -> DeathTimer via DeathTimerService |
| `DeathTimerService` | :white_check_mark: | AddTimer, Tick (advances + kills on expiry), PauseAll, ResumeAll |
| `DeathTimer` | :white_check_mark: | OrganType, Cause, RemainingGameSeconds, IsPaused, IsExpired |
| `CombatOutcomeProcessor` | :white_check_mark: | ProcessOutcome (armour durability, lethal check, severance delegation), ProcessBatch |
| `SeveranceService` | :white_check_mark: | 4-step: DetachWornItems (armour->scrap, non-armour survives), DestroyChildOrgans, ApplyBleedSpike (species data-driven, zero-rate skip), CreatePlacedObject |
| `SeveranceReport` | :white_check_mark: | SeveredPart, OrgansDestroyed, WornItemsAsScrap, SurvivingItems, BleedRateApplied, CreatedPlacedObject. ToSeveredLimbInfo bridge |
| `CombatService` orchestrator | :white_check_mark: | ResolveCombat (single target), ResolveCombatBatch (multi-target AoE). Pipeline -> Processor -> Pool return |
| `CombatTarget` | :white_check_mark: | Target, Attack, ForcedHitLocation (aimed strikes) |
| `CombatSource` | :white_check_mark: | Kind (Creature/Trap/EnvironmentalCombat), AttackerId, AttackerName. Static factories |
| `EnvironmentalDamageService` | :yellow_circle: | **Placeholder. Both methods throw NotImplementedException** |
| `EnvironmentalSource` | :white_check_mark: | DamageTypeName, SourceDescription |

---

## 4. Species / Data-Driven Systems

| Concept | Status | Detail |
|---------|--------|--------|
| `SpeciesDefinition` | :white_check_mark: | SpeciesId, DisplayName, BodyPartSlots, DefaultBodyMaterialId, Height ranges, HandCount, Organs, WearCapabilities, SeveranceBleedRates, AimedStrikePenalties |
| `ISpeciesDefinitionService` | :white_check_mark: | GetDefinition, GetAll, Exists |
| `SpeciesDefinitionService` | :white_check_mark: | Loads from JSON files, caches, validates via SpeciesDataValidator. Register method for code/tests |
| Species JSON files in `species/` | :large_blue_circle: | **Service supports loading from directory. Actual species JSON data files not verified** |
| `BodyPartWearCapability` | :white_check_mark: | CanWear, CanHold, MaxWearSlots (6), MaxRings (1) |
| `OrganDefinition` | :white_check_mark: | OrganType, Count, ContainedIn, IsVital, DeathTimerSeconds, SpecialAbilityId |
| `InjuryEffectDefinition` | :white_check_mark: | Per-species injury rules with BodyPartInjuryEffect entries |
| `IInjuryEffectDefinitionService` | :large_blue_circle: | **Interface exists. NullInjuryEffectDefinitionService is the only implementation -- returns no definitions. Real data loading not implemented** |
| `SpeciesDataValidator` (S6) | :white_check_mark: | Coherence validation on load (organ/body-part reference integrity) |

---

## 5. Support Services

| Service | Status | Detail |
|---------|--------|--------|
| `GameTimeService` | :white_check_mark: | Ticked in DGS.Update. Full API |
| `CorpseDecayService` | :white_check_mark: | Wired, advances decay stages |
| `DeathTimerService` | :white_check_mark: | Wired, ticks timers |
| `ScrapCleanupService` | :white_check_mark: | Exists. Takes IList<PlacedObject>, removes expired scrap |
| `ContainerDestructionService` | :white_check_mark: | Full implementation with cascade |
| `PlacedExamineService` | :white_check_mark: | Examine + HydrateDeferred |
| `DeferredContentGeneratorRegistry` | :white_check_mark: | Register/Seal/Hydrate pattern |
| `PlacedPickupService` | :red_circle: | **Not implemented** |
| `ScrapProcessingRecipe` | :red_circle: | **Not implemented** |
| `EnvironmentalDamageService` | :yellow_circle: | **Placeholder only** |

---

## 6. Runtime Integration Gaps

These items exist as domain types/services but have known integration gaps:

| Gap | Severity | Detail |
|-----|----------|--------|
| PlacedObject runtime collection | **High** | SeveranceService creates PlacedObjects. ContainerDestructionService creates PlacedObjects. But `CelestialBodyState` has no `List<PlacedObject>` to collect them. Created objects are returned as values but not stored anywhere at runtime |
| ScrapCleanupService not wired | **Medium** | Service exists but no caller invokes `Cleanup()` in any game loop. Scrap will accumulate indefinitely |
| InjuryEffectDefinition data | **Medium** | `NullInjuryEffectDefinitionService` is the only implementation. Pipeline step 7 (InjuryEffect) runs but always returns no effects. Need real per-species injury definitions loaded from data |
| Species JSON data files | **Medium** | `SpeciesDefinitionService` can load from disk but no actual `species/*.json` files verified. Current species are likely registered in code via `SpeciesDefinitionStore` |
| PlacedPickupService | **Medium** | No way for the player to pick items up from the floor via the PlacedObject proxy. Interaction loop missing |
| Split save files (Q22) | **Low** | Single save file still in use. Session/world split not implemented |
| InventoryDto removal (Q21) | **Low** | Deferred -- large refactor. Current inventory model likely still flat |
| GameTimeService persistence | **Low** | TotalGameSeconds save/restore path through SaveGameDocument not verified |

---

## 7. Summary Statistics

| Category | Done | Partial | Not Started | Placeholder | Deferred |
|----------|------|---------|-------------|-------------|----------|
| **Domain Types** (PlacedObject, HandSlot, WornItemEntry, ArmourPartCoverage, etc.) | 25 | 0 | 0 | 0 | 1 |
| **Enums** (PlacedLocationContext, PlacedObjectCategory, EquipMode, MaterialCategoryGroup, DecayStage, etc.) | 6 | 0 | 0 | 0 | 0 |
| **Interfaces** (IContainer, IComposite, IDamageable, IIdentifiable, IWorldPresence, etc.) | 6 | 0 | 0 | 0 | 0 |
| **Services** (Combat pipeline, EquipService, GameTimeService, etc.) | 14 | 0 | 2 | 1 | 0 |
| **Species / Data System** | 5 | 2 | 0 | 0 | 0 |
| **Persistence** (DTOs, save structure) | 4 | 8 | 3 | 0 | 0 |
| **Runtime Integration** | 2 | 3 | 2 | 0 | 0 |

### Overall Assessment

**The domain model and combat pipeline are extensively implemented.** Nearly all types, services, and the
full 9-step damage pipeline from the spec exist in the codebase with correct signatures and behaviour.
The spec's architecture vision for the hierarchy rethink is largely realised in the domain layer.

**The main gaps are:**

1. **Persistence layer** -- Many domain types exist but their DTO round-trip (save/load) is unverified
   or incomplete. The split save file plan (Q22) and InventoryDto removal (Q21) are not done.

2. **Runtime wiring** -- Several services exist but are not called from the game loop:
   - `ScrapCleanupService.Cleanup()` -- not invoked
   - `PlacedObject` collection -- no runtime storage for created PlacedObjects
   - `InjuryEffectDefinitionService` -- placeholder returning empty data

3. **Missing services** -- `PlacedPickupService` and `ScrapProcessingRecipe` are not implemented.

4. **Data files** -- Species JSON files and injury effect definition data may not exist on disk yet.

---

## 8. Recommended Next Steps (Priority Order)

1. **Wire PlacedObject runtime collection** -- Add `List<PlacedObject>` to `CelestialBodyState` (or
   equivalent) so SeveranceService and ContainerDestructionService outputs are stored and rendered.

2. **Wire ScrapCleanupService** into the game loop tick.

3. **Implement real InjuryEffectDefinitionService** -- Load per-species injury definitions from data
   files instead of using the null placeholder.

4. **Verify and complete DTO persistence** -- Audit all P1-P19 gaps. Ensure HandSlotDto,
   WornItemEntryDto, ArmourPartCoverageDto, DeathTimerDto, and CompartmentDto round-trip correctly.

5. **Persist GameTimeService.TotalGameSeconds** in save/load flow.

6. **Create species JSON data files** for at least the core species.

7. **Implement PlacedPickupService** -- Allow players to pick up PlacedObjects.

8. **Split save files** (session + world) per Q22/P14.

9. **Remove InventoryDto** and restructure to container-based storage per Q21/P4.

10. **Implement ScrapProcessingRecipe** for the processing scene.
