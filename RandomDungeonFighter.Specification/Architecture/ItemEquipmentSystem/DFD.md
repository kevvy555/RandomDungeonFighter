# Item and Equipment System Data Flow Diagram

```mermaid
flowchart LR
    subgraph Defs_Layer["Definitions & Configuration"]
        GameDef[GameDefinitionStore]
        Profiles[IItemGenerationProfile]
    end

    subgraph Gen_Layer["Item Generation"]
        Gen[ItemGenerator]
        Req[ItemGenerationRequest]
    end

    subgraph Core_Layer["Item Core Model"]
        Inst[ItemInstance]
        Parts[ItemPartComponent]
    end

    subgraph Validation_Layer["Assembly & Validation"]
        Asm[ItemAssemblyService]
        Val[IValidationService]
    end

    subgraph Stats_Layer["Statistics & Analysis"]
        Der[DerivedStatsService]
        MatAgg[MaterialAggregationService]
    end

    subgraph Equipment_Layer["Equipment Application"]
        Eq[EquipService]
        CES[CreatureEquipmentService]
        Strat[IEquipStrategy]
        ArmourS[ArmourEquipStrategy]
        WeaponS[WeaponEquipStrategy]
        Cov[ArmourCoverageBuilder]
    end

    subgraph Creature_Layer["Target Creature State"]
        Creature[CreatureEntity]
        Body[BodyPartComponent]
    end

    subgraph Persist_Layer["Persistence Pipeline"]
        Storage[ItemStorageService]
        Serializer[ItemSerializer]
        Store[IItemStore]
        LocalStore[LocalItemStore]
        Client[DesktopStorageClient]
        Json[items.json in AppData]
    end

    Facade["ItemSystemFacade<br/>Central Orchestrator"]

    GameDef -->|part/material/recipe| Facade
    Profiles -->|generation profile| Facade
    Req -->|generation request| Facade

    Facade -->|uses| Gen
    Gen -->|creates instances| Inst
    Inst --> Parts

    Facade -->|uses| Asm
    Val -->|validates| Asm
    Asm -->|assembles| Inst

    Facade -->|uses| Der
    Der -->|depends on| MatAgg
    Der -->|analyzes| Inst

    Facade -->|uses| Eq
    Facade -->|uses| CES
    CES -->|routes to| Strat
    Strat -->|implements| ArmourS
    Strat -->|implements| WeaponS

    ArmourS -->|equips via| Eq
    ArmourS -->|builds coverage| Cov
    Eq -->|targets| Body
    WeaponS -->|equips to| Creature
    Body -->|owned by| Creature

    Facade -->|uses| Storage
    Facade -->|uses| Serializer

    Storage -->|writes| Store
    Serializer -->|prepares| Store
    Store -->|delegates to| LocalStore
    LocalStore -->|uses| Client
    Client -->|writes| Json

    Inst -->|flows through| Storage
    Inst -->|flows through| Serializer
```
