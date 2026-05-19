# Monster AI and Encounter Control System - Class Relationships

```mermaid
classDiagram
    class MonsterService {
      +SpawnForLevel(rooms,corridors,depth)
      +SpawnBossForScenario(scenario,room,depth)
      +Monsters
      +DeadMonsters
      +DroppedItems
      +DungeonObjectiveCompleted event
    }
    class MonsterSpawner {
      +SpawnForLevel(...)
      +SpawnBoss(room,depth,name)
    }
    class MonsterAI {
      +UpdateDecisions(monster,...)
      +UpdateMovement(monster,...)
      +CanSee(monster,...)
    }
    class MonsterInstance {
      +Behavior
      +Tier
      +CurrentPath
      +State
      +DeathState
    }
    class CreatureStateController
    class AStarPathfinder
    class DoorManager
    class DungeonScenario

    MonsterService --> MonsterSpawner : uses
    MonsterService --> MonsterAI : ticks
    MonsterService --> MonsterInstance : owns list
    MonsterAI --> AStarPathfinder : path queries
    MonsterAI --> DoorManager : door blockers
    MonsterInstance --> CreatureStateController : state model
    MonsterService --> DungeonScenario : objective tracking
``