# Dropped Items

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

`DroppedItemEntity` is a world object that wraps an `ItemInstance` and exposes it as a damageable
entity in the dungeon. It inherits from `WorldObjectBase` and implements `IDamageable`. Damage
can be applied directly (overall condition reduction) or via `IDurabilityService.ApplyWear` on
the underlying item, followed by `RefreshCondition()` to sync. When condition reaches 0, the item
is marked Broken and deactivated.

## Core Concepts

| Term | Definition |
|------|------------|
| **DroppedItemEntity** | World object wrapping an ItemInstance; targetable until Broken |
| **OverallCondition** | Cached 0–1 average condition across parts; syncs with Health float |
| **IsTargetable** | True if IsActive and LifecycleState != Broken |
| **DamageableKind** | DroppedItem — distinct from Character, Monster, or Ore |
| **SurfaceHardness** | Fixed at 30.0 (used by attacker's weapon wear calculation) |
| **RefreshCondition** | Recomputes OverallCondition from DurabilityService after external wear |
| **ApplyDamage** | Simplified direct condition reduction (for non-weapon environmental damage) |

## Behaviour

### Construction
- Takes an `ItemInstance`, float x/y position.
- Sets `ObjectType = "DroppedItem"`, `IsDestructible = true`.
- Initialises `OverallCondition = DurabilityService.ComputeOverallCondition(item)`.
- `MaxHealth = 1.0f`, `Health = (float)OverallCondition`.

### ApplyDamage (simplified path)
- For non-weapon damage (e.g. environment, AoE).
- `dealt = min(OverallCondition, amount)`; OverallCondition decremented.
- If OverallCondition <= 0: `LifecycleState = Broken`, `IsActive = false`.

### RefreshCondition (weapon/durability path)
- Called after `IDurabilityService.ApplyWear` has been applied externally.
- Recomputes from `DurabilityService.ComputeOverallCondition(Item)`.
- Deactivates if 0 or item is already Broken.

## Data Model

| Field | Type | Purpose |
|-------|------|---------|
| Item | ItemInstance | The wrapped item (parts, connections, magic state, lifecycle) |
| OverallCondition | double | Cached 0–1 condition; synced to Health |
| SurfaceHardness | double | 30.0 — used for weapon wear calculations on this target |
| IsTargetable | bool | Active AND not Broken |
| DamageableId | EntityId | Same as WorldObjectBase.Id |
| DamageableKind | DamageableKind | DroppedItem |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | SurfaceHardness is fixed at 30.0 — not derived from part materials |
| 2 | Full per-part wear via IDurabilityService is the preferred damage path; ApplyDamage is a simplified fallback |
| 3 | RefreshCondition must be called after external durability modifications to keep Health in sync |
| 4 | Item becomes untargetable (IsTargetable = false) as soon as LifecycleState = Broken |
| 5 | OverallCondition is initialised from DurabilityService at construction — starts at actual part condition |

## Open Questions

| # | Question |
|---|----------|
| 1 | What system picks up DroppedItemEntity into a character's inventory — is there a pickup radius check? |
| 2 | SurfaceHardness = 30.0 is a hardcoded constant — should it derive from root part material? |

## Cross-References

- `DroppedItemEntity.cs` — entity implementation
- `DurabilityService.cs` — ComputeOverallCondition, ApplyWear
- docs/spec/WorldObject/Item/ItemStructure/ItemStructure.md — the wrapped ItemInstance
- docs/spec/Actor/Inventory/Inventory.md — picking up into inventory
- docs/spec/Actor/Combat/CoreCombat/CoreCombat.md — attacking dropped items (IDamageable)
