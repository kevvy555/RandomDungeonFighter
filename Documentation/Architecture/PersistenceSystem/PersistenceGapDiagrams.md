# Persistence Gap Diagrams

Last updated: 2026-05-22

## Diagram 1: Save and Continue Flow (current)

```mermaid
sequenceDiagram
    participant Player
    participant Input as DungeonInputController
    participant Store as GameSessionStore
    participant Monster as MonsterService
    participant Controller as GameSessionController
    participant SaveSvc as GameSaveService
    participant Serializer as SaveGameSerializer
    participant DAL as DesktopStorageClient
    participant Game as Game1.OnContinueGame
    participant Scene as DungeonGameScene

    Player->>Input: Open save menu (optional)
    Input->>Monster: PersistToDigState
    Input->>Controller: SaveSnapshot

    Player->>SaveSvc: Save
    SaveSvc->>Store: PreSaveCapture
    Store->>Controller: SaveSnapshot
    Store->>Monster: PersistToDigState
    SaveSvc->>Serializer: ToSessionDocument + ToWorldDocument
    Note right of Serializer: ControllerState, DungeonScenarios, dig state
    SaveSvc->>DAL: SaveSessionBundleAsync + manifest
    DAL->>DAL: Archive savegame.json.legacy if present

    Player->>Game: Continue
    Game->>DAL: TryLoadValidSplitSaveAsync or TryLoadSplitSavePairAsync
    Game->>Serializer: FromDocuments
    Note right of Serializer: ResumedFromSave, LastControllerSnapshot
    Game->>Scene: Boot DungeonGameScene
    Scene->>Controller: RestoreSnapshot
    Scene->>Controller: ResumeFromPersistedState
    Note right of Controller: ApplyZSlice / surface / space
    Controller->>Controller: Update skips InitializeSurfaceMode when underground
```

## Diagram 2: Mutable State vs Persistence Coverage

```mermaid
flowchart LR
    subgraph RuntimeState[Runtime State]
        A[Character health wounds equipment]
        B[Stamina and exhaustion]
        C[Traversal mode and Z slice]
        D[Dug and broken voxels]
        E[Partial voxel damage]
        F[Monsters corpses drops doors]
        G[Dungeon scenarios objectives]
        H[Item instances]
    end

    subgraph Persisted[Persisted targets]
        P1[characters.json]
        P2[items.json]
        P3[savegame-session.json]
        P4[savegame-world.json]
        P5[savegame-manifest.json]
    end

    A --> P1
    B --> P1
    H --> P2
    C --> P3
    G --> P3
    D --> P4
    E --> P4
    F --> P4
    P3 --- P5
    P4 --- P5
```

## Diagram 3: Save Contract Status

```mermaid
flowchart TD
    Contract[Save quit continue same state]

    Contract --> World[World state]
    Contract --> Player[Player state]
    Contract --> Durability[Durability]
    Contract --> Validation[Tests]

    World --> WorldOk[Geometry monsters corpses drops doors partial voxel scenarios]
    Player --> PlayerOk[Character items wounds stamina traversal mode]
    Durability --> DurOk[Awaited item flush write gate split manifest legacy archive]
    Validation --> ValPartial[Serializer DAL contract tests]
    Validation --> ValGap[No full Graphics Continue UI harness]
```
