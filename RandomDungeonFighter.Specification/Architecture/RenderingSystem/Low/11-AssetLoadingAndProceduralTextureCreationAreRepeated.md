# Asset Loading And Procedural Texture Creation Are Repeated

## Summary

Multiple rendering subsystems create their own procedural textures or own their own content-loading and cache rules. The duplication is not as risky as the high and medium findings, but it does create drift in texture setup, fallback policy, and cache invalidation style.

## Current implementation shape

- `MonsterRenderer` creates a circle texture for blood splatters.
- `BloodPoolManager` creates its own feathered circle texture.
- `FloorDropRenderer` builds and caches splat-mask textures and material composites.
- Other renderers maintain dedicated texture caches or their own load wrappers.

## Why this matters

- Error handling and cache policy are inconsistent.
- Similar procedural texture setup logic is repeated in multiple places.
- A future graphics-asset refactor will have to touch many small isolated caches.

## Key impacted files

- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/MonsterRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/BloodPoolManager.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/FloorDropRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/DungeonTileTextureManager.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/LimbTextureCache.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/Items/ItemContentTextureCache.cs`
- `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Bootstrap.cs`

## Target state

- Common asset-loading policy and common procedural-texture factories are shared where reuse is meaningful.
- Domain-specific caches still exist, but they delegate common concerns rather than reimplementing them.

## Implementation outline

1. Inventory procedural textures and cache types that are actually duplicated.
2. Extract shared procedural texture helpers first.
3. Extract a shared graphics asset registry or loader facade only where it reduces real duplication.
4. Migrate subsystems incrementally so cache invalidation remains understandable.

## Validation focus

- Verify procedural textures still match current visuals.
- Verify cache invalidation and disposal behavior remain correct.