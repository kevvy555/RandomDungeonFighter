# Service-Oriented Gameplay Runtime Orchestration - Data Flow Diagram

```mermaid
flowchart TD
    Input[Player Input] --> GameSessionController
    GameSessionController --> CharacterService
    GameSessionController --> MonsterService
    GameSessionController --> StaminaService
    GameSessionController --> GameTimeService
    GameSessionController --> WorldServices[Placed Pickup, Examine, Corpse Decay]
    GameSessionController --> MultiplayerManager
    GameSessionController --> SavePipeline[GameSaveService]
    CharacterService --> State[Session State]
    MonsterService --> State
    StaminaService --> State
    WorldServices --> State
    State --> Renderer[Graphics Engine]
``