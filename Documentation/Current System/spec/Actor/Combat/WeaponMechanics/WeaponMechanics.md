# Weapon Mechanics

**Status:** Current  
**Last Updated:** 2025-07-22

## Overview

Weapon mechanics covers four systems:

1. **Contact-Part Selection** — weighted selection of the striking part per attack using `ContactWeight`.
2. **Part-Based Weapon Properties** — each part carries `CombatDamageType` and `ContactWeight`; per-part `DamagePotential` and `WeaponReachTiles` are derived at runtime.
3. **Structural Stress** — impact stress accumulated on joints, triggering immediate detachment when tolerance is exceeded.
4. **Durability Wear** — gradual per-part condition degradation per swing/attack, propagated via BFS vibration falloff through the part graph.

A **Detach Cascade** re-evaluates remaining joints after each initial detachment to propagate chain failures.

## Core Concepts

| Term | Definition |
|------|------------|
| **ContactPart** | The part selected to receive primary impact via `CombatContactPartSelector` (weighted by `ContactWeight`) |
| **ContactWeight** | Fixed per-`PartDef` value (0.0-1.0). Finishing parts: 0.8-1.0. Structural parts: 0.2-0.3. Normalised at runtime. |
| **CombatDamageType** | Per-part damage type: Slashing, Piercing, or Blunt. Determines pipeline behaviour (penetration, wound type, tissue depth). |
| **DamagePotentialByPart** | Precomputed per-part damage potential stored in `ItemDerivedStats`. Formula: `partMass x max(0.25, partLeverage) x (1 + aqEdgePrecisionBonus)` |
| **WeaponReachTiles** | Total weapon length converted to tile units (1 tile = 50px). Determines creature attack range. |
| **ConnectionStress** | Accumulated stress on a joint (ConnectionKey to double in ItemStressState) |
| **JointTolerance** | Physical strength of a joint from child+parent material strengths |
| **MagicalReinforcement** | Increases effective tolerance above physical — see CombatMagic spec |
| **DurabilityWear** | Per-part 0-1 condition value; contact part takes full wear, connected parts reduced by VibrationFalloff^distance |
| **VibrationFalloff** | CombatTuning constant: wear multiplier per graph hop from contact part (default 0.3) |
| **DetachCascade** | After initial detachment, re-checks all remaining joints; fails any that are now overstressed |
| **BFS downstream** | On detach: the detached root + all its children are removed from the item graph |

## Contact-Part Selection (CombatContactPartSelector)

`CombatContactPartSelector` provides unified weighted contact-part selection for both creature combat and mining/stress systems. It implements `IImpactResolver`.

**Algorithm:**
1. Gather all parts currently in the weapon (parts that have detached are gone).
2. Exclude `PartCategory.Augment` parts — augments never participate in contact selection.
3. Look up each part's `PartDef.ContactWeight`.
4. Sum all weights; map the external roll into `[0, totalWeight)`.
5. Walk parts accumulating weight until the mapped value is covered — that part strikes.
6. The selected part's `CombatDamageType` determines the attack's weapon type.
7. The selected part's material `StructuralStrength` becomes `WeaponSurfaceHardness`.
8. The selected part's precomputed `DamagePotential` from `ItemDerivedStats.DamagePotentialByPart` becomes the attack's base damage.

**Dynamic degradation:** If a finishing part breaks off and detaches, only remaining parts are candidates. Weights re-normalise automatically. A pole-only weapon (no finishing part) has the pole at 100% — damage type shifts to Blunt, damage potential drops significantly. The weapon becomes a poor stick.

**Default ContactWeight ranges:**

| Part Category | ContactWeight | Examples |
|--------------|---------------|----------|
| Finishing (blade, point, head) | 0.8 - 1.0 | short_blade (0.9), spear_point (0.9), axe_head (1.0), hammer_head (1.0), mace_head (0.95) |
| Structural (handle, pole) | 0.2 - 0.3 | handle_short (0.2), handle_long_pole (0.3) |

## Part-Based Weapon Properties

### CombatDamageType by Part

| Part Definition | CombatDamageType | ContactWeight |
|----------------|------------------|---------------|
| `finish_spear_point` | Piercing | 0.9 |
| `finish_short_blade` | Slashing | 0.9 |
| `finish_long_blade` | Slashing | 0.9 |
| `finish_axe_head` | Slashing | 1.0 |
| `finish_hammer_head` | Blunt | 1.0 |
| `finish_mace_head` | Blunt | 0.95 |
| `struct_handle_short` | Blunt | 0.2 |
| `struct_handle_long_pole` | Blunt | 0.3 |

### Per-Part Damage Potential

Computed by `DerivedStatsService` and stored in `ItemDerivedStats.DamagePotentialByPart`:

```
partLeverage    = distance from part centre to weapon centre-of-mass / 100.0
partDamage      = partMass x max(0.25, partLeverage) x (1 + aqEdgePrecisionBonus)
```

The whole-weapon `DamagePotential` is retained as the maximum of all per-part potentials (for display/tooltip).

### Weapon Reach

Computed by `DerivedStatsService` from weapon geometry:

```
weaponReach = sum of part heights along the structural chain / 50.0
```

Conversion: 1 tile = 50px. A Long Pole (200px) + Spear Point (40px) = 240px = 4.8 tiles reach.

A creature's effective attack range equals `WeaponReachTiles` from their equipped weapon. A creature with no weapon cannot attack.

## Weapon Archetypes

### MonsterWeaponGenerator

Generates random weapons for monsters from the full set of finishing parts:

| Weapon Archetype | Structural | Finishing | Primary Damage Type |
|-----------------|------------|-----------|-------------------|
| Dagger | Short Handle | Short Blade | Slashing |
| Sword | Short Handle | Long Blade | Slashing |
| Axe | Short Handle | Axe Head | Slashing |
| Hammer | Short Handle | Hammer Head | Blunt |
| Mace | Short Handle | Mace Head | Blunt |
| Spear | Long Pole | Spear Point | Piercing |
| Halberd | Long Pole | Axe Head | Slashing |
| Pike | Long Pole | Spear Point | Piercing |
| War Hammer | Long Pole | Hammer Head | Blunt |

Dual-head weapons (25% chance): two finishing parts on two Major anchors. Example: Hammer Head + Spear Point on Long Pole. Material variety (iron, copper, bronze) already exists.

### DefaultWeaponCatalog

Provides 8 hardcoded weapon archetypes for player starting weapons: ShortSword, LongSword, Axe, Spear, Hammer, Mace, Halberd, WarHammer. `BuildDefault()` returns a Short Sword. Each archetype is a real `ItemInstance` built programmatically with proper part definitions, connections, and anchor assignments.

## Structural Stress (StructuralStressService)

`ApplyImpact` flow:

1. `CombatContactPartSelector.SelectActiveContactPart` — picks the contact part using `ContactWeight` weighting (deterministic given `ContactSelectionRoll`).
2. Compute `appliedStress = DamagePotential x intensity x hardness x heavyMul` (heavy strike = x1.35).
3. Find the **incoming Major connection** to the contact part (ordered deterministically if multiple).
4. Accumulate `stressState.ConnectionStress[key] += appliedStress`.
5. Compute `physicalTolerance` from child+parent material strengths.
6. Call `MagicalReinforcementService.ReinforceJointIfNeeded` — may raise effective tolerance.
7. Mark joint as magic-dependent via `MagicDependencyService` if reinforcement was required and applied.
8. If `stressTotalOnJoint > effectiveTolerance`: joint fails to `DetachmentService.DetachParts` called.
9. After initial detach: `DetachCascadeService.Resolve` checks remaining joints.

If the contact part has no incoming Major joint (i.e. it is the root), stress is noted but no joint fails.

## Durability Wear (DurabilityService)

`ApplyWear` flow:

1. Compute wear for contact part: `BaseWearPerSwing x impactSeverity x targetHardness / (materialDurability x mqMultiplier)`.
2. Instability amplification: `instabilityMul = 1 + (InstabilityLevel / InstabilityMax) x InstabilityWearAmplification`.
3. Apply amplified wear to contact part.
4. BFS from contact part through item connections: secondary parts at distance `d` take `contactWear x VibrationFalloff^d` wear (skipped if < 1e-8).
5. If root part durability reaches 0 and item is Finalized: `LifecycleState = Broken`, emits `ITEM_BROKEN`.

**MQ multiplier:** `mqMultiplier = 1 + (MQ/MQMax) x MaxDurabilityMultiplierFromMQ` — higher MQ reduces wear.

**Bidirectional wear in creature combat:** After the 9-step damage pipeline, `DurabilityService.ApplyWear` is called via `CombatService`. `TargetHardness` comes from the defender's body material `StructuralStrength`. A soft weapon vs hard target = heavy wear; a hard weapon vs soft target = minimal wear.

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
| 1 | Physical joint tolerance computation — what is the exact formula from material strengths? |
| 2 | `BaseWearPerSwing` value not visible in this file — where is it set in CombatTuning? (Answer: default 0.001, see CombatTuning spec) |

## Resolved Questions

| # | Question | Resolution |
|---|----------|------------|
| 1 | `ImpactResolver.SelectActiveContactPart` — what determines which part is selected? | Resolved: `CombatContactPartSelector` uses `PartDef.ContactWeight` for weighted random selection. Augment parts excluded. The legacy `RandomActiveContactResolver` (heuristic string matching) has been retired. |

## Cross-References

- `CombatContactPartSelector.cs` — unified weighted contact-part selection (implements IImpactResolver)
- `StructuralStressService.cs` — stress accumulation and joint failure
- `DurabilityService.cs` — per-part wear (used by both mining and creature combat)
- `DetachmentService.cs` — BFS detach and part removal
- `DetachCascadeService.cs` — cascade re-evaluation
- `CombatAttackBuilder.cs` — builds AttackDefinition using CombatContactPartSelector
- `DefaultWeaponCatalog.cs` — 8 hardcoded weapon archetypes for player starting weapons
- `MonsterWeaponGenerator.cs` — random weapon generation for monsters with all type combos
- `DerivedStatsService.cs` — computes WeaponReachTiles, DamagePotentialByPart, HandlingDemand
- docs/spec/Actor/Combat/CoreCombat/CoreCombat.md — swing pipeline, creature combat pipeline
- docs/spec/Actor/Combat/Magic/CombatMagic.md — magical reinforcement and instability amplification
