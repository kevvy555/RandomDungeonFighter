# Physical Body, Anatomy, and Equipment Attachment System - Sequence Diagram

```mermaid
sequenceDiagram
    participant Runtime
    participant Creature as CreatureEntity
    participant EquipRouter as CreatureEquipmentService
    participant Strategy as IEquipStrategy
    participant Equip as EquipService
    participant Part as BodyPartComponent

    Runtime->>Creature: Generate/set body parts
    Runtime->>EquipRouter: Equip generated item
    EquipRouter->>Strategy: Select handler(item type)
    Strategy->>Equip: Equip(...)
    Equip->>Part: Validate capabilities and layers
    Equip->>Part: Add WornItemEntry or HeldItemId
    Runtime->>Part: Apply combat damage
    Part-->>Runtime: Bleed and severance state
``