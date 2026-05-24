# DungeonTileRenderer Is A World Compositor

## Summary

`DungeonTileRenderer` no longer behaves like a tile-only renderer. It owns environment tiles, player sprites, remote players, monster and corpse sequencing, blood pools, drip particles, and floor-drop integration.

## Current implementation shape

- Environment drawing and creature drawing live in the same class.
- The renderer knows about blood pools and drip particles.
- It also sequences floor-drop rendering and remote player drawing.

## Why this matters

- The type name hides how much orchestration responsibility it actually carries.
- It is difficult to refactor one world pass without affecting many unrelated concerns.
- The class is a natural accumulation point for future rendering scope creep.

## Key impacted files

- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/DungeonTileRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/DungeonRenderCoordinator.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/MonsterRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/FloorDropRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Bootstrap.cs`

## Target state

- Environment rendering, creature rendering, and floor-object sequencing are separate responsibilities.
- The type name matches the actual responsibility of each extracted class.

## Implementation outline

1. Split environment-only methods from creature and drop methods.
2. Extract creature sequencing into a dedicated world-creature renderer.
3. Move floor-object sequencing into its own pass owner.
4. Rename any remaining coordinator class so its name matches its actual scope.

## Validation focus

- Verify tiles, creatures, blood pools, and floor objects keep the same ordering after extraction.
- Keep focused tests around any helper math that moves during the split.