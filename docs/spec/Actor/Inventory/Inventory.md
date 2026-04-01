# Inventory

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

Two aggregates manage carried and equipped items: `Inventory` (ordered list of item IDs with capacity
limits and duplicate prevention) and `Equipment` (slot-keyed dictionary of equipped item IDs). Both
live on `Character` and are mutated through command handlers. Mass/encumbrance is resolved externally
— neither aggregate reads item definitions.

## Core Concepts

| Term | Definition |
|------|------------|
| **Inventory** | Ordered list of EntityId with capacity limit and duplicate guard |
| **Equipment** | Dictionary of EquipmentSlot → EntityId; one item per slot |
| **EquipmentSlot** | MainHand, OffHand, Head, Chest, Legs, Feet |
| **InventoryCommandHandler** | Handles Add, Remove, Store commands against a resolved Character |
| **EquipmentCommandHandler** | Handles Equip, Unequip commands against a resolved Character |
| **StoreItem** | Stores ItemInstance in ItemStorageService AND adds its ID to Inventory |
| **Encumbrance** | CurrentCarryMass vs MaxCarryMass — resolved externally, not by Inventory aggregate |

## Inventory Aggregate

`Inventory` class (in `Models/Inventory.cs`):

| Operation | Behaviour |
|-----------|-----------|
| `Add(itemId)` | Returns AlreadyExists if duplicate; CapacityExceeded if at limit; otherwise Success |
| `Remove(itemId)` | Returns NotFound if not present; otherwise removes and returns Success |
| `Contains(itemId)` | O(n) linear scan |
| `Capacity` | Defaults to `int.MaxValue` (effectively unlimited unless set) |
| `ItemIds` | Read-only ordered list; insertion order preserved |

## Equipment Aggregate

`Equipment` class (in `Models/Equipment.cs`):

| Operation | Behaviour |
|-----------|-----------|
| `Equip(slot, itemId)` | Returns SlotOccupied (with previous item ID) if slot taken; otherwise Success |
| `Unequip(slot)` | Returns SlotEmpty if nothing equipped; otherwise removes and returns (Success, previousItemId) |
| `GetSlot(slot)` | Returns EntityId? — null if empty |
| `GetAllEquippedIds()` | Returns list of all currently equipped EntityIds |
| `IsSlotOccupied(slot)` | Bool check |

Note: `Equip` does **not** auto-unequip the previous item — caller receives `SlotOccupied` and must unequip first.

## Command Handlers

### InventoryCommandHandler

| Command | Behaviour |
|---------|-----------|
| `HandleAdd` | Resolves character → calls `Inventory.Add` |
| `HandleRemove` | Resolves character → calls `Inventory.Remove` |
| `HandleStore` | Calls `ItemStorageService.StoreItem`, sets `item.OwnerCharacterId`, calls `Inventory.Add` |

### EquipmentCommandHandler

| Command | Behaviour |
|---------|-----------|
| `HandleEquip` | Resolves character → calls `Equipment.Equip`; returns previous item ID on success |
| `HandleUnequip` | Resolves character → calls `Equipment.Unequip`; returns unequipped item ID |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Inventory prevents duplicate item IDs — same item cannot be added twice |
| 2 | Inventory capacity defaults to unlimited; must be set explicitly to enforce a limit |
| 3 | Equipment slot is exclusive — `Equip` fails if slot is already occupied |
| 4 | Mass/encumbrance calculation is the caller's responsibility, not the aggregate's |
| 5 | `StoreItem` stores in ItemStorageService AND adds to inventory — both must succeed for a clean state |
| 6 | Character resolution is via injected `Func<EntityId, Character?>` — null return causes failure result |

## Open Questions

| # | Question |
|---|----------|
| 1 | No MaterialBag / raw resource storage observed in these files — is it on a separate aggregate or model? |
| 2 | No swap-equip shortcut exists — is auto-unequip-then-equip planned as a higher-level command? |
| 3 | Inventory ordering is insertion-order — is a sort or drag-reorder feature planned? |

## Cross-References

- `Models/Inventory.cs` — Inventory aggregate
- `Models/Equipment.cs` — Equipment aggregate
- `Commands/Handlers/InventoryCommandHandler.cs` — inventory command handling
- `Commands/Handlers/EquipmentCommandHandler.cs` — equipment command handling
- docs/spec/Actor/Character/Character.md — Character owns both aggregates
- docs/spec/Actor/Agent/AgentTypes/AgentTypes.md — MonsterWeaponGenerator equips into MainHand at spawn
