# Persistence Gap Diagrams

## Diagram 1: Current Save and Continue Flow With Gap Markers

```mermaid
sequenceDiagram
    participant Player
    participant Input as DungeonInputController
    participant Monster as MonsterService
    participant Controller as GameSessionController
    participant SaveSvc as GameSaveService
    participant Serializer as SaveGameSerializer
    participant DAL as DesktopStorageClient
    participant Files as Save Files
    participant Game as Game1.OnContinueGame
    participant Scene as DungeonGameScene

    Player->>Input: Open save menu
    Input->>Monster: PersistToDigState(currentBody)
    Input->>Controller: SaveSnapshot()
    Note right of Controller: G1 snapshot is memory-only

    Player->>SaveSvc: Save
    SaveSvc->>SaveSvc: SaveCurrentCharacterAsync()
    SaveSvc->>SaveSvc: ItemStorage.FlushToDisk()
    Note right of SaveSvc: G5 item write is not awaited
    Note right of SaveSvc: G6 service-level writes are not atomic
    SaveSvc->>Serializer: ToSessionDocument(session)
    SaveSvc->>Serializer: ToWorldDocument(session)
    Note right of Serializer: G2 no scenario/objective payload
    Note right of Serializer: G4 no partial voxel damage payload
    SaveSvc->>DAL: SaveSessionSaveAsync(sessionDoc)
    SaveSvc->>DAL: SaveWorldSaveAsync(worldDoc)
    Note right of DAL: G7 files are atomic individually, not as a pair
    DAL->>Files: Write savegame-session.json
    DAL->>Files: Write savegame-world.json

    Player->>Game: Continue
    Game->>DAL: LoadSessionSaveAsync()
    Game->>DAL: LoadWorldSaveAsync()
    Game->>Serializer: FromDocuments(sessionDoc, worldDoc)
    Game->>Scene: Boot DungeonGameScene
    Scene->>Controller: new GameSessionController(session)
    Controller->>Controller: first Update() initializes surface mode
    Note right of Controller: G1 loaded underground or space sessions can resume in the wrong mode
    Scene->>Scene: Register scenarios if present
    Note right of Scene: G2 loaded sessions currently have no DungeonScenarios to register
```

## Diagram 2: Mutable State Ownership vs Persistence Coverage

```mermaid
flowchart LR
    subgraph RuntimeState[Runtime State]
        A[Character core state\nhealth, wounds, equipment, inventory refs]
        B[Character stamina and exhaustion]
        C[Traversal/controller mode\nsurface, underground, space, z slice]
        D[Digged and broken voxels]
        E[Partial voxel damage\nand pending removed volume]
        F[Monsters, corpses, drops, doors, placed objects]
        G[Dungeon scenarios and objectives]
        H[Item instances]
    end

    subgraph Persisted[Current persistence target]
        P1[characters.json\nCharacterDto]
        P2[items.json\nItemsDocument]
        P3[savegame-session.json\nSessionSaveDocument]
        P4[savegame-world.json\nWorldSaveDocument]
    end

    A --> P1
    H --> P2
    D --> P4
    F --> P4

    B -. G3 gap: DTO exists but mapper does not use it .-> P1
    C -. G1 gap: not serialized .-> P3
    E -. G4 gap: controller-only caches .-> P4
    G -. G2 gap: session-only state .-> P3

    P3 -. G7 split pair commit risk .- P4
    P2 -. G5 and G6 async durability and write-order risk .- A
```

## Diagram 3: Save Contract Heat Map

```mermaid
flowchart TD
    Contract[Save, quit, continue, resume the same state]

    Contract --> World[World state]
    Contract --> Player[Player state]
    Contract --> Durability[Save durability]
    Contract --> Validation[Test coverage]

    World --> WorldGood[Saved today:\nfull dig geometry, monsters, corpses, drops, doors, placed objects]
    World --> WorldGap1[G2: scenario and objective layer missing]
    World --> WorldGap2[G4: partial voxel mining progress missing]

    Player --> PlayerGood[Saved today:\nbody parts, wounds, held and worn items, inventory ownership]
    Player --> PlayerGap1[G1: traversal mode and controller context missing]
    Player --> PlayerGap2[G3: stamina and exhaustion missing]

    Durability --> DurabilityGap1[G5: item flush not awaited]
    Durability --> DurabilityGap2[G6: read-modify-write races]
    Durability --> DurabilityGap3[G7: split save pair is not transactional]

    Validation --> ValidationGap[G8: no end-to-end save/quit/continue test]
```