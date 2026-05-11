# Layer 6 — Cross-Layer Overview

> **UPDATED (Q24-Q48):** FurnitureEntity/WearableContainer/Equipment eliminated. Floor->Placed. DamagePipelineService added. EquipService replaces Equipment. Organ/armour relationships added.
> **UPDATED (Q49-Q64, S1-S10):** SpeciesDefinitionService with coherence validation (S1, S6). DamageReport with armour-break events and pooling (S2, S7, Q58, Q64 single-threaded Stack). MaterialDefinition with MaterialCategoryGroup renamed LightLayer/MediumLayer/HeavyLayer with fixed costs and `int LayerOrder` (Q55, Q59, S10). Equip-order constraint (S5). Strict reverse unequip (Q61). MaxWearSlots configurable per species/body part (Q63, S8). DeferredContentGeneratorRegistry with startup registration (S4, Q57). Monster armour at dungeon generation (Q60). No species schema validation (Q56). **Pipeline is pure calculation (Q62, S9)** — new `CombatOutcomeProcessor` handles all combat side effects.
> **UPDATED (Q65-Q68, S11-S12):** **CombatService orchestrator (Q68, S12)** — single entry point for all combat. **SeveranceService (Q65, S11)** — dedicated service for severance cascades, called by CombatOutcomeProcessor. **Batch DamageReport processing (Q66)** — CombatOutcomeProcessor.ProcessBatch for multi-hit/AoE. **Pipeline reads live state (Q67)** — no pre-snapshot. **4-service combat architecture:** CombatService -> DamagePipelineService -> CombatOutcomeProcessor -> SeveranceService.
> **UPDATED (Q69-Q72, S13-S14):** Severed limb+items as single PlacedObject with armour as scrap (Q69). **CombatService combat-only (Q70)** — no fall/poison/environmental. **Multi-target AoE batching (Q71).** Data-driven severance bleed per species/body part (Q72). **CombatSource for attribution (S13)** — identifies attacker for combat log, AI retaliation, XP. **SeveranceReport value object (S14)** — consistent with DamageReport pattern.
> **UPDATED (Q73-Q77, S15-S17):** **Configurable pipeline steps (Q73)** — `PipelineStepConfig` controls which steps run; non-combat damage reuses pipeline. **CombatTarget value object (S15)** with aimed strikes via `ForcedHitLocation`. **Multiple attacks per creature (Q74)** via multiple CombatTarget entries. **Severance scrap conversion (Q75)** using ContainerDestructionService pattern; **non-armour items survive (S16)**. **Zero bleed rate skip (Q76).** **Self-inflicted CombatSource (Q77)** with AI self-target guard. **EnvironmentalDamageService placeholder (S17)** for future non-combat damage.
> **UPDATED (Q78-Q83):** **EnvironmentalSource value object (Q78)** — non-combat damage uses EnvironmentalSource (DamageTypeName, SourceDescription), not CombatSource. **Aimed strike accuracy penalty (Q79)** — configurable per body part. **Spell attacks via CombatTarget (Q80)** — spells use AttackDefinition, can miss. **Severance scrap reprocessable (Q81)** in processing scene. **No special AI self-damage behaviour (Q82).** **EnvironmentalDamageService instant/over-time split (Q83)** — ApplyInstantDamage + ApplyOverTimeDamage methods.

```mermaid
classDiagram
    direction LR

    class PhysicalBase
    class CreatureEntity
    class Character
    class MonsterInstance
    class AssembledItem
    class BodyPartComponent
    class ItemPartComponent
    class HandSlot
    class WornItemEntry
    class Compartment
    class ArmourPartCoverage
    class PlacedObject
    class PlacedPickupService
    class PlacedExamineService
    class ItemStorageService
    class CorpseDecayService
    class ContainerDestructionService
    class DamagePipelineService
    class DamageReport
    class EquipService
    class CombatOutcomeProcessor
    class SeveranceService
    class SeveranceReport
    class CombatService
    class InjuryEffectService
    class GameTimeService
    class SpeciesDefinitionService
    class MaterialDefinition
    class DeferredContentGeneratorRegistry
    class ScrapProcessingRecipe
    class ScrapCleanupService
    class CombatTarget
    class PipelineStepConfig
    class EnvironmentalDamageService
    class EnvironmentalSource
    class IContainer["&lt;&lt;interface&gt;&gt; IContainer"]
    class MaterialComposition["MaterialComposition (future)"]

    Character --|> CreatureEntity
    MonsterInstance --|> Character

    CreatureEntity *-- BodyPartComponent : body parts + organs
    CreatureEntity *-- HandSlot : hands

    BodyPartComponent *-- WornItemEntry : equipment per body part
    BodyPartComponent o-- BodyPartComponent : organs via ChildOrganIds

    AssembledItem *-- ItemPartComponent : item parts
    AssembledItem *-- ArmourPartCoverage : armour coverage
    AssembledItem ..|> IContainer : if has Compartments

    ItemPartComponent *-- Compartment : container capability

    EquipService --> BodyPartComponent : equips to
    EquipService --> AssembledItem : equips item

    GameTimeService --> CorpseDecayService : game time
    GameTimeService --> ScrapCleanupService : game time
    CorpseDecayService --> CreatureEntity : advances decay
    ScrapCleanupService --> PlacedObject : removes expired scrap
    ContainerDestructionService --> IContainer : destroys + spills
    ContainerDestructionService --> ScrapProcessingRecipe : creates scrap via

    DamagePipelineService --> BodyPartComponent : resolves hit
    DamagePipelineService --> ArmourPartCoverage : resolves armour
    DamagePipelineService --> DamageReport : returns (pure calculation)

    CombatOutcomeProcessor --> DamageReport : consumes
    CombatOutcomeProcessor --> EquipService : breaks armour parts
    CombatOutcomeProcessor --> PlacedObject : creates scrap
    CombatOutcomeProcessor --> InjuryEffectService : applies effects
    CombatOutcomeProcessor --> CreatureEntity : applies wounds + timers
    CombatOutcomeProcessor --> SeveranceService : delegates severance

    SeveranceService --> BodyPartComponent : processes severed part
    SeveranceService --> EquipService : detaches worn items
    SeveranceService --> PlacedObject : creates severed limb
    SeveranceService --> CreatureEntity : organ cascade + bleed
    SeveranceService --> SeveranceReport : returns

    CombatOutcomeProcessor --> SeveranceReport : consumes for UI events

    CombatService --> DamagePipelineService : resolves damage
    CombatService --> CombatOutcomeProcessor : processes outcomes
    CombatService --> DamageReport : manages pool lifecycle
    CombatService --> CombatTarget : accepts batch targets

    EnvironmentalDamageService ..> DamagePipelineService : future - reduced config
    EnvironmentalDamageService ..> PipelineStepConfig : future - skips steps
    EnvironmentalDamageService ..> EnvironmentalSource : future - damage attribution

    DamagePipelineService --> PipelineStepConfig : configurable steps

    SpeciesDefinitionService --> CreatureEntity : provides species data
    SpeciesDefinitionService --> EquipService : wear capabilities

    MaterialDefinition --> EquipService : slot consumption per material

    DeferredContentGeneratorRegistry --> PlacedExamineService : content generation

    PlacedPickupService --> PlacedObject : reads
    PlacedPickupService --> IContainer : places into
    PlacedPickupService --> ItemStorageService : resolves via
    PlacedExamineService --> PlacedObject : hydrates
    ItemStorageService --> AssembledItem : stores

    PhysicalBase <|-- AssembledItem
    PhysicalBase <|-- BodyPartComponent
    PhysicalBase <|-- ItemPartComponent

    MaterialComposition --> PhysicalBase : extends (Phase 2)
```

**How the layers connect**

| Relationship | Description |
|---|---|
| `PhysicalBase` -> parts and items | All atomic objects share mass, volume, and damage state |
| `CreatureEntity` composes `BodyPartComponent` | A creature IS its body parts. Organs are child body parts via `ParentBodyPartId`/`ChildOrganIds` (Q36). |
| `CreatureEntity` owns `HandSlot` | Hands hold one item each (equipped or loose). No pockets. 0 hands = no item interaction (Q5, Q18) |
| `BodyPartComponent` owns `WornItemEntry` | Equipment binds to body parts, not abstract slots. `EquipmentSlot` enum retired. Data-driven `BodyPartWearCapability` per species (Q32, Q48, G7). |
| `EquipService` replaces `Equipment` class | Validates equip against species capabilities and material slot costs (Q59). Three equip modes: Individual, Separable, Inseparable (Q43, R16). **Equip-order constraint (S5/R26):** innermost-layer-first — LightLayer before MediumLayer before HeavyLayer. **Strict reverse unequip (Q61):** outermost-first, no auto-cascade, player removes manually. Uses `MaterialCategoryGroup.LayerOrder` integer comparison (S10/R31). Severance bypasses ordering. MaxWearSlots configurable per species/body part, default 6 (Q63, S8/R29). |
| `AssembledItem` is unified | Weapons, armour, furniture, containers are all AssembledItem with `IsPlaceable`/`IsWearable` flags. FurnitureEntity and WearableContainer eliminated (Q25, Q28). |
| `IContainer` from Compartments | Container capability comes from `Compartment` on `ItemPartComponent`. Multi-compartment containers have independent volume/weight per compartment (Q26). |
| `ArmourPartCoverage` | Armour items define coverage per body part: percentage, thickness, durability. Damage degrades specific part. Multi-part armour covers multiple body parts (Q33, Q39, R15). |
| `DamagePipelineService` | 9-step combat chain returning `DamageReport` value object (S2/R23). **Pure calculation (Q62, S9/R30):** does NOT create scrap, update equipment, or fire events. All side effects handled by `CombatOutcomeProcessor`. **Configurable step chain (Q73):** `PipelineStepConfig` controls which steps run — default all 9 for combat, reduced config for non-combat damage (skip HitLocation/ArmourResolution). HitLocation -> ArmourResolution -> Wound -> TissueDepth -> WoundDepth -> OrganDamage -> InjuryEffects -> CriticalInjury -> Bleed. Weapon type affects penetration (Q44). Death timers run to completion — healing deferred (Q54). (G5, R18, S2, Q62, Q73) |
| `DamageReport` | **NEW (S2/R23), UPDATED (S7/R28, Q58, Q62, Q64).** Value object capturing all pipeline step outcomes: hit part, damage after armour, wound severity, penetration depth, organ hits, injury effects, lethality, death timers started, **armour-break events (S7)** — which parts broke, scrap created, body parts exposed. Feeds combat log directly without UI diffing state. **Object pooling (Q58)** via single-threaded `Stack<DamageReport>` (Q64). **Consumed by CombatOutcomeProcessor (Q62, S9)** for side effects. |
| `CombatOutcomeProcessor` | **NEW (Q62, S9/R30), UPDATED (Q65, Q66, S11, S13, S14).** Consumes `DamageReport` and performs all combat side effects: applies armour durability changes, creates scrap PlacedObjects from `ArmourBreakEntry` list, updates worn item lists via `EquipService`, applies wounds and injury effects, starts death timers, fires UI events with **CombatSource attribution (S13)**. **Delegates severance to SeveranceService (Q65, S11)** and **consumes SeveranceReport (S14)** for UI event consolidation. **Supports batch processing (Q66):** `ProcessBatch(target, List<DamageReport>, CombatSource)` consolidates UI events for multi-hit/AoE attacks including severance outcomes. |
| `SeveranceService` | **NEW (Q65, S11/R32), UPDATED (Q69, Q72, Q75, Q76, Q81, S14/R35, S16/R37).** Dedicated service for body part severance cascading effects. Called by `CombatOutcomeProcessor` when `DamageReport.WoundSeverity = Severed`. Handles: worn item detachment (bypasses unequip-order Q61), child organ destruction, **data-driven bleed spike per species/body part (Q72)** with **zero-rate skip (Q76)**, **limb+items as single PlacedObject with armour converted to scrap via ContainerDestructionService pattern (Q75)** and **non-armour items surviving intact (S16)**. **Scrap is reprocessable in processing scene (Q81)** — same path as container scrap (R7). **Returns SeveranceReport (S14)** with **WornItemsAsScrap/SurvivingItems split (S16/R37)**. Prevents CombatOutcomeProcessor from becoming a god class. Independently testable. |
| `SeveranceReport` | **NEW (S14/R35), UPDATED (Q75, Q76, S16/R37).** Value object returned by `SeveranceService.ProcessSeverance`. **WornItemsAsScrap** (armour converted to scrap, Q75) and **SurvivingItems** (rings/amulets intact, S16) replace generic ItemsDetached. BleedRateApplied = 0 when skipped (Q76). Consumed by `CombatOutcomeProcessor` to include severance outcomes in UI event batch (Q66). Consistent with DamageReport "mutation returns data, caller fires events" pattern. |
| `CombatService` | **NEW (Q68, S12/R33), UPDATED (Q70, Q71, Q74, Q77, Q80, Q82, S13/R34, S15/R36).** Thin orchestrator — single entry point for **combat damage only (Q70)**. Non-combat damage via future **EnvironmentalDamageService (S17)**. **CombatSource parameter (S13)** identifies attacker for attribution (combat log, AI retaliation, XP/kill tracking) including **self-inflicted damage (Q77)** with AI self-target guard — **no special AI behaviour on self-damage (Q82)**. **Spell attacks via CombatTarget with spell's AttackDefinition (Q80).** **CombatTarget value object (S15/R36):** `{ Target, Attack, ForcedHitLocation? }` for aimed strikes with **accuracy penalty (Q79)**. **Multiple attacks per creature (Q74)** via multiple CombatTarget entries. **Multi-target AoE batching (Q71):** `ResolveCombatBatch(List<CombatTarget>, CombatSource)` with cross-target UI consolidation. Manages DamageReport pool lifecycle. |
| `SpeciesDefinitionService` | **NEW (S1/R22), UPDATED (Q56, S6/R27).** Loads and caches species definition data from JSON files (one per species, Q49). Contains body parts, organs, hand count, wear capabilities, initial equipment loadouts. Validates organ/body-part coherence on load (S6). No JSON schema validation (Q56). DataAccess loads, Core consumes via interface. (Q49, S1, S6, Q56) |
| `CombatTarget` | **NEW (S15/R36), UPDATED (Q79, Q80).** Lightweight value object: `{ CreatureEntity Target, AttackDefinition Attack, BodyPartComponent? ForcedHitLocation }`. Used by `CombatService.ResolveCombatBatch`. One entry per attack instance — multiple entries for same creature = multiple attacks (Q74, e.g. dual-wielding). Optional `ForcedHitLocation` overrides `HitLocationService` for aimed strikes with **configurable accuracy penalty per body part (Q79)**. **Spell attacks use CombatTarget with spell's AttackDefinition (Q80)** — spells can miss, no separate path. |
| `PipelineStepConfig` | **NEW (Q73).** Configures which `DamagePipelineService` steps execute. Default: all 9 steps (combat). Reduced config: skip HitLocation + ArmourResolution (environmental/fall damage). Static factories: `CombatDefault` (all enabled), `Environmental(targetPart)` (HitLocation + Armour skipped). |
| `EnvironmentalDamageService` | **NEW (S17/R38), UPDATED (Q78, Q83) — PLACEHOLDER.** Reserved service for future non-combat damage (fall, poison, lava, drowning). **Two methods (Q83):** `ApplyInstantDamage` (one-shot) and `ApplyOverTimeDamage` (tick-based with GameSeconds rate). Uses **EnvironmentalSource (Q78)** for attribution (not CombatSource). Calls `DamagePipelineService` with reduced `PipelineStepConfig` (Q73). Not implemented until non-combat damage in scope. Prevents CombatService scope creep (Q70). |
| `EnvironmentalSource` | **NEW (Q78).** Value object for non-combat damage attribution: `DamageTypeName` (string, e.g. "Lava", "Fall"), optional `SourceDescription`. Used by death log and UI. No attacker entity — environment is the source. No XP for environmental deaths. Separate from CombatSource to keep CombatSource combat-only. |
| `MaterialDefinition` | **NEW (Q55), UPDATED (Q59, S10).** Each material declares its `MaterialCategoryGroup` (renamed: LightLayer/MediumLayer/HeavyLayer) and fixed `SlotsConsumed` (1/2/3). `MaterialCategoryGroup` includes `int LayerOrder` for data-driven equip/unequip ordering (S10). No "all remaining" concept. EquipService checks material group to determine how many wear slots an item consumes. (Q55, Q59, S10) |
| `DeferredContentGeneratorRegistry` | **NEW (S4/R25), UPDATED (Q57).** Registry mapping container type to content generator. All generators register at startup — fail-fast (Q57). `PlacedExamineService` delegates hydration. Extensible for new container types. Contents persist normally after generation (Q50). |
| `InjuryEffectService` | Data-driven effects per injury. Both immediate and over-time. Species-specific (dragon fire gland, spider venom). `InjuryEffectDefinition` table (Q37, Q40, R12). |
| `ContainerDestructionService` | Overweight/damage destruction — spills contents as PlacedObjects, creates scrap (weight*0.5, IsScrap). Scrap processable at 90% yield via ScrapProcessingRecipe (Q1, Q2, Q11). |
| `CorpseDecayService` | Advances dead creatures through Fresh -> Rotten -> Skeleton using game time. 3 game-days / 60 game-days. Gated by `CanCorpsesRot` (Q9, Q13) |
| `PlacedPickupService` chain | Placed object -> validate -> place into best IContainer -> record via ItemStorageService |
| `PlacedExamineService` | Read-only hydration for examine UI. Returns name, weight, material only. Handles `IsDeferredContent` lazy hydration for dungeon containers (Q10, Q14, Q19, Q42) |
| `GameTimeService` | Foundational time system — configurable multiplier (default 10x). Persisted in `SaveGameDocument.TotalGameSeconds`. Resumes on load, no offline time (Q13, Q16) |
| `ScrapProcessingRecipe` | Auto-generated from material. Converts scrap items back to usable material at 90% yield (Q11) |
| `ScrapCleanupService` | Removes scrap from the floor after 1 game-day (86400 game-seconds). Uses `GameTimeService` for time tracking (Q23) |
| `MaterialComposition` (Phase 2) | Future multi-material support hangs off PhysicalBase without breaking existing classes (Q3) |
| **Persistence** | Split storage (R8): items in `items.json` (including placed furniture with `IsPlaceable`), dead creatures in Monsters list, non-item debris as `ScrapPlacedObjectDto` (Q20, Q24). `PlacedObject` is runtime proxy. Containers store `CompartmentDto.ContentIds` (R9). No `InventoryDto` (Q21). `FurnitureEntityDto` eliminated (Q28). Save split into `savegame-session.json` + `savegame-world.json` (Q22). Equipment persisted as `WornItemEntryDto` on `BodyPartDto` (Q32). |

--> [Back to index](diagram-proposed-hierarchy-rethink.md)
