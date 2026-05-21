# Gore And Combat Feedback Rendering

## Scope

This system renders blood pools, wound drip particles, severed limb projectiles, hit bursts, floating text, and wound lines layered across the world and late overlay passes.

## Main classes

- `CreatureConditionEffectsController`
- `BloodPoolManager`
- `CreatureDripManager`
- `SeveredLimbManager`
- `FloatingTextManager`
- `WoundLineRenderer`
- `DungeonCombatPresentationController`

## Rendered world things

- Persistent blood pools on the floor
- Active wound-drip particle emitters
- Severed limb projectiles in flight
- Hit burst particle effects
- Floating combat text
- Wound lines on creature sprites

## How it works

- `DungeonCombatPresentationController` spawns floating text and severed-limb projectiles in response to combat outcomes.
- `CreatureConditionEffectsController` owns blood-pool state, drip emitters, hit-burst consumption, and the callback that fires when a severed limb lands.
- `BloodPoolManager` grows and merges pools over time and draws them under creatures.
- `CreatureDripManager` attaches particle emitters to creature anchors and periodically feeds their volume back into pools.
- `DungeonTileRenderer.DrawMonsters()` draws pools and under-sprite drip emitters before dropped objects and living monsters.
- `DungeonRenderCoordinator` draws late overlays such as floating text and severed limbs after the main world path.

## Data Flow Diagram

```mermaid
flowchart TD
    Combat[DungeonCombatPresentationController and combat services]
    MonsterSvc[MonsterService bleed snapshots and hit bursts]
    CharacterSvc[CharacterService bleed state]
    EffectsCtrl[CreatureConditionEffectsController]
    LimbMgr[SeveredLimbManager]
    Drips[CreatureDripManager]
    Pools[BloodPoolManager]
    Floating[FloatingTextManager]
    Wounds[WoundLineRenderer]
    Tile[DungeonTileRenderer]
    Coord[DungeonRenderCoordinator]
    Batch[SpriteBatch]

    Combat --> LimbMgr
    Combat --> Floating
    MonsterSvc --> EffectsCtrl
    CharacterSvc --> EffectsCtrl
    LimbMgr --> EffectsCtrl
    EffectsCtrl --> Drips
    EffectsCtrl --> Pools
    EffectsCtrl --> Tile
    Tile --> Pools
    Tile --> Drips
    Coord --> Floating
    Coord --> LimbMgr
    Wounds --> Batch
    Pools --> Batch
    Drips --> Batch
    Floating --> Batch
    LimbMgr --> Batch
```

## Sequence Diagram

```mermaid
sequenceDiagram
    participant Combat as DungeonCombatPresentationController
    participant LimbMgr as SeveredLimbManager
    participant Effects as CreatureConditionEffectsController
    participant Pools as BloodPoolManager
    participant Drips as CreatureDripManager
    participant Coord as DungeonRenderCoordinator
    participant Tile as DungeonTileRenderer
    participant Floating as FloatingTextManager

    Combat->>LimbMgr: Spawn severed limb projectile
    Combat->>Floating: Spawn combat text
    loop each update
        LimbMgr->>LimbMgr: Update projectile physics
        opt projectile lands
            LimbMgr->>Effects: OnLanded(...)
            Effects->>Pools: SpawnPool(...)
            Effects->>Effects: Create drip emitter and drop body part
        end
        Effects->>Effects: TickLimbBloodDrain()
        Effects->>Drips: Update active creature drip emitters
    end
    Coord->>Effects: TickCreatureDrips(deltaTime, origin)
    Coord->>Effects: ConsumeHitBursts(origin)
    Tile->>Pools: Draw()
    Tile->>Drips: RenderBloodDripsBelowSpritePass()
    Coord->>LimbMgr: Draw()
    Coord->>Floating: Draw()
```

## Audit notes

- `CreatureConditionEffectsController` crosses from rendering into gameplay flow because it also owns death, save, and navigation behavior.
- Blood rendering lifecycle is split between controller, tile renderer, limb renderer, combat presentation, and the coordinator.
- Multiple effect systems independently manage batch or material transitions instead of going through one unified effects pass.