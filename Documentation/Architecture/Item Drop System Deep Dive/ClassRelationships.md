# Item Drop System Class Relationships

## Diagram 1: Unified Dungeon Drop Path

```mermaid
classDiagram
    class DungeonGameScene {
        +OnStart()
        +RestoreSnapshot()
    }

    class DungeonWorldDropProvider {
        +GetOrCreate()
        +ResolveDropLocationContext()
    }

    class BallisticDropLandingResolver {
        +Resolve()
        +Create()
    }

    class DungeonInventoryController {
        +DropInventoryItemAsync()
        +DropInventoryMaterialAsync()
        +DropInventoryBodyPartAsync()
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

    class CombatOutcomeProcessor {
        +WorldDropService
        +ResolveDropContext
    }

    class MonsterService {
        +WorldDropService
        +ApplyInjuryDropEffectsFromHit()
        +TryFinalizeHeldWeaponAsScrapDrop()
        +PersistToDigState()
        +RestoreFromDigState()
    }

    class CharacterService {
        +TryDropHeldBodyPartAt()
    }

    class WorldDropService {
        +DropItem()
        +DropItemById()
        +DropResourceChunk()
        +DropBodyPart()
        +DropSalvageItem()
        +ResolveLocation()
    }

    class CelestialBodyState {
        +PlacedObjects
        +ResourceChunks
    }

    class DungeonDropRuntime {
        +WorldDropService
        +FallbackPlacedObjects
        +FallbackDroppedResourceChunks
        +DroppedParts
        +DroppedLimbs
    }

    DungeonGameScene --> DungeonWorldDropProvider : owns
    DungeonGameScene --> DungeonDropRuntime : owns fallback sinks

    DungeonWorldDropProvider --> BallisticDropLandingResolver : injects resolver
    DungeonWorldDropProvider --> WorldDropService : constructs and wires
    DungeonWorldDropProvider --> MonsterService : injects service
    DungeonWorldDropProvider --> CombatOutcomeProcessor : injects service

    DungeonInventoryController --> DungeonWorldDropProvider : requests service
    MiningSwingHandler --> DungeonWorldDropProvider : requests service
    CreatureConditionEffectsController --> SeveredLimbManager : subscribes to landing
    CreatureConditionEffectsController --> DungeonWorldDropProvider : callback uses provider

    DungeonInventoryController --> WorldDropService : item and body-part drops
    MiningSwingHandler --> WorldDropService : salvage drops
    MonsterService --> WorldDropService : death, key, injury, scrap drops
    CombatOutcomeProcessor --> WorldDropService : armour scrap drops
    CharacterService --> WorldDropService : held body-part drops

    WorldDropService --> CelestialBodyState : writes placed objects and chunks
```

## Diagram 2: Pickup And Render Consumers

```mermaid
classDiagram
    class ItemPickupHandler {
        +TryPickupAtClick()
    }

    class PickupClickResolver {
        +Resolve()
    }

    class WorldPickupCoordinator {
        +TryPickupAt()
    }

    class PlacedItemPickupTarget {
        +TryPickup()
    }

    class PlacedBodyPartPickupTarget {
        +TryPickup()
    }

    class ResourceChunkPickupTarget {
        +TryPickup()
    }

    class CorpseLootPickupTarget {
        +TryPickup()
    }

    class FloorDropRenderer {
        +DrawPlacedObjects()
        +DrawDroppedLimbs()
    }

    class CelestialBodyState {
        +PlacedObjects
        +ResourceChunks
    }

    ItemPickupHandler --> PickupClickResolver : resolves topmost click target
    ItemPickupHandler --> WorldPickupCoordinator : dispatches pickup
    PickupClickResolver --> CelestialBodyState : scans placed objects and chunks
    WorldPickupCoordinator --> PlacedItemPickupTarget : placed item acquisition
    WorldPickupCoordinator --> PlacedBodyPartPickupTarget : body-part acquisition
    WorldPickupCoordinator --> ResourceChunkPickupTarget : chunk acquisition
    WorldPickupCoordinator --> CorpseLootPickupTarget : corpse acquisition
    FloorDropRenderer --> CelestialBodyState : renders placed items and body parts
```

## Notes

- `MonsterService.DroppedItems` is no longer part of the live dungeon drop architecture.
- `PlacedObject.Location` is now a first-class boundary between surface and dungeon floor content.
- `DungeonDropRuntime.DroppedParts` and `DroppedLimbs` remain as fallback state, not the normal dungeon authority.