# Item Drop System Class Relationships

## Diagram 1: Live Drop Producers And Shared Registrations

```mermaid
classDiagram
    class DungeonGameScene {
        +OnStart()
        +RestoreSnapshot()
    }

    class DungeonInventoryController {
        +DropInventoryItemAsync()
        +DropInventoryMaterialAsync()
        +DropInventoryBodyPartAsync()
        +GetOrCreateDropService()
    }

    class CombatOutcomeProcessor {
        +WorldDropService
        +ResolveDropContext
    }

    class MonsterService {
        +DroppedItems
        +DroppedItemSink
        +WorldDropService
        +TryFinalizeHeldWeaponAsScrapDrop()
        +PersistToDigState()
        +RestoreFromDigState()
    }

    class CharacterService {
        +TryDropHeldBodyPartAt()
    }

    class MiningSwingHandler {
        +SpawnDroppedParts()
    }

    class CreatureConditionEffectsController {
        +RegisterLimbDrainOnLanded()
    }

    class SeveredLimbManager {
        +Spawn()
        +OnLanded
    }

    class WorldDropService {
        +DropItem()
        +DropItemById()
        +DropResourceChunk()
        +DropBodyPart()
        +ResolveLocation()
    }

    class DungeonDropRuntime {
        +WorldDropService
        +DroppedParts
        +DroppedLimbs
        +FallbackDroppedResourceChunks
        +FallbackPlacedObjects
    }

    class CelestialBodyState {
        +DroppedItems
        +ResourceChunks
        +PlacedObjects
    }

    DungeonGameScene --> DungeonDropRuntime : owns
    DungeonGameScene --> WorldDropService : constructs and wires
    DungeonGameScene --> MonsterService : injects drop service
    DungeonGameScene --> CombatOutcomeProcessor : injects drop service

    DungeonInventoryController --> WorldDropService : uses for inventory drops
    DungeonInventoryController --> CharacterService : body-part drop source

    CombatOutcomeProcessor --> WorldDropService : armour scrap drop
    MonsterService --> WorldDropService : unusable weapon drop
    CharacterService --> WorldDropService : held body-part drop

    CreatureConditionEffectsController --> SeveredLimbManager : subscribes to landing
    CreatureConditionEffectsController --> DungeonGameScene : invokes landing callback
    DungeonGameScene --> WorldDropService : body-part landing when service exists
    DungeonGameScene --> DungeonDropRuntime : fallback dropped limbs when service missing

    MiningSwingHandler --> DungeonDropRuntime : direct dropped-part path
    WorldDropService --> MonsterService : dropped item sink
    WorldDropService --> CelestialBodyState : resource and placed-object sinks
```

## Diagram 2: Drop State Ownership

```mermaid
classDiagram
    class WorldDropService
    class MonsterService
    class CelestialBodyState
    class DungeonDropRuntime

    class DroppedItemEntity
    class ResourceChunkEntity
    class PlacedObject
    class DroppedPart
    class DroppedLimb

    MonsterService o-- DroppedItemEntity : DroppedItems
    CelestialBodyState o-- ResourceChunkEntity : ResourceChunks
    CelestialBodyState o-- PlacedObject : PlacedObjects
    DungeonDropRuntime o-- DroppedPart : DroppedParts
    DungeonDropRuntime o-- DroppedLimb : DroppedLimbs

    WorldDropService --> MonsterService : uses dropped item sink
    WorldDropService --> CelestialBodyState : uses resource and placed-object sinks

    note for DungeonDropRuntime "Scene-only drop state still exists beside Core-owned world state"
```

## Notes

- `WorldDropService` centralizes registration for three drop families, but not all of them.
- `DungeonDropRuntime` is still a real gameplay state owner, not just a render cache.
- The scene has to know both persistent Core stores and scene-only GraphicsEngine stores to describe the full drop system.