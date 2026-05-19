# Service-Oriented Gameplay Runtime Orchestration - Sequence Diagram

```mermaid
sequenceDiagram
    participant Loop as Frame Loop
    participant Session as GameSessionController
    participant Stamina as StaminaService
    participant Monsters as MonsterService
    participant Time as GameTimeService
    participant Save as GameSaveService

    loop each frame
      Loop->>Session: Update tick
      Session->>Stamina: Resolve stamina zone and costs
      Session->>Monsters: Update monsters and encounters
      Session->>Time: Advance game time
      Session->>Session: Apply movement, mining, interactions
    end
    Loop->>Save: SaveAllAsync(session) when requested
``