# Item And Floor Drop Rendering Is Split Across Multiple Passes

## Summary

Floor chunks and dropped limbs are rendered in one place, while dropped parts and dropped weapons are rendered later inside the creature pass. The policy for floor-object layering is therefore distributed rather than centralized.

## Current implementation shape

- `DungeonRenderCoordinator.DrawBasicTilePath()` draws chunks and dropped limbs before creatures.
- `DungeonTileRenderer.DrawMonsters()` draws dropped parts and dropped weapons after blood pools and before live monsters.
- `ItemPickupHandler` and `FloorDropRenderer` are involved in both phases.

## Why this matters

- Floor-object layering rules are harder to change and explain.
- Pickup visuals and click-priority policy can drift from draw-order policy.
- New floor-object types may end up in yet another pass.

## Key impacted files

- `RandomDungeonFighter.GraphicsEngine/Services/DungeonRenderCoordinator.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/DungeonTileRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/FloorDropRenderer.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/PickupClickResolver.cs`
- `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Bootstrap.cs`

## Target state

- One floor-object pass owns the ordering of chunks, limbs, dropped parts, dropped weapons, and placed items.
- Click-resolution assumptions line up with draw-order assumptions.

## Implementation outline

1. Define a single floor-object phase in the world render pipeline.
2. Move all floor-drop drawing into that phase.
3. Normalize depth, dungeon-index, and location filtering in one place.
4. Re-check pickup resolution against the new visual order.

## Validation focus

- Verify all floor object categories still draw at the intended layer relative to blood pools and living creatures.
- Verify pickup targeting still prefers the visually topmost object.