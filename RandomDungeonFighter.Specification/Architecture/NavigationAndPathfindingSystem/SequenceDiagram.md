# Navigation and Pathfinding System - Sequence Diagram

```mermaid
sequenceDiagram
    participant AI as MonsterAI
    participant Path as AStarPathfinder
    participant Geo as VoxelGeometryState

    AI->>Path: FindPath(start,goal,absZ,...)
    loop node expansion
      Path->>Geo: IsDug/IsStairs/IsShaft
      Geo-->>Path: walkable or blocked
    end
    Path-->>AI: Path array or null
    AI->>AI: Advance PathIndex and movement
``