# Weapon Mechanics

**Status:** Draft
**Last Updated:** —

## Overview
Weapon degradation and destruction systems. Weapons accumulate stress and lose durability through use, eventually detaching parts in a cascade.

## Core Concepts
- **Structural Stress:** Accumulated from target hardness
- **Durability:** Per-part wear from combat swings
- **Detachment:** Parts break off when durability reaches zero
- **Cascade:** Detachment can trigger chain reactions through the item graph

## Behaviour
_To be populated via code analysis of `StructuralStressService.cs`, `DurabilityService.cs`, `DetachmentService.cs`, `DetachCascadeService.cs`, `ImpactResolver.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Core Combat](../CoreCombat/CoreCombat.md) — swing pipeline that triggers wear
- [Item Structure](../../../WorldObject/Item/ItemStructure/ItemStructure.md) — part graph that determines cascade
