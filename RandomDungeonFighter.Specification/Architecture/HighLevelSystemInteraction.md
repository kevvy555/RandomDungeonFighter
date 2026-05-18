# High-Level System Interaction

```mermaid
flowchart LR
    subgraph DAL [RandomDungeonFighter.DAL]
        D1[Repositories]
        D2[Storage]
        D3[Models/Entities]
    end

    subgraph CORE [RandomDungeonFighter.CoreGameEngine]
        C1[Arena/Combat]
        C2[Animation]
        C3[World/Spatial]
        C4[Creatures]
        C5[Game State/Orchestration]
    end

    subgraph GRAPHICS [RandomDungeonFighter.GraphicsEngine]
        G1[UI]
        G2[Rendering]
        G3[Input Handling]
        G4[Sound/Services]
    end

    D1 -- provides data --> C5
    D2 -- loads/saves --> D1
    D3 -- data models --> D1

    C5 -- requests data --> D1
    C5 -- updates state --> D1

    C5 -- game state --> G1
    C5 -- world/creature state --> G2
    G3 -- input events --> C5
    G1 -- UI actions --> C5
    G4 -- sound triggers --> G2
```

---

**Explanation:**
- DAL: Data access, persistence, and configuration.
- Core: Game logic, rules, and orchestration.
- Graphics: Rendering, UI, and input.
- Arrows show the direction of data and control flow between systems.
