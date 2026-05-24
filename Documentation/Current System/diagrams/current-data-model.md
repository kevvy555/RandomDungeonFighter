# Current Data Model - World Objects

Generated from codebase audit — **updated after Phase A/B/C/D/E integration work + dungeon scenario / boss / key / blood-splatter additions**.

## Legend
- **GREEN nodes** = Fully integrated into the runtime (wired, ticked, persisted)
- **BLUE nodes** = Exist as code, instantiated, but not fully connected to all consumers yet
- **WHITE/default nodes** = Existing types still active in the runtime
- **GREY nodes** = Support / value types (no colour category)
- Dashed borders = Interfaces
- Solid borders = Classes

```mermaid
graph TB
    %% ══════════════════════════════════════════════════════════════
    %% INTERFACES (Layer 1)
    %% ══════════════════════════════════════════════════════════════
    subgraph Interfaces ["Layer 1: Interfaces"]
        direction LR
        IPhysical["IPhysical<br/><i>Mass, Volume, Density</i>"]:::iface
        IComposite["IComposite&lt;T&gt;<br/><i>Components: IReadOnlyList&lt;T&gt;</i>"]:::iface
        IDamageable["IDamageable<br/><i>ApplyDamage, CurrentHealth,<br/>SurfaceHardness, Kind</i>"]:::iface
        IContainer["IContainer<br/><i>TryAdd, Remove, Contents,<br/>MaxVolume, MaxWeight</i>"]:::iface
        IHoldable["IHoldable<br/><i>ObjectId, DisplayName,<br/>Width, Height, Depth</i>"]:::iface
        IIdentifiable["IIdentifiable<br/><i>Id, Name, IsActive</i>"]:::iface
        IWorldPresence["IWorldPresence<br/><i>Position, Rotation,<br/>Scale, IsVisible</i>"]:::iface
        ICreatureStats["ICreatureStats<br/><i>Stamina, Lifeforce,<br/>Strength, Stats...</i>"]:::iface

        IHoldable -.->|extends| IPhysical
        IHoldable -.->|extends| IIdentifiable
    end

    %% ══════════════════════════════════════════════════════════════
    %% PHYSICAL FOUNDATION (Layer 2)
    %% ══════════════════════════════════════════════════════════════
    subgraph PhysicalLayer ["Layer 2: Physical Foundation"]
        direction TB
        PhysicalBase["PhysicalBase<br/><i>Width, Height, Depth,<br/>MaterialId, Mass=Density*Vol</i>"]:::integrated
        PhysicalBase -.->|implements| IPhysical

        ComponentObject["ComponentObject<br/><i>ComponentId, DefinitionId,<br/>Durability, Transform3D</i>"]:::integrated
        ComponentObject -->|extends| PhysicalBase

        BodyPartComponent["BodyPartComponent<br/><i>PartType, JointType, Tissues,<br/>WoundSeverity, WornItems,<br/>Organs, IsSevered</i>"]:::integrated
        BodyPartComponent -->|extends| ComponentObject

        ItemPartComponent["ItemPartComponent<br/><i>MQ, AQ, Compartment,<br/>Transform2D</i>"]:::integrated
        ItemPartComponent -->|extends| ComponentObject

        PlantPartComponent["PlantPartComponent<br/><i>GrowthStage, Moisture</i>"]:::integrated
        PlantPartComponent -->|extends| ComponentObject
    end

    %% ══════════════════════════════════════════════════════════════
    %% ENTITY HIERARCHY (Layers 2-3)
    %% ══════════════════════════════════════════════════════════════
    subgraph EntityHierarchy ["Layer 2-3: Entity Hierarchy"]
        direction TB
        GameEntity["GameEntity<br/><i>Id, Name, ObjectType,<br/>Health, MaxHealth,<br/>Durability, IsActive</i>"]:::existing
        GameEntity -->|extends| PhysicalBase

        WorldEntityWO["WorldEntity<br/><i>(WorldObjects ns)<br/>Position, X, Y, Z,<br/>Rotation, Scale, IsVisible</i>"]:::existing
        WorldEntityWO -->|extends| GameEntity
    end

    %% ══════════════════════════════════════════════════════════════
    %% CREATURE COMPOSITE (Layer 3)
    %% ══════════════════════════════════════════════════════════════
    subgraph CreatureComposite ["Layer 3: Creature Composite"]
        direction TB
        CreatureEntity["CreatureEntity<br/><i>SpeciesId, HandSlots,<br/>DeathState, BloodState,<br/>BodyParts, ResourceChunks,<br/>IsCorpseAttackable,<br/>static SetPipelineService()</i>"]:::integrated
        CreatureEntity -->|extends| WorldEntityWO
        CreatureEntity -.->|implements| IComposite
        CreatureEntity -.->|implements| IDamageable
        CreatureEntity -.->|implements| ICreatureStats

        Character["Character<br/><i>HealthRegenPerSecond,<br/>CompletedDungeons</i>"]:::existing
        Character -->|extends| CreatureEntity

        MonsterInstance["MonsterInstance<br/><i>MonsterTier, AI state,<br/>Speed, AttackRange,<br/>DeadSpritePath, Loot,<br/>CarriedKeyId</i>"]:::existing
        MonsterInstance -->|extends| Character

        DeathState["DeathState<br/><i>IsDead, DeathGameTime,<br/>Stage (DecayStage),<br/>FacingAngleAtDeath,<br/>BloodColorPacked,<br/>CauseOfDeath, ActiveTimers,<br/>StackHeight, HitCount</i>"]:::integrated
        CreatureEntity -.->|"set on death (nullable)"| DeathState

        HandSlot["HandSlot<br/><i>SlotIndex, EquippedItemId,<br/>HeldItemId</i>"]:::integrated
        CreatureEntity -.->|"has many"| HandSlot

        BloodState["BloodState<br/><i>TotalVolume, CurrentVolume,<br/>BloodType, BloodColorPacked</i>"]:::integrated
        CreatureEntity -.->|has| BloodState

        StateController["CreatureStateController<br/><i>Behavior, Tier, Pathfinding,<br/>Cooldowns, Timers</i>"]:::existing
        CreatureEntity -.->|"has (nullable)"| StateController
    end

    %% ══════════════════════════════════════════════════════════════
    %% ITEM COMPOSITE (Layer 3)
    %% ══════════════════════════════════════════════════════════════
    subgraph ItemComposite ["Layer 3: Item Composite"]
        direction TB
        ItemInstance["ItemInstance<br/><i>ItemId, Parts, Connections,<br/>Tags, EquipMode, ArmourCoverage,<br/>IsWearable, IsPlaceable, IsScrap</i>"]:::integrated
        ItemInstance -.->|implements| IComposite

        WornItemEntry["WornItemEntry<br/><i>ItemId, ItemPartId,<br/>LayerIndex, MaterialCategory</i>"]:::integrated
        BodyPartComponent -.->|"has many"| WornItemEntry

        ArmourPartCoverage["ArmourPartCoverage<br/><i>ItemPartId, BodyPartId,<br/>CoveragePercent, Thickness,<br/>Durability</i>"]:::integrated
        ItemInstance -.->|"has many"| ArmourPartCoverage

        Compartment["Compartment<br/><i>MaxVolume, MaxWeight,<br/>Contents, AccessSpeed</i>"]:::integrated
        ItemPartComponent -.->|"has (nullable)"| Compartment
    end

    %% ══════════════════════════════════════════════════════════════
    %% WORLD OBJECTS ON FLOOR (Layer 5)
    %% ══════════════════════════════════════════════════════════════
    subgraph FloorObjects ["Layer 5: World Objects on Floor"]
        direction TB
        Tile["Tile<br/><i>GridX, GridY, TileType,<br/>IsWalkable, MaterialStrength</i>"]:::existing
        Tile -->|extends| WorldEntityWO
        Tile -.->|implements| IDamageable

        PlaceholderEntity["PlaceholderEntity<br/><i>(minimal, for off-screen)</i>"]:::existing
        PlaceholderEntity -->|extends| WorldEntityWO

        PlacedObject["PlacedObject<br/><i>Category, Location, Mass,<br/>DisplayName, IsScrap,<br/>MaterialId, LinkedItemId,<br/>GameSecondsCreated</i>"]:::partial
        PlacedObject -.->|"(standalone — no WorldEntity inheritance)"| WorldEntityWO

        DroppedItemEntityWO["DroppedItemEntity<br/><i>(WorldObjects ns)<br/>ItemId, SourceSpeciesId,<br/>GameSecondsDropped</i>"]:::integrated
        DroppedItemEntityWO -->|extends| WorldEntityWO

        ResourceChunkEntity["ResourceChunkEntity<br/><i>Purity, Yield,<br/>SurfaceHardness</i>"]:::integrated
        ResourceChunkEntity -->|extends| WorldEntityWO
        ResourceChunkEntity -.->|implements| IDamageable
        ResourceChunkEntity -.->|implements| IHoldable
        ResourceChunkEntity -.->|implements| IWorldPresence

        HeldBodyPart["HeldBodyPart<br/><i>PartType, SpeciesId,<br/>SurfaceHardness</i>"]:::integrated
        HeldBodyPart -->|extends| PhysicalBase
        HeldBodyPart -.->|implements| IHoldable

        DoorInstance["DoorInstance<br/><i>DoorState, SwingAngle,<br/>Material, HingeSide,<br/>IsLocked, LinkedKeyId</i>"]:::existing
        DoorInstance -.->|implements| IDamageable

        BloodSplatter["BloodSplatter<br/><i>X, Y, SplatCount, Seed,<br/>BloodColorPacked,<br/>DepthLevel, DungeonIndex,<br/>TimeRemaining, TotalLifetime</i>"]:::integrated
    end

    %% ══════════════════════════════════════════════════════════════
    %% SUPPORT VALUE TYPES
    %% ══════════════════════════════════════════════════════════════
    subgraph Support ["Support Value Types"]
        direction LR
        SeveredLimbInfo["SeveredLimbInfo<br/><i>PartType, Mass, DamageDealt<br/>(VFX record struct)</i>"]:::support
        MaterialSummary["MaterialSummary<br/><i>MaterialId, TotalMass,<br/>AvgPurity, AvgYield</i>"]:::support
        DeathTimer["DeathTimer<br/><i>RemainingGameSeconds,<br/>Cause, IsPaused</i>"]:::support
        DecayStage["DecayStage<br/><i>Fresh / Rotten / Skeleton</i>"]:::support
    end

    DeathState -.->|"has many"| DeathTimer
    DeathState -.->|has| DecayStage

    %% ══════════════════════════════════════════════════════════════
    %% STYLING
    %% ══════════════════════════════════════════════════════════════
    classDef iface fill:#f0f0f0,stroke:#666,stroke-width:2px,stroke-dasharray: 5 5,color:#333
    classDef integrated fill:#d4edda,stroke:#28a745,stroke-width:2px,color:#155724
    classDef partial fill:#cce5ff,stroke:#004085,stroke-width:2px,color:#004085
    classDef existing fill:#fff,stroke:#333,stroke-width:1px,color:#333
    classDef support fill:#f5f5f5,stroke:#aaa,stroke-width:1px,color:#555
```

## Status Summary

### INTEGRATED (green — running, wired, persisted)
| Type | Status |
|---|---|
| PhysicalBase, ComponentObject, BodyPartComponent, ItemPartComponent | Active in entity hierarchy |
| CreatureEntity | Full pipeline, IsCorpseAttackable, ResourceChunks, static pipeline injection |
| DeathState | Populated on monster death; StackHeight + HitCount used by renderer/collision |
| BloodState, HandSlot, WornItemEntry, ArmourPartCoverage, Compartment | Active |
| MonsterInstance | Dead monsters in `_deadMonsters` list; CarriedKeyId for key loot |
| DroppedItemEntity (WorldObjects ns) | Active — weapons dropped on monster death |
| ResourceChunkEntity | Active — boss rewards, mined ore |
| HeldBodyPart, ItemInstance | Active |
| DoorInstance, Tile | Active |
| BloodSplatter | Fully integrated — `MonsterService._bloodSplatters`, rendered by `DungeonTileRenderer`; permanent (no aging while in dungeon) |

### PARTIAL (blue — code exists, instantiated, but not all consumers connected)
| Type | Gap |
|---|---|
| PlacedObject | Created by SeveranceService for severed limbs, but no runtime collection stores/renders them yet |
| ScrapCleanupService | Instantiatable but CelestialBodyState has no `List<PlacedObject>` to clean up |

### NO LONGER EXISTS (eliminated this sprint)
| Removed type | Replaced by |
|---|---|
| CorpseEntity | Dead MonsterInstance with DeathState set (IsDead=true) |
| CorpseEntityDto | MonsterInstanceDto with IsDead=true + StackHeight/HitCount |
| WorldEntityKind enum | Removed (was only used by CorpseEntity) |
| DroppedItemEntity (Monsters ns — old duplicate) | DroppedItemEntity (WorldObjects ns) |
