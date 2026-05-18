# Rendering System Sequence Diagrams

## Frame Rendering Sequence

```mermaid
sequenceDiagram
    participant GameLoop
    participant DungeonRenderCoordinator
    participant AnimationResolver
    participant MonsterRenderer
    participant CreatureLimbRenderer
    participant ILimbDrawStrategy
    participant SpriteBatch
    participant Graphics

    GameLoop->>AnimationResolver: UpdateLayers(deltaTime)
    AnimationResolver->>AnimationResolver: Tick all layers
    AnimationResolver-->>GameLoop: Updated
    GameLoop->>DungeonRenderCoordinator: Draw()
    DungeonRenderCoordinator->>DungeonRenderCoordinator: Smooth camera
    DungeonRenderCoordinator->>SpriteBatch: Begin(samplerState)
    DungeonRenderCoordinator->>DungeonRenderCoordinator: DrawTiles()
    DungeonRenderCoordinator->>MonsterRenderer: RenderMonsters(sb, monsters)
    MonsterRenderer->>CreatureLimbRenderer: Render(sb, creature, pose)
    CreatureLimbRenderer->>CreatureBodyLayout: ComputeLayout(parts)
    CreatureBodyLayout-->>CreatureLimbRenderer: LimbLayoutEntries
    loop For each body part
        CreatureLimbRenderer->>ILimbDrawStrategy: DrawLimb(sb, entry, ...)
        ILimbDrawStrategy->>SpriteBatch: Draw(texture, position, ...)
        CreatureLimbRenderer->>WoundLineRenderer: DrawWoundLines()
        WoundLineRenderer->>SpriteBatch: Draw(lines)
    end
    DungeonRenderCoordinator->>FloatingTextManager: Render(sb)
    DungeonRenderCoordinator->>SeveredLimbManager: Render(sb)
    DungeonRenderCoordinator->>SpriteBatch: End()
    SpriteBatch->>Graphics: Flush to GPU
```

## Creature Rendering Pipeline

```mermaid
sequenceDiagram
    participant AnimationResolver
    participant MonsterRenderer
    participant CreatureLimbRenderer
    participant CreatureBodyLayout
    participant ItemRenderer
    participant TextureLimbDrawStrategy

    AnimationResolver->>AnimationResolver: ResolveFinalPose()
    AnimationResolver-->>MonsterRenderer: AnimationPose
    MonsterRenderer->>CreatureLimbRenderer: Render(creature, pose)
    CreatureLimbRenderer->>CreatureBodyLayout: ComputeLayout(bodyParts)
    CreatureBodyLayout->>CreatureBodyLayout: Sort by draw order
    CreatureBodyLayout-->>CreatureLimbRenderer: Layout entries
    loop For each layout entry
        CreatureLimbRenderer->>TextureLimbDrawStrategy: DrawLimb(entry, screenPos)
        TextureLimbDrawStrategy->>ItemRenderer: GetItemTexture(equipment)
        alt Has equipment
            ItemRenderer-->>TextureLimbDrawStrategy: EquipmentTexture
            TextureLimbDrawStrategy->>TextureLimbDrawStrategy: DrawEquipment()
        end
        TextureLimbDrawStrategy->>TextureLimbDrawStrategy: DrawLimbTexture()
    end
```

## Strategy Pattern: Limb Draw Strategy Selection

```mermaid
sequenceDiagram
    participant CreatureLimbRenderer
    participant StrategySelector
    participant TextureLimbDrawStrategy
    participant DebugLimbDrawStrategy
    participant WoundLineRenderer

    CreatureLimbRenderer->>StrategySelector: GetStrategy(debugMode)
    alt Debug Mode Enabled
        StrategySelector->>DebugLimbDrawStrategy: Select
        DebugLimbDrawStrategy-->>CreatureLimbRenderer: Strategy
        CreatureLimbRenderer->>DebugLimbDrawStrategy: DrawLimb(box outline)
    else Normal Mode
        StrategySelector->>TextureLimbDrawStrategy: Select
        TextureLimbDrawStrategy-->>CreatureLimbRenderer: Strategy
        CreatureLimbRenderer->>TextureLimbDrawStrategy: DrawLimb(texture)
    end
    
    CreatureLimbRenderer->>WoundLineRenderer: DrawWoundLines()
    WoundLineRenderer->>ProceduralSplatMaskFactory: GetWoundMask()
    WoundLineRenderer->>WoundLineRenderer: DrawWoundCurves()
```
