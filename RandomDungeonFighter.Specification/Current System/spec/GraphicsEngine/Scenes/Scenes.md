# Scenes — Implementation Inventory

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

All MonoGame/Nez scenes in `RandomDungeonFighter.GraphicsEngine`. Each scene is a Nez `Scene` or `BaseScene` subclass. Navigation is performed by `Game1`'s `GoTo*` methods, which construct a new scene instance and call `Core.StartSceneTransition`.

See [Game1](Game1.md) for the composition root and navigation wiring.

## Scene Inventory

| Class | File | Base | GameFlow Spec |
|---|---|---|---|
| `MainMenuScene` | `Scenes/MainMenuScene.cs` | `BaseScene` | [MainMenu](../../GameFlow/MainMenu/MainMenu.md) |
| `CharacterCreationAndSelection` | `Scenes/MainMenu/CreateSelectCharacter/CharacterCreationAndSelection.cs` | `BaseScene` | [CharacterSelection](../../GameFlow/CharacterSelection/CharacterSelection.md) |
| `SettingsScene` | `Scenes/MainMenu/Settings/SettingsScene.cs` | `Scene` | [Settings](../../GameFlow/Settings/Settings.md) |
| `SaveGameScene` | `Scenes/MainMenu/SaveGameScene.cs` | `BaseScene` | [SaveGame](../../GameFlow/SaveGame/SaveGame.md) |
| `MultiplayerLobbyScene` | `Scenes/MainMenu/MultiplayerLobbyScene.cs` | `BaseScene` | [MultiplayerLobby](../../GameFlow/MultiplayerLobby/MultiplayerLobby.md) |
| `CraftingHubScene` | `Scenes/MainMenu/CraftingWorkshop/CraftingHubScene.cs` | `BaseScene` | [CraftingHub](../../GameFlow/CraftingHub/CraftingHub.md) |
| `ForgeScene` | `Scenes/MainMenu/CraftingWorkshop/ForgeScene.cs` | `BaseScene` | [Forge](../../GameFlow/Forge/Forge.md) |
| `AssemblyCanvasScene` | `Scenes/MainMenu/CraftingWorkshop/AssemblyCanvasScene.cs` | `Scene` | [AssemblyCanvas](../../GameFlow/AssemblyCanvas/AssemblyCanvas.md) |
| `PartLibraryScene` | `Scenes/MainMenu/CraftingWorkshop/PartLibraryScene.cs` | `Scene` | [PartLibrary](../../GameFlow/PartLibrary/PartLibrary.md) |
| `PartAuthoringScene` | `Scenes/MainMenu/CraftingWorkshop/PartAuthoringScene.cs` | `Scene` | [PartAuthoring](../../GameFlow/PartAuthoring/PartAuthoring.md) |
| `ProcessingScene` | `Scenes/MainMenu/CraftingWorkshop/ProcessingScene.cs` | `BaseScene` | [ProcessingStation](../../GameFlow/ProcessingStation/ProcessingStation.md) |
| `TemplateBrowserScene` | `Scenes/MainMenu/CraftingWorkshop/TemplateBrowserScreen.cs` | `BaseScene` | [TemplateBrowser](../../GameFlow/TemplateBrowser/TemplateBrowser.md) |
| `ControlTestingScene` | `Scenes/MainMenu/ControlTesting/ControlTestingScene.cs` | `BaseScene` | [ControlTesting](../../GameFlow/ControlTesting/ControlTesting.md) |
| `ButtonTestingScene` | `Scenes/MainMenu/ControlTesting/ButtonTestingScene.cs` | `BaseScene` | [ControlTesting](../../GameFlow/ControlTesting/ControlTesting.md) |
| `SelectBoxTestingScene` | `Scenes/MainMenu/ControlTesting/SelectBoxTestingScene.cs` | `BaseScene` | [ControlTesting](../../GameFlow/ControlTesting/ControlTesting.md) |

> **Note:** `DungeonGameScene` and `DungeonGenerationScene` live in `RandomDungeonFighter.GraphicsEngine` but outside the `Scenes/MainMenu/` subtree — they are dungeon gameplay scenes rather than menu scenes.

## Constructor Signatures

All scenes receive their navigation callbacks and services via constructor injection. No scene performs its own navigation — it invokes injected `Action` delegates supplied by `Game1`.

| Scene | Key Constructor Parameters |
|---|---|
| `MainMenuScene` | `bool hasSaveGame`, 7 × `Action` (continue, singlePlayer, multiplayer, character, settings, controlTesting, quit) |
| `CharacterCreationAndSelection` | `ICharacterStore`, `CharacterService`, `IDefinitionStore`, `Action onBack` |
| `SettingsScene` | `Action onBack`, `Action<int,int>? onResolutionChanged`, `Action<bool>? onFullscreenChanged`, current W/H/fullscreen |
| `SaveGameScene` | `Func<Task<bool>> onSave`, `Action onBack` |
| `MultiplayerLobbyScene` | `ICharacterStore`, `MultiplayerManager`, `Action<EntityId> startDungeonGeneration`, `Action onCancel` |
| `CraftingHubScene` | 6 × `Action` (createNewItem, browseTemplates, manageMaterials, buildParts, forge, back) |
| `ForgeScene` | `Action onBack` |
| `AssemblyCanvasScene` | `StubPartDefinitionService`, `IDefinitionStore`, `IItemAssemblyService`, `IAssemblyQueryService`, `SnapBuilderFacade`, `IValidationService`, `IPartFabricationService`, `IAssemblyAnalysisService`, `Character`, `Action<ItemInstance> onItemComplete`, `Action onBack`, `PartAuthoringDefinition initialPart` |
| `PartLibraryScene` | `StubPartDefinitionService`, `Action<PartAuthoringDefinition> onPartSelected`, `Action onBack` |
| `PartAuthoringScene` | `StubPartDefinitionService`, `Action onBack` |
| `ProcessingScene` | `Action onBack`, `IDefinitionStore`, `IStage1ProcessingService`, `Character`, `CharacterService` |
| `TemplateBrowserScene` | `TemplateStorageService`, `Action<ItemTemplate> onTemplateSelected`, `Action onBack` |
| `ControlTestingScene` | `Action onBack`, `Action onButtonTesting`, `Action onSelectBoxTesting` |

## Base Class Usage

| Base | Scenes that use it | What it adds |
|---|---|---|
| `BaseScene` | All menu scenes | `InitializeMenuScene()`, `CreateMenuUi()`, font cache via `FontCache`, `ApplyDesignResolution()` |
| `Scene` (Nez direct) | `SettingsScene`, `AssemblyCanvasScene`, `PartLibraryScene`, `PartAuthoringScene` | Sets up `UICanvas` manually; no shared font cache |

> **Open question:** `SettingsScene` directly extends `Scene` and sets up its own `UICanvas` rather than using `BaseScene`. This means it gets no shared font cache. Intentional divergence, or oversight?

## Lifecycle Patterns

Two patterns are in use:

**Pattern A — `Initialize()` (most scenes):**
```
Scene() constructor → Initialize() → SetupUI()
```
- `Initialize()` is called by Nez before constructor-injected parameters are guaranteed to be set in derived classes.
- Scenes using this pattern must be careful not to call constructor-assigned fields in `Initialize()`.

**Pattern B — `OnStart()` (preferred for scenes with constructor dependencies):**
```
Scene() constructor → Initialize() → OnStart() → SetupUI()
```
- `OnStart()` fires after the scene is fully activated. Constructor parameters are safe to use here.
- `CharacterCreationAndSelection`, `MultiplayerLobbyScene`, `TemplateBrowserScene`, `MainMenuScene`, `CraftingHubScene` use this pattern.

## Cross-References

- [GraphicsEngine/Scenes/BaseScene](BaseScene.md) — shared base class
- [GraphicsEngine/Scenes/Game1](Game1.md) — creates all scenes via `GoTo*` methods
- [GameFlow/README](../../GameFlow/README.md) — full scene navigation map
