# Navigation and Pathfinding System - Class Relationships

```mermaid
classDiagram
    class AStarPathfinder {
      +FindPath(geometry,start,goal,absZ,...)
      -Heuristic(ax,ay,bx,by)
      -ReconstructPath(cameFrom,current)
    }
    class VoxelGeometryState {
      +IsDug(x,y,z)
      +IsStairs(x,y,z)
      +IsShaft(x,y,z)
    }
    class MonsterAI
    class MonsterInstance

    MonsterAI --> AStarPathfinder : requests paths
    AStarPathfinder --> VoxelGeometryState : walkability query
    MonsterInstance --> MonsterAI : supplies start/goal context
``