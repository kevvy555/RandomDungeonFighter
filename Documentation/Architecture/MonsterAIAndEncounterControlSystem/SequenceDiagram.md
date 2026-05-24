# Monster AI and Encounter Control System - Sequence Diagram

```mermaid
sequenceDiagram
    participant Session
    participant Service as MonsterService
    participant AI as MonsterAI
    participant Path as AStarPathfinder
    participant Doors as DoorManager

    Session->>Service: SpawnForLevel(...)
    loop AI tick
      Service->>AI: UpdateDecisions(monster,...)
      AI->>Path: FindPath(...)
      AI->>Doors: Is door blocking?
      Path-->>AI: Path or null
      AI-->>Service: Behavior and movement intent
    end
    Service->>Service: Resolve combat and deaths
    Service-->>Session: Objective completion event (boss kill)
``