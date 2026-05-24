# World Entity and Placed Object Runtime System - Data Flow Diagram

```mermaid
flowchart TD
    GameLogic["Game Logic"] -->|"Spawn Entity"| WorldEntity
    WorldEntity -->|"Drop Item"| DroppedItemEntity
    Player["Player Action"] -->|"Interact"| PlacedObject
    PlacedObject -->|"Examine"| PlacedObjectDetail
    WorldEntity -->|"Update Position"| GameLogic
    DroppedItemEntity -->|"Pickup/Destroy"| GameLogic
    PlacedObject -->|"Update State"| GameLogic
``