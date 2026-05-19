# World Entity and Placed Object Runtime System - Sequence Diagram

```mermaid
sequenceDiagram
    participant GameLogic
    participant WorldEntity
    participant DroppedItem as DroppedItemEntity
    participant Player
    participant PlacedObj as PlacedObject
    participant Detail as PlacedObjectDetail

    GameLogic->>WorldEntity: Spawn entity
    WorldEntity->>DroppedItem: Drop item
    Player->>PlacedObj: Interact
    PlacedObj->>Detail: Examine
    WorldEntity->>GameLogic: Update position
    DroppedItem->>GameLogic: Pickup/Destroy
    PlacedObj->>GameLogic: Update state
``