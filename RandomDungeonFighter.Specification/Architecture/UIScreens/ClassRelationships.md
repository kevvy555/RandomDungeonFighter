# UI Screens Class Relationships

```mermaid
classDiagram
    class Game1 {
        -DesktopStorageClient _desktopStorage
        -CharacterService _characterService
        -MultiplayerManager _multiplayer
        -GameSaveService _saveService
        +Initialize()
        -GoToMainMenu()
        -GoToArenaSetup()
    }

    class BaseScene {
        +InitializeMenuScene(clearColor)
        +ApplyDesignResolution()
        +GetDefaultFont(index)
        +LoadFont(assetPath)
        +LoadFonts(assetPaths)
        +ApplyBaseLayout(mainTable, columnCells)
        +CreateMenuUi(...)
    }

    class MainMenuScene {
        -bool _hasSaveGame
        -Action _continue
        -Action _startSinglePlayer
        -Action _startMultiplayer
        -Action _createSelectCharacter
        -Action _openSettings
        -Action _openControlTesting
        -Action _openGraphicsTester
        -Action? _openArena
        -Action _quit
    }

    class CharacterCreationAndSelection {
        -ICharacterStore _characterStore
        -CharacterService _characterService
        -IDefinitionStore _definitionStore
        -SpeciesDefinitionStore _speciesStore
        -CharacterSelectionController _controller
        -Action _onBack
    }

    class SettingsScene {
        -Action _onBack
        -Action _onApply
    }

    class ControlTestingScene {
        -Action _onBack
        -Action _onButtonTesting
        -Action _onSelectBoxTesting
    }

    class ButtonTestingScene {
        -Action _onBack
    }

    class SelectBoxTestingScene {
        -Action _onBack
    }

    class MultiplayerLobbyScene {
        -ICharacterStore _characterStore
        -MultiplayerManager _multiplayer
        -Action~EntityId~ _startDungeonGeneration
        -Action _onCancel
        -MultiplayerLobbyController _controller
    }

    class DungeonGenerationScene {
        -EntityId _characterId
        -Action~GameStartRequest~ _onComplete
        -Action _onCancel
        -Action~SessionConfig~? _onExplore3D
        -GenerationController _controller
    }

    class DungeonGameScene {
        -GameSessionController _sessionController
        -DungeonRenderCoordinator _rendering
        -DungeonHudController _hud
        -DungeonInteractionController _interaction
        -DungeonCombatPresentationController _combatPresentation
        -DungeonMonsterController _monsters
        -DungeonInventoryController _inventory
        -CreatureConditionEffectsController _conditionEffects
        -DungeonMeleeCombatController _meleeCombat
        -SoundService _soundService
    }

    class SaveGameScene {
        -Func~Task~bool~~ _onSave
        -Action _onBack
        -Action _onQuitToLobby
    }

    class GameOverScene {
        -Action _returnToMenu
    }

    class ArenaSetupScene {
        -Action~GameStartRequest, ArenaConfig~ _onFight
        -Action _onCancel
        -CharacterSelectionController _rosterController
    }

    class CraftingHubScene {
        -Action _onCreateNewItem
        -Action _onBrowseTemplates
        -Action _onManageMaterials
        -Action _onBuildParts
        -Action _onForge
        -Action _onBack
    }

    class TemplateBrowserScene {
        -Action _onBack
        -Action _onLoadTemplate
    }

    class ProcessingScene {
        -Action _onBack
    }

    class PartLibraryScene {
        -Action _onBack
    }

    class PartAuthoringScene {
        -Action _onBack
    }

    class AssemblyCanvasScene {
        -Action _onBack
        -Action _onFinalize
    }

    class ForgeScene {
        -Action _onBack
    }

    class DungeonRenderCoordinator {
        -GameSessionController _sessionController
        -DungeonHudController _hud
        -SeveredLimbManager _severedLimbMgr
        -FloatingTextManager _floatingTextMgr
    }

    class DungeonHudController {
        +Update()
        +Render()
    }
    class DungeonInteractionController {
        +Update()
        +HandleMouseClick()
    }
    class DungeonCombatPresentationController {
        +HandleCombatOutcome()
        +Update()
    }
    class DungeonMonsterController {
        +Update()
        +SpawnMonsters()
    }
    class DungeonInventoryController {
        +Update()
        +RenderInventory()
    }
    class CreatureConditionEffectsController {
        +Update()
        +Render()
    }
    class DungeonMeleeCombatController {
        +Update()
        +ResolveSwing()
    }
    class MultiplayerLobbyController
    class GenerationController
    class CharacterSelectionController
    class GameFlowController
    class GameAppController
    class GameSessionController
    class GameStartPipeline
    class GameSaveService
    class DesktopStorageClient
    class MultiplayerManager
    class CharacterService
    class ICharacterStore
    class IDefinitionStore
    class SpeciesDefinitionStore
    class GameSaveDocument
    class GameStartRequest
    class SessionConfig
    class ArenaConfig

    Game1 --> GameAppController
    Game1 --> GameFlowController
    Game1 --> GameSaveService
    Game1 --> DesktopStorageClient
    Game1 --> CharacterService
    Game1 --> MultiplayerManager

    BaseScene <|-- MainMenuScene
    BaseScene <|-- CharacterCreationAndSelection
    BaseScene <|-- SettingsScene
    BaseScene <|-- ControlTestingScene
    BaseScene <|-- ButtonTestingScene
    BaseScene <|-- SelectBoxTestingScene
    BaseScene <|-- MultiplayerLobbyScene
    BaseScene <|-- DungeonGenerationScene
    BaseScene <|-- DungeonGameScene
    BaseScene <|-- SaveGameScene
    BaseScene <|-- GameOverScene
    BaseScene <|-- ArenaSetupScene
    BaseScene <|-- CraftingHubScene
    BaseScene <|-- TemplateBrowserScene
    BaseScene <|-- ProcessingScene
    BaseScene <|-- PartLibraryScene
    BaseScene <|-- PartAuthoringScene
    BaseScene <|-- AssemblyCanvasScene
    BaseScene <|-- ForgeScene

    MainMenuScene --> CharacterCreationAndSelection
    MainMenuScene --> SettingsScene
    MainMenuScene --> ControlTestingScene
    MainMenuScene --> MultiplayerLobbyScene
    MainMenuScene --> DungeonGenerationScene
    MainMenuScene --> DungeonGameScene
    MainMenuScene --> ArenaSetupScene

    ControlTestingScene --> ButtonTestingScene
    ControlTestingScene --> SelectBoxTestingScene

    DungeonGenerationScene --> GenerationController
    DungeonGenerationScene --> GameStartRequest
    DungeonGenerationScene --> SessionConfig
    DungeonGenerationScene --> GameStartPipeline

    CharacterCreationAndSelection --> CharacterSelectionController
    CharacterSelectionController --> ICharacterStore
    CharacterSelectionController --> CharacterService
    CharacterSelectionController --> IDefinitionStore
    CharacterSelectionController --> SpeciesDefinitionStore

    MultiplayerLobbyScene --> MultiplayerLobbyController
    MultiplayerLobbyScene --> MultiplayerManager
    MultiplayerLobbyScene --> ICharacterStore

    DungeonGameScene --> GameSessionController
    DungeonGameScene --> DungeonRenderCoordinator
    DungeonGameScene --> DungeonHudController
    DungeonGameScene --> DungeonInteractionController
    DungeonGameScene --> DungeonCombatPresentationController
    DungeonGameScene --> DungeonMonsterController
    DungeonGameScene --> DungeonInventoryController
    DungeonGameScene --> CreatureConditionEffectsController
    DungeonGameScene --> DungeonMeleeCombatController
    DungeonGameScene --> GameSaveDocument

    SaveGameScene --> GameSaveService
    GameOverScene --> GameFlowController
    ArenaSetupScene --> GameStartRequest
    ArenaSetupScene --> ArenaConfig
    ArenaSetupScene --> CharacterSelectionController

    CraftingHubScene --> TemplateBrowserScene
    CraftingHubScene --> ProcessingScene
    CraftingHubScene --> PartLibraryScene
    CraftingHubScene --> PartAuthoringScene
    CraftingHubScene --> AssemblyCanvasScene
    CraftingHubScene --> ForgeScene
```
