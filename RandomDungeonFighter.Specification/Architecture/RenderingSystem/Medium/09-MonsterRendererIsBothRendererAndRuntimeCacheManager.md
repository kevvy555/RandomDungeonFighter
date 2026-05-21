# MonsterRenderer Is Both Renderer And Runtime Cache Manager

## Summary

`MonsterRenderer` is responsible for rendering monsters, but it also owns species caches, dead sprites, per-monster animation controllers, weapon-change tracking, and anchor caches. The renderer is therefore also acting as a monster-render runtime store.

## Current implementation shape

- Per-species renderer caches and dead-sprite caches live in `MonsterRenderer`.
- Per-monster animation controllers and weapon state are also stored there.
- Draw logic and runtime cache invalidation are mixed in the same type.

## Why this matters

- Lifetime management is harder to test and evolve.
- Draw-time responsibilities are mixed with entity-runtime concerns.
- Despawn and cleanup behavior can be overlooked because the cache owner and drawer are the same object.

## Key impacted files

- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/MonsterRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/Animation/CreatureAnimationController.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/CreatureLimbRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/DungeonTileRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Bootstrap.cs`

## Target state

- Per-monster runtime state lives in a dedicated runtime cache or component store.
- `MonsterRenderer` focuses on draw-time behavior and renderer lookup.

## Implementation outline

1. Define a small monster-render runtime record that owns animation and weapon-tracking state.
2. Move runtime lifecycle management out of `MonsterRenderer`.
3. Keep `MonsterRenderer` responsible for rendering and species-level assets only.
4. Add cleanup paths for dead or despawned monsters in the runtime store.

## Validation focus

- Verify monster animation events and weapon grip changes still fire correctly.
- Verify dead and removed monsters do not leave stale runtime entries behind.