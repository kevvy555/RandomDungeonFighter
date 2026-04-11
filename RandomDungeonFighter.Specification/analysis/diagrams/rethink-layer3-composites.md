# Layer 3 — Composite Entities

> **Updated Q24-Q48:** AssembledItem gains IWorldPresence/flags/EquipMode. BodyPartComponent gains WornItems, organ containment. Compartment model for multi-compartment containers. OrganDefinition for species-defined organs.
> **Updated Q49-Q60, S1-S7:** SpeciesDefinitionService (S1) loads species data with organ/body-part coherence validation on load (S6). No JSON schema validation (Q56).

```mermaid
classDiagram
    direction LR

    class IIdentifiable["&lt;&lt;interface&gt;&gt; IIdentifiable"] {
        +Guid Id
    }
    class IWorldPresence["&lt;&lt;interface&gt;&gt; IWorldPresence"] {
        +Position WorldPosition
        +float Rotation
        +SegmentAddress Segment
    }
    class IComposite["&lt;&lt;interface&gt;&gt; IComposite~T~"] {
        +IReadOnlyList~T~ Parts
    }
    class IDamageable["&lt;&lt;interface&gt;&gt; IDamageable"] {
        +TakeDamage()
    }
    class IPhysical["&lt;&lt;interface&gt;&gt; IPhysical"] {
        +float Mass
        +float Volume
    }

    class BodyPartComponent {
        +PartType PartType
        +List~WornItemEntry~ WornItems
        +string ParentBodyPartId
        +List~string~ ChildOrganIds
    }
    class ItemPartComponent {
        +string PartRole
        +Compartment Compartment
    }

    class WornItemEntry {
        +EntityId ItemId
        +int LayerIndex
        +string MaterialCategory
    }

    class Compartment {
        +double MaxVolume
        +double MaxWeight
        +double CurrentVolume
        +double CurrentWeight
        +float AccessSpeed
        +bool IsDetachable
        +List~EntityId~ Contents
    }

    class OrganDefinition {
        +string OrganType
        +int Count
        +bool IsVital
        +float DeathTimerSeconds
        +string SpecialAbilityId
    }

    class EquipMode {
        &lt;&lt;enum&gt;&gt;
        Individual
        Separable
        Inseparable
    }

    class DeathState {
        +double GameSecondsSinceDeath
        +DecayStage Stage
        +float FacingAngleAtDeath
        +uint BloodColorPacked
    }

    class DecayStage {
        &lt;&lt;enum&gt;&gt;
        Fresh
        Rotten
        Skeleton
    }

    class GameTimeService {
        +double TotalGameSeconds
        +double GameTimeMultiplier
        +double DeltaGameTime
        +Advance(double realDelta)
        +double ToGameDays(double gameSec)
    }

    class CorpseDecayService {
        +Advance(CreatureEntity, double deltaGameTime)
        +bool CanCorpsesRot
        +double FreshToRottenGameDays
        +double RottenToSkeletonGameDays
    }

    class SpeciesDefinitionService {
        +GetSpecies(speciesId) SpeciesDefinition
        +GetOrganDefinitions(speciesId) List
        +ValidateCoherence(speciesId) bool
    }

    class CreatureEntity {
        +Guid SpeciesId
        +BloodState BloodState
        +DeathState DeathState
        +bool IsDead
        +float Strength
        +float Dexterity
        +float CurrentCarryMass
        +float MaxCarryMass
        +float VisionRange
        +List~HandSlot~ HandSlots
    }

    class HandSlot {
        +int SlotIndex
        +Guid EquippedItemId
        +Guid HeldItemId
    }

    class Character {
        +float HealthRegenPerSecond
        +int Level
    }

    class MonsterInstance {
        +object StateController
        +int MonsterTier
    }

    class AssembledItem {
        +Guid ItemId
        +Guid RootPartId
        +string Name
        +int LifecycleState
        +float StressState
        +object MagicState
        +bool IsScrap
        +bool IsPlaceable
        +bool IsWearable
        +EquipMode EquipMode
    }

    CreatureEntity ..|> IIdentifiable
    CreatureEntity ..|> IWorldPresence
    CreatureEntity ..|> IDamageable
    CreatureEntity ..|> IPhysical
    CreatureEntity ..|> IComposite
    CreatureEntity *-- DeathState
    CreatureEntity *-- BodyPartComponent
    CreatureEntity *-- HandSlot

    BodyPartComponent *-- WornItemEntry
    BodyPartComponent o-- BodyPartComponent : organs via ChildOrganIds

    ItemPartComponent *-- Compartment

    DeathState *-- DecayStage
    GameTimeService --> CorpseDecayService : game time
    CorpseDecayService --> CreatureEntity : advances decay
    SpeciesDefinitionService --> CreatureEntity : provides species data
    SpeciesDefinitionService --> OrganDefinition : loads organ defs

    Character --|> CreatureEntity
    MonsterInstance --|> Character

    AssembledItem ..|> IIdentifiable
    AssembledItem ..|> IWorldPresence
    AssembledItem ..|> IPhysical
    AssembledItem ..|> IComposite
    AssembledItem *-- ItemPartComponent
    AssembledItem *-- EquipMode
```

**Entities in this layer**

| Class | Role |
|---|---|
| `CreatureEntity` | Base for all living things — composes body parts, tracks death state, has hand slots |
| `Character` | Player-controlled creature — adds level and regen |
| `MonsterInstance` | AI-driven creature — adds tier and state machine |
| `DeathState` | Owned value object capturing corpse timing and decay stage |
| `DecayStage` | Enum: Fresh, Rotten, Skeleton — controls corpse appearance |
| `GameTimeService` | Tracks game time at configurable multiplier (default 10x real time). 1 game-day = 86400 game-seconds. Persisted in `SaveGameDocument.TotalGameSeconds` — resumes on load, no offline time (Q13, Q16) |
| `CorpseDecayService` | Advances decay using game time. Fresh->Rotten = 3 game-days, Rotten->Skeleton = 60 game-days. Gated by `CanCorpsesRot` (Q9, Q13) |
| `HandSlot` | One item per hand, equipped or held, not both. Count = `SpeciesDefinition.HandCount`. 0 hands = no item interaction at all (Q5, Q12, Q18) |
| `AssembledItem` | Unified object for weapons, armour, tools, furniture, containers. `IsPlaceable`/`IsWearable` flags replace FurnitureEntity/WearableContainer subclasses (Q25, Q28). `EquipMode`: Individual/Separable/Inseparable (Q43). `IsScrap` marks scrap: same material, weight halved, processable at 90% yield (Q11). Implements `IWorldPresence` for world placement. |
| `BodyPartComponent` | A body part owned by a creature. Gains `WornItems` for equipment binding (Q32), `ParentBodyPartId`/`ChildOrganIds` for organ containment (Q36) |
| `ItemPartComponent` | A structural part owned by an assembled item. Optionally owns a `Compartment` for container capability (Q26) |
| `WornItemEntry` | What is worn on a body part: item ID, layer index, material category (Q32) |
| `Compartment` | Per-part container storage with independent volume, weight, access speed. `IsDetachable` for removable compartments (Q26, Q29, Q30) |
| `OrganDefinition` | Species data: organ type, count, vital flag, death timer, optional special ability (Q45, R11). Loaded at runtime from species JSON files (Q49) by `SpeciesDefinitionService` (S1), not a component. |
| `SpeciesDefinitionService` | **NEW (S1/R22), UPDATED (Q56, S6/R27).** Loads and caches species definitions from per-species JSON files (Q49). Provides organ definitions, body part configurations, hand count, wear capabilities, and initial equipment loadouts. Validates organ/body-part coherence on load (S6/R27) — all ParentBodyPartId/ChildOrganIds references must be valid, fail-fast on errors. No JSON schema validation (Q56). DataAccess loads, Core consumes via interface. |
| `EquipMode` | Enum: Individual (parts separate), Separable (linked, disassemblable), Inseparable (one piece, parts for damage only) (Q43) |

--> [Back to index](diagram-proposed-hierarchy-rethink.md)
