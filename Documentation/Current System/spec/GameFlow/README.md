# GameFlow

Meta-game systems. One folder per game scene/screen.

## Screens

The game navigates between these screens (defined in `GameFlowScreen` enum + additional scenes):

| Screen | Scene File | Description |
|--------|-----------|-------------|
| [MainMenu](MainMenu/MainMenu.md) | `MainMenuScene.cs` | Top-level navigation hub |
| [CharacterSelection](CharacterSelection/CharacterSelection.md) | `CharacterCreationAndSelection.cs` | Create and select characters |
| [DungeonGeneration](DungeonGeneration/DungeonGeneration.md) | `DungeonGenerationScene.cs` | Pre-dungeon configuration |
| [DungeonGame](DungeonGame/DungeonGame.md) | `DungeonGameScene.cs` | Main gameplay — exploration, combat, mining |
| [CraftingHub](CraftingHub/CraftingHub.md) | `CraftingHubScene.cs` | Crafting workshop navigation |
| [PartLibrary](PartLibrary/PartLibrary.md) | `PartLibraryScene.cs` | Browse and manage parts |
| [AssemblyCanvas](AssemblyCanvas/AssemblyCanvas.md) | `AssemblyCanvasScene.cs` | Visual item assembly |
| [TemplateBrowser](TemplateBrowser/TemplateBrowser.md) | `TemplateBrowserScreen.cs` | Browse saved templates |
| [PartAuthoring](PartAuthoring/PartAuthoring.md) | `PartAuthoringScene.cs` | Design new parts |
| [Forge](Forge/Forge.md) | `ForgeScene.cs` | Part fabrication from materials |
| [ProcessingStation](ProcessingStation/ProcessingStation.md) | `ProcessingScene.cs` | Material processing UI |
| [GameOver](GameOver/GameOver.md) | `GameOverScene.cs` | Death/game over screen |
| [SaveGame](SaveGame/SaveGame.md) | `SaveGameScene.cs` | Save/load game |
| [MultiplayerLobby](MultiplayerLobby/MultiplayerLobby.md) | `MultiplayerLobbyScene.cs` | Multiplayer lobby |
| [Settings](Settings/Settings.md) | `SettingsScene.cs` | Game settings |
| [ControlTesting](ControlTesting/ControlTesting.md) | `ControlTestingScene.cs`, `ButtonTestingScene.cs`, `SelectBoxTestingScene.cs` | Developer UI control test harness |

## Navigation Flow

Controlled by `GameFlowController` — manages screen transitions and state.

## Cross-References

- [Actor/Character](../Actor/Character/Character.md) — character selection flow
- [Process/Crafting](../Process/Crafting/Crafting.md) — crafting workshop scenes
- [Process/Processing](../Process/Processing/Processing.md) — processing station scene
