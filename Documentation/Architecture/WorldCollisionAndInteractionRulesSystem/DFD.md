# World Collision and Interaction Rules System - Data Flow Diagram

```mermaid
flowchart TD
    Player["Player Movement"] -->|"Attempt Move"| CollisionService
    CollisionService -->|"Check Entity Collisions"| ObbCollision2D
    CollisionService -->|"Check Torso Bounds"| TorsoCollisionBounds
    CollisionService -->|"Check Border Constraints"| BorderConstraints
    ObbCollision2D -->|"Detect Overlap"| CollisionService
    TorsoCollisionBounds -->|"Provide Extents"| CollisionService
    BorderConstraints -->|"Provide Edges"| CollisionService
    CollisionService -->|"Result"| PlayerCollisionResult
    PlayerCollisionResult -->|"Adjust Position/Speed"| Player
``