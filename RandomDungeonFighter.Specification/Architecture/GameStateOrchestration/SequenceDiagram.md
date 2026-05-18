# Game State/Orchestration Sequence Diagrams

## App Initialization and Character Selection

```mermaid
sequenceDiagram
    participant Player
    participant GameAppController
    participant GameFlowController
    participant CharacterSelectionController
    participant CharacterService
    participant Storage

    Player->>GameAppController: Start Application
    GameAppController->>Storage: LoadAsync()
    Storage-->>GameAppController: GameSettings
    GameAppController->>GameFlowController: Initialize()
    GameFlowController->>GameFlowController: SetState(MainMenu)
    GameFlowController-->>GameAppController: Ready
    Player->>GameFlowController: GoToCharacterSelection()
    GameFlowController->>CharacterSelectionController: LoadCharactersAsync()
    CharacterSelectionController->>Storage: GetAsync()
    Storage-->>CharacterSelectionController: CharactersDocument
    CharacterSelectionController-->>Player: Characters Loaded
    Player->>CharacterSelectionController: SelectCharacter(id)
    CharacterSelectionController->>CharacterService: SetCurrentCharacter()
    CharacterService-->>CharacterSelectionController: Set
```

## Game Start Pipeline

```mermaid
sequenceDiagram
    participant Player
    participant GameFlowController
    participant GameStartPipeline
    participant CharacterService
    participant SpatialManager
    participant DungeonGenerator
    participant GameSession

    Player->>GameFlowController: GoToDungeonGeneration()
    GameFlowController->>GameStartPipeline: ExecuteAsync(request)
    GameStartPipeline->>CharacterService: LoadItems()
    GameStartPipeline->>CharacterService: LoadCharacter()
    GameStartPipeline->>SpatialManager: CreateSpatialManager()
    GameStartPipeline->>GameStartPipeline: BuildRegionHierarchy()
    GameStartPipeline->>GameStartPipeline: RegisterContentProviders()
    GameStartPipeline->>SpatialManager: ActivateSpawnSegment()
    GameStartPipeline->>DungeonGenerator: GenerateDungeons()
    DungeonGenerator-->>GameStartPipeline: DungeonScenarios
    GameStartPipeline->>GameStartPipeline: PreloadNeighbours()
    GameStartPipeline->>GameStartPipeline: SetPlayerSpawnPosition()
    GameStartPipeline->>GameSession: AssembleSession()
    GameSession-->>GameStartPipeline: Ready
    GameStartPipeline-->>Player: GameSession
```

## Gameplay Loop and Run End

```mermaid
sequenceDiagram
    participant Player
    participant GameSessionController
    participant GameSession
    participant RunEndPolicyResolver
    participant IRunEndPolicy
    participant GameFlowController

    Player->>GameSessionController: HandleInput()
    GameSessionController->>GameSession: UpdateAsync()
    GameSession->>GameSession: ApplyCombat/Mining/Movement
    GameSession-->>GameSessionController: Updated State
    GameSessionController->>RunEndPolicyResolver: Resolve(RunMode)
    RunEndPolicyResolver->>IRunEndPolicy: CheckRunEnd()
    IRunEndPolicy->>IRunEndPolicy: Evaluate End Conditions
    alt Run Ended
        IRunEndPolicy-->>GameSessionController: RunEnd Decision
        GameSessionController->>GameFlowController: HandleRunEnd()
        GameFlowController->>GameFlowController: SetState(RunEnd)
        GameFlowController-->>Player: Show Run End Screen
    else Run Continues
        IRunEndPolicy-->>GameSessionController: Continue
        GameSessionController-->>Player: Render Updated State
    end
```
