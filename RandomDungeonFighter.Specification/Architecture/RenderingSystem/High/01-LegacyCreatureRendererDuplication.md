# Legacy Creature Renderer Duplication

## Summary

The runtime still carries two living-creature render pipelines: the obsolete `CharacterBodyRenderer` path and the articulated `CreatureLimbRenderer` path. That duplicates species loading, body-layout rules, renderer selection, and fallback behavior.

## Current implementation shape

- `CharacterBodyRenderer` is marked obsolete but still instantiated and passed into the active world renderer.
- `MonsterRenderer.EnsureSpeciesLoaded()` builds both a legacy body renderer and a limb renderer per species.
- `DungeonTileRenderer` keeps both `_bodyRenderer` and `_limbRenderer` fields alive.
- Bootstrap wiring in the dungeon scene still treats both renderers as first-class dependencies.

## Why this matters

- Any creature-render feature change can require edits in two paths.
- Species loading and layout logic are duplicated.
- It is not obvious which renderer is authoritative for living creatures.
- The repository rule to replace old systems instead of preserving a legacy path is not being followed in this slice.

## Key impacted files

- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/CharacterBodyRenderer.cs` - obsolete legacy renderer still present in runtime.
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/CreatureLimbRenderer.cs` - replacement renderer that already owns articulated creature drawing.
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/MonsterRenderer.cs` - per-species loader and draw-time fallback owner.
- `RandomDungeonFighter.GraphicsEngine/Services/Rendering/DungeonTileRenderer.cs` - keeps both renderer references and routes player and monster drawing.
- `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Bootstrap.cs` - bootstraps both renderer systems.

## Target state

- A single articulated renderer owns all living creature drawing.
- Corpse rendering, if it still needs special handling, exists as a separate corpse-specific helper instead of a second full body-render pipeline.
- Bootstrap only wires one living-creature renderer path.

## Implementation outline

1. Identify the remaining behaviors only available in `CharacterBodyRenderer`.
2. Move those missing behaviors into `CreatureLimbRenderer` or a small corpse-only helper.
3. Remove the legacy renderer creation path from `MonsterRenderer.EnsureSpeciesLoaded()`.
4. Remove `_bodyRenderer` from `DungeonTileRenderer` once parity is reached.
5. Simplify bootstrap wiring so only the articulated renderer is passed into the world render stack.
6. Update the architecture docs and tests after the runtime path is reduced to one renderer.

## Validation focus

- Compare player and monster rendering in both textured and debug modes.
- Verify held weapon alignment and body-part visibility toggles still behave correctly.
- Verify corpse drawing still works after the legacy living-creature path is removed.