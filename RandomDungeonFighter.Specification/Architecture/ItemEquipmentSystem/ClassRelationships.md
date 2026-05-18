# Item and Equipment System Class Relationships

```mermaid
classDiagram
    class ItemSystemFacade {
        -IItemAssemblyService _assembly
        -IDerivedStatsService _derived
        -IStructuralStressService _stress
        -IMagicCollapseService _magicTick
        -IEffectsEngine _effects
        -IItemSerializer _serializer
        -IDurabilityService _durability
        -IStaminaService _stamina
        +CreateEmptyItem(...)
        +AttachPart(...)
        +FinalizeItem(...)
        +ComputeDerived(...)
        +ApplyImpact(...)
        +ApplyDurabilityWear(...)
        +SaveItem(...)
        +LoadItem(...)
    }

    class ItemSystemFacadeFactory {
        +CreateDefault() IItemSystemFacade
        +CreateMiningOrchestrator(...)
        +CreateWeaponImpactPipeline(...)
    }

    class IItemAssemblyService
    class ItemAssemblyService {
        +CreateEmptyItem(...)
        +Attach(...)
        +Detach(...)
        +Finalize(...)
    }

    class IDerivedStatsService
    class DerivedStatsService {
        -IMaterialAggregationService _materials
        +ComputeItem(...)
        +ComputeEncumbrance(...)
    }

    class ItemGenerator {
        -IDefinitionStore _defs
        -Random _rng
        +Generate(ownerId, profile)
    }

    class IItemGenerationProfile {
        +CreateRequests(rng, defs)
    }

    class ItemGenerationRequest {
        +ItemAssemblyMode AssemblyMode
        +DefinitionId RootPartDefinitionId
        +DefinitionId MaterialId
        +int MQ
        +int AQ
        +DefinitionId? FinishingPartId1
        +DefinitionId? FinishingPartId2
        +BodyPartType? TargetBodyPartType
        +string? MaterialCategory
        +bool IsWearable
    }

    class GeneratedItem {
        +ItemInstance Item
        +ItemGenerationRequest Request
    }

    class ItemInstance {
        +EntityId ItemId
        +EntityId RootPartId
        +Dictionary~EntityId, ItemPartComponent~ Parts
        +List~ConnectionInstance~ Connections
        +EntityId? OwnerCharacterId
        +bool IsWearable
        +EquipMode EquipMode
        +List~ArmourPartCoverage~? ArmourCoverage
        +ItemLifecycleState LifecycleState
    }

    class ItemPartComponent
    class ConnectionInstance
    class ArmourPartCoverage

    class ItemStorageService {
        -Dictionary~EntityId, ItemInstance~ _items
        -IItemStore _store
        -IDefinitionStore _definitions
        +LoadAsync()
        +StoreItem(item)
        +GetItem(itemId)
        +RemoveItem(itemId)
        +FlushToDisk()
    }

    class IItemStore {
        +GetAsync()
        +SaveAsync(doc)
    }

    class LocalItemStore {
        -DesktopStorageClient _storage
        +GetAsync()
        +SaveAsync(doc)
    }

    class DesktopStorageClient {
        +LoadItemsAsync()
        +SaveItemsAsync(doc)
    }

    class ItemsDocument {
        +List~ItemDto~ Items
    }

    class IItemSerializer {
        +ToDto(item)
        +FromDto(dto)
        +ToJson(dto)
        +FromJson(json)
    }

    class ItemSerializer {
        -IDefinitionStore _definitionStore
        +ToDto(item)
        +FromDto(dto)
        +ToJson(dto)
        +FromJson(json)
    }

    class CreatureEquipmentService {
        -ItemStorageService _itemStorage
        -IReadOnlyList~IEquipStrategy~ _strategies
        +EquipGeneratedItems(creature, generatedItems, speciesDef)
    }

    class IEquipStrategy {
        +CanHandle(item, request)
        +Equip(creature, item, request, speciesDef)
    }

    class WeaponEquipStrategy
    class ArmourEquipStrategy {
        -IDefinitionStore _defs
        -EquipService _equipService
        -ArmourCoverageBuilder _armourCoverageBuilder
    }

    class EquipService {
        +Func~string, WearLayerConfig~ LayerConfigResolver
        +Equip(bodyPart, itemId, itemPartId, materialCategory, wearCaps)
        +Unequip(bodyPart, itemId)
        +EquipMultiPart(...)
        +Hold(bodyPart, itemId, wearCaps)
        +Release(bodyPart)
    }

    class ArmourCoverageBuilder {
        +BuildCoverage(item, targetBodyPart)
    }

    class WearLayerConfig {
        +int SlotCost
        +int LayerOrder
    }

    class CreatureEntity {
        +TryHoldItem(itemId)
        +TryReleaseItem(itemId)
        +IReadOnlyList~BodyPartComponent~ BodyParts
    }

    class BodyPartComponent {
        +BodyPartType PartType
        +bool IsSevered
        +List~WornItemEntry~ WornItems
        +EntityId? HeldItemId
    }

    class IDefinitionStore
    class GameDefinitionStore

    ItemSystemFacadeFactory --> ItemSystemFacade
    ItemSystemFacade --> IItemAssemblyService
    IItemAssemblyService <|.. ItemAssemblyService
    ItemSystemFacade --> IDerivedStatsService
    IDerivedStatsService <|.. DerivedStatsService
    ItemSystemFacade --> IItemSerializer
    IItemSerializer <|.. ItemSerializer

    ItemGenerator --> IItemGenerationProfile
    ItemGenerator --> ItemGenerationRequest
    ItemGenerator --> GeneratedItem
    GeneratedItem --> ItemInstance
    GeneratedItem --> ItemGenerationRequest

    ItemInstance --> ItemPartComponent
    ItemInstance --> ConnectionInstance
    ItemInstance --> ArmourPartCoverage

    CreatureEquipmentService --> ItemStorageService
    CreatureEquipmentService --> IEquipStrategy
    IEquipStrategy <|.. WeaponEquipStrategy
    IEquipStrategy <|.. ArmourEquipStrategy
    ArmourEquipStrategy --> EquipService
    ArmourEquipStrategy --> ArmourCoverageBuilder
    ArmourEquipStrategy --> IDefinitionStore
    WeaponEquipStrategy --> CreatureEntity

    EquipService --> BodyPartComponent
    EquipService --> WearLayerConfig

    ItemStorageService --> IItemStore
    IItemStore <|.. LocalItemStore
    LocalItemStore --> DesktopStorageClient
    ItemStorageService --> ItemsDocument

    ItemSerializer --> ItemInstance
    ItemSerializer --> ItemsDocument

    IDefinitionStore <|.. GameDefinitionStore
    ItemGenerator --> IDefinitionStore
    DerivedStatsService --> IDefinitionStore
    ItemStorageService --> IDefinitionStore
```
