# Service-Oriented Gameplay Runtime Orchestration - Class Relationships

```mermaid
classDiagram
    class GameSessionController {
      +Session
      +World
      +Spatial
      +MineVoxelResult
      +EffectiveSpeedTilesPerSecond
    }
    class GameSession
    class CharacterService
    class MonsterService
    class GameTimeService
    class GameSaveService
    class StaminaService
    class PlacedPickupService
    class PlacedExamineService
    class CorpseDecayService
    class MultiplayerManager

    GameSessionController --> GameSession : owns runtime session
    GameSessionController --> CharacterService : player data
    GameSessionController --> MonsterService : encounter runtime
    GameSessionController --> StaminaService : movement stamina
    GameSessionController --> GameTimeService : game clock
    GameSessionController --> PlacedPickupService : item pickup flow
    GameSessionController --> PlacedExamineService : examine flow
    GameSessionController --> CorpseDecayService : corpse lifecycle
    GameSessionController --> MultiplayerManager : optional net sync
    GameSessionController --> GameSaveService : save trigger
``