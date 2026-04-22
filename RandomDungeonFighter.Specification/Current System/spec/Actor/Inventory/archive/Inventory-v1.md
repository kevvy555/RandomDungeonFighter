# Inventory

**Status:** Draft
**Last Updated:** —

## Overview
Inventory and equipment system. Any actor can carry items and equip gear into slots.

## Core Concepts
- **Inventory:** Ordered list of item IDs with capacity limits and duplicate prevention
- **Equipment Slots:** MainHand, OffHand, Head, Chest, Legs, Feet
- **Encumbrance:** CurrentCarryMass vs MaxCarryMass (resolved externally, not by inventory aggregate)
- **Material Bag:** Separate storage for raw mined resources before processing

## Behaviour
_To be populated via code analysis of `Inventory.cs`, `Equipment.cs`, `InventoryCommands.cs`, `InventoryCommandHandler.cs`, `EquipmentCommands.cs`, `EquipmentCommandHandler.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Character](../Character/Character.md) — character stats (encumbrance, carry mass)
- [Item Structure](../../WorldObject/Item/ItemStructure/ItemStructure.md) — items in inventory
- [Dropped Items](../../WorldObject/Item/DroppedItems/DroppedItems.md) — items dropped from inventory
