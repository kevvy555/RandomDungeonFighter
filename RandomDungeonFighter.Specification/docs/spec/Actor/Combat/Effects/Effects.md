# Effects

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The Effects system applies data-driven modifiers triggered by game events (e.g. on weapon impact).
`EffectsEngine` collects active `EffectDef` bindings from an item's currently-attached parts,
filters by trigger type, applies stacking rules, scales by approved input axes, and produces
damage/lifeforce/stamina deltas plus status effect applications. Evaluation is fully deterministic.

## Core Concepts

| Term | Definition |
|------|------------|
| **EffectDef** | Data definition: category, trigger, stacking rule, magnitude, scaling inputs, resource cost |
| **EffectsContext** | Runtime snapshot of all scaling inputs (EdgeMass, Leverage, StrikeIntensity, etc.) |
| **TriggerType** | When the effect fires (e.g. OnImpact) |
| **EffectCategory** | DamageModifier, Status, or Resource |
| **ScalingInput** | Approved axes: EdgeMass, Leverage, StrikeIntensity, AmplificationMagnitude, InstabilityLevel, HandlingRatio, ComplexityScore, MaterialQuality, AssemblyQuality |
| **StackingRule** | Per-effect rule controlling how multiple instances combine |
| **HardLimitsDef** | Provides MaxStacks, MaxTotalDamageMultiplierFromEffects, MaxOnHitLifeforceRestoreFraction |
| **StatusEffectInstance** | Applied status: StatusId, SourceItemId, TargetId, Stacks, RemainingSeconds |
| **StatusEffectMaintenance** | Prunes status effects whose source item is no longer active |

## Behaviour

### Effect Collection & Ordering
- Effects are sourced **only from currently-attached parts** (no persistence from detached parts).
- Binding collection iterates attached parts; evaluation ordered by `(PartId, EffectId)` — deterministic.
- Effects not matching `ctx.Trigger` are excluded before processing.

### DamageModifier Effects
- Flat damage added directly to `damageDelta`.
- Multiplier applied as `totalMultiplier * (1 + (mul - 1) * scalar)`, capped at `HardLimitsDef.MaxTotalDamageMultiplierFromEffects`.
- Elemental overlay emits a `EFFECT_ELEMENTAL_OVERLAY` game event (modelled as damage delta for now).

### Status Effects
- Duration taken from binding override or defaults to 3.0 s.
- Stacks clamped: `[1, HardLimitsDef.MaxStacksPerEffectType]`.
- Emits `STATUS_APPLIED` game event.

### Resource Effects
- `Magnitude.Flat * scalar` applied to `lifeforceDelta`.
- On-hit restore capped at `MaxOnHitLifeforceRestoreFraction * SourceCharacter.LifeforceMax`.
- `ResourceCost` on the effect def drains lifeforce and stamina additionally.
- Emits `RESOURCE_EFFECT` game event.

### Status Maintenance
- `StatusEffectMaintenance.PruneByActiveSources` removes any status effects whose source item is no longer in the active equipped set.

## Data Model

### EffectDef

| Field | Type | Purpose |
|-------|------|---------|
| Id | DefinitionId | Unique effect identifier |
| DisplayName | string | Human-readable label |
| Category | EffectCategory | DamageModifier / Status / Resource |
| Trigger | TriggerType | When the effect fires |
| StackingRule | StackingRule | How multiple instances stack |
| MaxStacks | int | Per-effect stack cap |
| Magnitude | EffectMagnitude | Flat, Multiplier, ArmorPenetration, Elemental |
| ScalingInputs | IReadOnlyList\<ScalingInput\> | Approved axes for scalar computation |
| ResourceCost | ResourceCost? | LifeforceCost + StaminaCost per trigger |
| InstabilityImpact | InstabilityImpact? | AddedPerTrigger + AddedPerSecondPassive |

### EffectsContext (built by EffectsContextBuilder)

| Input | Source |
|-------|--------|
| EdgeMass | DamagePotential × 0.35 (approximation) |
| Leverage | sqrt(RotationalInertia) / TotalMass |
| InstabilityLevel | item.MagicState.InstabilityRiskIndicator (placeholder) |
| HandlingRatio | Strength / HandlingDemand |
| MaterialQuality | max MQ across all parts |
| AssemblyQuality | max AQ across all parts |
| ComplexityScore | from IDerivedStatsService |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Effects only sourced from currently-attached parts — detached parts have no effect |
| 2 | Evaluation order is deterministic: sorted by (PartId, EffectId) |
| 3 | Total damage multiplier from effects is hard-capped by HardLimitsDef |
| 4 | On-hit lifeforce restore is capped at MaxOnHitLifeforceRestoreFraction × LifeforceMax |
| 5 | Status stacks clamped to [1, MaxStacksPerEffectType] |
| 6 | Status effects are pruned when their source item leaves the active equipped set |

## Open Questions

| # | Question |
|---|----------|
| 1 | EdgeMass and Leverage are marked as "approximations until explicit tagging exists" — when will this be formalised? |
| 2 | InstabilityLevel uses `InstabilityRiskIndicator` as a placeholder — is a direct level feed planned? |
| 3 | Elemental overlay is modelled as a damage delta with a game event only — full elemental damage pipeline pending? |

## Cross-References

- `EffectsEngine.cs` — core apply logic
- `EffectsContextBuilder.cs` — builds EffectsContext from derived stats
- `EffectDef.cs` — effect definition record
- `StatusEffectMaintenance.cs` — prune stale status effects
- docs/spec/Actor/Combat/CoreCombat/CoreCombat.md — effects triggered during swing pipeline
- docs/spec/Actor/Combat/Magic/CombatMagic.md — instability impacts from effects
- docs/spec/Magic/Lifeforce/Lifeforce.md — lifeforce resource consumed by Resource effects
