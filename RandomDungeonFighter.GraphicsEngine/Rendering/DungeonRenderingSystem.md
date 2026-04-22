# Dungeon Rendering System Overview

```mermaid
graph TD
    A[DungeonGameScene]
    B[DungeonTileRenderer]
    C[MonsterRenderer]
    D[Player Renderer]
    E[SpriteBatch]
    F[MonsterService]
    G[SessionController]
    H[PickupHandler]
    I[BodyRenderer]
    J[PlayerLimbRenderer]

    A -->|Constructs| B
    A -->|Provides: getPlayerSizeMultiplier, getMonsterSizeMultiplier, getTileSize, etc.| B
    B -->|Draws Player| D
    B -->|Draws Monsters/Corpses| C
    B -->|Draws Dropped Items| H
    B -->|Draws Player Limbs| J
    B -->|Draws Body| I
    B -->|Uses| E
    B -->|Reads monsters| F
    B -->|Reads session state| G
    C -->|Uses| E
    D -->|Uses| E
    H -->|Uses| E
    I -->|Uses| E
    J -->|Uses| E
    F -->|Provides monster data| B
    G -->|Provides session data| B
```

**Legend:**
- **DungeonGameScene**: Main scene, wires up rendering and provides state/multiplier lambdas.
- **DungeonTileRenderer**: Central renderer, draws player, monsters, items, etc.
- **MonsterRenderer**: Handles monster/corpse drawing.
- **Player Renderer**: Handles player sprite drawing.
- **SpriteBatch**: MonoGame/Nez drawing context.
- **MonsterService**: Provides monster data.
- **SessionController**: Provides session/game state.
- **PickupHandler**: Draws dropped items/parts/weapons.
- **BodyRenderer/PlayerLimbRenderer**: Draws body/limbs for player/monsters.
