# Core Combat

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The combat system governs all damaging interactions in the game. It is built around two orchestration layers:

- **`CombatSwingOrchestrator`** — the primary 11-step pipeline used in the dungeon for weapon swings against tiles, monsters, and world entities.
- **`CombatResolutionService`** — an older 12-step pipeline for character-vs-character (PvE) attacks via `AttackContext`.

Both pipelines are deterministic given the same inputs. All numeric tuning values live in `CombatTuning` (a sealed record with defaults).

## Core Concepts

- **Swing:** A single attack event. Costs stamina, may deal damage, degrades the weapon.
- **IDamageable:** Interface implemented by any damageable target (Character, Tile, DroppedItem, WorldEntity). Targets expose `ApplyDamage(amount)`, `CurrentHealth`, `MaxHealth`, `IsTargetable`, `SurfaceHardness`, and `DamageableKind`.
- **DamageableKind:** Enum — Tile, Character, DroppedItem, WorldEntity.
- **SurfaceHardness:** Target resistance value. For Characters, resolved from `BodyMaterialId` (material StructuralStrength); falls back to Strength stat.
- **CombatTuning:** Single record of all numeric constants (stamina costs, wear rates, instability values). Default instance used unless overridden.
- **SwingBlockReason:** Enum — None, WeaponBroken, HandlingTooLow, InsufficientStamina. A blocked swing returns a failed `CombatSwingResult` with zero damage.

## Behaviour

### CombatSwingOrchestrator — 11-Step Pipeline

Entry point: `ExecuteSwing(CombatSwingRequest request)`  
Inputs: Wielder (CharacterInstance), Weapon (ItemInstance), TargetMaterialId, TargetHardness, Tick (long).

| Step | Name | What Happens |
|------|------|-------------|
| 1 | Precondition checks | Block if weapon Broken or handlingRatio < MinHandlingRatioToInitiateAttack |
| 2 | Stamina drain | Compute cost = BaseStaminaCostPerSwing x complexity x handling x encumbrance; block if insufficient; drain wielder stamina |
| 3 | Compute swing damage | rawDamage = DamagePotential x (Strength / 10.0), min 0.1 |
| 4 | Apply weapon effects (OnImpact) | EffectsEngine applies any OnImpact effects; adjusts effectiveDamage, stamina, lifeforce |
| 5 | Ore resistance / target hardness | EffectiveDamage passed to caller; caller divides by ore resistance for HP reduction |
| 5b | Snapshot parts | All current parts snapshotted before stress/cascade can remove them (for floor-drop sprites) |
| 6 | Weapon stress | ImpactResolver applies structural stress using TargetHardness; may detach parts |
| 7 | Durability wear | Contact part and propagated parts wear down; BFS vibration falloff = 0.3/hop |
| 8 | Instability (magic weapons) | Magic-dependent weapons gain InstabilityPerSwing = 0.05 instability |
| 9 | Cascade check | If any part broken or joint failed: DetachCascadeService resolves part removal |
| 10 | Magic passive tick | Magic-dependent weapons tick passive magic; drains wielder LifeforceCurrent |
| 11 | Assemble result | Build CombatSwingResult with all outputs |

### Stamina Cost Formula

`staminaCost = BaseStaminaCostPerSwing x complexityPenalty x handlingPenalty x encumbranceScale`  
Where:
- `complexityPenalty = 1.0 + ComplexityScore x 0.01`  
- `handlingPenalty = 1.0 / max(0.3, handlingRatio)` (handlingRatio = Strength / HandlingDemand)  
- `encumbranceScale = 1.0 + EncumbranceRatio x 0.5`  
- Result is clamped to minimum `MinStaminaCostPerSwing = 1.0`  
- Base cost = 8.0

### Swing Damage Formula

`rawDamage = max(0.1, DamagePotential x (Strength / 10.0))`  
Strength multiplier is linear: 10 Str = 1.0x, 20 Str = 2.0x.

### Swing Interval Formula

`interval = clamp(0.35 / AttackSpeedFactor, 0.08, 1.5)` seconds

### Ore Resistance Formula

`resistance = max(1.0, 150.0 x Density x StructuralStrength x sqrt(Durability))`  
Tuned so mid-tier iron weapon (~19 DamagePotential) breaks dirt in 1 hit, granite in ~15 hits.

### Collision System

All collision resolution is in `CollisionService` (static methods, called each frame).

| Collision Type | Behaviour |
|---------------|-----------|
| Player vs Monster | Strength-ratio push: stronger entity pushes more; both positions adjusted |
| Monster vs Player (overlap) | Post-movement correction: only monster position adjusted |
| Player vs Corpse (single) | Speed bump: player slowed by 0.4x, scale boosted 1.15x; passage allowed |
| Player vs Corpse (2+ stacked) | Fully blocks player movement |
| Monster vs Monster | Equal push: overlap split 50/50 between both monsters |
| Monster vs Corpse (single) | Allow passage (walk over) |
| Monster vs Corpse (2+ stacked) | Monster pushed away; corpse immovable |

Collision radius: Characters = 0.35f, Corpses = 0.35f.

### CombatResolutionService (Legacy PvE pathway)

A 12-step pipeline (`ResolveAttack(AttackContext)`) for character-vs-character combat. Uses `AttackContext` with Attacker, Defender, AttackerWeapon, DefenderArmor. Steps closely mirror the swing orchestrator but include a magic reinforcement flow step and character-vs-character damage application. Note: this service appears to be an older/parallel implementation to `CombatSwingOrchestrator` — see Open Questions.

## Data Model

### CombatSwingRequest
| Field | Type | Notes |
|-------|------|-------|
| `Wielder` | CharacterInstance | Attacker state (stats, stamina, lifeforce) |
| `Weapon` | ItemInstance | Weapon being swung |
| `TargetMaterialId` | DefinitionId | Material of the target (for ore resistance) |
| `TargetHardness` | double | Material StructuralStrength (for stress system) |
| `Tick` | long | Frame tick for deterministic RNG seeding |

### CombatSwingResult
| Field | Type | Notes |
|-------|------|-------|
| `Succeeded` | bool | False = swing was blocked |
| `BlockReason` | SwingBlockReason | None / WeaponBroken / HandlingTooLow / InsufficientStamina |
| `EffectiveDamage` | double | Damage after effects; caller divides by ore resistance |
| `StaminaCost` | double | Stamina consumed |
| `LifeforceDrained` | double | Lifeforce consumed (magic weapons) |
| `WeaponConditionBefore/After` | double | Overall weapon condition 0-1 |
| `WeaponBroken` | bool | Weapon transitioned to Broken this swing |
| `PartsDetached` | IReadOnlyList<EntityId> | Part IDs removed from weapon |
| `DetachedPartSnapshots` | IReadOnlyList<DetachedPartSnapshot> | Part data for floor-drop sprites |
| `UpdatedWielder` | CharacterInstance | Wielder after stamina/lifeforce drain |
| `UpdatedWeapon` | ItemInstance | Weapon after stress/durability/cascade |
| `Events` | IReadOnlyList<IGameEvent> | All events emitted |

### DamageRequest / DamageResult
Used for generic IDamageable attacks. `DamageRequest` carries: AttackerId, TargetId, TargetKind, RawDamage, StrikeIntensity, WeaponSurfaceHardness. `DamageResult` carries: TargetId, TargetKind, DamageDealt, HealthBefore, HealthAfter, TargetDestroyed, Events.

### CombatTuning Defaults

| Constant | Default | Notes |
|----------|---------|-------|
| `BaseStaminaCostPerSwing` | 8.0 | Base cost before modifiers |
| `MinStaminaCostPerSwing` | 1.0 | Floor |
| `ComplexityMultiplierScale` | 0.01 | Per complexity point |
| `MinHandlingPenaltyCap` | 0.3 | Poor handling triples cost at this cap |
| `EncumbranceCostScale` | 0.5 | Full load adds 50% stamina cost |
| `DefaultStaminaRegenPerSecond` | 5.0 | Base regen rate |
| `DefaultStaminaMax` | 100.0 | Starting max stamina |
| `BaseWearPerSwing` | 0.001 | 0.1% per hit ~= 1000 swings |
| `VibrationFalloff` | 0.3 | Per BFS hop (1 hop = 30% of contact wear) |
| `InstabilityWearAmplification` | 0.5 | Max instability adds 50% wear |
| `InstabilityPerSwing` | 0.05 | Magic weapon instability gain per swing |
| `OreResistanceScale` | 150.0 | Material HP scaling constant |
| `BaseSwingInterval` | 0.35s | At AttackSpeedFactor = 1.0 |
| `MinSwingInterval` | 0.08s | Spam prevention floor |
| `MaxSwingInterval` | 1.5s | Slow weapon ceiling |

## Rules & Constraints

- A swing is blocked (no damage, no stamina cost) if: weapon is Broken, handling ratio is below `MinHandlingRatioToInitiateAttack`, or stamina is insufficient.
- Stamina drain is applied before damage — a swing that cannot be afforded is fully cancelled.
- Effective damage is returned to the caller raw; the caller is responsible for dividing by ore resistance to compute actual HP reduction.
- Durability wear propagates through the weapon graph via BFS with 0.3 falloff per hop.
- Cascade (part detachment) is only triggered if a part broke or a joint failed during stress.
- Magic passive tick only runs if `weapon.MagicState.IsMagicDependent` and the weapon is not Broken.
- All combat operations are immutable with respect to weapon/wielder — updated copies are returned in the result.
- Collision resolution runs every frame after movement; all types use circle-vs-circle overlap detection.
- Strength ratio determines push share in player-monster collisions: `playerRatio = playerStrength / (playerStrength + monsterStrength)`.

## Open Questions

- **Two orchestrators:** Both `CombatSwingOrchestrator` (11 steps) and `CombatResolutionService` (12 steps) exist. Are they used for different scenarios, or is one being replaced by the other?
- **Character.ApplyDamage vs DamageRequest:** Characters implement `IDamageable.ApplyDamage` directly. Is `DamageRequest`/`DamageResult` actually used in the live dungeon scene, or is it a planned abstraction layer?
- **Monster health pool:** Where is monster health stored and how does `ApplyDamage` get called on a monster? (MonsterInstance was not examined in this pass.)
- **Blood splatter trigger:** The spec stub mentions blood splatters on hits. Where is the trigger — in the orchestrator result handling in the scene, or emitted as a game event?
- **Character.BaseDamage (25f):** This field exists on Character but `ComputeSwingDamage` uses `DamagePotential` from derived weapon stats. Is `BaseDamage` used anywhere in combat, or is it a legacy/unused field?

## Cross-References

- [Character](../../Character/Character.md) - wielder stats, SurfaceHardness, IDamageable implementation
- [Weapon Mechanics](../WeaponMechanics/WeaponMechanics.md) - durability, stress, part detachment
- [Effects](../Effects/Effects.md) - OnImpact effects applied in Step 4
- [Combat Magic](../Magic/CombatMagic.md) - magic passive tick (Step 10) and reinforcement flow
- [Lifeforce](../../..\Magic\Lifeforce\Lifeforce.md) - lifeforce drain during magic tick
- [AgentTypes](../../Agent/AgentTypes/AgentTypes.md) - monster targets, MonsterInstance
