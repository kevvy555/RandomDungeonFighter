# Item and Equipment System Data Flow Diagram

```mermaid
flowchart TD
    subgraph Authoring_and_Definitions
        Defs[GameDefinitionStore]
        Profiles[IItemGenerationProfile]
        Req[ItemGenerationRequest]
    end

    subgraph Build_and_Validate
        Gen[ItemGenerator]
        Asm[ItemAssemblyService]
        Val[IValidationService]
        Inst[ItemInstance]
        Der[DerivedStatsService]
    end

    subgraph Equip_Runtime
        CES[CreatureEquipmentService]
        Strat[IEquipStrategy]
        ArmourS[ArmourEquipStrategy]
        WeaponS[WeaponEquipStrategy]
        Eq[EquipService]
        Creature[CreatureEntity]
        Body[BodyPartComponent]
        Cov[ArmourCoverageBuilder]
    end

    subgraph Persistence
        Storage[ItemStorageService]
        Store[IItemStore]
        LocalStore[LocalItemStore]
        Client[DesktopStorageClient]
        Doc[ItemsDocument]
        Json[items.json in AppData]
        Serializer[ItemSerializer]
    end

    subgraph Facade
        Facade[ItemSystemFacade]
    end

    Profiles --> Req
    Req --> Gen
    Defs --> Gen
    Gen --> Inst

    Inst --> Asm
    Val --> Asm
    Asm --> Inst
    Inst --> Der
    Defs --> Der

    Inst --> CES
    Req --> CES
    CES --> Strat
    Strat --> ArmourS
    Strat --> WeaponS

    ArmourS --> Eq
    ArmourS --> Cov
    WeaponS --> Creature
    Eq --> Body
    Body --> Creature

    Inst --> Storage
    Storage --> Doc
    Storage --> Store
    Store --> LocalStore
    LocalStore --> Client
    Client --> Json

    Inst --> Serializer
    Serializer --> Doc

    Facade --> Asm
    Facade --> Der
    Facade --> Serializer
    Facade --> Inst
```
