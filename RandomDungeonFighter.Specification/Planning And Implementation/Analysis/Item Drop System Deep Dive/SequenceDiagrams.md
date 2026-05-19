# Item Drop System Sequence Diagrams

## Sequence 1: Inventory Item Drop

```mermaid
sequenceDiagram
    participant Player
    participant UI as Inventory UI
    participant Inv as DungeonInventoryController
    participant Character
    participant DropSvc as WorldDropService
    participant MonsterSvc as MonsterService.DroppedItems

    Player->>UI: Drop equipped or carried item
    UI->>Inv: DropInventoryItemAsync(item)
    Inv->>Inv: GetOrCreateDropService()
    Inv->>Character: Remove owned item and unequip if needed
    Inv->>DropSvc: DropItem(item, player drop context)
    DropSvc->>MonsterSvc: Add DroppedItemEntity
```

## Sequence 2: Armour Break Scrap Drop

```mermaid
sequenceDiagram
    participant Combat as CombatOutcomeProcessor
    participant Resolver as ResolveDropContext
    participant DropSvc as WorldDropService
    participant MonsterSvc as MonsterService.DroppedItems

    Combat->>Combat: Detect worn armour with zero durability
    Combat->>Resolver: Resolve drop context for target
    Resolver-->>Combat: DropActorContext
    Combat->>DropSvc: DropItem(scrap item, drop context)
    DropSvc->>MonsterSvc: Add DroppedItemEntity
```

## Sequence 3: Severed Limb Landing

```mermaid
sequenceDiagram
    participant Presentation as DungeonCombatPresentationController
    participant LimbMgr as SeveredLimbManager
    participant Effects as CreatureConditionEffectsController
    participant Scene as DungeonGameScene.Bootstrap callback
    participant DropSvc as WorldDropService
    participant Runtime as DungeonDropRuntime

    Presentation->>LimbMgr: Spawn(speciesId, partType, mass, world position)
    LimbMgr->>Effects: OnLanded(world position, partType, mass, blood data)
    Effects->>Scene: onLimbLandedDropPart(partType, mass, world position, depth, dungeon)

    alt dig state and drop service available
        Scene->>DropSvc: DropBodyPart(partType, mass, DefinitionId("orc"), context)
    else no active drop service path
        Scene->>Runtime: DroppedLimbs.Add(new DroppedLimb(...))
    end
```

## Sequence 4: Fallback Limb Pickup Identity Loss

```mermaid
sequenceDiagram
    participant Player
    participant Pickup as SceneDroppedLimbPickupTarget
    participant CharacterSvc as CharacterService
    participant ItemPickup as WorldItemPickupService
    participant Runtime as DungeonDropRuntime.DroppedLimbs

    Player->>Pickup: Right click dropped limb from scene fallback list
    Pickup->>CharacterSvc: GetCurrentCharacter()
    Pickup->>Pickup: Build new HeldBodyPart with SpeciesId = "unknown"
    Pickup->>Pickup: Build new HeldBodyPart with PrimaryMaterialId = "unknown"
    Pickup->>ItemPickup: TryPickupHeldBodyPart(character, held)
    ItemPickup-->>Pickup: success or failure

    alt pickup succeeds
        Pickup->>Runtime: Remove dropped limb
    end
```

## Notes

- Inventory item and material drops are resilient because they lazily create `WorldDropService` when needed.
- Inventory body-part drops are not symmetric with item and material drops; they require `_drops.WorldDropService` to already exist.
- The severed-limb landing path shows both the hard-coded species bug and the fallback split.