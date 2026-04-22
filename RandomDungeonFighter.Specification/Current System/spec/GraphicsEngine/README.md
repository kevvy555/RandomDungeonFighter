# GraphicsEngine

**Project:** `RandomDungeonFighter.GraphicsEngine`
**Target:** `net8.0-windows`
**Framework:** Nez (MonoGame-based)

The graphics engine is the **presentation layer** of the game. It owns:
- The MonoGame/Nez application entry point (`Game1`, `Program`)
- All Nez scenes (one per screen — documented under [GameFlow](../GameFlow/README.md))
- Rendering subsystems (dungeon tiles, characters, items, contours)
- Reusable Nez UI controls and skin helpers
- Input mapping from hardware keys to `IInputActionSource`
- Graphics-side services (`TemplateStorageService`, `ItemTemplate`)

It depends on `CoreGameEngine` for all game logic and on `DAL` for local storage via `DesktopStorageClient`.

## Sub-Specs

| Spec | Content |
|------|---------|
| [Scenes/Scenes](Scenes/Scenes.md) | Full scene inventory — all 15 scene classes, constructor signatures, base class usage, lifecycle patterns |
| [Scenes/BaseScene](Scenes/BaseScene.md) | Common scene base class — fonts, design resolution, menu UI factory |
| [Scenes/Game1](Scenes/Game1.md) | Root compositor — service wiring, scene navigation, fullscreen toggle |
| [Rendering/Rendering.md](Rendering/Rendering.md) | ItemRenderer, CharacterBodyRenderer, MonsterRenderer, DungeonTileTextureManager, ContourRenderer |
| [UI/UI.md](UI/UI.md) | Reusable Nez UI controls and skin/atlas helpers |
| [Input/Input.md](Input/Input.md) | NezInputActionSource — keyboard-to-InputAction mapping |

## Architecture Notes
- All GameFlow scene specs live under [GameFlow](../GameFlow/README.md).
- `Game1` is the **composition root** — it creates all services and wires scene transitions. No DI container is used; all wiring is manual.
- The rule from `copilot-instructions.md`: **do not modify** `RandomDungeonFighter.Desktop`. All GraphicsEngine changes go in this project.
- Scenes inherit `BaseScene` (which wraps Nez `Scene`). Some utility scenes (`PartLibraryScene`, `PartAuthoringScene`, `SettingsScene`) inherit `Scene` directly.

## Cross-References
- [GameFlow](../GameFlow/README.md) — all scene-level specs
- [DAL](../DAL/DAL.md) — `DesktopStorageClient` used by `Game1`
- [CoreGameEngine services](../../RandomDungeonFighter.CoreGameEngine/) — all game logic consumed here
