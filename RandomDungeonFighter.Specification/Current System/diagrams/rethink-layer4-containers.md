# Layer 4 — Equipment, Armour, and Containers

> **MAJOR REWRITE (Q24-Q48). UPDATED (Q49-Q64, S1-S10):** FurnitureEntity eliminated. WearableContainer eliminated. Equipment class replaced by EquipService. Body-part-based equipment system. Armour coverage model. Multi-compartment containers. MaterialCategoryGroup moved to material definition (Q55) and renamed LightLayer/MediumLayer/HeavyLayer with FIXED slot costs (Q59) and `int LayerOrder` for data-driven ordering (S10). MaxWearSlots configurable per species/body part, default 6 (Q59, Q63, S8). Equip-order constraint: innermost-first (S5). Strict reverse unequip: outermost-first (Q61). SpeciesDefinitionService with coherence validation (S1, S6). DamageReport with armour-break events and pooling (S2, S7, Q58, Q64). ItemPartId on ArmourPartCoverage (S3). DeferredContentGeneratorRegistry with startup registration (S4, Q57). Monster armour at dungeon generation (Q60). Pipeline is report-only; CombatOutcomeProcessor handles side effects (Q62, S9).

```mermaid
classDiagram
    direction LR

    class IContainer["&lt;&lt;interface&gt;&gt; IContainer"] {
        +double TotalMaxVolume
        +double TotalMaxWeight
        +double TotalCurrentVolume
        +double TotalCurrentWeight
        +IReadOnlyList~Compartment~ Compartments
    }
    class IDamageable["&lt;&lt;interface&gt;&gt; IDamageable"] {
        +TakeDamage()
    }

    class AssembledItem {
        +bool IsPlaceable
        +bool IsWearable
        +EquipMode EquipMode
        +bool IsScrap
    }

    class BodyPartComponent {
        +PartType PartType
        +List~WornItemEntry~ WornItems
        +string ParentBodyPartId
        +List~string~ ChildOrganIds
    }

    class BodyPartWearCapability {
        +BodyPartType PartType
        +string SpeciesId
        +int MaxWearSlots
        +int MaxRings
        +bool CanWear
        +bool CanHold
    }

    class WearLayerConfig {
        +MaterialCategoryGroup Group
        +int SlotsConsumed
    }

    class MaterialDefinition {
        +string MaterialId
        +MaterialCategoryGroup Group
        +int SlotsConsumed
    }

    class MaterialCategoryGroup {
        <<enum>>
        LightLayer
        MediumLayer
        HeavyLayer
        +int LayerOrder
    }

    class WornItemEntry {
        +EntityId ItemId
        +int LayerIndex
        +string MaterialCategory
    }

    class ArmourPartCoverage {
        +string BodyPartId
        +EntityId ItemPartId
        +float CoveragePercent
        +float ThicknessAtPart
        +float CurrentDurability
        +float MaxDurability
    }

    class EquipService {
        +Equip(creature, item, bodyPart)
        +Unequip(creature, item, bodyPart)
        +CanEquip(creature, item, bodyPart) bool
        +GetWornAt(bodyPart) List
        +ValidateLayerOrder(bodyPart, material) bool
        +ValidateUnequipOrder(bodyPart, item) bool
    }

    class ContainerDestructionService {
        +OnDestroyed(IContainer)
        +SpillContents(IContainer, Position)
        +CreateScrap(IContainer)
    }

    class ScrapProcessingRecipe {
        +Guid MaterialId
        +double YieldFactor
    }

    class SpeciesDefinitionService {
        +GetSpecies(speciesId) SpeciesDefinition
        +GetWearCapabilities(speciesId) List
    }

    class EquipMode {
        &lt;&lt;enum&gt;&gt;
        Individual
        Separable
        Inseparable
    }

    AssembledItem ..|> IContainer : if has Compartments
    AssembledItem ..|> IDamageable
    AssembledItem *-- EquipMode
    AssembledItem *-- ArmourPartCoverage

    BodyPartComponent *-- WornItemEntry
    BodyPartWearCapability --> BodyPartComponent : defines capabilities

    MaterialDefinition *-- MaterialCategoryGroup : material determines group
    MaterialDefinition *-- WearLayerConfig : layer config per material
    WearLayerConfig *-- MaterialCategoryGroup

    EquipService --> BodyPartComponent : equips to
    EquipService --> AssembledItem : equips item
    EquipService --> BodyPartWearCapability : validates against
    EquipService --> MaterialDefinition : checks material slot consumption

    ContainerDestructionService --> IContainer : destroys
    ContainerDestructionService --> ScrapProcessingRecipe : creates scrap via

    SpeciesDefinitionService --> BodyPartWearCapability : loads from species data
```

**Entities in this layer**

| Class | Role |
|---|---|
| `IContainer` | Shared contract — total volume + weight from sum of Compartments. Overweight at insertion triggers destruction. No runtime nesting depth tracking (Q15). |
| `AssembledItem` | Unified: furniture, wearable storage, armour, weapons are all AssembledItem with flags. `IsPlaceable` = can be placed in world (chest, shelf). `IsWearable` = can be worn (backpack, armour). Both can be true (Q25, Q28, Q41). Container capability from Compartments on parts (Q26). |
| `BodyPartComponent` | Each body part tracks its `WornItems` — what equipment is worn at each layer. Replaces abstract EquipmentSlot (Q32). Organs are child body parts via `ParentBodyPartId`/`ChildOrganIds` (Q36). |
| `BodyPartWearCapability` | Data-driven per species per body part type. Defines: `MaxWearSlots` configurable per species/body part, default 6 (Q59, Q63, S8/R29), `CanWear`, `CanHold`, max rings for fingers (Q48, R21). **No longer specifies MaterialCategoryGroup (Q55)** — the material itself determines slot consumption via fixed costs (Q59). |
| `WearLayerConfig` | **Moved to MaterialDefinition (Q55).** Each material declares its group and FIXED slot consumption (Q59). Cloth=1 slot (LightLayer), leather=2 slots (MediumLayer), metal=3 slots (HeavyLayer). No "all remaining" concept. |
| `MaterialCategoryGroup` | Enum grouping layer configurations (Q59 RENAMED): LightLayer (cloth/fur/silk — 1 slot, LayerOrder 1), MediumLayer (leather/wood — 2 slots, LayerOrder 2), HeavyLayer (metal/stone/crystal/bone — 3 slots, LayerOrder 3). All costs are fixed integers. `int LayerOrder` for data-driven equip/unequip ordering (S10/R31). No "all remaining" concept (Q46, Q55, Q59, S10). |
| `MaterialDefinition` | **NEW (Q55).** Material's wear layer configuration. Each material declares which `MaterialCategoryGroup` it belongs to and how many slots it consumes. |
| `WornItemEntry` | What is worn at a body part: item reference, layer position, material category (Q32). |
| `ArmourPartCoverage` | Per armour piece: which body part it covers, `ItemPartId` referencing the owning part (S3), coverage percentage, thickness, durability. Multi-part armour has multiple entries. Damage degrades specific part, not whole suit (Q33, Q39, R15, S3). |
| `EquipService` | Replaces `Equipment` class. Validates equip against `BodyPartWearCapability` (MaxWearSlots configurable, default 6) and material's `MaterialCategoryGroup` (fixed slot consumption Q59). **Equip-order constraint (S5):** innermost-layer-first. **Strict reverse unequip (Q61):** outermost-first, no auto-cascade. Uses `MaterialCategoryGroup.LayerOrder` integer comparison (S10). Severance bypasses ordering. Three equip modes. Inseparable items equippable with missing parts (Q53). Detects held shields for passive coverage (Q32, Q35, Q43, Q53, Q55, Q59, S5, Q61, S10). |
| `EquipMode` | Individual (parts separate), Separable (linked suit, disassemblable), Inseparable (one piece, parts for damage tracking — wearable with missing parts creating coverage gaps, Q53) (Q43, R16). |
| `ContainerDestructionService` | Destruction pipeline: mark destroyed, eject contents from all compartments, create scrap (weight = original * 0.5, IsScrap = true, same material) (Q1, Q2, Q11). |
| `ScrapProcessingRecipe` | Auto-generated from material. Processing converts scrap to usable material at YieldFactor = 0.9 (90%). Total recovery chain = 55% (Q11). |
| `SpeciesDefinitionService` | **NEW (S1/R22), UPDATED (Q56, S6/R27).** Loads and caches species definition data from JSON files (one per species, Q49). Contains body parts, organs, wear capabilities, initial equipment loadouts. Validates organ/body-part coherence on load (S6) — fail-fast on invalid references. No JSON schema validation (Q56). DataAccess loads, Core consumes via interface. |

> **ELIMINATED (Q28):** `FurnitureEntity` — replaced by `AssembledItem` with `IsPlaceable = true`. `WearableContainer` — replaced by `AssembledItem` with `IsWearable = true` and Compartments. `Equipment` class — replaced by `EquipService` + body-part-based `WornItems`. `EquipmentSlot` enum — retired, equipment binds to body part instances.

> **Note (Q55, Q59, Q63, S10):** `MaterialCategoryGroup` is determined by the **material type**, not the species or body part. All slot costs are FIXED integers (Q59): LightLayer (cloth/fur/silk) = 1 slot (LayerOrder 1), MediumLayer (leather/wood) = 2 slots (LayerOrder 2), HeavyLayer (metal/stone/crystal/bone) = 3 slots (LayerOrder 3). No "all remaining" concept. `BodyPartWearCapability` defines `MaxWearSlots` configurable per species/body part, default 6 (Q63, S8). Equip-order (S5): innermost-layer-first. Strict reverse unequip (Q61): outermost-first. Uses `LayerOrder` integer comparison (S10).

> **Note (Q5, Q12):** Creatures use `HandSlot` (see Layer 3) for built-in carrying. Hand count = `SpeciesDefinition.HandCount`. 0 hands = cannot hold anything. Hands hold one item each — equipped or loose, not both. All other storage requires equipped wearable containers.

> **Note (Q15):** Containers can still be nested, but contents of a nested container **cannot be modified** while it is inside a parent. The container must be removed first. Weight is snapshot-at-insertion.

> **Note (Q47, R19):** Ring slots are per-finger, not per-hand. Each finger is a `BodyPartComponent`. `BodyPartWearCapability` for finger includes `MaxRings`. Species with long fingers may allow multiple rings.

--> [Back to index](diagram-proposed-hierarchy-rethink.md)
