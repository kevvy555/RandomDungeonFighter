# Rendering System Class Relationships

The diagram below shows ownership and draw-time delegation in the current GraphicsEngine runtime. Solid arrows represent direct ownership or invocation during bootstrapping or rendering. The largest architectural bypasses are `ScreenSpaceRenderer` and the Nez `Stage`, which sit outside `DungeonRenderCoordinator`.

```mermaid
classDiagram
    class DungeonGameScene {
        +Initialize()
        +OnStart()
        +Update()
        +RenderDungeon(SpriteBatch)
    }

    class DungeonRenderer {
        +Render(Scene)
    }

    class ScreenSpaceRenderer

    class DungeonRenderCoordinator {
        +TileSize
        +Render(SpriteBatch)
        -DrawBasicTilePath()
        -DrawContourMaskPath()
        -DrawLayerDebugView()
    }

    class DungeonTileRenderer {
        +DrawNeighborSegments()
        +DrawPlayerSprite()
        +DrawMonsters()
        +DrawRemotePlayers()
        +DrawFloorHoles()
    }

    class MonsterRenderer {
        +Update()
        +DrawMonster()
        +DrawCorpse()
        +EnsureSpeciesLoaded()
    }

    class CreatureLimbRenderer {
        +Update()
        +Draw()
        +DrawWithPose()
    }

    class CharacterBodyRenderer {
        +Draw()
    }

    class CreatureAnimationController {
        +Update()
        +GetCurrentPose()
    }

    class CreatureBodyLayout {
        +ComputeLayout()
    }

    class JointPoseApplier {
        +Apply()
    }

    class TextureLimbDrawStrategy {
        +DrawLimb()
        +DrawHeldItem()
    }

    class DebugLimbDrawStrategy {
        +DrawLimb()
    }

    class ItemRenderer {
        +BakeAssembly()
        +RenderPart()
    }

    class ItemVisualCacheService

    class ItemPickupHandler {
        +DrawFloorChunks()
        +DrawDroppedLimbs()
        +DrawDroppedWeapons()
        +DrawPlacedObjects()
        +TryPickupAtClick()
    }

    class FloorDropRenderer {
        +DrawFloorChunks()
        +DrawDroppedLimbs()
        +DrawPlacedObjects()
    }

    class DoorInteractionHandler {
        +DrawDoorInstances()
        +TryClickDoor()
        +TryAttackHoveredDoor()
    }

    class DebugOverlayRenderer {
        +DrawCollisionDebug()
        +DrawLosDebug()
        +DrawTileDurability()
    }

    class ContourRenderer {
        +Draw()
        +DrawStencilMask()
    }

    class SpaceRenderer {
        +DrawSpaceView()
        +DrawDepartureTransition()
    }

    class CreatureConditionEffectsController {
        +TickLimbBloodDrain()
        +TickCreatureDrips()
        +ConsumeHitBursts()
        +RegisterLimbDrainOnLanded()
    }

    class BloodPoolManager {
        +SpawnPool()
        +Update()
        +Draw()
    }

    class CreatureDripManager {
        +Update()
        +RenderBloodDripsBelowSpritePass()
    }

    class SeveredLimbManager {
        +Spawn()
        +Update()
        +Draw()
    }

    class FloatingTextManager {
        +Spawn()
        +Update()
        +Draw()
    }

    class DungeonHudController {
        +SetupHudUi()
        +UpdateHud()
    }

    class Stage

    DungeonGameScene --> DungeonRenderer : registers
    DungeonGameScene --> ScreenSpaceRenderer : registers
    DungeonRenderer --> DungeonGameScene : calls RenderDungeon
    DungeonGameScene --> DungeonRenderCoordinator : owns
    DungeonGameScene --> DungeonHudController : owns
    DungeonGameScene --> CreatureConditionEffectsController : owns
    DungeonGameScene --> MonsterRenderer : bootstraps
    DungeonGameScene --> CreatureLimbRenderer : player renderer
    DungeonRenderCoordinator --> DungeonTileRenderer : world pass
    DungeonRenderCoordinator --> SpaceRenderer : space path
    DungeonRenderCoordinator --> ContourRenderer : contour path
    DungeonRenderCoordinator --> DebugOverlayRenderer : diagnostics
    DungeonRenderCoordinator --> ItemPickupHandler : floor-drop path
    DungeonRenderCoordinator --> DoorInteractionHandler : door path
    DungeonRenderCoordinator --> FloatingTextManager : overlay
    DungeonRenderCoordinator --> SeveredLimbManager : overlay
    DungeonTileRenderer --> MonsterRenderer : creature pass
    DungeonTileRenderer --> CreatureLimbRenderer : player pass
    DungeonTileRenderer --> CharacterBodyRenderer : legacy fallback
    DungeonTileRenderer --> BloodPoolManager : floor blood
    DungeonTileRenderer --> CreatureDripManager : under-sprite particles
    MonsterRenderer --> CreatureAnimationController : per-monster state
    MonsterRenderer --> CreatureLimbRenderer : articulated species renderers
    MonsterRenderer --> CharacterBodyRenderer : legacy species renderers
    CreatureLimbRenderer --> CreatureBodyLayout : layout
    CreatureLimbRenderer --> JointPoseApplier : pose application
    CreatureLimbRenderer --> TextureLimbDrawStrategy : textured mode
    CreatureLimbRenderer --> DebugLimbDrawStrategy : debug mode
    TextureLimbDrawStrategy --> ItemRenderer : held items
    ItemPickupHandler --> FloorDropRenderer : delegates drawing
    CreatureConditionEffectsController --> BloodPoolManager : owns
    CreatureConditionEffectsController --> CreatureDripManager : owns
    CreatureConditionEffectsController --> SeveredLimbManager : landing hook
    DungeonHudController --> Stage : builds Nez UI
```

## Key relationship takeaways

- `DungeonRenderCoordinator` is the authoritative world-pass selector.
- `DungeonTileRenderer` is not only a tile renderer; it also owns player, monster, blood-pool, and floor-drop sequencing.
- `CreatureLimbRenderer` is the new articulated body pipeline, but `CharacterBodyRenderer` still remains in the runtime as a legacy fallback.
- HUD and particle layers remain on a separate Nez render path.
