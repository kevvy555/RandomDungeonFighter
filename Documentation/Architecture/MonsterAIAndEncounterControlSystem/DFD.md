# Monster AI and Encounter Control System - Data Flow Diagram

```mermaid
flowchart TD
    DungeonLayout[Rooms/Corridors] --> MonsterSpawner
    MonsterSpawner -->|spawned monsters| MonsterService
    MonsterService -->|10Hz decisions| MonsterAI
    MonsterAI -->|line of sight| VoxelGeometry[VoxelGeometryState]
    MonsterAI -->|path request| AStarPathfinder
    MonsterAI -->|door constraint| DoorManager
    AStarPathfinder --> MonsterAI
    MonsterAI -->|behavior updates| MonsterService
    MonsterService -->|combat/death| EncounterState[DeadMonsters and Drops]
    MonsterService -->|boss kill| DungeonScenario
    DungeonScenario --> ObjectiveEvent[DungeonObjectiveCompleted]
``