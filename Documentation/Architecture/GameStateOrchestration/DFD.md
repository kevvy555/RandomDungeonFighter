# Game State/Orchestration Data Flow Diagram

```mermaid
flowchart TD
    subgraph Game Orchestration
        GAC[GameAppController]
        GFC[GameFlowController]
        GSC[GameSessionController]
        GSP[GameStartPipeline]
        CSC[CharacterSelectionController]
        RER[RunEndPolicyResolver]
        IRP[IRunEndPolicy]
    end

    subgraph Game Session
        GS[GameSession]
        SM[SpatialManager]
        SC[SegmentContent]
        DG[DungeonLayout]
    end

    Player -- "Initialize App" --> GAC
    GAC -- "Load Settings" --> GFC
    GFC -- "Character Selection" --> CSC
    CSC -- "Select/Create Character" --> GFC
    GFC -- "Start Game" --> GSP
    GSP -- "Build World" --> SM
    GSP -- "Create Session" --> GS
    GS --> SC
    GS --> DG
    GS -- "Game State" --> GSC
    GSC -- "Player Actions" --> GS
    GSC -- "Check Run End" --> RER
    RER -- "Query Policy" --> IRP
    IRP -- "Run End Decision" --> GSC
    GSC -- "Save/Restore State" --> GS
```
