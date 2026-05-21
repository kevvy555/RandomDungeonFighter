# Item Equipment And Floor-Drop Rendering

## Scope

This system bakes assembled items, caches their visuals, attaches held equipment to creatures, and renders dropped items, dropped limbs, placed objects, and mined resource chunks on the floor.

## Main classes

- `ItemRenderer`
- `ItemVisualCacheService`
- `ItemPartSpriteResolver`
- `ItemPartDrawer`
- `FloorDropRenderer`
- `ItemPickupHandler`
- `PickupClickResolver`

## Rendered world things

- Held weapons in player and monster hands
- Baked multi-part item assemblies
- Dropped items and debris from `PlacedObjects`
- Dropped body parts and limbs
- Resource chunks from mining

## How it works

- `ItemRenderer` bakes an `ItemInstance` or a single `ItemPartComponent` into a `RenderTarget2D` using definition-driven sprite resolution.
- `ItemVisualCacheService` avoids rebaking the same item assembly every frame.
- `CreatureLimbRenderer` and `MonsterRenderer` use baked textures to draw held items at the correct hand anchors.
- `FloorDropRenderer` renders floor chunks, dropped limbs, and placed items using current tile size, location filters, depth filters, and cached item visuals.
- `ItemPickupHandler` is the bridge between render-time floor-drop drawing and click-time pickup behavior.

## Data Flow Diagram

```mermaid
flowchart LR
    Defs[IDefinitionStore]
    ItemState[ItemInstance and ItemPartComponent]
    Cache[ItemVisualCacheService]
    ItemRendererNode[ItemRenderer]
    PartResolver[ItemPartSpriteResolver and ItemPartDrawer]
    FloorDrops[FloorDropRenderer]
    Pickup[ItemPickupHandler]
    Resolver[PickupClickResolver]
    WorldPickup[WorldPickupCoordinator]
    CreaturePass[CreatureLimbRenderer and MonsterRenderer]
    Batch[SpriteBatch]

    Defs --> ItemRendererNode
    ItemState --> ItemRendererNode
    ItemRendererNode --> PartResolver
    PartResolver --> Cache
    Cache --> CreaturePass
    Cache --> FloorDrops
    Pickup --> FloorDrops
    Resolver --> Pickup
    Pickup --> WorldPickup
    FloorDrops --> Batch
    CreaturePass --> Batch
```

## Sequence Diagram

```mermaid
sequenceDiagram
    participant Coord as DungeonRenderCoordinator
    participant Tile as DungeonTileRenderer
    participant Pickup as ItemPickupHandler
    participant Floor as FloorDropRenderer
    participant Cache as ItemVisualCacheService
    participant ItemRendererNode as ItemRenderer

    Coord->>Pickup: DrawFloorChunks()
    Coord->>Pickup: DrawDroppedLimbs()
    Tile->>Pickup: DrawDroppedWeapons()
    Pickup->>Floor: DrawPlacedObjects()
    opt item texture cache miss
        Floor->>Floor: End outer SpriteBatch
        Floor->>Cache: Ensure floor item texture
        Cache->>ItemRendererNode: BakeAssembly(item)
        ItemRendererNode-->>Cache: RenderTarget2D
        Floor->>Floor: Resume outer SpriteBatch
    end
    Floor-->>Tile: Draw floor item textures
```

## Audit notes

- `ItemPickupHandler` mixes draw delegation, click resolution, pickup mutation, and inspect overlay composition.
- Floor-drop rendering is split across two different phases instead of one dedicated floor-object pass.
- `FloorDropRenderer.DrawPlacedObjects()` generates missing visuals during draw by ending the caller's batch, which couples the floor-drop renderer tightly to outer render state.