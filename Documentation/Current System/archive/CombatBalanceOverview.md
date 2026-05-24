# Combat Balance Overview — Player vs Monster Fight System

> **Purpose**: Reference document describing every stage of the fight pipeline that affects combat balance.
> All values are taken directly from the current codebase.
> No implementation changes are proposed here.

---

## Table of Contents

1. [System Architecture Summary](#1-system-architecture-summary)
2. [Stage 1 — Attack Initiation & Cooldown](#2-stage-1--attack-initiation--cooldown)
3. [Stage 2 — Damage Values by Species](#3-stage-2--damage-values-by-species)
4. [Stage 3 — Surface Hardness Damage Reduction](#4-stage-3--surface-hardness-damage-reduction)
5. [Stage 4 — Hit Location Selection](#5-stage-4--hit-location-selection)
6. [Stage 5 — Body Part Mass (the wound severity denominator)](#6-stage-5--body-part-mass-the-wound-severity-denominator)
7. [Stage 6 — Wound Severity Classification](#7-stage-6--wound-severity-classification)
8. [Stage 7 — Wound Escalation Logic](#8-stage-7--wound-escalation-logic)
9. [Stage 8 — Active Bleed Rate per Body Part](#9-stage-8--active-bleed-rate-per-body-part)
10. [Stage 9 — Blood Volume & Drain Tick](#10-stage-9--blood-volume--drain-tick)
11. [Stage 10 — Death Detection](#11-stage-10--death-detection)
12. [Stage 11 — Secondary Blood Effects](#12-stage-11--secondary-blood-effects)
13. [End-to-End Worked Examples](#13-end-to-end-worked-examples)
14. [Balance Levers Reference Table](#14-balance-levers-reference-table)

---

## 1. System Architecture Summary

Combat damage does **not** reduce hit points directly when a creature has body parts. Instead:

```
Attack
  └─► Surface hardness reduction
        └─► Weighted random hit location selected
              └─► Wound severity assigned (ratio of damage / part mass)
                    └─► Wound severity may escalate from prior wounds
                          └─► ActiveBleedRate accumulates on that body part
                                └─► BleedService drains CurrentVolume each frame
                                      └─► Health display = BloodRatio × MaxHealth
                                            └─► Death when CurrentVolume = 0
```

The creature's **Health bar is a direct mirror of blood volume**, not a separate pool.

---

## 2. Stage 1 — Attack Initiation & Cooldown

### Monster attacks
Managed by `MonsterService.TryAttackNearest()`.

| Species    | AttackCooldown | AttackRange | Attacks/minute |
|------------|---------------|-------------|----------------|
| Human      | 1.1 s         | 1.5 tiles   | ~55            |
| Elf        | 0.9 s         | 1.5 tiles   | ~67            |
| Dwarf      | 1.3 s         | 1.2 tiles   | ~46            |
| **Orc**    | **1.2 s**     | **1.8 tiles** | **~50**      |
| Orc Boss   | 1.0 s         | 2.25 tiles  | ~60            |

### Player attacks
Initiated from `DungeonGameScene.TryPlayerAttackMonster()`. The cooldown and range come from the player's equipped weapon or character service — separate from the species combat profiles above.

---

## 3. Stage 2 — Damage Values by Species

`SpeciesCombatProfile.BaseDamage` — raw damage before any reduction.

| Species    | BaseDamage |
|------------|-----------|
| Human      | 8.0       |
| Elf        | 7.0       |
| Dwarf      | 10.0      |
| **Orc**    | **15.0**  |
| Orc Boss   | 30.0      |

The **player's** BaseDamage is set in `CreatureEntity.BaseDamage` (default `25f`) and may be overridden by character service / equipment. At the time of this document the base player damage in the code is **25**.

---

## 4. Stage 3 — Surface Hardness Damage Reduction

**File**: `CreatureEntity.ApplyDamage()`

```csharp
var effectiveDamage = amount / (1.0 + SurfaceHardness);
```

`SurfaceHardness` is resolved from the creature's body material `StructuralStrength`.

| Material    | StructuralStrength | Damage multiplier |
|-------------|-------------------|--------------------|
| mat_flesh   | 0.1               | ÷ 1.1 = **×0.909** |

This is a flat ~9% reduction. All current species use `mat_flesh`, so every creature takes ~91% of nominal damage regardless of species.

| Species    | Raw damage | Effective damage |
|------------|-----------|-----------------|
| Human      | 8.0       | 7.27            |
| Elf        | 7.0       | 6.36            |
| Dwarf      | 10.0      | 9.09            |
| Orc        | 15.0      | 13.64           |
| Orc Boss   | 30.0      | 27.27           |
| Player     | 25.0      | 22.73           |

---

## 5. Stage 4 — Hit Location Selection

**File**: `HitLocationService.SelectHitTarget()`

Parts are **weighted by volume** (Width × Height × Depth after scale). Larger parts are hit more often. All current combat uses `HitZone.Random` (no zone targeting).

### Representative orc hit probabilities (1.95 m height, scale ≈ 0.746)

The torso completely dominates because it is by far the largest single body part.

| Part type      | Count | Approx. volume each (m³) | Hit probability |
|----------------|-------|--------------------------|-----------------|
| Torso          | 1     | ~0.119                   | **~73%**        |
| Upper Leg      | 2     | ~0.006 each              | ~7% each (~14%) |
| Lower Leg      | 2     | ~0.004 each              | ~5% each (~10%) |
| Head           | 1     | ~0.005                   | ~3%             |
| Upper Arm      | 2     | ~0.003 each              | ~2% each (~4%)  |
| Other parts    | many  | very small               | <1% combined    |

> **Key insight**: approximately **73% of all hits land on the torso**. Only ~27% of hits reach limbs.

---

## 6. Stage 5 — Body Part Mass (the wound severity denominator)

**File**: `PhysicalBase.Mass = Density × Volume`

`mat_flesh` density = **1050 kg/m³**. All dimensions are scaled at generation time.

### Orc body part masses at mid-range dimensions (scale ≈ 0.746)

| Part          | Approx. dimensions (W×H×D m) | Volume (m³) | Mass (kg) |
|---------------|------------------------------|-------------|-----------|
| Torso         | 0.43 × 0.46 × 0.23           | ~0.045      | ~47.7     |
| Upper Leg ×2  | 0.10 × 0.31 × 0.10           | ~0.0031     | ~3.26     |
| Lower Leg ×2  | 0.08 × 0.29 × 0.08           | ~0.0019     | ~2.00     |
| Head          | 0.17 × 0.19 × 0.17           | ~0.0055     | ~5.78     |
| Upper Arm ×2  | 0.08 × 0.24 × 0.08           | ~0.0015     | ~1.58     |
| Lower Arm ×2  | 0.06 × 0.22 × 0.06           | ~0.00079    | ~0.83     |
| Hand ×2       | 0.08 × 0.10 × 0.03           | ~0.00024    | ~0.25     |
| Foot ×2       | 0.08 × 0.05 × 0.21           | ~0.00084    | ~0.88     |
| Finger ×10    | 0.013 × 0.046 × 0.013        | ~0.0000078  | ~0.0082   |
| Toe ×10       | 0.013 × 0.033 × 0.025        | ~0.000011   | ~0.012    |

**Total orc mass ≈ 75–80 kg → total blood ≈ 5.25–5.6 litres** (at 0.07 L/kg).

---

## 7. Stage 6 — Wound Severity Classification

**File**: `WoundService.ApplyWound()`

Severity is determined by: `ratio = effectiveDamage / partMass`

| Threshold constant  | Value | Meaning                                           |
|---------------------|-------|---------------------------------------------------|
| `ScratchThreshold`  | 0.10  | ratio < 10% of part mass → Scratch               |
| `CutThreshold`      | 0.30  | ratio 10–30% of part mass → Cut                  |
| *(implicit)*        | —     | ratio > 30% → DeepWound                          |
| `SeveredThreshold`  | **50.00** | ratio ≥ 5000% → instant Sever (boss-only) |

### Player hitting an orc (effective damage = 22.73)

| Part hit      | Part mass | Ratio   | Base severity |
|---------------|-----------|---------|---------------|
| Torso         | 47.7 kg   | 0.477   | **DeepWound** |
| Upper Leg     | ~3.26 kg  | 6.97    | **DeepWound** |
| Lower Leg     | ~2.00 kg  | 11.37   | **DeepWound** |
| Upper Arm     | ~1.58 kg  | 14.39   | **DeepWound** |
| Lower Arm     | ~0.83 kg  | 27.39   | **DeepWound** |
| Head          | ~5.78 kg  | 3.93    | **DeepWound** |
| Hand          | ~0.25 kg  | 90.9    | **DeepWound** (ratio < 5000) |
| Finger        | ~0.008 kg | 2841    | **DeepWound** (ratio < 5000) |

With `SeveredThreshold = 50.0`: **all standard player hits classify as DeepWound** regardless of which part is hit. Sever requires the two-consecutive-DeepWound escalation rule (next stage).

### Orc hitting the player (effective damage = 13.64)

Produces the same DeepWound pattern against the player's similarly-scaled flesh body.

---

## 8. Stage 7 — Wound Escalation Logic

**File**: `WoundService.ApplyWound()` — escalation block

The wound applied to a part is **not simply the base severity** — the prior wound state on that part matters.

```
if baseSeverity == None           → keep existing wound (no change)
if previous >= DeepWound
   AND baseSeverity >= DeepWound  → SEVERED  (two deep hits on same part)
if previous < baseSeverity        → apply baseSeverity directly
if previous < DeepWound           → escalate by 1 level
else                              → cap at DeepWound
```

### Escalation path for a typical orc torso (player hitting DeepWound damage):

| Hit # | Previous wound | Base severity | Resulting wound |
|-------|---------------|---------------|-----------------|
| 1st   | None          | DeepWound     | **DeepWound**   |
| 2nd   | DeepWound     | DeepWound     | **Severed**     |

> **Two consecutive DeepWound hits on the same body part sever it.** Given the 73% torso probability, the 2nd hit has only a ~73% chance of landing on the same torso, making double-torso sequences common. Limb severing requires two very unlucky consecutive hits to the same small part.

### Escalation path for a scratch → cut scenario:

| Hit # | Previous wound | Base severity | Resulting wound |
|-------|---------------|---------------|-----------------|
| 1st   | None          | Scratch       | Scratch         |
| 2nd   | Scratch       | Scratch       | **Cut**         |
| 3rd   | Cut           | Scratch       | **DeepWound**   |
| 4th   | DeepWound     | DeepWound     | **Severed**     |

---

## 9. Stage 8 — Active Bleed Rate per Body Part

**File**: `BodyPartComponent.ActiveBleedRate`

```csharp
WoundSeverity.None      => 0.0
WoundSeverity.Scratch   => 0.0
WoundSeverity.Cut       => 0.003 * BleedRateMultiplier   L/s
WoundSeverity.DeepWound => 0.015 * BleedRateMultiplier   L/s
WoundSeverity.Severed   => 0.05  * BleedRateMultiplier   L/s
```

`BleedRateMultiplier` encodes the biological danger of each part type (high-flow arteries vs. extremities).

### BleedRateMultiplier values by part and species

| Part type   | Human | Elf  | Dwarf | Orc  | OrcBoss |
|-------------|-------|------|-------|------|---------|
| Head        | 1.5   | 1.5  | 1.5   | 1.5  | 1.5     |
| Torso       | 1.5   | 1.3  | 1.8   | **1.8** | 1.8  |
| Upper Arm   | 1.2   | 1.0  | 1.4   | 1.4  | 1.4     |
| Lower Arm   | 1.0   | 0.8  | 1.2   | 1.2  | 1.2     |
| Hand        | 0.5   | 0.4  | 0.6   | 0.6  | 0.6     |
| Finger      | 0.1   | 0.08 | 0.12  | 0.12 | 0.12    |
| Upper Leg   | 2.0   | 1.8  | 2.2   | **2.2** | 2.2  |
| Lower Leg   | 1.8   | 1.5  | 2.0   | **2.0** | 2.0  |
| Foot        | 0.5   | 0.4  | 0.6   | 0.6  | 0.6     |
| Toe         | 0.05  | 0.04 | 0.06  | 0.06 | 0.06    |

### Resulting bleed rates (L/s) for common wound scenarios

| Wound type | Part hit     | Multiplier | L/s    |
|------------|-------------|------------|--------|
| Cut        | Orc Torso   | 1.8        | 0.0054 |
| Cut        | Orc Upper Leg | 2.2      | 0.0066 |
| DeepWound  | Orc Torso   | 1.8        | 0.027  |
| DeepWound  | Orc Upper Leg | 2.2      | 0.033  |
| Severed    | Orc Torso   | 1.8        | 0.09   |
| Severed    | Orc Upper Leg | 2.2      | 0.11   |

---

## 10. Stage 9 — Blood Volume & Drain Tick

**File**: `BleedService.Update()` and `BloodState`

Each frame: `bloodLost = totalBleedRate × deltaSeconds`

`CurrentVolume -= bloodLost`  (clamped to ≥ 0)

`BloodState.BloodVolumePerKg = 0.07 L/kg` — standard mammalian proportion.

### Blood volumes by species

| Species    | Approx. total mass | Blood volume |
|------------|-------------------|--------------|
| Human      | ~55–65 kg         | ~3.9–4.6 L   |
| Elf        | ~45–55 kg         | ~3.2–3.9 L   |
| Dwarf      | ~70–85 kg         | ~4.9–6.0 L   |
| **Orc**    | **~75–80 kg**     | **~5.3–5.6 L** |
| Orc Boss   | ~120–130 kg       | ~8.4–9.1 L   |

### Time to death estimates for an orc (5.5 L blood)

These assume a single wound is the only active bleed source — multiple wounds stack linearly.

| Scenario                                | Total bleed rate | TTD       |
|-----------------------------------------|-----------------|-----------|
| Single Cut to torso                     | 0.0054 L/s      | ~17 min   |
| Single DeepWound to torso (1 hit)       | 0.027 L/s       | ~3.4 min  |
| DeepWound torso + DeepWound upper leg   | 0.060 L/s       | ~1.5 min  |
| Severed torso                           | 0.090 L/s       | ~61 sec   |
| Severed upper leg (×1)                  | 0.110 L/s       | ~50 sec   |
| Severed torso + severed upper leg       | 0.200 L/s       | ~28 sec   |

---

## 11. Stage 10 — Death Detection

**File**: `BleedService.Update()` and `CreatureEntity.ApplyDamage()`

There are two detection points:

1. **Per-frame (primary)** — `BleedService.Update()` called by `MonsterService` each frame for all alive monsters with body parts. When `Blood.IsLethalLoss` becomes true (`CurrentVolume <= 0`), it sets `creature.IsDead = true`, `creature.IsActive = false`, `creature.Health = 0f`, and returns `DeathOccurred = true`. `MonsterService` then sets `m.State = MonsterState.Dead`.

2. **On-hit (secondary safety check)** — `CreatureEntity.ApplyDamage()` also checks `Blood.IsLethalLoss` immediately after applying the wound. This only triggers if a single hit drains all remaining blood to zero simultaneously (practically only possible from very large damage values or near-zero current blood).

> **Important**: `IsLethalLoss` is `CurrentVolume <= 0` — death occurs only when all blood is gone. There is no percentage-based early death threshold.

---

## 12. Stage 11 — Secondary Blood Effects

**File**: `CreatureEntity` (BloodSpeedMultiplier, BloodStrengthMultiplier)

As blood drains, two multipliers degrade linearly:

```csharp
BloodSpeedMultiplier    = Blood.BloodRatio   // 1.0 full → 0.0 dead
BloodStrengthMultiplier = Blood.BloodRatio   // 1.0 full → 0.0 dead
```

At **50% blood remaining** → 50% movement speed and 50% effective strength. This means a wounded creature gradually slows and weakens even before death — creating a natural escalating disadvantage.

The **Health bar** displayed in the UI is also derived from blood:

```
Health = BloodRatio × MaxHealth   (when body parts exist)
```

---

## 13. End-to-End Worked Examples

### Example A: Player attacks an Orc, first hit to torso (most likely)

1. Player raw damage: **25**
2. Surface hardness reduction: `25 / 1.1 = 22.73` effective
3. Hit location: **Torso** (73% probability)
4. Torso mass: **~47.7 kg**
5. ratio = `22.73 / 47.7 = 0.477`
6. 0.477 > CutThreshold(0.30) but < SeveredThreshold(50.0) → **DeepWound**
7. Previous wound: None → escalation: DeepWound is applied directly
8. Bleed rate: `0.015 × 1.8 = 0.027 L/s`
9. TTD from this wound alone: `5.5 / 0.027 = ~204 seconds (~3.4 min)`

### Example B: Player hits same orc torso a second time

1. Steps 1–5 same; ratio = 0.477 → base severity: DeepWound
2. Previous wound: **DeepWound** + base severity ≥ DeepWound → **SEVERED**
3. Bleed rate: `0.05 × 1.8 = 0.09 L/s` (replacing DeepWound rate)
4. TTD from severed torso alone: `5.5 / 0.09 = ~61 seconds`
5. Existing wounds on other parts add to total bleed rate

### Example C: Player hits orc upper leg (7% chance each leg)

1. Player effective damage: 22.73
2. Upper leg mass: **~3.26 kg**
3. ratio = `22.73 / 3.26 = 6.97`
4. 6.97 > 0.30 but < 50.0 → **DeepWound**
5. First hit → DeepWound. Bleed rate: `0.015 × 2.2 = 0.033 L/s`
6. Second consecutive hit on same leg → **Severed**. Bleed rate: `0.05 × 2.2 = 0.11 L/s`

### Example D: Orc hits player (first hit)

1. Orc raw damage: 15
2. Effective damage: `15 / 1.1 = 13.64`
3. Assuming player is a scaled human (~60 kg → blood ~4.2 L)
4. Torso hit (~73%): mass ~25 kg, ratio = `13.64 / 25 = 0.55` → **DeepWound**
5. Bleed rate: `0.015 × 1.5 = 0.0225 L/s`
6. TTD from this wound: `4.2 / 0.0225 = ~187 seconds (~3.1 min)`

---

## 14. Balance Levers Reference Table

All constants and values that directly control combat balance, where they live, and what they affect.

| Lever | Location | Current Value | Effect of increasing | Effect of decreasing |
|-------|----------|--------------|---------------------|---------------------|
| `ScratchThreshold` | `WoundService` | 0.10 | More scratches, fewer cuts | More cuts from light hits |
| `CutThreshold` | `WoundService` | 0.30 | More cuts, fewer deep wounds | More deep wounds from moderate hits |
| `SeveredThreshold` | `WoundService` | **50.00** | Harder one-hit sever | Easier one-hit sever |
| Cut bleed base | `BodyPartComponent` | 0.003 L/s | Faster death from cuts | Cuts more survivable |
| DeepWound bleed base | `BodyPartComponent` | 0.015 L/s | Faster death from deep wounds | Longer fights |
| Severed bleed base | `BodyPartComponent` | 0.05 L/s | Severed = rapid death | Severed less immediately fatal |
| `BleedRateMultiplier` (upper leg) | `InitialSpeciesData` | 2.2 | Leg wounds more deadly | Leg wounds less deadly |
| `BleedRateMultiplier` (torso) | `InitialSpeciesData` | 1.5–1.8 | Torso wounds more deadly | Torso wounds less deadly |
| `BloodVolumePerKg` | `BloodState` | 0.07 L/kg | More blood → longer fights | Less blood → shorter fights |
| `mat_flesh` `StructuralStrength` | `GameDataSeeder` | 0.1 | Less effective damage (÷ 1.x) | More raw damage passes through |
| `BaseDamage` (Orc) | `InitialSpeciesData` | 15.0 | Orc hits harder | Orc hits softer |
| `BaseDamage` (OrcBoss) | `InitialSpeciesData` | 30.0 | Boss hits harder | Boss hits softer |
| `BaseDamage` (Player) | `CreatureEntity` | 25.0 | Player hits harder | Player hits softer |
| `AttackCooldown` (Orc) | `InitialSpeciesData` | 1.2 s | Fewer attacks/min | More attacks/min |
| Body part dimensions | `InitialSpeciesData` | Per species | Heavier parts → lower wound ratios | Lighter parts → higher wound ratios |
| `MinTotalHeight`/`MaxTotalHeight` | `InitialSpeciesData` | Per species | Larger body → more mass → lower ratios | Smaller body → less mass → higher ratios |
| Two-hit sever rule | `WoundService` (line 112) | On by default | N/A | Remove to prevent escalation severing |

---

*Generated from codebase state on branch `ImplementCrafting`.*
