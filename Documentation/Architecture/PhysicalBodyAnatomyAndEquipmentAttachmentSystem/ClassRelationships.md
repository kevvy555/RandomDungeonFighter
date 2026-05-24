# Physical Body, Anatomy, and Equipment Attachment System - Class Relationships

```mermaid
classDiagram
    class CreatureEntity {
      +BodyParts
      +SetBodyParts(parts)
      +RecalculateBlood()
    }
    class BodyPartComponent {
      +PartType
      +JointType
      +SideIndex
      +ParentBodyPartId
      +ChildOrganIds
      +WornItems
      +HeldItemId
      +IsSevered
      +ActiveBleedRate
    }
    class BodyPartHierarchyRules {
      +GetParentType(partType)
      +GetChildTypes(partType)
    }
    class EquipService {
      +Equip(bodyPart,itemId,...)
      +Unequip(bodyPart,itemId)
      +ForceUnequip(bodyPart,itemId)
      +EquipRing(finger,...)
      +Hold(bodyPart,itemId,...)
      +Release(bodyPart)
      +EquipMultiPart(...)
    }
    class CreatureEquipmentService
    class IEquipStrategy
    class ArmourCoverageBuilder
    class WornItemEntry

    CreatureEntity --> BodyPartComponent : aggregates
    BodyPartHierarchyRules --> BodyPartComponent : topology rules
    BodyPartComponent --> WornItemEntry : contains layers
    EquipService --> BodyPartComponent : mutates
    CreatureEquipmentService --> EquipService : delegates
    CreatureEquipmentService --> IEquipStrategy : routes by item type
    IEquipStrategy --> ArmourCoverageBuilder : armor mapping
``