# Creature And Monster Rendering

## Scope

This system renders the player body, living monsters, corpses, remote players, held weapons, wound lines, and per-creature animation state.

## Main classes

- `CreatureLimbRenderer`
- `MonsterRenderer`
- `CreatureAnimationController`
- `CreatureBodyLayout`
- `JointPoseApplier`
- `TextureLimbDrawStrategy`
- `DebugLimbDrawStrategy`
- `CharacterBodyRenderer` (legacy fallback)

## Rendered world things

- Player articulated limbs
- Monster articulated limbs and corpse sprites
- Monster health bars
- Remote players using the legacy single-sprite fallback
- Held weapons attached to hands
- Wound lines over damaged body parts

## How it works

- The player uses a dedicated `_playerLimbRenderer` that is updated each frame from movement and grip state.
- `MonsterRenderer` owns per-species renderer caches and per-monster animation controllers so monsters can share species textures while keeping independent motion state.
- `CreatureLimbRenderer` computes body layout, applies hierarchical joint pose accumulation, chooses textured or debug draw strategies, and optionally draws held items.
- `MonsterRenderer.DrawMonster()` prefers the articulated limb path and falls back to `CharacterBodyRenderer` only for the legacy species path.
- Corpses are rendered through a separate dead-sprite path instead of the articulated pose system.

## Data Flow Diagram

```mermaid
flowchart TD
    CharacterSvc[CharacterService]
    MonsterSvc[MonsterService]
    Defs[IDefinitionStore and species data]
    Items[ItemStorage and grip assessment]
    Tile[DungeonTileRenderer]
    Monster[MonsterRenderer]
    PlayerLimb[CreatureLimbRenderer]
    Anim[CreatureAnimationController]
    Layout[CreatureBodyLayout]
    Pose[JointPoseApplier]
    TextureStrategy[TextureLimbDrawStrategy]
    DebugStrategy[DebugLimbDrawStrategy]
    Legacy[CharacterBodyRenderer]
    Batch[SpriteBatch]

    CharacterSvc --> PlayerLimb
    MonsterSvc --> Monster
    Defs --> Monster
    Items --> Monster
    Tile --> PlayerLimb
    Tile --> Monster
    Monster --> Anim
    Monster --> PlayerLimb
    Monster --> Legacy
    PlayerLimb --> Layout
    PlayerLimb --> Pose
    PlayerLimb --> TextureStrategy
    PlayerLimb --> DebugStrategy
    PlayerLimb --> Batch
    Monster --> Batch
    Legacy --> Batch
```

## Sequence Diagram

```mermaid
sequenceDiagram
    participant Update as DungeonGameScene.Update
    participant Tile as DungeonTileRenderer
    participant Monster as MonsterRenderer
    participant Anim as CreatureAnimationController
    participant Limb as CreatureLimbRenderer
    participant Layout as CreatureBodyLayout
    participant Pose as JointPoseApplier
    participant Strategy as Draw strategy

    Update->>Monster: Update(deltaTime, monsters)
    Update->>Limb: Update(player motion, grip)
    Tile->>Limb: DrawPlayerSprite()
    Tile->>Monster: DrawCorpse()
    loop each living monster
        Monster->>Anim: GetCurrentPose()
        Monster->>Limb: DrawWithPose(...)
        Limb->>Layout: ComputeLayout(parts)
        Limb->>Pose: Apply(pose, layout)
        alt textured mode
            Limb->>Strategy: Draw limbs and held item
        else debug mode
            Limb->>Strategy: Draw debug limbs
        end
    end
```

## Audit notes

- `CharacterBodyRenderer` duplicates the articulated path and should be removed once the last fallback usage is retired.
- `MonsterRenderer` mixes rendering, species loading, animation runtime ownership, dead-sprite handling, and health-bar drawing.
- Remote players still bypass the articulated body system and draw through a much simpler fallback path.