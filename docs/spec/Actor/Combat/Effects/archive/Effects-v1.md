# Effects

**Status:** Draft
**Last Updated:** —

## Overview
Status effect system. Effects are sourced from attached parts, triggered by game events, and applied with deterministic stacking rules.

## Core Concepts
- **Triggers:** OnImpact, passive tick, etc.
- **Stacking:** Per-effect stacking rules with hard caps from `HardLimitsDef`
- **Scaling:** Approved axes from `EffectDef.ScalingInputs`
- **Deterministic:** Evaluation order is deterministic by (PartId, EffectId)

## Behaviour
_To be populated via code analysis of `EffectsEngine.cs`, `EffectsContextBuilder.cs`, `StatusEffectMaintenance.cs`, `EffectDef.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Core Combat](../CoreCombat/CoreCombat.md) — effects triggered during combat
- [Combat Magic](../Magic/CombatMagic.md) — magic-specific effects
- [Item Structure](../../../WorldObject/Item/ItemStructure/ItemStructure.md) — effects sourced from parts
