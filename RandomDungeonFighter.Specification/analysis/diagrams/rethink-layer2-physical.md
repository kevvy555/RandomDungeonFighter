# Layer 2 — Physical Foundation

> Atomic physical objects. All have a single material, dimensions, and derived mass.
> `ComponentObject` is the base for parts (body parts and item parts).
> `ResourceChunkEntity` is an atomic world material that also holds position and can be damaged.

```mermaid
classDiagram
    direction LR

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

    class IHoldable {
        <<interface>>
        +EntityId ObjectId
        +string DisplayName
        +double Mass
    }

    class IWorldPresence {
        <<interface>>
        +SpatialCoordinate Position
        +bool IsVisible
    }

    class PhysicalBase {
        <<abstract>>
        +double Width
        +double Height
        +double Depth
        +DefinitionId MaterialId
        +double Mass
        +double Volume
        +double Density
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
        +JointType JointType
        +List Tissues
        +WoundSeverity CurrentWound
        +double BleedRateMultiplier
        +bool CanRegenerate
    }

    class ItemPartComponent {
        +int MQ
        +int AQ
        +Transform2D Transform2D
    }

    class HeldBodyPart {
        +BodyPartType PartType
        +string SpeciesId
        +DefinitionId PrimaryMaterialId
        +double SurfaceHardness
    }

    note for HeldBodyPart "Created on pickup.\nPickup converts FloorObject\nto this full held type."

    class ResourceChunkEntity {
        +double Purity
        +double Yield
        +double SurfaceHardness
    }

    note for ResourceChunkEntity "Atomic material chunk.\nExists in world with position.\nCan be smashed (IDamageable).\nCan be carried (IHoldable)."

    IPhysical <|.. PhysicalBase

    PhysicalBase <|-- ComponentObject
    ComponentObject <|-- BodyPartComponent
    ComponentObject <|-- ItemPartComponent

    PhysicalBase <|-- HeldBodyPart
    IHoldable <|.. HeldBodyPart

    PhysicalBase <|-- ResourceChunkEntity
    IDamageable <|.. ResourceChunkEntity
    IHoldable <|.. ResourceChunkEntity
    IWorldPresence <|.. ResourceChunkEntity
```
