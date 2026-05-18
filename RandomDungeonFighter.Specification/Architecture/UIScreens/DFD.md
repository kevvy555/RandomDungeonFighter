# UI Screens Data Flow Diagram

```mermaid
flowchart TD
    subgraph App Shell
        G1[Game1]
        GM[GameAppController]
        GF[GameFlowController]
    end

    subgraph Menu Screens
        MM[MainMenuScene]
        CCS[CharacterCreationAndSelection]
        SS[SettingsScene]
        CTS[ControlTestingScene]
        MLS[MultiplayerLobbyScene]
        DGS[DungeonGenerationScene]
        AAS[ArenaSetupScene]
    end

    subgraph Gameplay Screens
        DGSN[DungeonGameScene]
        SGS[SaveGameScene]
        GOS[GameOverScene]
        DRC[DungeonRenderCoordinator]
        HUD[DungeonHudController]
        INT[DungeonInteractionController]
        COMB[DungeonCombatPresentationController]
        MON[DungeonMonsterController]
        INV[DungeonInventoryController]
        COND[CreatureConditionEffectsController]
        MELEE[DungeonMeleeCombatController]
    end

    subgraph Crafting Screens
        CH[CraftingHubScene]
        TB[TemplateBrowserScene]
        PR[ProcessingScene]
        PL[PartLibraryScene]
        PA[PartAuthoringScene]
        AC[AssemblyCanvasScene]
        FS[ForgeScene]
    end

    subgraph Services and Data
        CS[CharacterService]
        MS[MultiplayerManager]
        DS[DesktopStorageClient]
        GSS[GameSaveService]
        GSP[GameStartPipeline]
        CC[CharacterSelectionController]
        GC[GenerationController]
        GPL[GameSessionController]
    end

    Player -- "launches app" --> G1
    G1 -- "initializes flow and services" --> GM
    G1 -- "sets initial scene" --> MM
    GM --> GF

    MM -- "button clicks" --> CCS
    MM -- "button clicks" --> SS
    MM -- "button clicks" --> CTS
    MM -- "button clicks" --> MLS
    MM -- "button clicks" --> DGS
    MM -- "button clicks" --> AAS

    CCS -- "load/select/create character" --> CC
    CC -- "read/write roster" --> CS
    CC -- "persist roster" --> DS

    SS -- "read/apply settings" --> DS
    CTS -- "test UI controls" --> CTS
    MLS -- "lobby selection + start request" --> MS
    MLS -- "select current character" --> CC
    DGS -- "configure world and request start" --> GC
    GC -- "build GameStartRequest" --> GSP
    GSP -- "produce ready GameSession" --> DGSN
    AAS -- "build arena request" --> DGSN

    DGSN -- "gameplay input" --> GPL
    DGSN -- "HUD state" --> HUD
    DGSN -- "mouse/world interactions" --> INT
    DGSN -- "combat feedback" --> COMB
    DGSN -- "monster updates" --> MON
    DGSN -- "inventory UI" --> INV
    DGSN -- "condition effects" --> COND
    DGSN -- "attack resolution" --> MELEE
    DGSN -- "save request" --> SGS
    DGSN -- "game over transition" --> GOS
    DGSN -- "render commands" --> DRC

    SGS -- "save current session" --> GSS
    GOS -- "return to main menu" --> GF

    CH -- "open crafting branches" --> TB
    CH -- "open crafting branches" --> PR
    CH -- "open crafting branches" --> PL
    CH -- "open crafting branches" --> PA
    CH -- "open crafting branches" --> AC
    CH -- "open crafting branches" --> FS

    TB --> DS
    PR --> DS
    PL --> DS
    PA --> DS
    AC --> DS
    FS --> DS
```
