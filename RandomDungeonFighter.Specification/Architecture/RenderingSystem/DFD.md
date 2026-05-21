# Rendering System Data Flow Diagram

This DFD shows how runtime state from CoreGameEngine is transformed into world-space and screen-space drawing across the gameplay scene.

```mermaid
flowchart LR
    subgraph UpdateFlow[Per-frame state production]
        InputCtrl[DungeonInputController]
        SessionCtrl[GameSessionController]
        CharacterSvc[CharacterService]
        MonsterSvc[MonsterService]
        SceneUpdate[DungeonGameScene.Update]
        HudState[DungeonHudController.UpdateHud]
        EffectsState[CreatureConditionEffectsController]

        InputCtrl --> SceneUpdate
        SessionCtrl --> SceneUpdate
        CharacterSvc --> SceneUpdate
        MonsterSvc --> SceneUpdate
        SceneUpdate --> HudState
        SceneUpdate --> EffectsState
    end

    subgraph WorldRender[World render path]
        WorldRenderer[DungeonRenderer]
        RenderDungeon[DungeonGameScene.RenderDungeon]
        EnsureLoaded[EnsureLoadedContent]
        Coordinator[DungeonRenderCoordinator]
        BasicPath[Standard world path]
        ContourPath[Contour mask path]
        LayerPath[Layer debug path]
        SpacePath[Space path]
        TileRenderer[DungeonTileRenderer]
        CreatureRenderer[MonsterRenderer and CreatureLimbRenderer]
        DropRenderer[ItemPickupHandler and FloorDropRenderer]
        GoreRenderer[BloodPoolManager and CreatureDripManager]
        DoorRenderer[DoorInteractionHandler]
        DebugRenderer[DebugOverlayRenderer]
        LateOverlays[FloatingTextManager and SeveredLimbManager]
        WorldBatch[SpriteBatch world passes]

        WorldRenderer --> RenderDungeon
        RenderDungeon --> EnsureLoaded
        EnsureLoaded --> Coordinator
        HudState --> Coordinator
        EffectsState --> Coordinator
        SessionCtrl --> Coordinator
        Coordinator --> BasicPath
        Coordinator --> ContourPath
        Coordinator --> LayerPath
        Coordinator --> SpacePath
        BasicPath --> TileRenderer
        ContourPath --> TileRenderer
        LayerPath --> TileRenderer
        TileRenderer --> CreatureRenderer
        TileRenderer --> DropRenderer
        TileRenderer --> GoreRenderer
        Coordinator --> DoorRenderer
        Coordinator --> DebugRenderer
        Coordinator --> LateOverlays
        SpacePath --> WorldBatch
        TileRenderer --> WorldBatch
        CreatureRenderer --> WorldBatch
        DropRenderer --> WorldBatch
        GoreRenderer --> WorldBatch
        DoorRenderer --> WorldBatch
        DebugRenderer --> WorldBatch
        LateOverlays --> WorldBatch
    end

    subgraph ScreenSpace[Separate Nez screen-space path]
        ScreenRenderer[ScreenSpaceRenderer]
        HudStage[DungeonHudController Stage]
        ParticleEntities[Nez particle entities]
        ScreenBatch[Nez screen-space renderer]

        HudStage --> ScreenRenderer
        ParticleEntities --> ScreenRenderer
        ScreenRenderer --> ScreenBatch
    end

    WorldBatch --> BackBuffer[Back buffer]
    ScreenBatch --> BackBuffer
```
