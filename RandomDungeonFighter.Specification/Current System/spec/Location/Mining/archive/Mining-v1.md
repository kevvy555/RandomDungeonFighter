# Mining

**Status:** Draft
**Last Updated:** —

## Overview
Voxel mining system. Players break voxels to extract raw materials with deterministic purity and yield based on spatial position.

## Core Concepts
- **Ore Resistance:** Computed from material density, structural strength, durability (scaled by `OreResistanceScale`)
- **Mining Yield:** Raw `MaterialInstance` created from mined voxels
- **Purity:** Deterministic per-deposit (8×8×8 voxel regions share values)
- **Yield Factor:** Per-material yield range (min/max on 0–1 scale)
- **Material Resolver:** Maps voxel positions to material IDs

## Behaviour
_To be populated via code analysis of `MiningYieldService.cs`, `CombatDamageService.ComputeOreResistance()`, `MaterialResolver.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Material Properties](../../WorldObject/Material/MaterialProperties/MaterialProperties.md) — mined materials
- [World](../World/World.md) — voxel state being mined
- [Processing](../../Process/Processing/Processing.md) — processing mined materials
- [Core Combat](../../Actor/Combat/CoreCombat/CoreCombat.md) — mining uses the combat swing system
