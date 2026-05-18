# Rendering System Class Relationships

```mermaid
classDiagram
    class DungeonRenderCoordinator {
        -GameSessionController _sessionController
        -DungeonHudController _hud
        -ComponentRenderState _renderState
        -CharacterService _characterService
        -FloatingTextManager _floatingTextMgr
        -SeveredLimbManager _severedLimbMgr
        +float TileSize
        +Update()
        +Draw(SpriteBatch)
    }
    class MonsterRenderer {
        -Dictionary~string, CreatureLimbRenderer~ _limbRenderers
        -Dictionary~EntityId, CreatureAnimationController~ _perMonsterAnimControllers
        -Dictionary~EntityId, RenderTarget2D~ _weaponTextureCache
        +OnMonsterAnimationEvent Event
        +RenderMonster(SpriteBatch, MonsterInstance)
        +RenderCorpse()
    }
    class CreatureLimbRenderer {
        -CreatureBodyLayout _layout
        -ILimbDrawStrategy _drawStrategy
        -WoundLineRenderer _woundRenderer
        +Render(SpriteBatch, CreatureInstance, AnimationPose)
    }
    class SpaceRenderer {
        -GameSessionController _sessionController
        -SegmentWorld _world
        +DrawDepartureTransition(SpriteBatch)
        +DrawStarField()
        +DrawPlanetDisc()
    }
    class ILimbDrawStrategy {
        +DrawLimb()
        +DrawOrgan()
        +DrawEquipment()
        +DrawWeapon()
    }
    class TextureLimbDrawStrategy {
        -ItemRenderer _itemRenderer
        +DrawLimb()
        +DrawOrgan()
        +DrawEquipment()
    }
    class DebugLimbDrawStrategy {
        +DrawLimb()
        +DrawOrgan()
    }
    class CreatureBodyLayout {
        +ComputeLayout(parts)
        +GetDrawOrder()
    }
    class LimbLayoutEntry {
        +BodyPartType PartType
        +int SideIndex
        +Vector2 NormPos
        +Vector2 NormSize
        +int DrawOrder
    }
    class WoundLineRenderer {
        +DrawWoundLines(sb, position, width, height, rotation, scratchCount, cutCount)
    }
    class ProceduralSplatMaskFactory {
        +static BuildAlphaMasks(maskSize, variants)
    }
    class SeveredLimbManager {
        -List~SeveredLimbProjectile~ _projectiles
        +AddSeveredLimb()
        +Update()
        +Render()
    }
    class AnimationResolver {
        +AddLayer()
        +UpdateLayers(deltaTime)
        +ResolveFinalPose()
    }
    class AnimationPose {
        +SetPartPose()
        +TryGetPartPose()
        +Blend()
    }
    class ItemRenderer {
        +RenderWeapon()
        +RenderArmour()
    }
    class FloatingTextManager {
        +AddFloatingText()
        +Update()
        +Render()
    }
    class ComponentRenderState {
        +BodyPartComponent[] Parts
        +int[] WoundCounts
    }

    DungeonRenderCoordinator --> MonsterRenderer
    DungeonRenderCoordinator --> SpaceRenderer
    DungeonRenderCoordinator --> FloatingTextManager
    DungeonRenderCoordinator --> SeveredLimbManager
    DungeonRenderCoordinator --> ComponentRenderState
    MonsterRenderer --> CreatureLimbRenderer
    MonsterRenderer --> ItemRenderer
    CreatureLimbRenderer --> ILimbDrawStrategy
    CreatureLimbRenderer --> CreatureBodyLayout
    CreatureLimbRenderer --> WoundLineRenderer
    CreatureLimbRenderer --> AnimationResolver
    CreatureLimbRenderer --> AnimationPose
    ILimbDrawStrategy <|.. TextureLimbDrawStrategy
    ILimbDrawStrategy <|.. DebugLimbDrawStrategy
    TextureLimbDrawStrategy --> ItemRenderer
    CreatureBodyLayout --> LimbLayoutEntry
    WoundLineRenderer --> ProceduralSplatMaskFactory
```
