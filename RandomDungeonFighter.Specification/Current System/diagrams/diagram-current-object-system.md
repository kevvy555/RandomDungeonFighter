# Current Object System — Class Diagram

> Illustrates the fragmented state of the current object system.
> Boundary violations and name collisions are annotated.

```mermaid
classDiagram
    direction TB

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
        -Dictionary resourceChunks
        -List bodyParts
    }

    class Character {
        +float HealthRegenPerSecond
        +int Level
    }

    class MonsterInstance {
        +StateController StateController
        +string AiProfile
    }

    class Inventory {
        +int Capacity
        +int Count
        +Add(EntityId)
        +Remove(EntityId)
        +Contains(EntityId)
    }

    class Equipment {
        +Equip(EquipmentSlot, EntityId)
        +Unequip(EquipmentSlot)
        +IsEquipped(EntityId)
    }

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

    class ResourceChunkEntity {
        +double Purity
        +double Yield
        +double ChunkSurfaceHardness
    }

    class ItemInstance {
        +EntityId ItemId
        +EntityId RootPartId
        +string Name
        +ItemLifecycleState LifecycleState
    }

    note for ItemInstance "NOT in PhysicalBase hierarchy.\nNo Mass or Dimensions at item level."

    class ConnectionInstance {
        +EntityId ParentPartId
        +EntityId ChildPartId
        +AnchorKind AnchorKind
    }

    class DroppedItemEntity_WorldObjects {
        <<WorldObjects namespace>>
        +double OverallCondition
        +double SurfaceHardness
    }

    note for DroppedItemEntity_WorldObjects "Full IDamageable wrapper.\nIn Core/WorldObjects namespace."

    class DroppedItemEntity_Monsters {
        <<Monsters namespace>>
        +EntityId ItemId
        +string SourceSpeciesId
        +int DepthLevel
    }

    note for DroppedItemEntity_Monsters "Lightweight stub.\nIn Core/Monsters namespace.\nNAME COLLISION with WorldObjects version."

    class CorpseEntity {
        +string SpeciesId
        +double CorpseHealth
        +int StackHeight
        +List CarriedItemIds
        +List CarriedChunks
    }

    class DroppedLimb {
        <<GraphicsEngine>>
        +BodyPartType PartType
        +double Mass
        +float WorldX
        +float WorldY
        +int DepthLevel
        +int DungeonIndex
        +Texture2D Texture
        +Vector2 DrawSize
    }

    note for DroppedLimb "BOUNDARY VIOLATION: gameplay-significant\nworld object defined in GraphicsEngine.\nNo EntityId. Not persisted."

    class DroppedPart {
        <<GraphicsEngine>>
        +float WorldX
        +float WorldY
        +bool IsActive
    }

    note for DroppedPart "BOUNDARY VIOLATION: wraps ItemPartComponent\nbut defined in GraphicsEngine."

    class ItemPickupHandler {
        <<GraphicsEngine>>
        -List pickedUpLimbs
        +TryPickupDroppedLimb()
        +TryPickupFloorChunk()
        +TryPickupDroppedWeapon()
        +TryPickupDroppedPart()
    }

    note for ItemPickupHandler "BOUNDARY VIOLATION: body part inventory\nstored here in GraphicsEngine.\n4 divergent pickup code paths."

    class ItemStorageService {
        -Dictionary items
        +Store(EntityId, ItemInstance)
        +TryGet(EntityId, ItemInstance)
        +Remove(EntityId)
    }

    class CharacterService {
        +Character CurrentCharacter
        +PickupItem()
        +DropItem()
    }

    class IPhysical {
        <<interface>>
        +double Mass
        +double Volume
        +double Density
    }

    class IDamageable {
        <<interface>>
        +double SurfaceHardness
        +double CurrentHealth
        +ApplyDamage(DamagePacket)
    }

    %% --- Inheritance: Main hierarchy ---
    PhysicalBase <|-- GameEntity
    GameEntity <|-- WorldEntity
    WorldEntity <|-- CreatureEntity
    CreatureEntity <|-- Character
    Character <|-- MonsterInstance

    %% --- Inheritance: WorldEntity branches ---
    WorldEntity <|-- ResourceChunkEntity
    WorldEntity <|-- CorpseEntity
    WorldEntity <|-- DroppedItemEntity_WorldObjects

    %% --- Inheritance: ComponentObject branch ---
    PhysicalBase <|-- ComponentObject
    ComponentObject <|-- BodyPartComponent
    ComponentObject <|-- ItemPartComponent

    %% --- Interface implementations ---
    IDamageable <|.. ResourceChunkEntity
    IDamageable <|.. DroppedItemEntity_WorldObjects
    IPhysical <|.. ResourceChunkEntity

    %% --- Composition / ownership on CreatureEntity ---
    CreatureEntity *-- Inventory : owns
    CreatureEntity *-- Equipment : owns
    CreatureEntity o-- ResourceChunkEntity : stores in _resourceChunks
    CreatureEntity o-- BodyPartComponent : composed of

    %% --- ItemInstance structure ---
    ItemInstance *-- ItemPartComponent : Parts dict
    ItemInstance *-- ConnectionInstance : Connections list

    %% --- DroppedItemEntity relationships ---
    DroppedItemEntity_WorldObjects --> ItemInstance : wraps
    DroppedItemEntity_Monsters --> ItemInstance : references by ItemId

    %% --- GraphicsEngine boundary violations ---
    DroppedPart --> ItemPartComponent : wraps
    ItemPickupHandler o-- DroppedLimb : stores _pickedUpLimbs
    ItemPickupHandler --> DroppedPart : renders

    %% --- Services ---
    ItemStorageService o-- ItemInstance : stores
    CharacterService --> Character : manages
    CharacterService --> ItemStorageService : delegates to

    %% --- Inventory/Equipment reference style ---
    Inventory ..> ItemInstance : references by EntityId
    Equipment ..> ItemInstance : references by EntityId
```
