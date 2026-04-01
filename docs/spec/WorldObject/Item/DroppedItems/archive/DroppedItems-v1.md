# Dropped Items

**Status:** Draft
**Last Updated:** —

## Overview
Items that exist as entities in the world. They can be picked up by actors or attacked and destroyed.

## Core Concepts
- **DroppedItemEntity:** Extends `WorldObjectBase`, implements `IDamageable`
- **Overall Condition:** Cached from part durability (0..1)
- **Destruction:** Full per-part durability semantics when attacked

## Behaviour
_To be populated via code analysis of `DroppedItemEntity.cs`, weapon drop/pickup logic in `DungeonGameScene.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Item Structure](../ItemStructure/ItemStructure.md) — the item's internal structure
- [Inventory](../../Actor/Inventory/Inventory.md) — picking up items into inventory
- [Core Combat](../../Actor/Combat/CoreCombat/CoreCombat.md) — attacking dropped items
