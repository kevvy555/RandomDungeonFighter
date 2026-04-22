# Proposed Architecture — Hierarchy Rethink

> Synthesises the user's rethink with codebase realities.
> **Updated with all resolved decisions from Q1-Q83, R1-R38, S1-S17, G1-G7, and persistence review (P1-P19).**
>
> Major changes (Q24-Q48): FurnitureEntity eliminated — all containers are AssembledItem with flags.
> WearableContainer eliminated. EquipmentSlot enum retired — equipment binds to body parts.
> Floor renamed to Placed throughout. Organ system as child body parts with species-defined counts.
> 9-step combat damage pipeline with armour resolution, wound depth, organ targeting, data-driven injury effects.
> Three equip modes: Individual, Separable, Inseparable. Multi-compartment containers from parts.
> Configurable wear layers with MaterialCategoryGroup. Per-finger ring slots. Deferred content for dungeon containers.
>
> Changes (Q49-Q55, S1-S4): MaterialCategoryGroup moved to material definition (Q55) — material type
> determines layerability, not species. SpeciesDefinitionService (S1) loads per-species JSON files (Q49).
> DamageReport value object (S2). ArmourPartCoverage gains ItemPartId (S3).
> DeferredContentGeneratorRegistry (S4). Healing deferred (Q54). Inseparable equip with missing parts (Q53).
>
> Changes (Q56-Q60, S5-S7): FIXED numeric slot costs (Q59) — LightLayer=1, MediumLayer=2, HeavyLayer=3.
> MaxWearSlots standardised to 6. No "all remaining" concept. Equip-order constraint innermost-first (S5).
> SpeciesDefinitionService coherence validation (S6). No species schema validation (Q56). DamageReport
> armour-break events (S7) and object pooling (Q58). DeferredContentGeneratorRegistry startup registration (Q57).
> Monster armour at dungeon generation (Q60).
>
> Changes (Q61-Q64, S8-S10): Strict reverse unequip order — outermost first, no auto-cascade (Q61).
> DamagePipelineService is pure calculation (Q62, S9) — new CombatOutcomeProcessor handles all side effects.
> MaxWearSlots configurable per species/body part, default 6 (Q63, S8). `int LayerOrder` on
> MaterialCategoryGroup for data-driven equip/unequip ordering (S10). Single-threaded Stack pool for
> DamageReport (Q64).
>
> Changes (Q65-Q68, S11-S12): **SeveranceService (Q65, S11)** — dedicated service for body part severance
> cascading effects (worn item detachment, organ destruction, bleed spike, limb becomes PlacedObject).
> **Batch DamageReport processing (Q66)** — CombatOutcomeProcessor.ProcessBatch for multi-hit/AoE attacks.
> **Pipeline reads live state directly (Q67)** — no pre-snapshot, single-threaded ensures consistency.
> **CombatService orchestrator (Q68, S12)** — thin service owning combat flow: pipeline -> processor ->
> pool return. Single entry point for AI, player, traps. **4-service combat architecture complete.**
>
> Changes (Q69-Q72, S13-S14): **Severed limb as single PlacedObject (Q69)** — limb and worn items stay
> together, worn armour treated as scrap. **CombatService combat-only (Q70)** — handles combat damage only,
> not fall/poison/environmental. **Multi-target AoE batching (Q71)** — ResolveCombatBatch with
> List&lt;CombatTarget&gt; for cross-creature processing. **Data-driven severance bleed (Q72)** —
> SeveranceBleedRate per species/body part in species definition. **CombatSource attribution (S13/R34)** —
> identifies attacker (creature, trap, environmental combat) for log, AI retaliation, XP tracking.
> **SeveranceReport value object (S14/R35)** — returned by SeveranceService, consumed by
> CombatOutcomeProcessor for UI consolidation.
>
> Changes (Q73-Q77, S15-S17): **Configurable pipeline steps (Q73)** — DamagePipelineService accepts
> PipelineStepConfig to skip steps for non-combat damage (same pipeline, reduced config).
> **CombatTarget value object (S15/R36)** — { Target, Attack, ForcedHitLocation? } for aimed strikes.
> **Multiple attacks per creature (Q74)** via multiple CombatTarget entries (e.g. dual-wielding).
> **Severance scrap conversion (Q75)** — armour converted to scrap using ContainerDestructionService
> pattern; **non-armour items survive (S16/R37)** — WornItemsAsScrap/SurvivingItems split on
> SeveranceReport. **Zero bleed rate skip (Q76)** — golem stone arm, no bleed spike.
> **Self-inflicted CombatSource (Q77)** — AI self-target guard prevents self-retaliation.
> **EnvironmentalDamageService placeholder (S17/R38)** — reserved for future non-combat damage.
>
> Changes (Q78-Q83): **EnvironmentalSource value object (Q78)** — non-combat damage uses dedicated
> EnvironmentalSource (DamageTypeName, SourceDescription) instead of CombatSource. CombatSource stays
> combat-only. **Aimed strike accuracy penalty (Q79)** — configurable per body part, smaller targets
> harder to hit. **Spell attacks via CombatTarget (Q80)** — spells use AttackDefinition, can miss,
> no separate damage path. **Severance scrap reprocessable (Q81)** — same processing path as container
> scrap (R7), different materials may need different methods. **No special AI self-damage behaviour
> (Q82)** — skip retaliation only, damage processed normally. **EnvironmentalDamageService instant/
> over-time split (Q83)** — ApplyInstantDamage for one-shot, ApplyOverTimeDamage with tick rate
> for sustained damage.
>
> This file is a navigation index. Each layer is its own diagram file for readability.

---

## Diagrams

| File | Contents |
|------|----------|
| [Layer 1 — Interfaces](./rethink-layer1-interfaces.md) | All behavioural contracts (IPhysical, IIdentifiable, IWorldPresence, IComposite, IDamageable, IContainer with volume+weight from Compartments, IHoldable). No NestingDepth (Q15). |
| [Layer 2 — Physical Foundation](./rethink-layer2-physical.md) | PhysicalBase, ComponentObject, BodyPartComponent, ItemPartComponent, ResourceChunkEntity |
| [Layer 3 — Composite Entities](./rethink-layer3-composites.md) | CreatureEntity + HandSlots + organ containment (Q36), Character, MonsterInstance, AssembledItem (IsPlaceable/IsWearable/EquipMode Q28/Q43), WornItemEntry (Q32), Compartment (Q26), OrganDefinition (Q45), DeathState, DecayStage, CorpseDecayService, GameTimeService, **SpeciesDefinitionService with coherence validation (S1, S6)** |
| [Layer 4 — Equipment, Armour, Containers](./rethink-layer4-containers.md) | EquipService (replaces Equipment Q32) with **equip-order constraint (S5)** and **strict reverse unequip (Q61)** using **LayerOrder integer comparison (S10)**, BodyPartWearCapability with MaxWearSlots configurable per species/body part, default 6 (Q48, Q55, Q59, Q63, S8), **MaterialDefinition with MaterialCategoryGroup renamed LightLayer/MediumLayer/HeavyLayer with FIXED costs 1/2/3 and LayerOrder (Q55, Q59, S10)**, WearLayerConfig per material (Q55), ArmourPartCoverage with ItemPartId (Q33, S3), EquipMode (Q43), ContainerDestructionService, ScrapProcessingRecipe, **SpeciesDefinitionService with coherence validation (S1, S6)**. **FurnitureEntity/WearableContainer/Equipment ELIMINATED (Q28).** |
| [Layer 5 — Placed Objects](./rethink-layer5-floor.md) | PlacedObject (renamed from FloorObject Q24), PlacedLocationContext, PlacedObjectCategory, PlacedPickupService, PlacedExamineService (+ IsDeferredContent Q42, Q50), ScrapCleanupService (Q23), PlacedObjectDetail, **DeferredContentGeneratorRegistry with startup registration (S4, Q57)** |
| [Layer 6 — Full Overview](./rethink-layer6-overview.md) | Cross-layer relationships: **CombatService orchestrator (Q68, S12)** as single entry point for **combat damage only (Q70)** with **CombatSource attribution (S13/R34)** including **self-inflicted damage (Q77)** and **no special AI self-damage behaviour (Q82)**, **CombatTarget value object (S15/R36)** with aimed strikes and **accuracy penalty (Q79)**, **spell attacks via AttackDefinition (Q80)**, and **multiple attacks per creature (Q74)**, **multi-target AoE batching (Q71)**, DamagePipelineService (G5) as **pure calculation reading live state (Q62, S9, Q67)** with **configurable step chain (Q73)** via PipelineStepConfig, returning **DamageReport with armour-break events and pooling (S2, S7, Q58, Q64)**, **CombatOutcomeProcessor (Q62, S9)** handling all combat side effects with **CombatSource for UI/log (S13)**, **SeveranceReport consumption (S14)** with **WornItemsAsScrap/SurvivingItems split (S16/R37)**, **severance delegation to SeveranceService (Q65, S11)** and **batch processing (Q66)**, **SeveranceService (Q65, S11)** for severance cascades returning **SeveranceReport (S14/R35)** with **scrap conversion (Q75)** and **scrap reprocessable (Q81)**, **non-armour survival (S16)**, **zero bleed skip (Q76)**, **single PlacedObject for severed limbs (Q69)** and **data-driven SeveranceBleedRate per species/body part (Q72)**, **EnvironmentalDamageService placeholder (S17/R38)** with **EnvironmentalSource (Q78)** for attribution and **instant/over-time split (Q83)** via reduced PipelineStepConfig, EquipService with **MaterialDefinition (Q55, Q59)**, **equip-order (S5)**, **strict reverse unequip (Q61)**, and **LayerOrder (S10)**, InjuryEffectService, **SpeciesDefinitionService with coherence validation (S1, S6, Q56)**, organ/armour/equipment binding, GameTimeService, CorpseDecayService, ContainerDestructionService, ScrapCleanupService, PlacedExamineService with **DeferredContentGeneratorRegistry startup registration (S4, Q57)**. **4-service combat architecture: CombatService -> DamagePipelineService -> CombatOutcomeProcessor -> SeveranceService.** |

---

## Layer Summary (text)

**Layer 1 — Interfaces:** `IPhysical`, `IIdentifiable`, `IWorldPresence` (Position/Rotation/Segment), `IComposite<T>`, `IDamageable`, `IContainer` (TotalMaxVolume/TotalMaxWeight from Compartments — no NestingDepth per Q15), `IHoldable`

**Layer 2 — Physical Foundation (atomic, single-material objects):**
- `PhysicalBase` (abstract) — Width/Height/Depth/MaterialId/Mass
- `ComponentObject` (abstract) — ComponentId/Durability/Transform
- `BodyPartComponent` — PartType/Tissues (mapped to materials per Q4)/WoundState/BleedRate/WornItems (Q32)/ParentBodyPartId/ChildOrganIds (Q36)
- `ItemPartComponent` — MQ/AQ/Transform2D/Compartment (optional, Q26)
- `ResourceChunkEntity` — Purity/Yield/SurfaceHardness

**Layer 3 — Composite Entities (made of components):**
- `CreatureEntity` — IComposite(BodyPartComponent), HandSlots (count = `SpeciesDefinition.HandCount` per Q5, Q12), DeathState with DecayStage
- `Character` extends `CreatureEntity`; `MonsterInstance` extends `Character`
- `AssembledItem` — IComposite(ItemPartComponent), IWorldPresence, LifecycleState, `IsScrap` (Q11), `IsPlaceable`/`IsWearable` flags (Q28), `EquipMode` (Q43)
- `WornItemEntry` — ItemId, LayerIndex, MaterialCategory (Q32). Equipment bound per body part.
- `Compartment` — per-part container storage: MaxVolume/MaxWeight/AccessSpeed/IsDetachable/Contents (Q26, Q29, Q30)
- `OrganDefinition` — species data: OrganType, Count, IsVital, DeathTimerSeconds, SpecialAbilityId (Q45, R11)
- `DecayStage` enum — Fresh/Rotten/Skeleton (Q9). Gated by `CanCorpsesRot` global setting
- `CorpseDecayService` — advances decay using game time. Fresh->Rotten = 3 game-days, Rotten->Skeleton = 60 game-days (Q9, Q13)
- `GameTimeService` — tracks game time at configurable multiplier (default 10x). 1 game-day = 86400 game-seconds. Persisted in `SaveGameDocument.TotalGameSeconds`, resumes on load (Q13, Q16)
- `HandSlot` — one item per hand, equipped or held, not both. 0 hands = cannot hold anything (Q5, Q12, Q18)

**Layer 4 — Equipment, Armour, and Containers:**
- `IContainer` — TotalMaxVolume/TotalMaxWeight from sum of Compartments. No NestingDepth (Q15).
- `AssembledItem` implements `IContainer` if it has Compartments. `IsPlaceable` = furniture. `IsWearable` = backpack/armour. Both can be true (Q28, Q41).
- `EquipService` — replaces `Equipment` class. Validates equip against `BodyPartWearCapability` (MaxWearSlots configurable per species/body part, default 6 Q63/S8) and material's `MaterialCategoryGroup` (fixed slot consumption 1/2/3, Q59). **Equip-order constraint (S5):** innermost-layer-first. **Strict reverse unequip (Q61):** outermost-first, no auto-cascade. Uses `MaterialCategoryGroup.LayerOrder` integer comparison (S10). Three equip modes. Inseparable items equippable with missing parts (Q53). (Q32, Q43, R16, Q59, S5, Q61, Q63, S8, S10)
- `BodyPartWearCapability` — data-driven per species per body part type. Defines `MaxWearSlots` configurable per species/body part, default 6 (Q59, Q63, S8/R29), `CanWear`, `CanHold`, max rings. **No longer specifies MaterialCategoryGroup (Q55)** (Q48, R21).
- `MaterialDefinition` — **NEW (Q55), UPDATED (Q59, S10).** Each material declares its `MaterialCategoryGroup` and fixed `SlotsConsumed`. LightLayer=1 (LayerOrder 1), MediumLayer=2 (LayerOrder 2), HeavyLayer=3 (LayerOrder 3). No "all remaining". `int LayerOrder` for data-driven ordering (S10).
- `WearLayerConfig` — **moved to MaterialDefinition (Q55).** LightLayer (cloth)=1 slot, MediumLayer (leather)=2, HeavyLayer (metal)=3. Fixed costs (Q59).
- `ArmourPartCoverage` — per armour item: BodyPartId, `ItemPartId` (S3), CoveragePercent, ThicknessAtPart, durability. Multi-part armour (Q33, Q39, R15, S3).
- `SpeciesDefinitionService` — **NEW (S1/R22), UPDATED (Q56, S6/R27).** Loads/caches species data from per-species JSON files (Q49). Validates organ/body-part coherence on load (S6). No schema validation (Q56).
- `ContainerDestructionService` — destruction pipeline: spill contents from all compartments, create scrap (Q1, Q2, Q11)
- `ScrapProcessingRecipe` — auto-generated from material. YieldFactor = 0.9 (90%). Full recovery chain = 55% (Q11)
- **ELIMINATED:** FurnitureEntity, WearableContainer, Equipment class, EquipmentSlot enum (Q28, Q32, G7).

**Layer 5 — Placed Objects (lightweight proxies, renamed from Floor Q24):**
- `PlacedObject` — single type for all placed objects, discriminated by Category + LocationContext. `IsScrap` flag (Q11). `GameSecondsCreated` for cleanup (Q23). `IsDeferredContent` for lazy hydration (Q42).
- `PlacedLocationContext` enum — Dungeon / Surface / Space / Interior
- `PlacedObjectCategory` enum — Material / BodyPart / Item / Container / Debris (Q28 — Furniture->Container)
- `PlacedPickupService` — single pickup entry point, converts PlacedObject to IHoldable
- `PlacedExamineService` — read-only hydration + deferred content generation via `DeferredContentGeneratorRegistry` (S4) for dungeon containers (Q10, Q14, Q42, S4)
- `PlacedObjectDetail` — transient value object: FullName, Weight, MaterialName. Feature-driven expansion (Q14, Q19)
- `ScrapCleanupService` — removes scrap after 1 game-day (86400 game-seconds). Uses GameTimeService (Q23)
- `DeferredContentGeneratorRegistry` — **NEW (S4/R25), UPDATED (Q57).** Registry mapping container type to content generator. All generators register at startup — fail-fast (Q57). Deferred content persists only `IsDeferredContent = true`; contents not pre-generated (Q50).

**Layer 9 — Combat Damage Pipeline (NEW, UPDATED Q62-Q77, S9, S11-S17):**
- `CombatService` — **NEW (Q68, S12/R33), UPDATED (Q70, Q71, Q74, Q77, Q79, Q80, Q82, S13/R34, S15/R36).** Thin orchestrator — single entry point for **combat damage only (Q70)** — non-combat damage via future **EnvironmentalDamageService (S17)** with **EnvironmentalSource (Q78)**. **CombatSource parameter (S13)** identifies attacker including **self-inflicted damage (Q77)** with AI self-target guard — **no special AI behaviour on self-damage (Q82)**. **Spell attacks via CombatTarget with spell's AttackDefinition (Q80).** **CombatTarget value object (S15/R36):** `{ Target, Attack, ForcedHitLocation? }` for aimed strikes with **configurable accuracy penalty per body part (Q79)**. **Multiple attacks per creature (Q74)** via multiple CombatTarget entries. **Multi-target (Q71):** `ResolveCombatBatch(List<CombatTarget>, CombatSource)` with cross-target UI consolidation. Manages DamageReport pool lifecycle.
- `DamagePipelineService` — **pure calculation (Q62, S9/R30), reads live state directly (Q67), UPDATED (Q73):** 9-step chain with **configurable step chain (Q73)** via `PipelineStepConfig`. Default runs all 9 steps. Non-combat damage skips HitLocation/ArmourResolution. Returns `DamageReport` (S2/R23): HitLocation, ArmourResolution, Wound, TissueDepth, WoundDepth, OrganDamage, InjuryEffects, CriticalInjury, Bleed. No pre-snapshot — single-threaded (Q64). (G5, R18)
- `DamageReport` — **NEW (S2/R23), UPDATED (S7/R28, Q58, Q64).** Value object capturing all pipeline step outcomes. **Single-threaded `Stack<DamageReport>` pool (Q64).** Enables combat log, damage preview, unit testing.
- `CombatOutcomeProcessor` — **NEW (Q62, S9/R30), UPDATED (Q65, Q66, S11, S13, S14).** Consumes `DamageReport` and performs all side effects. **CombatSource parameter (S13)** for UI attribution. **Delegates severance to SeveranceService (Q65, S11)** and **consumes SeveranceReport (S14)** with **WornItemsAsScrap/SurvivingItems split (S16)** — routes scrap to ScrapCleanupService. **Supports batch processing (Q66).**
- `SeveranceService` — **NEW (Q65, S11/R32), UPDATED (Q69, Q72, Q75, Q76, Q81, S14/R35, S16/R37).** Handles all severance cascading effects: worn item detachment, child organ destruction. **Armour converted to scrap via ContainerDestructionService pattern (Q75);** **non-armour items survive intact (S16).** **Scrap reprocessable in processing scene (Q81)** — same path as container scrap (R7). **Data-driven SeveranceBleedRate (Q72)** with **zero-rate skip (Q76).** **Returns SeveranceReport (S14)** with WornItemsAsScrap/SurvivingItems split (S16/R37). **Severed limb + worn items as single PlacedObject (Q69).**
- `SeveranceReport` — **NEW (S14/R35), UPDATED (Q75, Q76, S16/R37).** Value object: SeveredPart, OrgansDestroyed, **WornItemsAsScrap** (scrap, Q75), **SurvivingItems** (intact rings/amulets, S16), **BleedRateApplied** (0 when skipped, Q76), CreatedPlacedObject.
- `CombatTarget` — **NEW (S15/R36), UPDATED (Q79, Q80).** Value object: `{ Target, Attack, ForcedHitLocation? }`. One per attack instance. Multiple entries per creature = multiple attacks (Q74). Optional aimed strikes with **configurable accuracy penalty per body part (Q79)**. **Spell attacks use CombatTarget with spell's AttackDefinition (Q80).**
- `PipelineStepConfig` — **NEW (Q73).** Configures pipeline step execution. Default: all 9 steps. Reduced: skip HitLocation + ArmourResolution. Static factories for common configs.
- `EnvironmentalDamageService` — **NEW (S17/R38), UPDATED (Q78, Q83) — PLACEHOLDER.** Future non-combat damage. **Two methods (Q83):** `ApplyInstantDamage` (one-shot) and `ApplyOverTimeDamage` (tick-based). Uses **EnvironmentalSource (Q78)** for attribution (not CombatSource). Calls DamagePipelineService with reduced PipelineStepConfig. Not implemented.
- `EnvironmentalSource` — **NEW (Q78).** Value object: `DamageTypeName` (e.g. "Lava", "Fall"), optional `SourceDescription`. For death log / UI attribution of non-combat damage. No attacker entity. No XP. Separate from CombatSource.
- `ArmourResolutionService` — **pure calculation (Q62), reads live state (Q67):** resolves worn armour at hit location, calculates damage reduction and durability loss, **reports breaks via ArmourBreakEntry** (does not create scrap)
- `TissueDepthService` — resolves tissue hardness using material mappings (Q4)
- `WoundDepthService` — determines penetration depth with weapon-type modifiers (Q44, R14, R20)
- `InjuryEffectService` — applies data-driven `InjuryEffectDefinition` effects. Species-specific. Immediate and over-time (Q37, Q40, R12)
- `CriticalInjuryService` — checks vital organ thresholds, starts `DeathTimer` per organ (R13)
- `DeathTimer` — per-vital-organ timer. Brain = instant. Heart = minutes. Shortest active timer wins. Healing deferred (Q54). (G4, R13)
- **4-service combat architecture:** CombatService (orchestrator) -> DamagePipelineService (calculation) -> CombatOutcomeProcessor (mutation) -> SeveranceService (cascade)

**Layer 8 — Persistence Architecture (P1-P19, R8-R10 confirmed, Q20-Q28 resolved, Q49-Q50 resolved):**
- Split storage: items in `items.json` (including placed furniture with `IsPlaceable` Q28), dead creatures as monsters with `IsDead`, non-item debris as `ScrapPlacedObjectDto` (R8, Q20, Q24)
- **Species definitions: one JSON file per species in `species/` subfolder (Q49, S1/R22).** Loaded by `SpeciesDefinitionService`. Read-only reference data.
- **Deferred content: only `IsDeferredContent = true` persisted, contents NOT pre-generated (Q50).** Generated on first interaction.
- Container-item relationships via `CompartmentDto.ContentIds` on part DTOs (R9, Q26)
- `PlacedObject` is a runtime proxy reconstituted at load time, NOT a persistence concept (R8)
- DTOs expanded: `BodyPartDto` +WornItems/ParentBodyPartId/ChildOrganIds (Q32, Q36), `ItemDto` +IsPlaceable/IsWearable/EquipMode/ArmourCoverage/compartments (Q28, Q33), `MonsterInstanceDto` +death/decay/DeathTimers (P1, P19)
- DTOs eliminated: `CorpseEntityDto` (P1), `InventoryDto` (Q21), `FurnitureEntityDto` (Q28), `EquipmentDto` (Q32)
- New DTOs: `WornItemEntryDto` (P16), `CompartmentDto` (P17), `ArmourPartCoverageDto` (P18), `DeathTimerDto` (P19), `HandSlotDto` (P3), `ScrapPlacedObjectDto` (Q20, Q24)
- Save split into `savegame-session.json` + `savegame-world.json` (Q22)
- Scrap auto-cleanup after 1 game-day via `ScrapCleanupService` (Q23)
