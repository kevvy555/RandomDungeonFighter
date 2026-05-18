# Combat System Sequence Diagram

```mermaid
sequenceDiagram
    participant GameLogic
    participant CreatureMeleeCombatService
    participant CombatService
    participant CombatAttackBuilder
    participant CombatContactPartSelector
    participant IDerivedStatsService
    participant CombatHitOutcome
    participant CombatLogger

    GameLogic->>CreatureMeleeCombatService: RequestAttack()
    CreatureMeleeCombatService->>CombatService: ResolveAttack()
    CombatService->>CombatAttackBuilder: Build(weapon, attacker, defs, contactRoll)
    CombatAttackBuilder->>CombatContactPartSelector: SelectContactPart()
    CombatAttackBuilder->>IDerivedStatsService: ComputeItem()
    CombatAttackBuilder-->>CombatService: CombatAttackResult
    CombatService->>CombatHitOutcome: ProduceOutcome()
    CombatService-->>GameLogic: CombatHitOutcome
    CombatService-->>CombatLogger: CombatResolved Event
    CombatLogger->>CombatLogEntry: LogEntry
```
