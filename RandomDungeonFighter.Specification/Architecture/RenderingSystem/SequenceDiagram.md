# Rendering System Sequence Diagrams

## First render bootstrap sequence

```mermaid
sequenceDiagram
    participant Nez as Nez Scene Loop
    participant WorldRenderer as DungeonRenderer
    participant Scene as DungeonGameScene
    participant Load as EnsureLoadedContent
    participant Effects as CreatureConditionEffectsController
    participant Tile as DungeonTileRenderer
    participant Coord as DungeonRenderCoordinator

    Nez->>WorldRenderer: Render(scene)
    WorldRenderer->>Scene: RenderDungeon(spriteBatch)
    Scene->>Load: EnsureLoadedContent()
    Load->>Load: InitCoreResources()
    Load->>Load: InitInteractionHandlers()
    Load->>Load: InitTextures()
    Load->>Load: InitCharacterRenderer()
    Load->>Load: InitMonsterRenderer()
    Load->>Effects: Init(pixel)
    Load->>Effects: RegisterLimbDrainOnLanded(severedLimbMgr)
    Load->>Tile: SetTextures(...)
    Load->>Tile: Attach blood pools and drip manager
    Load-->>Scene: Rendering dependencies wired
    Scene->>Coord: Render(spriteBatch)
```

## Frame render sequence

```mermaid
sequenceDiagram
    participant Update as DungeonGameScene.Update
    participant Coord as DungeonRenderCoordinator
    participant Tile as DungeonTileRenderer
    participant Monster as MonsterRenderer
    participant Effects as CreatureConditionEffectsController
    participant Drops as ItemPickupHandler
    participant Debug as DebugOverlayRenderer
    participant Screen as ScreenSpaceRenderer
    participant GPU as Back buffer

    Update->>Effects: TickLimbBloodDrain()
    Update->>Monster: Update(deltaTime, monsters)
    Update->>Coord: next frame uses updated camera, world, and render state
    Coord->>Coord: Read current world, compute camera, snap origin
    Coord->>Effects: TickCreatureDrips(deltaTime, origin)
    Coord->>Effects: ConsumeHitBursts(origin)
    alt Space mode
        Coord->>Coord: Draw space path
    else Layer debug mode
        Coord->>Tile: DrawLayerDebugView()
        Coord->>Debug: Draw tile durability and debug overlays
    else Contour mask mode
        Coord->>Coord: DrawContourMaskPath()
    else Standard world path
        Coord->>Tile: DrawNeighborSegments()
        Coord->>Tile: Draw tiles and surface or underground layers
        Coord->>Drops: DrawFloorChunks and DrawDroppedLimbs
        Coord->>Monster: DrawCorpse()
        Coord->>Tile: DrawMonsters()
        Coord->>Drops: DrawDroppedParts and DrawDroppedWeapons
        Coord->>Debug: Draw diagnostics
    end
    Coord->>Coord: Draw floating text, severed limbs, completion overlay, and swing overlay
    Coord->>GPU: Flush world SpriteBatch passes
    Screen->>GPU: Draw HUD stage and particle layers
```
