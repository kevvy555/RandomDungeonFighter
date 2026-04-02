# Magic System

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The Magic System defines how magical energy interacts with items and characters. The current
implementation is a **minimal baseline**: `MagicFlowSolver` handles lifeforce drain proportional
to reinforcement deficit, and `MagicDependencyService` tracks which item joints are sustained by
magic. Full topology (conductivity graph traversal, amplifier chaining) is explicitly deferred.
Material-level properties (conductivity, affinity) influence reinforcement cost.

## Core Concepts

| Term | Definition |
|------|------------|
| **MagicDependency** | A joint whose stress exceeds physical tolerance and is sustained by lifeforce |
| **ReinforcementDeficit** | Amount by which stress exceeds physical tolerance — drives lifeforce cost |
| **Conductivity** | Material property: higher = cheaper reinforcement (75% weight in efficiency formula) |
| **Affinity** | Material property: secondary cost reduction (25% weight in efficiency formula) |
| **Amplification** | Per-amplifier boost (`BaseAmplificationPerAmplifier = 0.1`); not yet wired to a source |
| **ConnectionKey** | Deterministic string key for a parent-child-anchorSlot connection — used for magic-dependency tracking |

## MagicFlowSolver (current implementation)

`MagicFlowSolver.ApplyReinforcement`:

- Minimal: amplification magnitude = `activeAmplifiers × 0.1` (amplifier source not yet wired).
- If `!IsMagicDependent` or `ReinforcementDeficit <= 0`: no-op.
- Lifeforce cost: `deficit × ReinforcementLifeforceCostPerStress`.
- Drains `min(cost, available)` from wielder.
- Emits `REINFORCEMENT_APPLIED` (full payment) or `REINFORCEMENT_FAILED` (insufficient lifeforce).
- Emits `LIFEFORCE_DEPLETED` if wielder reaches 0.

**Full topology deferred:** conductivity graph traversal, multi-hop flow routing.

## MagicDependencyService

Tracks which joints are magic-dependent per `ItemInstance`:

| Method | Behaviour |
|--------|-----------|
| `MarkMagicDependentJoint(item, joint, true/false)` | Adds/removes ConnectionKey from `MagicDependentJoints`; updates `IsMagicDependent` flag |
| `Cleanup(item)` | Removes any tracked keys that no longer correspond to existing connections |

## Conductivity & Affinity Model

Used in `MagicalReinforcementService` to compute reinforcement efficiency:

```
conductivity = avg(parent.MagicalConductivity, child.MagicalConductivity)
affinity     = avg(parent.MagicalAffinity, child.MagicalAffinity)
efficiency   = 1 + conductivity × 0.75 + affinity × 0.25
cost         = baseCost / efficiency
```

- Higher conductivity → lower lifeforce cost per unit of reinforcement.
- Affinity provides a smaller secondary reduction.
- Both properties come from `IMaterialAggregationService` applied to the joint's parent and child parts.

## ItemMagicState

| Field | Type | Purpose |
|-------|------|---------|
| IsMagicDependent | bool | True if any joint is currently magic-dependent |
| MagicDependentJoints | HashSet\<string\> | Set of ConnectionKey strings |
| InstabilityLevel | double | Accumulated instability (0..InstabilityMax) |
| PassiveDrainPerMinuteEstimate | double | Estimated drain rate for UI |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Magic reinforcement only activates when stress exceeds physical tolerance |
| 2 | Conductivity (75%) and affinity (25%) reduce reinforcement cost but cannot reduce it to zero |
| 3 | MagicDependencyService.Cleanup must be called before passive tick to remove stale keys |
| 4 | Full flow topology (conductivity graph, amplifier chaining) is explicitly deferred |
| 5 | BaseAmplificationPerAmplifier = 0.1 — amplifier count source not yet wired |

## Open Questions

| # | Question |
|---|----------|
| 1 | What provides the amplifier count to MagicFlowSolver? |
| 2 | What is the intended full flow topology — tree traversal, conductivity weighting per hop? |
| 3 | Are there magic categories/schools beyond reinforcement (e.g. elemental, illusion)? |
| 4 | Essence extraction/conversion to lifeforce — where is this implemented? |

## Cross-References

- `MagicFlowSolver.cs` — lifeforce drain during reinforcement
- `MagicDependencyService.cs` — joint dependency tracking
- `MagicalReinforcementService.cs` — per-joint reinforcement cost
- docs/spec/Magic/Lifeforce/Lifeforce.md — lifeforce resource
- docs/spec/Actor/Combat/Magic/CombatMagic.md — magic applied in combat (collapse, instability)
- docs/spec/Actor/Combat/WeaponMechanics/WeaponMechanics.md — stress system that triggers magic dependency
