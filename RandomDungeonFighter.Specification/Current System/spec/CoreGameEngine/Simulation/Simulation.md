# Simulation

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The `CoreGameEngine.Items.Simulation` namespace implements the **physics of items in combat**. When a character attacks, the simulation pipeline resolves damage, consumes stamina and lifeforce, applies status effects, propagates structural stress through the weapon's part graph, and cascades detachments when joints fail. All operations are deterministic given the same inputs and emit a structured event log.

## Architecture

```
CombatResolutionService  (12-step orchestrator)
  ├── IDerivedStatsService      (Step 1 – compute derived stats + handling ratio)
  ├── IStaminaService           (Step 2 – consume attacker stamina)
  ├── IImpactResolver           (Step 3 – select contact part)
  ├── IMagicFlowSolver          (Step 6 – lifeforce drain for magic-dependent weapons)
  ├── IEffectsEngine            (Step 7 – OnImpact effect bindings)
  ├── IStressSolver             (Steps 9/10 – structural stress on weapon)
  ├── IInstabilityEngine        (Step 11 – instability accumulation)
  ├── IDetachCascadeService     (Step 12 – cascade detachments)
  └── IDurabilityService        (weapon durability drain)
```

---

## CombatResolutionService

The **12-step combat pipeline** orchestrating all sub-services. Handles two call paths:

| Method | Target | Returns |
|---|---|---|
| `ResolveAttack(AttackContext, defs, validation)` | Character → Character | `AttackResult` |
| `ResolveUniversalAttack(UniversalAttackContext, defs)` | Character → `IDamageable` | `UniversalAttackResult` |

### Attack pipeline steps

| Step | Sub-service | Action |
|---|---|---|
| 1 | `IDerivedStatsService` + `IValidationService` | Compute derived stats; check weapon not broken; check `handlingRatio ≥ MinHandlingRatioToInitiateAttack` |
| 2 | `IStaminaService` | Compute stamina cost from `HandlingDemand`; block if insufficient; drain on proceed |
| 3 | `IImpactResolver` | Select contact part (deterministic from `Tick` seed or host-supplied roll) |
| 4 | — | Read `derived.DamagePotential` as base damage |
| 5 | — | `physicalDamage = baseDamage × max(0.1, StrikeIntensity)` |
| 6 | `IMagicFlowSolver` | If `IsMagicDependent`: drain lifeforce proportional to reinforcement deficit; update attacker |
| 7 | `IEffectsEngine` | Apply `OnImpact` effect bindings from weapon parts; collect damage deltas, status changes, resource deltas |
| 8 | — | `totalDamage = physical + amplification + effectsDamage`; apply to defender health; set `DefenderDefeated` |
| 9 | `IStressSolver` | Apply structural stress to weapon at contact part |
| 10 | `IMagicFlowSolver` | Apply reinforcement flow if `ReinforcementRequired` from stress result |
| 11 | `IInstabilityEngine` | Accumulate instability; fire critical/collapse events |
| 12 | `IDetachCascadeService` | Cascade detachments for any overstressed joints |

**Early-exit events emitted:**

| Event | Reason |
|---|---|
| `ATTACK_BLOCKED` | Weapon broken, handling ratio too low, or stamina insufficient |

**Result types:**

```csharp
record AttackResult(
    DamageBreakdown Damage,
    List<StatusEffectInstance> StatusAppliedOrUpdated,
    List<IGameEvent> Events,
    Character UpdatedAttacker,
    Character UpdatedDefender,
    ItemInstance UpdatedWeapon,
    List<ItemInstance> UpdatedDefenderArmor,
    bool DefenderDefeated);

record DamageBreakdown(double Physical, double Amplification, double Effects, double Total);
```

---

## EffectsEngine

Applies **part-sourced effect bindings** to the combat context. Deterministic by `(PartId, EffectId)` ordering.

**Processing pipeline:**
1. Collect all `EffectBinding`s from currently-attached parts of the source item.
2. Filter by `Trigger == ctx.Trigger` (e.g. `OnImpact`).
3. Sort by `(SourcePartId, EffectId)` for determinism.
4. Apply stacking rules per `EffectDef.StackingRule` with caps from `HardLimitsDef`.
5. Evaluate each effect:

| `EffectCategory` | Output |
|---|---|
| `DamageModifier` | `damageDelta` (flat) + `totalMultiplier` (capped at `MaxTotalDamageMultiplierFromEffects`); optional elemental overlay event |
| `Status` | `StatusEffectInstance` with duration + stack count (clamped to `MaxStacksPerEffectType`) |
| `Resource` | `staminaDelta` / `lifeforceDelta` on attacker |

**Hard constraints:**
- Effects are only sourced from currently-attached parts — no ghost persistence.
- Scaling uses only `EffectDef.ScalingInputs` axes declared in the definition.
- Multiplier contributions are globally capped per `HardLimitsDef.MaxTotalDamageMultiplierFromEffects`.

**Result:**

```csharp
record EffectsResult(
    double DamageModifierDelta,
    double LifeforceDelta,
    double StaminaDelta,
    List<StatusEffectInstance> StatusChanges,
    List<IGameEvent> Events);
```

---

## InstabilityEngine

Accumulates `InstabilityLevel` on an item's `ItemMagicState` and fires threshold events.

**Two thresholds (from `HardLimitsDef`):**

| Threshold | Event | Action |
|---|---|---|
| `InstabilityCriticalThreshold` | `INSTABILITY_CRITICAL` | Warning only — no collapse yet |
| `InstabilityCollapseThreshold` | `INSTABILITY_COLLAPSE` | `CollapseTriggered = true` in result |

**Behaviour:**
- Added instability is clamped at zero (negative additions are ignored).
- Level is capped at `HardLimitsDef.InstabilityMax`.
- Critical event fires only on the transition (before < threshold ≤ after).
- Collapse result propagates back to `CombatResolutionService` which triggers magic-dependent handling.

```csharp
record InstabilityResult(ItemInstance Item, List<IGameEvent> Events, bool CollapseTriggered);
```

---

## StressSolver

Thin bridge between the combat pipeline and `IStructuralStressService`. Keeps `CombatResolutionService` decoupled from impact model details.

**Key logic:**
- Constructs an `ImpactRequest` from the combat context (`StrikeIntensity`, `ContactPartId`, `IsHeavyStrike` when `StrikeIntensity ≥ 0.8`).
- Calls `IStructuralStressService.ApplyImpact`.
- If the result joint failed **and** `IsMagicDependent`, sets `ReinforcementRequired = true` with the deficit (`AppliedImpactStress − JointTolerance`).

```csharp
record StressSolveResult(
    bool ReinforcementRequired,
    double ReinforcementDeficit,
    List<IGameEvent> Events);
```

---

## MagicFlowSolver

Drains **lifeforce from the wielder** to magically reinforce joints under stress. Two constants:

| Constant | Value | Purpose |
|---|---|---|
| `BaseLifeforceCostPerDeficit` | 0.5 | Fallback reference (actual cost from `defs.Limits`) |
| `BaseAmplificationPerAmplifier` | 0.1 | Per-amplifier magnitude contribution |

**Flow:**
1. If weapon is not `IsMagicDependent` or `ReinforcementDeficit ≤ 0` → no-op.
2. `lifeforceCost = deficit × ReinforcementLifeforceCostPerStress` (from `HardLimitsDef`).
3. Drain `min(cost, wielder.LifeforceCurrent)`.
4. If `actualDrain < cost` → `REINFORCEMENT_FAILED` event.
5. If `LifeforceCurrent ≤ 0` → `LIFEFORCE_DEPLETED` event.

**Events emitted:** `REINFORCEMENT_APPLIED`, `REINFORCEMENT_FAILED`, `LIFEFORCE_DEPLETED`.

---

## DetachCascadeService

After an initial part detachment, re-evaluates remaining joints and cascades further detachments if stress now exceeds recomputed tolerance.

**Algorithm (bounded iteration):**

```
for iteration in 0..MaxDetachCascadeIterations:
    failedChildren = FindOverstressedJoints(item)   // stress > recomputed tolerance
    if failedChildren is empty: break
    item = DetachmentService.DetachParts(item, failedChildren)
    CleanupStressForMissingConnections(item)
```

- `MaxDetachCascadeIterations` — hard limit from `HardLimitsDef` to prevent infinite loops.
- Only `AnchorKind.Major` joints are evaluated for cascade.
- `CASCADE_COMPLETE` event fired at end if any parts were detached.

```csharp
record DetachCascadeResult(
    ItemInstance Item,
    List<EntityId> DetachedRootParts,
    List<IGameEvent> Events);
```

---

## Game Events

All simulation services emit `IGameEvent` instances (`GameEvent(Tick, EventType, Dictionary<string,string> payload)`). Key event types:

| Event | Source |
|---|---|
| `ATTACK_BLOCKED` | CombatResolutionService — weapon broken / low handling / low stamina |
| `DAMAGE_DEALT` | CombatResolutionService — physical, effects, total, defeated flag |
| `EFFECT_ELEMENTAL_OVERLAY` | EffectsEngine |
| `STATUS_APPLIED` | EffectsEngine |
| `INSTABILITY_INCREASED` | InstabilityEngine |
| `INSTABILITY_CRITICAL` | InstabilityEngine — threshold crossed |
| `INSTABILITY_COLLAPSE` | InstabilityEngine — collapse triggered |
| `REINFORCEMENT_APPLIED` | MagicFlowSolver |
| `REINFORCEMENT_FAILED` | MagicFlowSolver |
| `LIFEFORCE_DEPLETED` | MagicFlowSolver |
| `CASCADE_ITERATION` | DetachCascadeService |
| `CASCADE_COMPLETE` | DetachCascadeService |

---

## Rules & Constraints

- R1: All simulation operations are deterministic — same inputs must produce same output.
- R2: Effects are never sourced from detached parts — only currently-attached parts contribute.
- R3: `StrikeIntensity < 0.1` is clamped to 0.1 — no zero-damage physical hits.
- R4: `IsHeavyStrike = StrikeIntensity ≥ 0.8` — affects structural stress category.
- R5: `MaxDetachCascadeIterations` is a hard limit — prevents infinite detachment loops.
- R6: `StressSolveContext.ImpactSeverity` maps 1:1 to `ImpactRequest.StrikeIntensity`.
- R7: Runtime-only state (`StressState`, `MagicState`) is **not** persisted — reset on load.

## Known Gaps

| Gap | Detail |
|---|---|
| Magic amplification magnitude | `BaseAmplificationPerAmplifier = 0.1` used but amplifier-counting logic not found in read files |
| Full magic-flow topology | Comment in `MagicFlowSolver` says "full topology is deferred" |
| Armour resolution | `DefenderArmor` collected but no armour damage-reduction step visible in read pipeline |
| `UniversalAttackResult` structure | Not fully read — targeting `IDamageable` path may differ from character path |

## Cross-References

- [CoreGameEngine/Items](../Items/Items.md) — `ItemInstance`, `PartInstance`, `ItemMagicState`, `ItemLifecycleState`
- [CoreGameEngine/Gameplay](../Gameplay/Gameplay.md) — `AttackContext` built in `GameSessionController`
- [CoreGameEngine/Monsters](../Monsters/Monsters.md) — monsters are `IDamageable` targets for `ResolveUniversalAttack`
- [CoreGameEngine/Persistence](../Persistence/Persistence.md) — `StressState`/`MagicState` are runtime-only; not saved
- [GameFlow/DungeonGame](../../GameFlow/DungeonGame/DungeonGame.md) — combat results consumed by dungeon scene
