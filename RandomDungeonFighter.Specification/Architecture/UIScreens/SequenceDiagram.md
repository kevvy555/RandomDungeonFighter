# UI Screens Sequence Diagrams

## Main Menu to Gameplay

```mermaid
sequenceDiagram
    participant Player
    participant Game1
    participant MainMenuScene
    participant CharacterCreationAndSelection
    participant DungeonGenerationScene
    participant GameStartPipeline
    participant DungeonGameScene

    Player->>Game1: Start application
    Game1->>MainMenuScene: Scene = MainMenuScene(...)
    MainMenuScene-->>Player: Main menu buttons displayed
    Player->>MainMenuScene: Click Create/Select Character
    MainMenuScene->>CharacterCreationAndSelection: Open scene
    CharacterCreationAndSelection->>CharacterCreationAndSelection: Load roster and bind UI
    Player->>CharacterCreationAndSelection: Select character and go back
    MainMenuScene->>DungeonGenerationScene: Open single-player setup
    DungeonGenerationScene->>DungeonGenerationScene: Bind config controls and preview
    Player->>DungeonGenerationScene: Click Start Game
    DungeonGenerationScene->>GameStartPipeline: ExecuteAsync(request)
    GameStartPipeline-->>DungeonGenerationScene: GameSession ready
    DungeonGenerationScene->>DungeonGameScene: Open gameplay scene
    DungeonGameScene->>DungeonGameScene: Initialize HUD, renderers, controllers
```

## Gameplay Overlay and Pause Flow

```mermaid
sequenceDiagram
    participant Player
    participant DungeonGameScene
    participant GameSessionController
    participant DungeonHudController
    participant DungeonRenderCoordinator
    participant SaveGameScene
    participant GameSaveService
    participant GameFlowController

    Player->>DungeonGameScene: Move / interact / attack
    DungeonGameScene->>GameSessionController: Update input and simulation
    GameSessionController->>DungeonHudController: Update HUD state
    GameSessionController->>DungeonRenderCoordinator: Request frame render
    DungeonRenderCoordinator->>DungeonRenderCoordinator: Draw world, monsters, effects, HUD
    Player->>DungeonGameScene: Press Escape
    DungeonGameScene->>SaveGameScene: Open pause/save UI
    SaveGameScene->>GameSaveService: Save current game
    GameSaveService-->>SaveGameScene: Save result
    Player->>SaveGameScene: Back to game
    SaveGameScene-->>DungeonGameScene: Resume
    Player->>SaveGameScene: Quit
    SaveGameScene->>GameFlowController: Return to lobby/menu flow
```

## Workshop and Utility Screens

```mermaid
sequenceDiagram
    participant Player
    participant MainMenuScene
    participant ControlTestingScene
    participant MultiplayerLobbyScene
    participant ArenaSetupScene
    participant CraftingHubScene
    participant TemplateBrowserScene
    participant ProcessingScene
    participant PartLibraryScene
    participant PartAuthoringScene
    participant AssemblyCanvasScene
    participant ForgeScene

    Player->>MainMenuScene: Choose Control Testing
    MainMenuScene->>ControlTestingScene: Open utility hub
    ControlTestingScene->>ControlTestingScene: Route to button/select-box demos
    Player->>MainMenuScene: Choose Multiplayer
    MainMenuScene->>MultiplayerLobbyScene: Open lobby
    Player->>MainMenuScene: Choose Arena
    MainMenuScene->>ArenaSetupScene: Open arena config
    Player->>MainMenuScene: Choose Crafting Workshop
    MainMenuScene->>CraftingHubScene: Open crafting hub
    CraftingHubScene->>TemplateBrowserScene: Browse templates
    CraftingHubScene->>ProcessingScene: Manage materials
    CraftingHubScene->>PartLibraryScene: Build parts
    CraftingHubScene->>PartAuthoringScene: Edit parts
    CraftingHubScene->>AssemblyCanvasScene: Assemble item
    CraftingHubScene->>ForgeScene: Forge / refine equipment
```
