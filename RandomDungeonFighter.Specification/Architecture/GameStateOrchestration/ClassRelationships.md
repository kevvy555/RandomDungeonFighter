# Game State/Orchestration Class Relationships

```mermaid
classDiagram
    class GameAppController {
        -IGameSettingsStore _settingsStore
        +GameFlowController Flow
        +InitializeAsync()
        +PersistAsync()
    }
    class GameFlowController {
        -CharacterService _characterService
        -GameFlowState _state
        -EntityId? _lastDungeonCharacterId
        -GameFlowScreen _lastDungeonReturnScreen
        +State
        +StateChanged Event
        +GoToMainMenu()
        +GoToCharacterSelection()
        +GoToMultiplayerLobby()
        +GoToDungeonGeneration()
        +GoToDungeon()
    }
    class GameSession {
        +SpatialManager? Spatial
        +SegmentContent? SegmentContent
        +DungeonLayout? Layout
        +EntityId CharacterId
        +SessionConfig Config
        +GameRunMode RunMode
        +DensityMap Map
        +TileMap TileMap
        +SegmentWorld World
        +DensityMap[] LevelMaps
        +bool[] GeneratedLayers
        +int TotalLayers
        +int[][] ExposedLayerDepth
        +Dictionary~Guid, CelestialBodyState~ SphereDigStates
        +Dictionary~int, DungeonScenario~ DungeonScenarios
        +ControllerSnapshot? LastControllerSnapshot
    }
    class GameSessionController {
        -MultiplayerManager _multiplayer
        -CharacterService? _characterService
        -InjuryEffectService? _injuryEffectService
        +MineVoxelAsync()
        +UpdateAsync()
        +HandleInputAsync()
    }
    class GameStartPipeline {
        -CharacterService _characterService
        +ExecuteAsync(GameStartRequest)
    }
    class GameStartRequest
    class SessionConfig
    class GameFlowState {
        +GameFlowScreen Screen
        +EntityId? CharacterId
        +GameFlowScreen? ReturnScreen
    }
    class GameFlowScreen {
        MainMenu
        CharacterSelection
        MultiplayerLobby
        DungeonGeneration
        Dungeon
    }
    class GameRunMode {
        Campaign
        Arena
    }
    class RunEndPolicyResolver {
        +Resolve(GameRunMode)
    }
    class IRunEndPolicy {
        +CheckRunEnd()
    }
    class CampaignRunEndPolicy
    class ArenaRunEndPolicy
    class CharacterSelectionController {
        -ICharacterStore _characterStore
        -CharacterService _characterService
        -IDefinitionStore _definitionStore
        +LoadCharactersAsync()
        +CreateCharacterAsync()
        +SelectCharacterAsync()
        +DeleteCharacterAsync()
    }

    GameAppController --> GameFlowController
    GameFlowController --> GameSession
    GameFlowController --> GameFlowState
    GameSessionController --> GameSession
    GameStartPipeline --> GameSession
    GameStartPipeline --> GameStartRequest
    GameStartPipeline --> SessionConfig
    GameSession --> GameRunMode
    RunEndPolicyResolver --> IRunEndPolicy
    IRunEndPolicy <|.. CampaignRunEndPolicy
    IRunEndPolicy <|.. ArenaRunEndPolicy
    CharacterSelectionController --> ICharacterStore
    CharacterSelectionController --> CharacterService
```
