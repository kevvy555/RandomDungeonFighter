# World Collision and Interaction Rules System - Sequence Diagram

```mermaid
sequenceDiagram
    participant Player
    participant Service as CollisionService
    participant OBB as ObbCollision2D
    participant Torso as TorsoCollisionBounds
    participant Borders as BorderConstraints
    participant Result as PlayerCollisionResult

    Player->>Service: Attempt move
    Service->>OBB: Check entity collisions
    Service->>Torso: Check torso bounds
    Service->>Borders: Check border constraints
    OBB-->>Service: Overlap result
    Torso-->>Service: Extents
    Borders-->>Service: Edges
    Service->>Result: Compute collision result
    Result->>Player: Adjust position/speed
``