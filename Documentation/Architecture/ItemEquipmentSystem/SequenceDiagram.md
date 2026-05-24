# Item and Equipment System Sequence Diagrams

## Generate and Equip Flow

```mermaid
sequenceDiagram
    participant Caller as Gameplay/Factory
    participant Defs as IDefinitionStore
    participant Gen as ItemGenerator
    participant CES as CreatureEquipmentService
    participant Storage as ItemStorageService
    participant Strat as IEquipStrategy
    participant ArmourS as ArmourEquipStrategy
    participant WeaponS as WeaponEquipStrategy
    participant Eq as EquipService
    participant Creature as CreatureEntity

    Caller->>Gen: Generate(ownerId, profile)
    Gen->>Defs: resolve parts and materials
    Defs-->>Gen: PartDef and MaterialDef
    Gen-->>Caller: IReadOnlyList<GeneratedItem>

    Caller->>CES: EquipGeneratedItems(creature, generatedItems, speciesDef)
    loop each generated item
        CES->>Strat: FindStrategy(CanHandle)
        Strat-->>CES: matching strategy
        CES->>Storage: StoreItem(item)

        alt armour item
            CES->>ArmourS: Equip(creature, item, request, speciesDef)
            ArmourS->>Eq: Equip(targetBodyPart, itemId, rootPartId, materialCategory, wearCapabilities)
            Eq-->>ArmourS: EquipResult
            ArmourS-->>CES: success or failure
        else weapon item
            CES->>WeaponS: Equip(creature, item, request, speciesDef)
            WeaponS->>Creature: TryHoldItem(itemId)
            Creature-->>WeaponS: true or false
            WeaponS-->>CES: success or failure
        end

        alt equip failed
            CES->>Storage: RemoveItem(itemId)
        end
    end
```

## Crafting Attach and Finalize Flow

```mermaid
sequenceDiagram
    participant Caller as Crafting UI/Service
    participant Facade as ItemSystemFacade
    participant Asm as ItemAssemblyService
    participant Val as IValidationService
    participant Item as ItemInstance

    Caller->>Facade: CreateEmptyItem(rootPart, schema, defsVersion)
    Facade->>Asm: CreateEmptyItem(...)
    Asm-->>Facade: CreateEmptyItemResult(item, events)
    Facade-->>Caller: new draft ItemInstance

    loop attach parts
        Caller->>Facade: AttachPart(item, request, defs, validation, ctx)
        Facade->>Asm: Attach(item, request, defs, validation, ctx)
        Asm->>Item: tentatively add ConnectionInstance
        Asm->>Val: ValidateItemGraph(item, ctx)
        alt invalid graph
            Asm->>Item: revert connection
            Asm-->>Facade: AssemblyResult invalid
        else valid graph
            Asm-->>Facade: AssemblyResult valid with PART_ATTACHED event
        end
        Facade-->>Caller: AssemblyResult
    end

    Caller->>Facade: FinalizeItem(item, defs, validation, ctx)
    Facade->>Asm: Finalize(...)
    Asm->>Val: ValidateItemGraph(item, ctx)
    alt valid
        Asm->>Item: LifecycleState = Finalized
    else invalid
        Asm->>Item: LifecycleState = Invalid
    end
    Asm-->>Facade: AssemblyResult
    Facade-->>Caller: final item state
```

## Persistence Load and Save Flow

```mermaid
sequenceDiagram
    participant Runtime as Gameplay Runtime
    participant Storage as ItemStorageService
    participant Store as IItemStore
    participant Local as LocalItemStore
    participant Client as DesktopStorageClient
    participant File as items.json

    Runtime->>Storage: LoadAsync()
    Storage->>Store: GetAsync()
    Store->>Local: GetAsync()
    Local->>Client: LoadItemsAsync()
    Client->>File: read JSON
    File-->>Client: ItemsDocument
    Client-->>Local: ItemsDocument
    Local-->>Store: ItemsDocument
    Store-->>Storage: ItemsDocument
    Storage->>Storage: dto.ToDomain(definitions)
    Storage-->>Runtime: in-memory item map ready

    Runtime->>Storage: StoreItem(item)
    Storage->>Storage: update dictionary
    Storage->>Store: SaveAsync(ItemsDocument)
    Store->>Local: SaveAsync(doc)
    Local->>Client: SaveItemsAsync(doc)
    Client->>File: write JSON
    File-->>Client: persisted
    Client-->>Local: success
    Local-->>Store: success
    Store-->>Storage: success
```
