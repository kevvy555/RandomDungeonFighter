# Combat Magic

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

Combat magic covers four intersecting systems that interact during and after weapon swings:
**Magical Reinforcement** (magic holds joints together when stress exceeds physical tolerance),
**Instability** (magic weapons accumulate instability per use, risking collapse),
**Magic Collapse** (lifeforce-depletion or instability threshold triggers item disassembly),
and **Magic Flow** (lifeforce drain proportional to reinforcement deficit during swings).

## Core Concepts

| Term | Definition |
|------|------------|
| **MagicDependentJoint** | A connection whose stress exceeds physical tolerance and is held by magic |
| **InstabilityLevel** | Accumulated instability on `ItemMagicState`; triggers events at critical and collapse thresholds |
| **MagicalReinforcement** | Increases joint effective tolerance above physical; costs lifeforce |
| **Conductivity** | Material property: higher conductivity reduces reinforcement lifeforce cost |
| **Affinity** | Material property: secondary cost reduction (25% weight vs conductivity 75%) |
| **PassiveDrain** | Per-tick lifeforce drain for each magic-dependent joint while item is active |
| **MagicFlowSolver** | Computes amplification magnitude and drains lifeforce proportional to reinforcement deficit |
| **Collapse** | When lifeforce is depleted or instability reaches collapse threshold: magic-dependent joints detach deterministically |

## Magical Reinforcement

Implemented in `MagicalReinforcementService.ReinforceJointIfNeeded`:

- Called during `StructuralStressService.ApplyImpact` after stress is accumulated on a joint.
- If `stressTotalOnJoint <= physicalTolerance`: no reinforcement needed, no lifeforce cost.
- If stress exceeds physical tolerance, reinforcement attempts to raise `effectiveTolerance` up to `stress` (capped at `physicalTolerance × MaxReinforcementMultiplierPerJoint`).
- **Cost formula:** `baseCost = provided × ReinforcementLifeforceCostPerStress`, then divided by efficiency: `efficiency = 1 + conductivity × 0.75 + affinity × 0.25`.
- If wielder lifeforce is 0: reinforcement fails, physical tolerance is used.
- No partial reinforcement — either fully applied or not at all.
- On success: joint is marked magic-dependent via `MagicDependencyService.MarkMagicDependentJoint`.

## Instability

Implemented in `InstabilityEngine.Apply`:

- `AddedInstability` is accumulated on `item.MagicState.InstabilityLevel` (clamped to `HardLimitsDef.InstabilityMax`).
- **Critical threshold event** emitted when level crosses `InstabilityCriticalThreshold`.
- **Collapse triggered** when level reaches `InstabilityCollapseThreshold` — `CollapseTriggered = true` returned to caller.
- Instability also amplifies durability wear: `instabilityMul = 1 + (InstabilityLevel / InstabilityMax) × InstabilityWearAmplification`.

## Magic Collapse (Lifeforce Depletion)

Implemented in `MagicCollapseService.TickPassiveMagic`:

- **Passive drain per tick:** based on number of magic-dependent joints. Each joint adds 10% of `MaxPassiveDrainFractionPerMinute × LifeforceMax` (capped at full base rate). Resting reduces drain by 25%.
- When lifeforce is drained to zero:
  1. `MAGIC_LIFEFORCE_DEPLETED` event emitted.
  2. All magic-dependent joints are identified (ordered deterministically).
  3. Each joint's child is detached via `IItemAssemblyService.Detach` (bounded by `MaxDetachCascadeIterations`).
  4. `MagicDependentJoints` cleared; `IsMagicDependent` set to false.
  5. `MAGIC_DEPENDENT_COLLAPSE` event emitted.

## Magic Flow Solver

`MagicFlowSolver.ApplyReinforcement` (minimal implementation):

- Only active if `item.MagicState.IsMagicDependent` and `ReinforcementDeficit > 0`.
- Lifeforce cost: `deficit × ReinforcementLifeforceCostPerStress`.
- Drains actual lifeforce from wielder (`min(cost, available)`).
- If full cost cannot be paid: `REINFORCEMENT_FAILED` event; otherwise `REINFORCEMENT_APPLIED`.
- Full magic-flow topology (conductivity graph traversal) is deferred.
- `BaseAmplificationPerAmplifier = 0.1` per active amplifier (amplification count not yet wired).

## Data Model

### ItemMagicState

| Field | Purpose |
|-------|---------|
| IsMagicDependent | True if any joint is currently magic-dependent |
| MagicDependentJoints | Set of ConnectionKey strings for dependent joints |
| InstabilityLevel | Current instability accumulation (0..InstabilityMax) |
| PassiveDrainPerMinuteEstimate | Computed each tick for UI display |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Reinforcement never reduces stress — only raises effective tolerance |
| 2 | Reinforcement is binary: fully applied or not at all (no partial) |
| 3 | Lifeforce = 0 causes immediate collapse with no grace period |
| 4 | Collapse detaches child parts in deterministic order, bounded by MaxDetachCascadeIterations |
| 5 | Conductivity reduces reinforcement cost (75% weight); affinity is secondary (25% weight) |
| 6 | Instability amplifies durability wear on each swing |
| 7 | MagicDependencyService.Cleanup removes stale joint keys on every passive tick |

## Open Questions

| # | Question |
|---|----------|
| 1 | MagicFlowSolver amplification count is not wired — where does amplifier count come from? |
| 2 | InstabilityLevel uses `InstabilityRiskIndicator` as proxy in EffectsContextBuilder — direct feed planned? |
| 3 | Full magic-flow topology (conductivity graph traversal) is deferred — what is the target design? |

## Cross-References

- `MagicCollapseService.cs` — passive drain and collapse
- `MagicalReinforcementService.cs` — joint reinforcement
- `InstabilityEngine.cs` — instability accumulation
- `MagicFlowSolver.cs` — lifeforce drain during reinforcement
- `MagicDependencyService.cs` — joint dependency tracking
- `StructuralStressService.cs` — calls reinforcement during impact
- docs/spec/Actor/Combat/CoreCombat/CoreCombat.md — magic called in swing pipeline
- docs/spec/Magic/Lifeforce/Lifeforce.md — lifeforce resource drained by magic
- docs/spec/Actor/Combat/WeaponMechanics/WeaponMechanics.md — instability amplifies durability wear
