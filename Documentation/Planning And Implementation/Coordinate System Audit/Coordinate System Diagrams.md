# Coordinate System Diagrams

## 1. Current coordinate spaces and owners

```mermaid
flowchart LR
    subgraph intent [Intended universal model]
        SA[SegmentAddress]
        LP[LocalPosition]
        SC[SpatialCoordinate]
        SA --> SC
        LP --> SC
    end

    subgraph runtime [Active runtime spaces]
        SL[Segment-local tile space]
        AT[Absolute tile world space]
        SP[Screen pixel space]
    end

    SC --> SL
    SL --> AT
    AT --> SP

    Player[Player and SegmentWorld] --> SC
    Spatial[SpatialManager and save/load] --> SC
    Monsters[Monsters and corpses] --> AT
    Chunks[Resource chunks] --> AT
    Placed[PlacedObject floor proxies] --> AT
    Doors[Door system] --> AT
    Voxels[CelestialBodyState voxel data] --> AT
    TileMaps[TileMap and DensityMap] --> SL
    Render[Rendering and pickup hit tests] --> SL
    Render --> AT
    Render --> SP
```

## 2. Current runtime conversion flow

```mermaid
flowchart TD
    Input[InputState] --> Move[CharacterMovement.Step]
    Move --> World[SegmentWorld local X/Y]
    World --> PlayerPos[Player SpatialCoordinate]

    PlayerPos --> PlayerAbs[Compute player absX absY from segment plus local]
    Voxels[CelestialBodyState and dungeon layout] --> AbsWorld[Absolute tile world]
    Doors[DoorInstance absX absY absZ] --> AbsWorld
    Monsters[Monster X Y treated as absolute] --> AbsWorld
    Chunks[ResourceChunk X Y Z treated as absolute] --> AbsWorld
    Placed[PlacedObject.Position X Y treated as absolute] --> AbsWorld

    PlayerAbs --> RenderLocal[Subtract segOffset to get view-local tiles]
    AbsWorld --> RenderLocal
    RenderLocal --> ScreenA[origin + local * tileSize]
    AbsWorld --> ScreenB[PlayerContext.WorldToScreen]

    ScreenA --> DrawTiles[Tile and monster drawing]
    ScreenA --> DrawDrops[Floor drop drawing]
    ScreenA --> DrawDoors[Door drawing after hinge math]
    ScreenB --> CombatFx[Combat text and feedback]
    ScreenB --> ParticleFx[Some effect anchor paths]
```

## 3. Type overloads causing drift

```mermaid
flowchart TB
    SA[SegmentAddress]
    LP[LocalPosition]
    WE[WorldEntity.X Y Z]

    SA --> SA1[Real segment index in SpatialManager]
    SA --> SA2[Absolute tile address in DoorInstance]
    SA --> SA3[GridX GridY LayerDepth in Tile]

    LP --> LP1[True segment-local player position]
    LP --> LP2[Absolute floor-object position in PlacedObject]
    LP --> LP3[Origin-hacked absolute monster position]

    WE --> WE1[Local player simulation in SegmentWorld]
    WE --> WE2[Absolute monster coordinates in rendering and collision]
    WE --> WE3[Absolute resource chunk coordinates in pickup and save data]
```

## 4. Recommended target model

```mermaid
flowchart LR
    subgraph sanctioned [Sanctioned spaces]
        SC[SpatialCoordinate]
        AT[AbsoluteTileCoordinate]
        LT[LocalTileCoordinate]
        SSP[ScreenSpaceProjector]
    end

    subgraph owners [Primary owners]
        Player[Player and movable WorldEntity types]
        Floor[PlacedObject and floor proxies]
        Door[Door system and voxel geometry]
        Maps[TileMap DensityMap SegmentWorld]
        Render[Rendering pickup combat fx multiplayer]
    end

    Player --> SC
    Floor --> SC
    Door --> AT
    Maps --> LT
    Render --> SSP

    SC --> Adapter1[ToAbsoluteTile]
    AT --> Adapter2[ToSpatialCoordinate when needed]
    LT --> Adapter3[ToScreen via projector]
    Adapter1 --> SSP
    Adapter2 --> SSP
    Adapter3 --> SSP
```