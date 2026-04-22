# Proposed Unified Object System — Class Diagram

> Illustrates the target state after unification.
> All world objects share `IHoldable`. Floor objects use a single `FloorObject` type.
> Body part inventory moves to Core. Pickup logic is centralised in `FloorPickupService`.

```mermaid
classDiagram
    direction TB

    class IWorldObject {
        <<interface>>
        +EntityId ObjectId
        +string DisplayName
        +WorldObjectCategory Category
    }

    class IPhysical {
        <<interface>>
        +double Mass
        +double Volume
        +double Density
    }

    class IHoldable {
        <<interface>>
        +DefinitionId PrimaryMaterialId
        +double SurfaceHardness
        +double Width
        +double Height
        +double Depth
    }

    class IDamageable {
        <<interface>>
        +double SurfaceHardness
        +double CurrentHealth
        +ApplyDamage(DamagePacket)
    }

    class PhysicalBase {
        <<abstract>>
        +double Width
        +double Height
        +double Depth
        +DefinitionId MaterialId
    }

    class GameEntity {
        +EntityId Id
        +string Name
        +float Health
        +bool IsActive
    }

    class WorldEntity {
        +float X
        +float Y
        +float Z
        +float Rotation
        +float Scale
        +float CollisionRadius
    }

    class CreatureEntity {
        +string SpeciesId
        +double CurrentCarryMass
        +double MaxCarryMass
        +BloodState Blood
        +Inventory Inventory
        +Equipment Equipment
        +HeldObjectStore HeldObjects
    }

    note for CreatureEntity "Three stores replaced by\nHeldObjectStore + Inventory (ID index)\n+ Equipment (slot bindings)."

    class Character {
        +float HealthRegenPerSecond
        +int Level
    }

    class Inventory {
        +int Capacity
        +int Count
        +Add(EntityId)
        +Remove(EntityId)
        +Contains(EntityId)
    }

    note for Inventory "ID index only.\nActual objects stored in HeldObjectStore."

    class Equipment {
        +Equip(EquipmentSlot, EntityId)
        +Unequip(EquipmentSlot)
        +IsEquipped(EntityId)
    }

    note for Equipment "Slot bindings only.\nActual objects stored in HeldObjectStore."

    class HeldObjectStore {
        -Dictionary objects
        +Add(EntityId, IHoldable)
        +Remove(EntityId)
        +TryGet(EntityId, IHoldable)
        +GetAll()
        +TotalMass()
    }

    note for HeldObjectStore "Unified store for all held object types.\nReplaces: _resourceChunks, _pickedUpLimbs,\nand ItemStorageService indirect access."

    class ResourceChunkEntity {
        +double Purity
        +double Yield
        +double ChunkSurfaceHardness
    }

    class HeldBodyPart {
        +BodyPartType PartType
        +string SpeciesId
        +DefinitionId PrimaryMaterialId
        +double SurfaceHardness
        +double Mass
        +double Width
        +double Height
        +double Depth
    }

    note for HeldBodyPart "Replaces DroppedLimb (GraphicsEngine).\nFull Core type. Persisted."

    class ItemInstance {
        +EntityId ItemId
        +EntityId RootPartId
        +string Name
        +ItemLifecycleState LifecycleState
    }

    class ItemHoldableAdapter {
        +EntityId ObjectId
        +double AggMass
        +double AggVolume
        +double AggSurfaceHardness
        -ItemInstance inner
    }

    note for ItemHoldableAdapter "Wraps ItemInstance as IHoldable.\nCaches aggregate physical properties\ncomputed from parts."

    class ComponentObject {
        <<abstract>>
        +EntityId ComponentId
        +DefinitionId DefinitionId
        +DurabilityState Durability
        +double Instability
        +Transform3D Transform
    }

    class BodyPartComponent {
        +BodyPartType PartType
        +WoundSeverity CurrentWound
        +double BleedRateMultiplier
    }

    class ItemPartComponent {
        +int MQ
        +int AQ
        +Transform2D Transform2D
    }

    class ConnectionInstance {
        +EntityId ParentPartId
        +EntityId ChildPartId
        +AnchorKind AnchorKind
    }

    class FloorObject {
        +EntityId ObjectId
        +WorldObjectCategory Category
        +string DisplayName
        +float WorldX
        +float WorldY
        +float WorldZ
        +int DepthLevel
        +int DungeonIndex
        +double Mass
        +float VisualScale
        +bool IsActive
        +DefinitionId MaterialId
        +BodyPartType PartType
        +string SpeciesId
        +EntityId LinkedItemId
    }

    note for FloorObject "Single type replaces: DroppedLimb, DroppedPart,\nDroppedItemEntity (both variants).\nOptional fields populated by Category.\nDefined in Core."

    class CorpseEntity {
        +string SpeciesId
        +double CorpseHealth
        +int StackHeight
    }

    class FloorObjectStore {
        -List objects
        +Add(FloorObject)
        +Remove(EntityId)
        +GetAtDepth(int)
        +GetAll()
    }

    note for FloorObjectStore "Core-managed. Replaces scattered floor\ncollections in GraphicsEngine.\nGraphicsEngine reads but does not own."

    class FloorPickupService {
        +TryPickup(EntityId, CreatureEntity)
        +CanPickup(EntityId, CreatureEntity)
    }

    note for FloorPickupService "Single pickup entry point in Core.\nReplaces 4 divergent paths in GraphicsEngine.\nResolves FloorObject to correct IHoldable type."

    class ItemStorageService {
        -Dictionary items
        +Store(EntityId, ItemInstance)
        +TryGet(EntityId, ItemInstance)
        +Remove(EntityId)
    }

    note for ItemStorageService "Retained for ItemInstance graph persistence.\nFloorPickupService resolves LinkedItemId via this."

    class CharacterService {
        +Character CurrentCharacter
        +PickupItem()
        +DropItem()
    }

    %% --- Interface hierarchy ---
    IWorldObject <|-- IHoldable
    IPhysical <|-- IHoldable

    %% --- IHoldable implementations ---
    IHoldable <|.. ResourceChunkEntity
    IHoldable <|.. HeldBodyPart
    IHoldable <|.. ItemHoldableAdapter

    %% --- IDamageable implementations ---
    IDamageable <|.. ResourceChunkEntity

    %% --- PhysicalBase inheritance chain ---
    PhysicalBase <|-- GameEntity
    GameEntity <|-- WorldEntity
    WorldEntity <|-- CreatureEntity
    CreatureEntity <|-- Character
    WorldEntity <|-- ResourceChunkEntity
    WorldEntity <|-- CorpseEntity

    %% --- ComponentObject branch ---
    PhysicalBase <|-- ComponentObject
    ComponentObject <|-- BodyPartComponent
    ComponentObject <|-- ItemPartComponent

    %% --- HeldBodyPart in PhysicalBase ---
    PhysicalBase <|-- HeldBodyPart

    %% --- CreatureEntity ownership ---
    CreatureEntity *-- Inventory : owns (ID index)
    CreatureEntity *-- Equipment : owns (slot bindings)
    CreatureEntity *-- HeldObjectStore : owns (unified storage)

    %% --- HeldObjectStore contents ---
    HeldObjectStore o-- ResourceChunkEntity : stores as IHoldable
    HeldObjectStore o-- HeldBodyPart : stores as IHoldable
    HeldObjectStore o-- ItemHoldableAdapter : stores as IHoldable

    %% --- Inventory/Equipment reference HeldObjectStore ---
    Inventory ..> HeldObjectStore : IDs resolve into
    Equipment ..> HeldObjectStore : IDs resolve into

    %% --- ItemInstance structure ---
    ItemInstance *-- ItemPartComponent : Parts dict
    ItemInstance *-- ConnectionInstance : Connections list
    ItemHoldableAdapter --> ItemInstance : wraps

    %% --- Floor system ---
    FloorObjectStore *-- FloorObject : manages
    FloorPickupService --> FloorObjectStore : reads
    FloorPickupService --> HeldObjectStore : writes into
    FloorPickupService --> ItemStorageService : resolves LinkedItemId

    %% --- Corpse drops floor objects ---
    CorpseEntity ..> FloorObject : drops on destroy

    %% --- Services ---
    ItemStorageService o-- ItemInstance : persists
    CharacterService --> Character : manages
    CharacterService --> FloorPickupService : delegates pickup to
```
