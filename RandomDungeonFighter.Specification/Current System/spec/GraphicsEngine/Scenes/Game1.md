# Game1 — Root Compositor

**Status:** In Review
**Last Updated:** 2025-07-14
**Source:** `RandomDungeonFighter.GraphicsEngine/Game1.cs`

## Overview
`Game1 : Core` is the MonoGame/Nez application entry point and **composition root**. It creates all game services, wires scene navigation callbacks, and owns the top-level `GoTo*` methods that switch the active Nez scene. No DI container is used — all wiring is manual constructor injection.

## Core Concepts
- **Composition Root:** All services are instantiated here: `DesktopStorageClient`, `CharacterService`, `GameSaveService`, `MultiplayerManager`, `IDefinitionStore`, all crafting services (`IItemAssemblyService`, `IAssemblyQueryService`, `SnapBuilderFacade`, etc.), `IStage1ProcessingService`.
- **Scene Navigation:** Each `GoTo*` method creates a new scene instance and calls `Core.StartSceneTransition`. Navigation callbacks are injected as `Action` or `Action<T>` delegates into each scene constructor.
- **DesktopStorageClient:** The single file-system I/O object for characters, items, settings, dungeon presets, and save game. Lives in `RandomDungeonFighter.DAL`.
- **Fullscreen Toggle:** `Alt+Enter` detected in `Update()` using `_previousKeyboardState`. Toggles between borderless fullscreen and windowed (1920×1080).
- **Windowed Defaults:** Width 1920, height 1080 (passed to `base` constructor).

## Behaviour
1. Constructor: `Core` base with `width=1920, height=1080`.
2. `Initialize()` (Nez lifecycle):
   - Creates `DesktopStorageClient`.
   - Creates `CharacterService`, `GameSaveService`, `MultiplayerManager`, `IDefinitionStore`, all crafting/processing services.
   - Calls `GoToMainMenu()`.
3. `GoToMainMenu()`: queries save-game existence, constructs `MainMenuScene` with all navigation callbacks, starts transition.
4. `GoToCharacterSelection()`: constructs `CharacterCreationAndSelection`, wires `_onBack` to return to main menu.
5. `GoToDungeonGeneration(characterId)`: constructs `DungeonGenerationScene`, wires callbacks for back / start dungeon.
6. `GoToDungeonGame(sessionConfig)`: constructs `DungeonGameScene` with all injected services; wires `Esc → GoToSaveGame`, crafting → `GoToCraftingHub`.
7. `GoToSaveGame()`: constructs `SaveGameScene` with `_onSave = async () => await _saveService.SaveAllAsync(...)`.
8. `GoToCraftingHub()`: constructs `CraftingHubScene`, wires all five sub-scene callbacks.
9. `GoToGameOver()`: constructs `GameOverScene`, wires back → `GoToMainMenu`.
10. `Update()`: checks `Alt+Enter` for fullscreen toggle.

## Service Inventory

| Service | Type | Role |
|---|---|---|
| `_desktopStorage` | `DesktopStorageClient` | File I/O for all local data |
| `_characterStore` | `ICharacterStore` | Character persistence (wraps DesktopStorageClient) |
| `_characterService` | `CharacterService` | Current character, item storage |
| `_saveService` | `GameSaveService` | Coordinates full save operation |
| `_definitionStore` | `IDefinitionStore` | Game definitions (materials, recipes, parts) |
| `_definitionsStorage` | `GameDefinitionsStorage` | Raw definitions file access |
| `_partService` | `StubPartDefinitionService` | Part library |
| `_templateStorage` | `TemplateStorageService` | In-memory template store |
| `_assemblyService` | `IItemAssemblyService` | Item assembly CRUD |
| `_queryService` | `IAssemblyQueryService` | Assembly reads and derived stats |
| `_snapFacade` | `SnapBuilderFacade` | Anchor snap detection |
| `_validationService` | `IValidationService` | Assembly validation |
| `_fabricationService` | `IPartFabricationService` | Creates PartInstance from definition |
| `_analysisService` | `IAssemblyAnalysisService` | Structural stress analysis |
| `_processingService` | `IStage1ProcessingService` | Material processing pipeline |
| `_multiplayer` | `MultiplayerManager` | Networking (UDP discovery + TCP) |

## Rules & Constraints
- R1: `Game1` is the only class that creates service instances — no other class `new`s services directly (they receive them injected).
- R2: Scene transitions always create a **new scene instance** — no scene pooling or reuse.
- R3: `Alt+Enter` fullscreen toggle saves `_windowedWidth/_windowedHeight` before entering fullscreen so that exit restores the exact windowed size.
- R4: `GameSaveService` receives a `_saveSaveGame` delegate that persists the `SaveGameDocument` via `DesktopStorageClient`.

## Open Questions
- OQ1: No DI container is used. As the service list grows this file will become increasingly difficult to maintain. A future migration to `Microsoft.Extensions.DependencyInjection` is not currently planned.
- OQ2: `_definitionsDocument` is loaded at startup — definitions changes during a session are not reloaded without restart.

## Cross-References
- [GameFlow/MainMenu](../../GameFlow/MainMenu/MainMenu.md) — first scene created
- [DAL/DAL](../../DAL/DAL.md) — `DesktopStorageClient` source
- [GameFlow/SaveGame](../../GameFlow/SaveGame/SaveGame.md) — `GoToSaveGame` wires `GameSaveService`
- [GraphicsEngine/BaseScene](BaseScene.md) — base class for all scenes created here
