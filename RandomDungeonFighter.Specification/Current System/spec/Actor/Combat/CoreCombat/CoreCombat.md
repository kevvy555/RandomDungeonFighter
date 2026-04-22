# Core Combat

**Status:** Current  
**Last Updated:** 2025-07-22

## Overview

The combat system governs all damaging interactions in the game. It is built around three orchestration layers:

- **`CombatSwingOrchestrator`** — the primary 11-step pipeline used in the dungeon for weapon swings against tiles, monsters, and world entities (mining/environmental damage).
- **`CombatService` + `DamagePipelineService`** — the 9-step biological damage pipeline for creature-vs-creature combat. Weapon data flows through `CombatAttackBuilder`; post-pipeline durability wear is applied via `DurabilityService`.
- **`CombatResolutionService`** — an older 12-step pipeline for character-vs-character (PvE) attacks via `AttackContext`. Legacy pathway.

All pipelines are deterministic given the same inputs. All numeric tuning values live in `CombatTuning` (a sealed record with defaults).

## Core Concepts

- **Swing:** A single mining/environmental attack event. Costs stamina, may deal damage, degrades the weapon.
- **Creature Attack:** A single creature-vs-creature combat event. Uses weapon-derived stats (damage, type, reach) via `CombatAttackBuilder`. Subject to hit-chance roll.
- **IDamageable:** Interface implemented by any damageable target (Character, Tile, DroppedItem, WorldEntity). Targets expose `ApplyDamage(amount)`, `CurrentHealth`, `MaxHealth`, `IsTargetable`, `SurfaceHardness`, and `DamageableKind`.
- **DamageableKind:** Enum — Tile, Character, DroppedItem, WorldEntity.
- **SurfaceHardness:** Target resistance value. For Characters, resolved from `BodyMaterialId` (material StructuralStrength); falls back to Strength stat.
- **CombatTuning:** Single record of all numeric constants (stamina costs, wear rates, instability values). Default instance used unless overridden.
- **SwingBlockReason:** Enum — None, WeaponBroken, HandlingTooLow, InsufficientStamina. A blocked swing returns a failed `CombatSwingResult` with zero damage.
- **CombatContactPartSelector:** Unified weighted contact-part selection using `PartDef.ContactWeight`. Replaces the legacy heuristic-based `RandomActiveContactResolver`. Used by both the creature combat pipeline and the mining/stress pipeline (via `IImpactResolver` interface).
- **CombatAttackBuilder:** Builds `AttackDefinition` from weapon data + attacker stats. Single service used symmetrically by player and monster attack paths.
- **HitChanceCalculator:** Pure-function hit chance computation incorporating attacker Strength, Dexterity, defender Dexterity, blood strength multiplier, and weapon handling demand.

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

A 12-step pipeline (`ResolveAttack(AttackContext)`) for character-vs-character combat. Uses `AttackContext` with Attacker, Defender, AttackerWeapon, DefenderArmor. Steps closely mirror the swing orchestrator but include a magic reinforcement flow step and character-vs-character damage application. Note: this is a legacy pathway; creature-vs-creature combat now uses the CombatAttackBuilder + CombatService pathway described below.

### Creature-vs-Creature Combat (Weapon-Aware Pipeline)

Entry point: `CombatAttackBuilder.Build()` followed by `CombatService.ResolveCombat()`

This is the current pathway for all player-vs-monster and monster-vs-player attacks. Weapon properties drive every aspect of the attack.

**Monster Attack Flow:**
1. `MonsterService.Update()` evaluates each monster for attack eligibility.
2. `HitChanceCalculator.Compute()` determines if the attack lands.
3. If hit: `CombatAttackBuilder.Build()` constructs `AttackDefinition` from the weapon.
4. `DungeonGameScene.ApplyMonsterAttacksToPlayer()` passes the prebuilt attack to `CombatService.ResolveCombat()`.
5. `CombatService` runs the 9-step `DamagePipelineService` (HitLocation, ArmourResolution, Wound, TissueDepth, WoundDepth, OrganDamage, InjuryEffect, CriticalInjury, Bleed).
6. Post-pipeline: `DurabilityService.ApplyWear()` degrades the attacker's weapon.

**Player Attack Flow:**
1. `DungeonGameScene` receives click input.
2. `CombatAttackBuilder.Build()` constructs `AttackDefinition` from the player's weapon.
3. `MonsterService.TryPlayerAttackMonster()` receives the prebuilt attack.
4. `CombatService.ResolveCombat()` runs the 9-step pipeline + post-pipeline durability wear.

### CombatAttackBuilder

Builds a complete `AttackDefinition` from weapon + attacker data:

1. Calls `CombatContactPartSelector.SelectContactPart()` to pick the striking part (weighted by `ContactWeight`).
2. Looks up the striking part's `PartDef.CombatDamageType` to set the attack's `WeaponType`.
3. Looks up the striking part's material `StructuralStrength` for `WeaponSurfaceHardness`.
4. Reads per-part `DamagePotential` from `ItemDerivedStats.DamagePotentialByPart`.
5. Computes `RawDamage = partDamagePotential x (effectiveStrength / 10.0)` where `effectiveStrength = Strength x BloodStrengthMultiplier`.
6. Computes `StrikeIntensity` from effective strength and weapon handling.
7. Returns `CombatAttackResult` containing `AttackDefinition`, `ContactPartId`, `DerivedStats`, and `WeaponId`.

Also provides `ComputeDerivedOnly()` for lightweight stat lookups (weapon reach, handling demand) without building a full attack.

### HitChanceCalculator

Pure static function computing hit probability:

```
effectiveStr    = Strength x BloodStrengthMultiplier
handlingRatio   = effectiveStr / weaponHandlingDemand
handlingPenalty = clamp(handlingRatio, 0.3, 1.0)
baseHitChance   = 0.70 + (dexDiff x 0.02)
finalHitChance  = clamp(baseHitChance x handlingPenalty, 0.10, 0.95)
```

Key behaviours:
- Handling penalty caps at 1.0 -- a weapon you can easily handle does not increase accuracy.
- Lower clamp is 0.10 to reflect truly unusable weapons.
- `BloodStrengthMultiplier` means a blood-drained creature struggles to control the weapon.
- Also provides `ComputeUnarmed()` for attacks without weapons (uses base hit chance only).

### Post-Pipeline Durability Wear

After the 9-step damage pipeline completes in `CombatService.ResolveCombat()`:

1. `DurabilityService.ApplyWear()` is called on the attacker's weapon.
2. `ContactPartId` (from `CombatAttackBuilder`) identifies the part that struck.
3. `ImpactSeverity` derives from `StrikeIntensity` in the attack.
4. `TargetHardness` comes from the defender's body material `StructuralStrength`.
5. Wear propagates through the weapon graph via BFS with `VibrationFalloff` per hop.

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

- **Two orchestrators:** `CombatSwingOrchestrator` (11 steps) handles mining/environmental swings. `CombatService` + `DamagePipelineService` (9 steps) handles creature-vs-creature combat. `CombatResolutionService` (12 steps) is a legacy pathway. The mining and creature combat pipelines are intentionally separate (see Weapon Combat Rework design document, decision Q8).
- **Character.ApplyDamage vs DamageRequest:** Characters implement `IDamageable.ApplyDamage` directly. Is `DamageRequest`/`DamageResult` actually used in the live dungeon scene, or is it a planned abstraction layer?
- **Monster health pool:** Where is monster health stored and how does `ApplyDamage` get called on a monster? (MonsterInstance was not examined in this pass.)
- **Blood splatter trigger:** The spec stub mentions blood splatters on hits. Where is the trigger — in the orchestrator result handling in the scene, or emitted as a game event?

## Cross-References

- [Character](../../Character/Character.md) - wielder stats, SurfaceHardness, IDamageable implementation
- [Weapon Mechanics](../WeaponMechanics/WeaponMechanics.md) - durability, stress, part detachment, contact-part selection, weapon types
- [Effects](../Effects/Effects.md) - OnImpact effects applied in Step 4
- [Combat Magic](../Magic/CombatMagic.md) - magic passive tick (Step 10) and reinforcement flow
- [Lifeforce](../../..\Magic\Lifeforce\Lifeforce.md) - lifeforce drain during magic tick
- [AgentTypes](../../Agent/AgentTypes/AgentTypes.md) - monster targets, MonsterInstance
- `CombatAttackBuilder.cs` - builds AttackDefinition from weapon data + attacker stats
- `HitChanceCalculator.cs` - pure-function hit chance with handling demand + blood strength
- `CombatContactPartSelector.cs` - weighted contact-part selection (implements IImpactResolver)
- `CombatService.cs` - creature combat orchestrator with post-pipeline durability wear
