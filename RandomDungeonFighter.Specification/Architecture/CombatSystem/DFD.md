# Combat System Data Flow Diagram

```mermaid
flowchart TD
    subgraph Combat System
        CMC[CreatureMeleeCombatService]
        CS[CombatService]
        CAB[CombatAttackBuilder]
        CCPS[CombatContactPartSelector]
        IDS[IDerivedStatsService]
        CHO[CombatHitOutcome]
        CL[CombatLogger]
        CLE[CombatLogEntry]
    end

    GameLogic -- "Attack Request" --> CMC
    CMC -- "Resolve Attack" --> CS
    CS -- "Build Attack" --> CAB
    CAB -- "Select Contact Part" --> CCPS
    CAB -- "Compute Derived Stats" --> IDS
    CAB -- "Return Attack Result" --> CS
    CS -- "Produce Hit Outcome" --> CHO
    CS -- "CombatResolved Event" --> CL
    CL -- "Log Entry" --> CLE
    CHO -- "Result" --> GameLogic
```
