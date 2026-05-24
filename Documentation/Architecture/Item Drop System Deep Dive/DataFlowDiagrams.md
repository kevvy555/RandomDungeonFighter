# Item Drop System Data Flow Diagrams

## Diagram 1: Producer To Store Map

```mermaid
flowchart LR
    subgraph Producers
        InvItem[Inventory item drop]
        InvMat[Inventory material drop]
        InvLimb[Inventory body-part drop]
        Armour[Armour break drop]
        Injury[Injury forced-drop effect]
        Death[Monster death and corpse cleanup]
        LimbLand[Severed limb landing]
        Mining[Mining salvage drop]
    end

    subgraph GraphicsOwner
        Provider[DungeonWorldDropProvider]
        Resolver[BallisticDropLandingResolver]
    end

    subgraph CoreRuntime
        DropSvc[WorldDropService]
    end

    subgraph CelestialBodyState
        Placed[(PlacedObjects)]
        Chunks[(ResourceChunks)]
    end

    InvItem --> Provider
    InvMat --> Provider
    InvLimb --> Provider
    LimbLand --> Provider
    Mining --> Provider

    Provider --> DropSvc
    Resolver --> DropSvc

    Armour --> DropSvc
    Injury --> DropSvc
    Death --> DropSvc

    DropSvc --> Placed
    DropSvc --> Chunks
```

## Diagram 2: Persistence, Render, And Pickup Consumers

```mermaid
flowchart TD
    Placed[(CelestialBodyState.PlacedObjects)] --> Save[SaveGameSerializer]
    Chunks[(CelestialBodyState.ResourceChunks)] --> Save

    Placed --> Render[FloorDropRenderer.DrawPlacedObjects]
    Placed --> Clicks[PickupClickResolver]
    Chunks --> Clicks

    Clicks --> Handler[ItemPickupHandler]
    Handler --> Coordinator[WorldPickupCoordinator]
    Coordinator --> ItemTarget[PlacedItemPickupTarget]
    Coordinator --> LimbTarget[PlacedBodyPartPickupTarget]
    Coordinator --> ChunkTarget[ResourceChunkPickupTarget]
```

## Diagram 3: Location-Aware Floor Filtering

```mermaid
flowchart TD
    Session[GameSessionController mode] --> Location{Surface or Dungeon?}
    Location --> Surface[PlacedLocationContext.Surface]
    Location --> Dungeon[PlacedLocationContext.Dungeon]

    Surface --> Renderer[FloorDropRenderer filter]
    Surface --> Pickup[PickupClickResolver filter]
    Dungeon --> Renderer
    Dungeon --> Pickup

    Renderer --> Placed[(PlacedObjects)]
    Pickup --> Placed

    DirectCtx[Direct DropActorContext creation] --> DefaultDungeon[Defaults to Dungeon when Location omitted]
    DefaultDungeon --> Placed
```

## Notes

- `PlacedObjects` is now the persistent floor-content store for items, salvage debris, and body parts.
- The legacy `DroppedItems` save field is intentionally ignored in the current runtime.
- The remaining live risk is not storage fragmentation. It is whether every producer sets `DropActorContext.Location` correctly.