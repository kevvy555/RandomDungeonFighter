# Layer 1 — Interfaces

> Behavioural contracts. Everything else implements or extends these.
> `IHoldable` composes `IPhysical` + `IIdentifiable` — any object that can be carried must be both physical and identifiable.

```mermaid
classDiagram
    direction LR

    class IPhysical {
        <<interface>>
        +double Mass
        +double Volume
        +double Density
    }

    class IIdentifiable {
        <<interface>>
        +EntityId Id
        +string Name
        +bool IsActive
    }

    class IWorldPresence {
        <<interface>>
        +SpatialCoordinate Position
        +float Rotation
        +float Scale
        +bool IsVisible
    }

    class IComposite {
        <<interface>>
        +IReadOnlyList Components
    }

    class IDamageable {
        <<interface>>
        +double SurfaceHardness
        +double CurrentHealth
        +ApplyDamage(DamagePacket)
    }

    class IContainer {
        <<interface>>
        +double MaxVolume
        +double MaxWeight
        +double CurrentVolume
        +double CurrentWeight
        +TryAdd(EntityId) bool
        +Remove(EntityId) bool
        +IReadOnlyList Contents
    }

    class IHoldable {
        <<interface>>
        +EntityId ObjectId
        +string DisplayName
        +double Mass
        +double Width
        +double Height
        +double Depth
    }

    IPhysical <|-- IHoldable
    IIdentifiable <|-- IHoldable
```
