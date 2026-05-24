# Item Drop System Sequence Diagrams

## Sequence 1: Inventory Item Drop

```mermaid
sequenceDiagram
    participant Player
    participant UI as Inventory UI
    participant Inv as DungeonInventoryController
    participant Provider as DungeonWorldDropProvider
    participant Character
    participant DropSvc as WorldDropService
    participant State as CelestialBodyState.PlacedObjects

    Player->>UI: Drop equipped or carried item
    UI->>Inv: DropInventoryItemAsync(item)
    Inv->>Provider: GetOrCreate()
    Provider-->>Inv: WorldDropService
    Inv->>Character: Remove owned item and unequip if needed
    Inv->>Inv: Build player DropActorContext with Location
    Inv->>DropSvc: DropItem(item, player context)
    DropSvc->>State: Add PlacedObject(Category.Item, LinkedItemId)
```

## Sequence 2: Severed Limb Landing

```mermaid
sequenceDiagram
    participant Presentation as DungeonCombatPresentationController
    participant LimbMgr as SeveredLimbManager
    participant Effects as CreatureConditionEffectsController
    participant Provider as DungeonWorldDropProvider
    participant DropSvc as WorldDropService
    participant Resolver as BallisticDropLandingResolver
    participant State as CelestialBodyState.PlacedObjects

    Presentation->>LimbMgr: Spawn(speciesId, primaryMaterialId, partType, mass)
    LimbMgr->>Effects: OnLanded(world position, species, material, blood data)
    Effects->>Provider: GetOrCreate()
    Provider-->>Effects: WorldDropService
    Effects->>Provider: ResolveDropLocationContext()
    Effects->>DropSvc: DropBodyPart(partType, mass, species, material, context, BallisticLanding)
    DropSvc->>Resolver: ResolveLocation(actor, BallisticLanding)
    Resolver-->>DropSvc: snapped floor location
    DropSvc->>State: Add PlacedObject(Category.BodyPart)
```

## Sequence 3: Mining Salvage Drop

```mermaid
sequenceDiagram
    participant Mining as MiningSwingHandler
    participant PickupSvc as WorldItemPickupService
    participant Store as ItemStorageService
    participant Provider as DungeonWorldDropProvider
    participant DropSvc as WorldDropService
    participant State as CelestialBodyState.PlacedObjects

    Mining->>Provider: GetOrCreate()
    Provider-->>Mining: WorldDropService
    loop each detached part snapshot
        Mining->>PickupSvc: CreateSalvageItem(part, definitions)
        PickupSvc-->>Mining: finalized salvage ItemInstance
        Mining->>Store: StoreItem(salvage item)
        Mining->>DropSvc: DropSalvageItem(salvage item, player offset context)
        DropSvc->>State: Add PlacedObject(Category.Item|Debris, LinkedItemId)
    end
```

## Sequence 4: Placed Item Pickup

```mermaid
sequenceDiagram
    participant Player
    participant Resolver as PickupClickResolver
    participant Handler as ItemPickupHandler
    participant Coordinator as WorldPickupCoordinator
    participant Target as PlacedItemPickupTarget
    participant CharacterSvc as CharacterService
    participant ItemPickup as WorldItemPickupService
    participant State as CelestialBodyState.PlacedObjects

    Player->>Resolver: Right click floor item bounds
    Resolver-->>Handler: PickupClickTarget(PlacedItem)
    Handler->>Coordinator: TryPickupAt(context)
    Coordinator->>Target: TryPickup(context)
    Target->>CharacterSvc: ItemStorage.GetItem(LinkedItemId)
    Target->>ItemPickup: TryPickupPlacedItem(character, item, displayName)

    alt pickup succeeds
        Target->>State: Remove matching PlacedObject
    end
```

## Notes

- Inventory body-part drops now use the same provider-backed service acquisition as item and material drops.
- The normal severed-limb path no longer falls back to a scene-only dropped-limb inventory during dungeon play.
- Mining salvage now enters the same persistent placed-object model as other floor items.