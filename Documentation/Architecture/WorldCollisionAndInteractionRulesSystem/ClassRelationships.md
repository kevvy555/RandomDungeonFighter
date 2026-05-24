# World Collision and Interaction Rules System - Class Relationships

```mermaid
classDiagram
    class CollisionService {
        +PlayerCollisionResult ResolvePlayerVsEntity(...)
        +float GetCorpseTorsoAngle(...)
        +bool IsSameInstancedDungeon(...)
    }
    class PlayerCollisionResult {
        +float X
        +float Y
        +float SpeedMultiplier
        +float ScaleMultiplier
        +bool Blocked
    }
    class ObbCollision2D {
        +void GetBasis(...)
        +float ProjectRadius(...)
        +bool Intersects(...)
    }
    class TorsoCollisionBounds {
        +(float, float) GetHalfExtentsOrFallback(WorldEntity)
        +void ApplyToEntityFromBodyParts(WorldEntity, IReadOnlyList<BodyPartComponent>, float, float)
    }
    class BorderConstraints {
        +Dictionary<BorderDirection, BorderEdge> Edges
    }
    class BorderEdge {
        +float[] Values
    }
    enum BorderDirection {
        PositiveX
        NegativeX
        PositiveY
        NegativeY
        PositiveZ
        NegativeZ
    }
    CollisionService o-- PlayerCollisionResult : returns
    CollisionService o-- ObbCollision2D : uses
    CollisionService o-- TorsoCollisionBounds : uses
    TorsoCollisionBounds o-- WorldEntity : inspects
    BorderConstraints o-- BorderEdge : contains
    BorderConstraints o-- BorderDirection : keyed by
``