# World Entity and Placed Object Runtime System - Class Relationships

```mermaid
classDiagram
    class GameEntity {
        +EntityId Id
        +string Name
        +string ObjectType
        +float Health
        +float MaxHealth
        +float Durability
        +float MaxDurability
        +bool IsDestructible
        +bool IsActive
    }
    class WorldEntity {
        +SpatialCoordinate Position
        +float X
        +float Y
        +float Z
        +float Rotation
        +float Scale
        +float Width
        +float Height
    }
    class DroppedItemEntity {
        +ItemInstance? Item
        +EntityId ItemId
        +string SourceSpeciesId
        +int DepthLevel
        +double? GameSecondsDropped
        +double OverallCondition
    }
    class PlacedObject {
        +Guid ObjectId
        +PlacedObjectCategory Category
        +PlacedLocationContext Location
        +LocalPosition Position
        +int DepthLevel
        +int DungeonIndex
        +float Mass
        +float VisualScale
        +string DisplayName
    }
    class PlacedObjectDetail {
        +string FullName
        +double Weight
        +string MaterialName
        +bool IsScrap
        +LifecycleState PhysicalLifecycleState
    }
    GameEntity <|-- WorldEntity
    WorldEntity <|-- DroppedItemEntity
    PlacedObjectDetail o-- PlacedObject : details
``