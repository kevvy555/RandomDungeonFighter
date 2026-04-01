# Weapon Mechanics

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

Weapon mechanics covers two coupled degradation systems: **Structural Stress** (impact stress accumulated
on joints, triggering immediate detachment when tolerance is exceeded) and **Durability Wear**
(gradual per-part condition degradation per swing, propagated via BFS vibration falloff through the
part graph). A **Detach Cascade** re-evaluates remaining joints after each initial detachment to
propagate chain failures.

## Core Concepts

| Term | Definition |
|------|------------|
| **ContactPart** | The part selected to receive primary impact (via ImpactResolver) |
| **ConnectionStress** | Accumulated stress on a joint (ConnectionKey → double in ItemStressState) |
| **JointTolerance** | Physical strength of a joint from child+parent material strengths |
| **MagicalReinforcement** | Increases effective tolerance above physical — see CombatMagic spec |
| **DurabilityWear** | Per-part 0–1 condition value; contact part takes full wear, connected parts reduced by VibrationFalloff^distance |
| **VibrationFalloff** | CombatTuning constant: wear multiplier per graph hop from contact part |
| **DetachCascade** | After initial detachment, re-checks all remaining joints; fails any that are now overstressed |
| **BFS downstream** | On detach: the detached root + all its children are removed from the item graph |

## Structural Stress (StructuralStressService)

`ApplyImpact` flow:

1. `ImpactResolver.SelectActiveContactPart` — picks the contact part (deterministic given `ContactSelectionRoll`).
2. Compute `appliedStress = DamagePotential × intensity × hardness × heavyMul` (heavy strike = ×1.35).
3. Find the **incoming Major connection** to the contact part (ordered deterministically if multiple).
4. Accumulate `stressState.ConnectionStress[key] += appliedStress`.
5. Compute `physicalTolerance` from child+parent material strengths.
6. Call `MagicalReinforcementService.ReinforceJointIfNeeded` — may raise effective tolerance.
7. Mark joint as magic-dependent via `MagicDependencyService` if reinforcement was required and applied.
8. If `stressTotalOnJoint > effectiveTolerance`: joint fails → `DetachmentService.DetachParts` called.
9. After initial detach: `DetachCascadeService.Resolve` checks remaining joints.

If the contact part has no incoming Major joint (i.e. it is the root), stress is noted but no joint fails.

## Durability Wear (DurabilityService)

`ApplyWear` flow:

1. Compute wear for contact part: `BaseWearPerSwing × impactSeverity × targetHardness / (materialDurability × mqMultiplier)`.
2. Instability amplification: `instabilityMul = 1 + (InstabilityLevel / InstabilityMax) × InstabilityWearAmplification`.
3. Apply amplified wear to contact part.
4. BFS from contact part through item connections: secondary parts at distance `d` take `contactWear × VibrationFalloff^d` wear (skipped if < 1e-8).
5. If root part durability reaches 0 and item is Finalized: `LifecycleState = Broken`, emits `ITEM_BROKEN`.

**MQ multiplier:** `mqMultiplier = 1 + (MQ/MQMax) × MaxDurabilityMultiplierFromMQ` — higher MQ reduces wear.

## Detach Cascade (DetachCascadeService)

After any detachment:

1. Iterate all remaining Major connections; recompute tolerance for each.
2. Any joint where `accumulatedStress > newTolerance` → add child to fail list.
3. Call `DetachmentService.DetachParts` for all newly-failed joints.
4. Repeat up to `HardLimitsDef.MaxDetachCascadeIterations`.
5. Emits `CASCADE_ITERATION` and `CASCADE_COMPLETE` events.
6. Cleans up stress entries for connections that no longer exist.

## Detachment (DetachmentService)

`DetachParts`:
- For each detach root: BFS collects that root + all downstream children.
- Removes all collected parts from `item.Parts`.
- Removes all connections involving any collected part.
- Emits `PART_DETACHED` per removed part.

## Data Model

| Field | Location | Purpose |
|-------|----------|---------|
| ConnectionStress | `ItemStressState.ConnectionStress` | Dict: ConnectionKey → accumulated stress |
| Durability.Current01 | `PartInstance.Durability` | 0–1 condition per part |
| InstabilityLevel | `ItemMagicState.InstabilityLevel` | Amplifies wear |
| LifecycleState | `ItemInstance.LifecycleState` | Finalized → Broken when root durability = 0 |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Only incoming Major connections to the contact part can fail from a single impact |
| 2 | Stress accumulates across swings — a joint can fail from cumulative hits |
| 3 | Heavy strikes apply 1.35× stress multiplier |
| 4 | If contact part has no incoming Major joint, no joint fails (root is always attached) |
| 5 | Cascade is bounded by MaxDetachCascadeIterations to prevent infinite loops |
| 6 | Vibration wear propagates via BFS; ignored if < 1e-8 per part |
| 7 | Root part durability = 0 marks the item Broken (not just the part) |
| 8 | MQ reduces wear; InstabilityLevel amplifies it |

## Open Questions

| # | Question |
|---|----------|
| 1 | `ImpactResolver.SelectActiveContactPart` — what determines which part is selected (roll range, weighting)? |
| 2 | Physical joint tolerance computation — what is the exact formula from material strengths? |
| 3 | `BaseWearPerSwing` value not visible in this file — where is it set in CombatTuning? |

## Cross-References

- `StructuralStressService.cs` — stress accumulation and joint failure
- `DurabilityService.cs` — per-part wear
- `DetachmentService.cs` — BFS detach and part removal
- `DetachCascadeService.cs` — cascade re-evaluation
- docs/spec/Actor/Combat/CoreCombat/CoreCombat.md — stress/wear called in swing pipeline
- docs/spec/Actor/Combat/Magic/CombatMagic.md — magical reinforcement and instability amplification
