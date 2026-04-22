# Weapon Combat Rework -- Design Document

**Status:** All Phases Complete (W01-W22 Done)  
**Created:** 2025-07-18  
**Last Updated:** 2025-07-22  
**Branch:** ImplementCrafting  
**Principle:** Everything that affects a player must also affect a monster. Combat logic is symmetric.

---

## 1. Summary of Problems (Current State)

The current creature-combat path (`CombatService` -> 9-step `DamagePipelineService`) does not read from
the equipped weapon at all. A parallel 11-step `CombatSwingOrchestrator` used for mining *does* read
weapon data, but is not wired into creature-vs-creature combat. The result is six major gaps:

| # | Gap | Where |
|---|-----|-------|
| G1 | **WeaponType is hardcoded** at call sites (Slashing for player, Blunt for monsters). Never read from weapon parts. | `MonsterService.TryHitPlayer`, `DungeonGameScene` |
| G2 | **Hit chance ignores weapon properties.** Only Dex-based (0.70 + dexDiff*0.02, clamped 25-95%). | `MonsterService.TryHitPlayer` |
| G3 | **Damage comes from species `BaseDamage`**, not from the weapon. | `SpeciesCombatProfile.BaseDamage`, `Character.BaseDamage` |
| G4 | **No weapon durability wear** in creature combat. Only the mining pipeline wears weapons. | `CombatSwingOrchestrator` (mining only) |
| G5 | **WeaponSurfaceHardness always 0.0** for player attacks on monsters. | `MonsterService.TryHitPlayer` |
| G6 | **ArmourResolutionStep.CollectArmourCoverages is a TODO stub** -- armour provides zero protection. | `ArmourResolutionStep` (deferred -- not part of this rework) |

---

## 2. Agreed Design Decisions

These were confirmed by the project owner and are not up for debate.

### 2.1 Part-Based Weapon Type (addresses G1)

Each weapon part (structural AND finishing) carries a `WeaponType` tag set at definition time.

| Part Definition | WeaponType |
|----------------|------------|
| Spear point    | Piercing   |
| Short Blade    | Slashing   |
| Long Blade     | Slashing   |
| Axe head       | Slashing   |
| Hammer head    | Blunt      |
| Pole / Handle  | Blunt      |

During combat a **single striking part is randomly selected** per attack. Selection is weighted by a
per-part **contact weight percentage**. Example for a pole-arm with a hammer and spear tip:

| Part | Contact Weight | Chance |
|------|---------------|--------|
| Hammer head | 40% | 40% |
| Spear point | 40% | 40% |
| Pole (structural) | 20% | 20% |

The selected part's `WeaponType` determines the damage type for that specific attack through the
entire pipeline (penetration modifiers, wound type, tissue depth, etc.).

**Contact weight is fixed per `PartDef`.** When multiple parts exist, weights are normalised to
their sum at runtime. A pole-only weapon (no finishing part) naturally has the pole at 100%.
If a finishing part breaks off and detaches, only remaining parts are candidates -- the weapon
dynamically degrades to lower-potential attacks.

Default contact weight ranges:
- Finishing parts (blade, point, hammer head): 0.8 -- 1.0
- Structural parts (pole, handle): 0.2 -- 0.3

### 2.2 Handling Demand Affects Hit Chance (addresses G2)

A creature wielding a weapon too heavy for them should be poor in combat. The `HandlingDemand`
derived stat (already computed by `DerivedStatsService`) becomes a factor in the hit chance formula.

- `handlingRatio = Strength / HandlingDemand`
- A ratio well below 1.0 (weapon too heavy) reduces hit chance.
- A ratio at or above 1.0 gives no bonus to hit chance (neutral).
- `BloodStrengthMultiplier` (from blood volume ratio) is factored into effective strength for
  both hit chance and damage -- a blood-drained creature fights weaker AND less accurately.

### 2.3 Weapon Length Determines Attack Range (addresses G2 partially)

Currently `AttackRange` is per-species (via `SpeciesCombatProfile`). This changes:

- Attack range is derived from the **weapon's total length** (sum of part heights along the
  structural axis, or a "reach" stat derived from geometry).
- A longer weapon allows the creature to attack from further away.
- Weapon length does NOT increase hit chance -- only range.
- Unarmed attack range is a future feature (see Section 9).
- **A creature with no weapon cannot attack** (current rule, unchanged for now).

### 2.4 Part-Based Damage Adjusted by Strength (addresses G3)

- Damage potential is **per striking part**, not whole-weapon. Precomputed and stored in
  `ItemDerivedStats` as a dictionary of `partId -> potential`.
- Which part is selected to strike (Section 2.1) determines the base damage.
- Creature `Strength` scales the damage multiplicatively (existing formula:
  `rawDamage = partDamagePotential x (Strength / 10.0)`).
- **`BaseDamage` is removed** from `SpeciesCombatProfile` and `CreatureEntity`.
  All damage flows through the weapon system.

### 2.5 Bidirectional Durability Wear (addresses G4, G5)

Weapon durability wear factors **both** the striking part's material hardness and the target's
surface material hardness. `StructuralStrength` from `MaterialProps` is the hardness proxy
(consistent with the mining pipeline).

| Scenario | Weapon Wear |
|----------|-------------|
| Hard weapon vs soft target | Minimal wear on weapon |
| Soft weapon vs hard armour | Heavy wear on weapon |
| Matched hardness | Moderate wear on both sides |

The `DurabilityService` already has `targetHardness` in its wear formula. This rework ensures:
1. The creature combat pipeline actually calls `DurabilityService` (post-pipeline step).
2. `WeaponSurfaceHardness` is populated from the striking part's material `StructuralStrength`.
3. Target hardness is read from the defender's body material `StructuralStrength`.
4. Armour material hardness is deferred until the armour system is implemented (see Section 9).

The two pipelines remain separate:
- **9-step DamagePipelineService** -- biological damage (wounds, tissues, organs). Gains a
  post-pipeline durability wear call.
- **11-step CombatSwingOrchestrator** -- tile/object damage (mining). Unchanged.

### 2.6 Fractures -- Deferred

Fracture mechanics are explicitly out of scope. The existing stress/cascade system remains as-is.

### 2.7 Symmetry

All the above applies identically to player and monster. Both use the same:
- Part-based weapon type selection
- Hit chance formula (with handling demand and blood strength)
- Weapon-length-derived attack range
- Part-based damage scaled by strength
- Bidirectional durability wear

A single `CombatAttackBuilder` service in `CoreGameEngine\Combat\` builds `AttackDefinition`
from weapon data. Both player and monster attack paths call this service. This enforces symmetry
and keeps weapon logic out of GraphicsEngine.

### 2.8 Blood Strength Affects Combat

`BloodStrengthMultiplier` (already on `ICreatureStats`, derived from blood volume ratio) feeds
into effective strength for both hit chance and damage. A creature that has bled heavily:
- Deals less damage (lower effective Strength in damage formula)
- Is less accurate (lower effective Strength in handling ratio)

---

## 3. Change Tracker

Each row is a discrete unit of work. Implementation order is roughly top-to-bottom but some
items can be parallelised.

### Phase 1 -- Data Model (no behaviour change)

| ID | Change | Files Impacted | Status |
|----|--------|---------------|--------|
| W01 | Add `WeaponType` field to `PartDef` | `PartDef.cs`, `PartAuthoringDefinition.cs`, `PartDefinitionDto.cs`, `PartLibraryStorage.cs` | **Done** |
| W02 | Add `ContactWeight` (double, 0-1) field to `PartDef` | Same as W01 | **Done** |
| W03 | Populate `WeaponType` and `ContactWeight` on all existing part definitions in `StubPartDefinitionService.InitializeSampleParts` | `StubPartDefinitionService.cs` | **Done** |
| W04 | Add `WeaponReach` and per-part `DamagePotentialByPart` to `ItemDerivedStats` | `DerivedModels.cs` | **Done** |

### Phase 2 -- Core Services

| ID | Change | Files Impacted | Status |
|----|--------|---------------|--------|
| W05 | Create `CombatContactPartSelector` -- weighted random selection of striking part | **NEW** `CoreGameEngine\Combat\CombatContactPartSelector.cs` | **Done** |
| W06 | Compute per-part `DamagePotential` in `DerivedStatsService` | `DerivedStatsService.cs` | **Done** |
| W07 | Compute `WeaponReach` from weapon geometry in `DerivedStatsService` | `DerivedStatsService.cs` | **Done** |
| W08 | Create `CombatAttackBuilder` -- builds `AttackDefinition` from weapon data + contact part selection | **NEW** `CoreGameEngine\Combat\CombatAttackBuilder.cs` | **Done** |

### Phase 3 -- Wire into Combat

| ID | Change | Files Impacted | Status |
|----|--------|---------------|--------|
| W09 | Rework hit chance formula: include `HandlingDemand` and `BloodStrengthMultiplier` | `MonsterService.cs`, `HitChanceCalculator.cs` (NEW), `DungeonGameScene.cs` | **Done** |
| W10 | Replace `AttackRange` source: weapon-derived (`WeaponReach`) | `MonsterService.cs` (GetWeaponReach, TryPlayerAttackMonster) | **Done** |
| W11 | Deprecate `BaseDamage` from `SpeciesCombatProfile`, `CreatureEntity` — field retained for backward compat | `SpeciesCombatProfile.cs`, `MonsterBudget.cs`, `MonsterAI.cs` | **Done** |
| W12 | Wire `DurabilityService.ApplyWear` into creature combat (post-pipeline) | `CombatService.cs`, `CombatAttackBuilder.cs` (WeaponId added to result) | **Done** |
| W13 | Populate `WeaponSurfaceHardness` from striking part material in `CombatAttackBuilder` | `CombatAttackBuilder.cs` (part of W08) | **Done** |
| W14 | Read target surface hardness from defender body material `StructuralStrength` | `CombatService.cs` (ApplyWeaponWear uses target.SurfaceHardness) | **Done** |

### Phase 4 -- Weapon Variety and Generation

| ID | Change | Files Impacted | Status |
|----|--------|---------------|--------|
| W15 | Add new part definitions: `finish_hammer_head`, `finish_mace_head` (Blunt finishing parts) | `StubPartDefinitionService.cs` | **Done** |
| W16 | Expand `MonsterWeaponGenerator` for full weapon variety (all type combos, short/long, dual-head) | `MonsterWeaponGenerator.cs` | **Done** (all 6 finishing parts; 25% dual-head chance; Major anchor collection) |
| W17 | Create hardcoded `DefaultWeaponCatalog` for player starting weapons (covers all scenarios) | **NEW** `CoreGameEngine\Items\DefaultWeaponCatalog.cs` | **Done** (8 archetypes: ShortSword, LongSword, Axe, Spear, Hammer, Mace, Halberd, WarHammer) |
| W18 | Wire `DefaultWeaponCatalog` as fallback when no save file exists | `CharacterSelectionController.cs` (SeedStartingWeapon) | **Done** (SeedStartingWeapon refactored to use DefaultWeaponCatalog.BuildDefault) |

### Phase 5 -- Retire and Spec

| ID | Change | Files Impacted | Status |
|----|--------|---------------|--------|
| W19 | Retire `RandomActiveContactResolver` (replaced by `CombatContactPartSelector`) | `RandomActiveContactResolver.cs`, `IImpactResolver.cs` consumers | **Done** (deleted RandomActiveContactResolver; CombatContactPartSelector now implements IImpactResolver) |
| W20 | Remove hardcoded `AttackDefinition` construction from `MonsterService` and `DungeonGameScene` | `MonsterService.cs`, `DungeonGameScene.cs` | **Done** (replaced with CombatAttackBuilder; fallback kept for unarmed) |
| W21 | Update `CoreCombat.md` spec | Spec file | **Done** (added creature combat pipeline, CombatAttackBuilder, HitChanceCalculator, post-pipeline durability, resolved BaseDamage question) |
| W22 | Update `WeaponMechanics.md` spec | Spec file | **Done** (added ContactWeight selection, part-based properties, weapon archetypes, resolved ImpactResolver question) |

---

## 4. Detailed Design Notes

### 4.1 Contact Part Selection (W05)

The existing `RandomActiveContactResolver` uses a heuristic (string matching on part definition IDs
like "blade", "point", "head") and selects uniformly. This is **retired** and replaced by a
**weighted selection** using the new `ContactWeight` field on `PartDef`.

**Algorithm:**
1. Gather all parts currently in the weapon (parts that have detached are gone).
2. Look up each part's `PartDef.ContactWeight`.
3. Sum all weights; generate a random value in `[0, totalWeight)`.
4. Walk parts accumulating weight until the random value is covered -- that part strikes.
5. Read the selected part's `PartDef.WeaponType` -- this becomes the attack's `WeaponType`.
6. Read the selected part's material `StructuralStrength` -- this becomes `WeaponSurfaceHardness`.
7. Read the selected part's precomputed `DamagePotential` from `ItemDerivedStats.DamagePotentialByPart`.

**Dynamic degradation:** If the hammer head breaks off a pole-hammer, only the pole remains.
The pole's contact weight (0.2) normalises to 100%. Damage type shifts to Blunt (pole), damage
potential drops significantly. The weapon becomes a poor stick -- exactly as expected.

### 4.2 Per-Part Damage Potential (W06)

Currently `DamagePotential` is whole-weapon: `edgeMass + (totalMass x leverage)`. The rework
computes per-part potential and stores it in `ItemDerivedStats.DamagePotentialByPart`.

**Formula per part:**
```
partLeverage    = distance from part centre to weapon centre-of-mass / 100.0
partDamage      = partMass x max(0.25, partLeverage) x (1 + aqEdgePrecisionBonus)
```

Where `partLeverage` is derived from the part's distance from the grip / center of mass.
A heavy blade far from the handle has high potential; a handle close to the grip has low potential.

The whole-weapon `DamagePotential` is retained as the maximum of all per-part potentials (for
display / tooltip purposes).

### 4.3 Weapon Reach (W07)

Derive from weapon geometry:
```
weaponReach = sum of part heights along the structural chain from root to furthest leaf
```
Convert from pixel-space to tile-space (divide by ~50, the approximate pixels-per-tile).
Add to `ItemDerivedStats` as `WeaponReach` (double, in tile units).

The creature's effective attack range = `weaponReach` from their equipped weapon.
If no weapon is equipped, the creature cannot attack (for now -- see Section 9).

### 4.4 Hit Chance Rework (W09)

Current formula (MonsterService): `hitChance = 0.70 + (dexDiff * 0.02)`, clamped `[0.25, 0.95]`

**New formula:**
```
effectiveStr    = Strength x BloodStrengthMultiplier
handlingRatio   = effectiveStr / weaponHandlingDemand
handlingPenalty = clamp(handlingRatio, 0.3, 1.0)
baseHitChance   = 0.70 + (dexDiff * 0.02)
finalHitChance  = clamp(baseHitChance x handlingPenalty, 0.10, 0.95)
```

Notes:
- `handlingPenalty` caps at 1.0 -- a weapon you can easily handle does not make you *more*
  accurate, it just does not penalise you.
- Lower clamp drops to 0.10 (from 0.25) to reflect truly unusable weapons.
- `BloodStrengthMultiplier` means a blood-drained creature struggles to control the weapon.
- This applies identically to player and monster attacks via `CombatAttackBuilder`.

### 4.5 Bidirectional Durability (W12, W13, W14)

The existing `DurabilityService.ApplyWear` formula:
```
wear = BaseWearPerSwing x impactSeverity x targetHardness / (materialDurability x mqMultiplier)
```

This naturally handles the bidirectional intent:
- `targetHardness` high + weapon `materialDurability` low = high wear (soft weapon vs hard target).
- `targetHardness` low + weapon `materialDurability` high = low wear (hard weapon vs soft target).

**Integration point:** After the 9-step damage pipeline resolves in `CombatService`:
1. Call `DurabilityService.ApplyWear` on the attacker's weapon.
2. `targetHardness` = defender's body material `StructuralStrength`.
3. `impactSeverity` = derived from the `DamagePacket.StrikeIntensity`.
4. The striking part (from W05) is the contact part for BFS propagation.

### 4.6 Removing BaseDamage (W11)

`SpeciesCombatProfile.BaseDamage`, `CreatureEntity.BaseDamage`, `CharacterDto.BaseDamage`, and
`SaveGameDocument.BaseDamage` are all removed. All damage flows through:
```
rawDamage = partDamagePotential x (effectiveStr / 10.0)
```
Where `effectiveStr = Strength x BloodStrengthMultiplier`.

Consumers of `BaseDamage` will be found via compiler errors after removal and redirected to
the weapon-based pipeline.

### 4.7 CombatAttackBuilder (W08)

**New service:** `CoreGameEngine\Combat\CombatAttackBuilder`

**Responsibilities:**
1. Accept attacker (`ICreatureStats`), weapon (`ItemInstance`), definitions (`IDefinitionStore`),
   derived stats (`ItemDerivedStats`), random source.
2. Call `CombatContactPartSelector` to pick the striking part.
3. Look up striking part's `WeaponType`, `StructuralStrength`, and per-part `DamagePotential`.
4. Compute `RawDamage = partDamagePotential x (effectiveStr / 10.0)`.
5. Compute `StrikeIntensity` from strength and weapon mass.
6. Build and return `AttackDefinition`.

Both `MonsterService.TryHitPlayer` and the player attack code in `DungeonGameScene` call this
single service. The hardcoded `AttackDefinition` construction is removed from both sites.

### 4.8 Weapon Variety (W15, W16, W17)

#### New Part Definitions (W15)

Currently there are no Blunt finishing parts. Add:
- `finish_hammer_head` -- Blunt, high ContactWeight, wide/short
- `finish_mace_head` -- Blunt, high ContactWeight, medium dimensions

#### Monster Weapon Generator Expansion (W16)

`MonsterWeaponGenerator` currently picks from a small fixed set. Expand to cover:

| Weapon Archetype | Structural | Finishing | Damage Types |
|-----------------|------------|-----------|-------------|
| Dagger | Handle | Short Blade | Slashing/Blunt |
| Sword | Handle | Long Blade | Slashing/Blunt |
| Spear | Long Pole | Spear Point | Piercing/Blunt |
| Hammer | Handle | Hammer Head | Blunt/Blunt |
| Mace | Handle | Mace Head | Blunt/Blunt |
| Axe | Handle | Axe Head | Slashing/Blunt |
| Halberd | Long Pole | Axe Head | Slashing/Blunt |
| Pike | Long Pole | Spear Point | Piercing/Blunt |
| War Hammer | Long Pole | Hammer Head | Blunt/Blunt |
| Dual-Head Pole | Long Pole | Hammer Head + Spear Point | Blunt/Piercing/Blunt |

Material variety already exists (iron, copper, bronze). Monster tier could influence which
archetypes and materials are available.

#### Default Player Weapon Catalog (W17)

A hardcoded `DefaultWeaponCatalog` provides a standard set of starting weapons for the player
when no save file exists. This set covers the same archetypes as the monster generator table
above, giving the player one of each type to experiment with. These are real `ItemInstance`
objects built programmatically (same path as `MonsterWeaponGenerator`).

---

## 5. Resolved Design Questions

All original open questions have been answered. Decisions are recorded here for reference.

| # | Question | Decision |
|---|----------|----------|
| Q1 | Unarmed attacks when no weapon | Creature cannot attack without a weapon (current behaviour). Natural weapons (fists, claws, teeth) are a **future feature** (Section 9). |
| Q2 | ContactWeight fixed or contextual | **Fixed per PartDef.** Normalised at runtime. A single-part weapon naturally gets 100%. |
| Q3 | Attack range for unarmed | Unarmed attack range is a **future feature** linked to arm length (Section 9). For now, no weapon = no attack. |
| Q4 | Where does attack builder live | **New `CombatAttackBuilder`** in `CoreGameEngine\Combat\`. Single service for player and monster. |
| Q5 | Per-part damage precomputed or on-demand | **Precomputed.** Stored in `ItemDerivedStats.DamagePotentialByPart`. |
| Q6 | Armour wear from weapon strikes | **Deferred.** Added to future enhancements (Section 9). Weapon rework uses body material hardness. |
| Q7 | What stat is hardness | **`StructuralStrength`** from `MaterialProps`. Consistent with mining pipeline. |
| Q8 | Merge the two pipelines | **Keep separate.** Creature pipeline gains post-pipeline durability call. Mining pipeline unchanged. |

---

## 6. Implementation Approach (Phased Order)

**Phase 1 -- Data Model** (no behaviour change yet):
1. W01: Add `WeaponType` to `PartDef` + authoring + DTO + storage
2. W02: Add `ContactWeight` to `PartDef` + authoring + DTO + storage
3. W03: Populate on all existing definitions (sample parts)
4. W04: Add `WeaponReach` and `DamagePotentialByPart` to `ItemDerivedStats`
5. W15: Add new Blunt finishing part definitions (hammer head, mace head)

**Phase 2 -- Core Services:**
6. W05: `CombatContactPartSelector` (weighted part selection)
7. W06: Per-part `DamagePotential` computation
8. W07: `WeaponReach` computation
9. W08: `CombatAttackBuilder`

**Phase 3 -- Wire into Combat:**
10. W09: Hit chance formula rework
11. W10: Attack range from weapon
12. W11: Remove `BaseDamage`
13. W12-W14: Durability wear in creature combat

**Phase 4 -- Weapon Variety:**
14. W16: Expand `MonsterWeaponGenerator`
15. W17-W18: `DefaultWeaponCatalog` for player starting weapons

**Phase 5 -- Retire and Spec:**
16. W19: Retire `RandomActiveContactResolver`
17. W20: Remove hardcoded `AttackDefinition` construction
18. W21-W22: Spec updates

---

## 7. Files Reference

Key files that will be modified or created:

| File | Role |
|------|------|
| `CoreGameEngine\Items\Definitions\PartDef.cs` | Add WeaponType, ContactWeight |
| `CoreGameEngine\Items\Definitions\PartAuthoringDefinition.cs` | Add WeaponType, ContactWeight + map to PartDef |
| `CoreGameEngine\Items\Persistence\Dto\PartLibraryDto.cs` | Add WeaponType, ContactWeight to DTO |
| `CoreGameEngine\Items\Persistence\PartLibraryStorage.cs` | Serialize/deserialize new fields |
| `CoreGameEngine\Items\Definitions\StubPartDefinitionService.cs` | Populate new fields on sample parts, add hammer/mace parts |
| `CoreGameEngine\Items\Derived\DerivedModels.cs` | Add WeaponReach, DamagePotentialByPart |
| `CoreGameEngine\Items\Derived\DerivedStatsService.cs` | Compute reach, per-part damage |
| `CoreGameEngine\Combat\AttackDefinition.cs` | May gain striking part ID field |
| `CoreGameEngine\Combat\CombatService.cs` | Wire durability wear post-pipeline |
| `CoreGameEngine\Combat\DamagePacket.cs` | Already carries WeaponType -- no change expected |
| `CoreGameEngine\Combat\WeaponType.cs` | Enum -- no change expected |
| `CoreGameEngine\Combat\CombatContactPartSelector.cs` | **NEW** -- weighted part selection |
| `CoreGameEngine\Combat\CombatAttackBuilder.cs` | **NEW** -- builds AttackDefinition from weapon |
| `CoreGameEngine\Items\DefaultWeaponCatalog.cs` | **NEW** -- hardcoded player starting weapons |
| `CoreGameEngine\Monsters\MonsterService.cs` | Use CombatAttackBuilder, rework hit chance |
| `CoreGameEngine\Monsters\MonsterInstance.cs` | AttackRange becomes weapon-derived |
| `CoreGameEngine\Monsters\MonsterWeaponGenerator.cs` | Expand weapon variety, ensure new fields |
| `CoreGameEngine\Physical\Species\SpeciesCombatProfile.cs` | Remove BaseDamage |
| `CoreGameEngine\Physical\CreatureEntity.cs` | Remove BaseDamage |
| `CoreGameEngine\Items\Persistence\Dto\CharacterDto.cs` | Remove BaseDamage |
| `CoreGameEngine\Models\SaveGameDocument.cs` | Remove BaseDamage |
| `CoreGameEngine\Items\Combat\DurabilityService.cs` | Already exists -- called from new path |
| `CoreGameEngine\Items\Combat\RandomActiveContactResolver.cs` | Retired (replaced by CombatContactPartSelector) |
| `GraphicsEngine\Scenes\DungeonGameScene.cs` | Use CombatAttackBuilder instead of hardcoded |

---

## 8. Resolved Remaining Questions

| # | Question | Decision |
|---|----------|----------|
| RQ1 | Augment parts in contact selection | **No.** Augments never participate in contact selection. Augments will modify a part's properties in the future (see F6). |
| RQ2 | Part detachment during combat | **Yes.** Recompute `ItemDerivedStats` after any detachment event. Next attack naturally uses only remaining parts. |
| RQ3 | Pixel-to-tile conversion for weapon reach | **1 tile = 50px.** Direct correlation: a 50px weapon spans 1 tile. Long Pole (200px) + Spear Point (40px) = 240px = 4.8 tiles reach. |

---

## 9. Future Enhancements

These are explicitly out of scope for the current rework but documented for future reference.

### F1: Natural Weapons (Unarmed Combat)

Creatures should be able to fight with fists, feet, claws, teeth, and head when unarmed.
Each species would define a set of natural weapon profiles:

| Body Part | WeaponType | Reach | Damage Potential |
|-----------|-----------|-------|-----------------|
| Fist | Blunt | Short (arm length) | Low |
| Foot/Kick | Blunt | Short | Medium |
| Head/Headbutt | Blunt | Very short | Medium-High |
| Claws | Slashing | Short | Medium |
| Teeth/Bite | Piercing | Very short | Medium |

Natural weapons would not degrade. Unarmed attack range would derive from arm/leg length
in the species body definition.

### F2: Unarmed Attack Range

Linked to F1. When no weapon is equipped, the creature's attack range would be derived from
body part reach (arm length, leg length for kicks). This requires the species body system to
expose limb dimensions.

### F3: Armour Durability Wear from Weapon Strikes

When the armour system is implemented (`CollectArmourCoverages` stub is completed), armour
should also take durability wear when struck. The wear formula is symmetric:
- Hard weapon vs soft armour = heavy armour wear
- Soft weapon vs hard armour = heavy weapon wear, minimal armour wear

### F4: Fracture Mechanics

Weapon parts could fracture under extreme stress before fully detaching. Fractured parts
would have reduced effectiveness (lower damage potential, chance of shattering on next hit).

### F5: Weapon-Type-Specific Combat Augments

Augment parts (spikes, reinforcement plates) could contribute to combat:
- Spike augments add a small Piercing damage component
- Reinforcement augments reduce durability wear
- Gem augments provide magical effects on hit

### F6: Augment Property Modification

Augments should modify the properties of the part they are attached to rather than
participating directly in contact selection. For example:
- A weight augment increases the part's mass (and therefore damage potential)
- A sharpening stone augment increases the part's effective edge precision
- A reinforcement plate increases the part's structural strength
- A magical gem adds elemental effects to the part's attacks

This keeps augments as modifiers rather than independent combat participants.

---

## 10. Revision History

| Date | Change |
|------|--------|
| 2025-07-18 | Initial draft from analysis session |
| 2025-07-18 | Resolved all 8 open questions. Added blood strength integration, weapon variety plan, default weapon catalog, future enhancements section. Status: Ready for Implementation. |
| 2025-07-18 | Resolved RQ1-RQ3. Augments never in contact selection (F6 added for future property modification). Part detachment triggers derived stats recompute. Pixel-to-tile ratio = 50px/tile. Implementation begun. |
| 2025-07-19 | **Phase 1 & 2 complete.** W01-W08 and W15 implemented. Data model extended (CombatDamageType, ContactWeight on PartDef with full persistence chain). DerivedStatsService computes per-part PartCombatProfile and WeaponReachTiles. CombatContactPartSelector (weighted selection) and CombatAttackBuilder (builds AttackDefinition from weapon+attacker) created. All existing tests pass. |
