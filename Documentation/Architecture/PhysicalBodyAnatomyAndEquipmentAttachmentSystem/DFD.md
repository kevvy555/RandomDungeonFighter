# Physical Body, Anatomy, and Equipment Attachment System - Data Flow Diagram

```mermaid
flowchart TD
    SpeciesDef[Species Definition] --> CreatureEntity
    CreatureEntity -->|owns| BodyPartComponent
    BodyPartHierarchyRules -->|parent/child constraints| BodyPartComponent
    EquipRequest[Equip/Hold Action] --> CreatureEquipmentService
    CreatureEquipmentService --> IEquipStrategy
    IEquipStrategy --> EquipService
    EquipService -->|validate slots/layers| BodyPartComponent
    EquipService -->|write worn entries| WornItems[WornItemEntry List]
    EquipService -->|set held item| HeldItem[HeldItemId]
    Combat[Damage/Severance] --> BodyPartComponent
    BodyPartComponent -->|bleed output| BloodModel[BloodState and Bleed Services]
``