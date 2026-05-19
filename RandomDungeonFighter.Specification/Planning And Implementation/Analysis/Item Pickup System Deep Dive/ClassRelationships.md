# Item Pickup System Class Relationships

## Diagram 1: Runtime Pickup Entry Path

```mermaid
classDiagram
    class DungeonGameScene {
        +Update()
        +InitInteractionHandlers()
    }

    class DungeonInteractionController {
        +ProcessMouseInteractions()
        +ProcessPickup()
        +TryPickupAtPosition()
    }

    class ItemPickupHandler {
        +TryLootCorpse()
        +TryPickupDroppedPart()
        +TryPickupDroppedLimb()
        +TryPickupDroppedWeapon()
        +TryPickupFloorChunk()
        +TryPickupPlacedObject()
        +DrawDroppedParts()
        +DrawDroppedWeapons()
        +DrawDroppedLimbs()
        +DrawPlacedObjects()
    }

    class CharacterService {
        +GetCurrentCharacter()
        +StoreItemForCurrentCharacter()
        +AddResourceChunkToCurrentCharacter()
        +GetItem()
    }

    class InventoryCommandHandler {
        +HandleStore()
    }

    class ItemStorageService
    class ContainerService {
        +FindBestContainer()
    }

    class MonsterService {
        +DeadMonsters
        +DroppedItems
        +DroppedItemSink
        +ItemStorage
        +WorldDropService
    }

    class GameSessionController {
        +CurrentDigState
        +World
        +ZSlice
    }

    class CelestialBodyState {
        +ResourceChunks
        +PlacedObjects
        +DeadMonsters
        +DroppedItems
    }

    class DungeonDropRuntime {
        +DroppedParts
        +DroppedLimbs
        +DroppedWeaponTextures
        +WorldDropService
    }

    class WorldDropService {
        +DropItem()
        +DropResourceChunk()
        +DropBodyPart()
    }

    class FloatingTextManager {
        +Spawn()
    }

    class PlacedPickupService {
        +CanPickup()
        +TryPickup()
    }

    DungeonGameScene --> DungeonInteractionController : owns
    DungeonGameScene --> ItemPickupHandler : constructs
    DungeonGameScene --> DungeonDropRuntime : owns scene drop state

    DungeonInteractionController --> ItemPickupHandler : dispatches right-click pickup

    ItemPickupHandler --> GameSessionController : reads segment and dig state
    ItemPickupHandler --> CharacterService : mutates inventory and resources
    ItemPickupHandler --> MonsterService : reads and removes corpse and dropped-item state
    ItemPickupHandler --> WorldDropService : drops picked limbs back into world state
    ItemPickupHandler --> FloatingTextManager : spawns player feedback
    ItemPickupHandler --> DungeonDropRuntime : reads and mutates scene-owned lists and caches

    GameSessionController --> CelestialBodyState : exposes CurrentDigState

    CharacterService --> InventoryCommandHandler : dispatches StoreItemCommand
    InventoryCommandHandler --> ItemStorageService : stores item instance
    InventoryCommandHandler --> ContainerService : resolves container placement

    ItemPickupHandler ..> PlacedPickupService : documented intent only
```

## Diagram 2: Pickup Target Ownership

```mermaid
classDiagram
    class ItemPickupHandler

    class MonsterService {
        +DeadMonsters
        +DroppedItems
    }

    class CelestialBodyState {
        +ResourceChunks
        +PlacedObjects
    }

    class DungeonDropRuntime {
        +DroppedParts
        +DroppedLimbs
        +DroppedWeaponTextures
    }

    class MonsterInstance
    class DroppedItemEntity
    class ResourceChunkEntity
    class PlacedObject
    class DroppedPart
    class DroppedLimb
    class DroppedWeaponTextureCache

    MonsterService o-- MonsterInstance : DeadMonsters
    MonsterService o-- DroppedItemEntity : DroppedItems
    CelestialBodyState o-- ResourceChunkEntity : ResourceChunks
    CelestialBodyState o-- PlacedObject : PlacedObjects
    DungeonDropRuntime o-- DroppedPart : DroppedParts
    DungeonDropRuntime o-- DroppedLimb : DroppedLimbs
    DungeonDropRuntime o-- DroppedWeaponTextureCache : DroppedWeaponTextures

    ItemPickupHandler --> MonsterService : mutates two pickup families
    ItemPickupHandler --> CelestialBodyState : mutates two pickup families
    ItemPickupHandler --> DungeonDropRuntime : mutates three scene-only pickup stores
```

## Notes

- `PlacedPickupService` exists in Core, but `ItemPickupHandler` does not call it.
- `ItemPickupHandler` directly knows about every pickup target store instead of depending on one world pickup abstraction.
- The scene injects both persistent Core state and non-persistent GraphicsEngine state into the same handler.