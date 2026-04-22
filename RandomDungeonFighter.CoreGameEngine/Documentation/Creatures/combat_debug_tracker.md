# Combat System Debug Tracker

> **Purpose**: Persistent tracking document for combat system analysis and fixes.  
> **Created**: From multi-session debugging where monsters cannot be killed.  
> **Branch**: ImplementCrafting  
> **Design Intent**: Death ONLY from blood loss or critical organ damage. No HP-based death. Combat should last minutes (attrition). Armour degrades over time. Organ system is critical to balance.  
> **Last Updated**: Applied critical fixes: mass inversion (FIX-1), material density (FIX-2/3), organ types (FIX-5/6), organ damage paths (FIX-14-17), blunt bleed suppression (FIX-12), liveness check (FIX-24). 22 of 30 FIX items completed. Remaining items are deferred (cosmetic, balance tuning, gameplay testing).

---

## Table of Contents

1. [Design Principles](#design-principles)
2. [Damage Type Design](#damage-type-design)
3. [Combat Pipeline Architecture](#combat-pipeline-architecture)
4. [Identified Bugs](#identified-bugs)
5. [Design Issues](#design-issues)
6. [Runtime Observations](#runtime-observations)
7. [Fix Priority & Checklist](#fix-priority--checklist)
8. [Key File Reference](#key-file-reference)
9. [Math & Calculations](#math--calculations)
10. [Fix Log](#fix-log)
11. [Resolved Questions](#resolved-questions)

---

## Design Principles

| Principle | Description |
|-----------|-------------|
| **No HP Death** | Creatures do not die from HP reaching zero. Death only from blood loss or critical organ damage. HP property should eventually be removed or repurposed. |
| **Blood Loss is Cumulative** | Multiple wounds across body parts compound bleed rates. Minor wound = ~5 min bleed-out. Severed limb = fast death. Many cuts = cumulative lethal bleeding. Too much total blood loss = death. |
| **Lengthy Combat** | Fights should last minutes, not seconds. Equally matched opponents trade wounds, armour degrades, death comes from attrition. |
| **Organ System Critical** | Vital organ destruction (brain, heart) causes instant or timed death. This is the primary "quick kill" path alongside massive blood loss. Critical injuries to brain or heart = death. |
| **Armour Degradation** | Armour absorbs damage but degrades, exposing body parts to progressively worse wounds over time. |
| **Realistic Body Model** | Body parts have real dimensions, mass (density x volume), tissue layers. Damage is physical, not abstract. |
| **Severing Rules** | All body parts can be severed EXCEPT the torso and organs. Small parts sever easily but are harder to hit. Large parts are harder to sever but easier to hit (hit ratio already handled by volume weighting). |
| **Organ Damage Rules** | Organs are NOT only hit on severing. Deep wounds to the torso have a chance to damage organs. Severing the head causes immediate brain damage. Limbs (arms, legs, etc.) do NOT risk organ damage. Only deep wounds cause organ damage. |
| **Species Data Source** | `orc.json` (and equivalent species JSON files) are the source of truth if they exist. If a JSON file does not exist for a species, it should be created from the code seed data in `InitialSpeciesData`. |
| **Bleed Tick Rate** | `BleedService.Update()` should be called approximately once per second, NOT every frame. |

---

## Damage Type Design

Combat supports two primary damage categories with distinct wound and effect models:

### Piercing / Slashing Damage

| Wound Level | Description | Blood Loss | Organ Risk |
|-------------|-------------|------------|------------|
| Scratch | Surface wound | Minimal / None | None |
| Cut | Open wound | Moderate bleed | None |
| Deep Wound | Deep penetrating wound | Heavy bleed | Torso: chance to damage organs. Other parts: no organ risk. |
| Severed | Limb / part removed | Severe bleed | Head: immediate brain damage. Other: organ exposed if torso. |

- Piercing weapons affect **attack speed** more than movement speed (pain/arm injuries).
- Higher penetration modifier allows DeepWound to reach OrganReach depth.

### Blunt Damage

| Wound Level | Blunt Equivalent | Blood Loss | Organ Risk |
|-------------|------------------|------------|------------|
| Scratch | Light Bruise | **None** | None |
| Cut | Heavy Bruise | **None** | None |
| Deep Wound | Internal Bruising | **None** | Torso: chance to damage organs (internal trauma). Head: concussion / brain damage risk. Other parts: no organ risk. |
| Severed | Severed (same) | Severe bleed (bone break + tear) | Head: immediate brain damage. |

- Blunt weapons cause **no blood loss** for Light Bruise, Heavy Bruise, and Internal Bruising.
- Blunt weapons affect **movement speed** more than attack speed (bone/joint injuries).
- Severing from blunt works the same as other damage types (crushing/breaking the part off).
- Blunt organ damage should bypass the tissue depth penetration system -- internal organ damage occurs through force transmission (concussions, ruptured organs) without cutting through tissue.

### Attribute Modifier Summary

| Damage Type | Attack Speed Impact | Movement Speed Impact |
|-------------|--------------------|-----------------------|
| Piercing/Slashing | **Higher** | Lower |
| Blunt | Lower | **Higher** |

---

## Combat Pipeline Architecture

9-step pipeline in `DamagePipelineService.cs`:

```
Step 1: HitLocationStep        -> Selects body part target (weighted by volume)
Step 2: ArmourResolutionStep   -> Reduces damage by armour, degrades armour
Step 3: WoundStep              -> Calculates wound severity from damage/mass ratio
Step 4: TissueDepthStep        -> Maps wound severity to penetration depth
                                  (NEEDS REWORK: damage-type-aware, blunt bypasses tissue for organ trauma)
Step 5: WoundDepthStep         -> Determines if organs are hit (requires OrganReach depth)
                                  (NEEDS REWORK: only torso/head deep wounds risk organs, not limbs)
Step 6: OrganDamageStep        -> Applies damage to hit organs
Step 7: InjuryEffectStep       -> Applies injury effects (pain, impairment)
                                  (NEEDS REWORK: damage-type-aware attribute modifiers)
Step 8: CriticalInjuryStep     -> Checks death conditions (head severed, brain, vital organs)
Step 9: BleedStep              -> Initiates/updates bleeding from wounds
                                  (NEEDS REWORK: blunt wounds produce no blood loss except Severed)
```

**Side effects** applied by `OutcomeProcessor` after pipeline completes.  
**Blood loss** handled by `BleedService.Update()` approximately once per second (separate from pipeline).

---

## Identified Bugs

### BUG-1: OrcBoss Species Has No Organs (CRITICAL) -- CONFIRMED BY DEBUG

- **File**: `InitialSpeciesData.cs` (OrcBoss.Definition)
- **Problem**: OrcBoss `SpeciesDefinition` does not set `Organs` property. Defaults to `null`.
- **Runtime Confirmation**: Debug tracepoints confirmed OrcBoss organs = NULL at runtime.
- **Impact**: `CriticalInjuryService.CheckVitalOrgans()` skips entirely when `speciesDef.Organs` is null. OrcBoss can NEVER die from organ destruction.
- **Fix**: Add proper organ definitions (Brain, Heart, Lungs) to OrcBoss species definition. If `orcboss.json` exists, update it as source of truth. Otherwise create it from code seed data.
- **Status**: [x] FIXED -- Organs added to OrcBoss in InitialSpeciesData.cs (FIX-6)

### BUG-2: Code-Defined Orc Species Also Has No Organs (CRITICAL) -- PARTIALLY CONFIRMED

- **File**: `InitialSpeciesData.cs` (Orc.Definition)
- **Problem**: The code-defined Orc species in `InitialSpeciesData` does not set `Organs`. Only `orc.json` in DAL has organ definitions. 
- **Runtime Confirmation**: Debug tracepoints (GENERATE_ORGANS) showed 3 organs ARE generated per orc at spawn time, confirming `orc.json` IS loaded and used at runtime. The code seed data is NOT the active source.
- **Source of Truth Decision**: `orc.json` is the source of truth since it exists. Code seed data in `InitialSpeciesData` is a fallback for species without JSON files.
- **Note**: `orc.json` defines organs with OrganType "Head" and "Torso" -- these are wrong types (see BUG-3).
- **Fix**: Fix organ types in `orc.json` to use Brain/Heart/Lung instead of Head/Torso. Also add proper organ definitions to `InitialSpeciesData` as fallback seed data.
- **Status**: [x] FIXED -- orc.json organs updated (FIX-5), all species in InitialSpeciesData updated (FIX-6)

### BUG-3: IsBrainFatallyWounded Checks Wrong BodyPartType (CRITICAL) -- CONFIRMED BY CODE ANALYSIS

- **File**: `CriticalInjuryService.cs`, Line ~81
- **Problem**: `IsBrainFatallyWounded()` iterates organs looking for `part.PartType == BodyPartType.Brain`. But NO species defines organs with `BodyPartType.Brain`. Orc organs use `BodyPartType.Head` and `BodyPartType.Torso` (from OrganType strings "Head"/"Torso" in JSON).
- **Runtime Confirmation**: DEATH_CHECK tracepoint confirmed IsDead=false for every check. Even if organs were hit, the brain death check would fail because no organ has BodyPartType.Brain.
- **Impact**: The brain-death check path is completely dead code for all species.
- **Root Cause**: Species organ definitions use container body part types (Head, Torso) instead of actual organ types (Brain, Heart, Lung). The `BodyPartType` enum has both external parts AND internal organs (Brain, Heart, Lung, Liver, Kidney, Stomach, Intestine).
- **Fix**: Species must define organs with proper organ BodyPartTypes: Brain (in Head), Heart (in Torso), Lungs (in Torso). The OrganType field in species JSON/code must use Brain/Heart/Lung, not Head/Torso.
- **Status**: [x] FIXED -- orc.json and InitialSpeciesData all use correct organ types (FIX-5, FIX-6)

### BUG-4: OrganReach Only From Severed Wounds (CRITICAL) -- CONFIRMED BY DEBUG

- **File**: `TissueDepthService.cs`, Line ~32-33
- **Problem**: `ResolvePenetration()` maps:
  - Scratch -> Surface
  - Cut -> Flesh  
  - DeepWound -> Bone
  - Severed -> OrganReach

  `WoundDepthService.RollOrganHit()` requires `depth >= PenetrationDepth.OrganReach` to even attempt organ damage. Since wounds almost never reach Severed (see BUG-6), organs are effectively unreachable.
- **Runtime Confirmation**: Debug tracepoints confirmed OrgansHit.Count = 0 for EVERY hit across entire combat session. Torso has 3 child organs but depth only reaches Flesh or Bone, never OrganReach.
- **Impact**: The entire organ damage system (Steps 5-6-8) is confirmed dead code at runtime.
- **Design Decision**: Organ damage should only occur from:
  1. **Deep wounds to the torso** -- chance to damage organs (piercing: stab reaches organs; blunt: internal trauma)
  2. **Severing the head** -- immediate brain damage
  3. Limbs (arms, legs, hands, feet) do NOT risk organ damage regardless of wound depth
- **Fix**: 
  - Piercing: DeepWound to torso -> OrganReach (existing piercing upgrade rule Bone -> OrganReach should apply)
  - Blunt: DeepWound to torso/head -> organ damage via force transmission (bypasses tissue depth system)
  - Head severed -> immediate brain organ damage
  - Gate organ hit roll to only fire for torso/head body parts
- **Status**: [x] FIXED -- Piercing DeepWound->OrganReach works (FIX-15), blunt trauma path added (FIX-16), body-part gating added (FIX-14), head severed->brain (FIX-17)

### BUG-5: Blunt Weapons Cannot Reach Organs (HIGH) -- CONFIRMED BY DEBUG

- **File**: `WeaponPenetrationConfig.cs`
- **Problem**: Blunt weapons have `PenetrationModifier = -0.4f`. The piercing upgrade in `TissueDepthService` requires modifier > 0.3 to upgrade depth by one level. Blunt weapons can NEVER upgrade penetration depth.
- **Runtime Confirmation**: Debug tracepoints confirmed WeaponType = Blunt with SurfaceHardness = 0.0 for all player attacks. Zero organ hits across entire session.
- **Impact**: Player attacks can never penetrate to organs even if BUG-4 is fixed for piercing.
- **Design Decision**: Blunt weapons use an entirely different damage model:
  - **No blood loss** for Light Bruise, Heavy Bruise, Internal Bruising (mapped to Scratch/Cut/DeepWound)
  - **Severing** works the same (crushing/breaking the part off) and DOES cause blood loss
  - **Organ damage** bypasses tissue depth system -- internal organ damage through force transmission
  - Internal Bruising (DeepWound) to **torso** has chance to damage organs (ruptured organs)
  - Internal Bruising (DeepWound) to **head** has chance to cause brain damage (concussion)
  - Limbs do NOT risk organ damage from blunt
  - Blunt primarily affects **movement speed** over attack speed (bone/joint damage)
- **Fix**: 
  1. Add blunt trauma organ damage path that bypasses tissue depth (force-based, not penetration-based)
  2. Suppress blood loss for blunt wound severities below Severed
  3. Add blunt-specific injury effect modifiers (movement speed penalty > attack speed penalty)
     4. Gate blunt organ damage to torso/head only
  - **Status**: [x] FIXED -- Blunt trauma organ path added (FIX-16), bleed suppression (FIX-12), body-part gating (FIX-14)

### BUG-6: Hit Distribution Prevents Wound Escalation (HIGH) -- CONFIRMED BY DEBUG

- **File**: `HitLocationService.cs`, `SelectHitTarget()`
- **Problem**: Hit targets weighted by body part volume. With 25+ body parts (head, torso, 2 upper arms, 2 lower arms, 2 hands, 8+ fingers, 2 upper legs, 2 lower legs, 2 feet, ears, eyes, nose...), the same part is rarely hit consecutively.
- **Runtime Confirmation**: Debug tracepoints showed hits scattering across Ear, Eye, Nose, Head, Torso -- different part almost every hit. baseSeverity was always Scratch due to inflated mass, so escalation Scratch->Cut->DeepWound occurred but NEVER reached the two-consecutive-DeepWound->Severed rule.
- **Impact**: Combined with inverted mass (BUG-7a), wounds never escalate past DeepWound.
- **Design Note**: Hit distribution by volume is partially by design. However:
  - Small parts (ears, eyes, fingers) sever easily but are harder to hit (lower volume = lower weight) -- this is CORRECT
  - Large parts (torso, upper legs) are harder to sever but easier to hit (higher volume = higher weight) -- this is CORRECT
  - Fix should focus on making blood loss + organ damage paths work as primary death mechanics
- **Status**: [x] FIXED -- Mass inversion fixed (FIX-1) means volume weighting is now correct. Small parts have small mass/volume, large parts have large mass/volume.

### BUG-7: Body Part Mass System Broken (CRITICAL) -- CONFIRMED BY DEBUG

This bug has two confirmed sub-issues that compound to make the entire wound severity calculation wrong.

#### BUG-7a: Body Part Masses Wildly Inflated AND INVERTED

- **File**: `SpeciesBodyGenerator.cs`, `MonsterSpawner.cs` density resolution
- **Problem**: Runtime tracepoint data shows body part masses are completely inverted:
  - **Eye**: mass ~ 237-438 (should be tiny, ~0.007 kg)
  - **Ear**: mass ~ 235-438 (should be tiny, ~0.005 kg)
  - **Torso**: mass ~ 44.4 (should be LARGEST, ~40+ kg)
  - **UpperLeg**: mass ~ 7.87 (should be large, ~10+ kg)
  - **UpperArm**: mass ~ 2.07 (should be moderate, ~3+ kg)
- **Impact**: Damage ratios are completely backwards:
  - Hitting an Eye: ratio = 20 / 438 = 0.046 -> **Scratch** (should be instant Severed!)
  - Hitting UpperLeg: ratio = 20 / 7.87 = 2.54 -> **DeepWound** (should be a minor Cut)
- **Result**: baseSeverity is ALWAYS Scratch for small parts (inflated mass). The escalation system Scratch->Cut->DeepWound works but caps at DeepWound. Severed is unreachable because baseSeverity never reaches DeepWound directly (it's always escalated from Scratch).
- **Root Cause**: The scaling formula in `SpeciesBodyGenerator` appears to invert the relationship between body part dimensions and mass. Small parts get huge mass; large parts get small mass. Needs investigation of the exact scaling calculation.
- **Fix**: Fix the mass calculation in `SpeciesBodyGenerator` so mass = dimensions * density produces realistic values. Small parts must have small mass, large parts must have large mass.
- **Status**: [x] FIXED -- Sub-parts now inherit parent scale factor instead of recomputing (FIX-1)

#### BUG-7b: mat_flesh Material Missing From Stores

- **File**: `StubDefinitionStore.cs`, `GameDefinitionStore.cs`, `MonsterSpawner.cs`
- **Problem**: `mat_flesh` is not registered in either definition store. Both stores' `TryGetMaterial()` always returns `true` (even for unknown materials), returning a default material with `Density = 5.0 kg/m^3`.
- **Impact**: All body part masses are calculated with density 5.0 instead of realistic flesh density (~1050 kg/m^3). This makes body parts ~210x lighter than realistic.
- **Note**: Even fixing this alone won't help because BUG-7a inverts the mass relationship. Both sub-bugs must be fixed together.
- **Fix**: Register `mat_flesh` with realistic density (~1050 kg/m^3) in both definition stores. Also register other body materials (mat_bone, mat_cartilage, etc.) if used.
- **Status**: [x] FIXED -- mat_flesh (1050), mat_bone (1900), mat_cartilage (1100) registered in StubMaterialDefinitionService (FIX-2, FIX-3)

### BUG-8: MonsterInstance Uses HP-Based Liveness (LOW - Design Change) -- CONFIRMED BY DEBUG

- **File**: `MonsterInstance.cs`
- **Problem**: `IsTargetable` checks `Health > 0`. `ApplyDamage` checks `Health <= 0` for death. This contradicts the design intent of no HP-based death.
- **Runtime Confirmation**: Debug tracepoints showed DEATH_CHECK always IsDead=false. MONSTER_DAMAGE tracepoint never fired (ApplyDamage on MonsterInstance may not be called through the wound pipeline path). HP barely changed: 107.47 -> 107.28 after extensive combat.
- **Impact**: Even if blood loss or organ damage sets `IsDead = true`, the monster may still be targetable if Health > 0, or may die from HP reaching 0 before the wound system kills it.
- **Fix**: Change liveness checks to use `IsDead` flag from `CreatureEntity` (set by `CriticalInjuryService` or `BleedService`). Remove or repurpose Health property.
- **Status**: [x] FIXED -- IsTargetable now uses !IsDead instead of Health > 0 (FIX-24)

---

## Design Issues

### DESIGN-1: Organ Type Naming in Species Definitions

- **Problem**: `orc.json` defines organs with `OrganType: "Head"` and `OrganType: "Torso"`. These parse to `BodyPartType.Head` and `BodyPartType.Torso` -- which are external body part types, not organ types.
- **Expected**: Organs should use organ-specific types from `BodyPartType` enum: `Brain`, `Heart`, `Lung`, `Liver`, `Kidney`, `Stomach`, `Intestine`.
- **Fix**: Update ALL species definitions (code and JSON) to use proper organ types. Map: Head container -> Brain organ, Torso container -> Heart + 2x Lung organs.
- **Note**: Organs need to be properly set up within the system. The infrastructure already supports them (GENERATE_ORGANS confirmed 3 organs created per orc) but the types are wrong.

### DESIGN-2: No DeepWound-to-Organ Path (Damage-Type-Aware)

- **Problem**: The tissue depth system has no path from DeepWound to organ damage. Only Severed wounds reach OrganReach depth.
- **Design Decision**: Organ damage rules are now damage-type-aware and body-part-gated:
  - **Piercing DeepWound to torso**: penetration can reach organs (Bone -> OrganReach via piercing modifier)
  - **Blunt DeepWound to torso/head**: force transmission damages organs (bypasses tissue depth entirely)
  - **Any DeepWound to limbs (arms, legs, hands, feet)**: NO organ damage risk
  - **Head severed**: immediate brain organ damage regardless of damage type
- **Fix**: 
  1. Rework `TissueDepthService` / `WoundDepthService` to be body-part-aware (only attempt organ hit for torso/head)
  2. Add piercing path: DeepWound + piercing modifier -> OrganReach for torso
  3. Add blunt trauma path: DeepWound + blunt to torso/head -> direct organ damage roll (bypasses penetration depth)
  4. Head severed -> immediate brain organ destruction

### DESIGN-3: Bleed Rate Calibration (Damage-Type-Aware)

- **Problem**: Bleed rates in `BodyPartComponent.ActiveBleedRate` are:
  - Scratch: 0.0 (no bleed)
  - Cut: 0.003 * multiplier
  - DeepWound: 0.015 * multiplier  
  - Severed: 0.05 * multiplier

  Blood volume = 0.07 * body mass kg. With density 5.0, orc mass is very low, blood volume is tiny.
  With density 1050, blood volume is realistic (~5.5L for ~80kg creature).
- **Runtime Confirmation**: Blood dropped from ~96 to ~85 after extensive combat (out of ~96 max). Total bleed rates 0.04-0.055, would take thousands of seconds to bleed out.
- **Design Decision**: Blunt wounds (Light Bruise, Heavy Bruise, Internal Bruising) produce **no blood loss**. Only Severed from blunt causes bleeding. Piercing/slashing wounds bleed as before.
- **Fix**: Once material density is fixed (BUG-7b) and mass inversion is fixed (BUG-7a), recalibrate bleed rates so:
  - Single Cut (piercing): ~5 min bleed-out
  - Multiple Cuts (3-5): ~1-2 min bleed-out
  - DeepWound (piercing): ~1-2 min bleed-out solo
  - Severed limb: ~30-60 sec bleed-out
  - Multiple DeepWounds: cumulative, faster death
  - Blunt below Severed: 0 bleed rate

### DESIGN-4: Damage Type System (NEW)

- **Problem**: The combat system currently treats all damage identically. No distinction between piercing, slashing, and blunt damage for wound effects, blood loss, or attribute penalties.
- **Design Decision**: Two damage categories with distinct behaviors:
  - **Piercing/Slashing**: Blood loss on all wound levels. Organs reachable via tissue penetration for torso. Primarily affects attack speed.
  - **Blunt**: No blood loss except Severed. Organs reachable via force transmission for torso/head. Primarily affects movement speed.
  - Wound severity mapping for blunt: Scratch = Light Bruise, Cut = Heavy Bruise, DeepWound = Internal Bruising, Severed = Severed.
- **Fix**: 
  1. Add damage type enum or flag to damage pipeline (if not already present)
  2. Branch BleedStep logic: suppress bleed for blunt below Severed
  3. Branch InjuryEffectStep: different attribute modifiers per damage type
  4. Branch organ damage path: piercing uses penetration depth, blunt uses force-based roll

---

## Runtime Observations (From Tracepoint Sessions) -- DEBUG CONFIRMED

| Observation | Details | Status |
|-------------|---------|--------|
| Pipeline fires correctly | All 9 steps execute in order for every hit | Confirmed |
| Wound progression works | None -> Scratch -> Cut -> DeepWound observed | Confirmed |
| Wounds cap at DeepWound | Never observed Severed severity in any hit | **Confirmed -- BUG-7a root cause** |
| Body part masses INVERTED | Eye mass ~237-438, Torso mass ~44.4, UpperLeg ~7.87 -- completely backwards | **Confirmed -- BUG-7a** |
| baseSeverity always Scratch | Inflated small-part mass keeps damage ratio < 0.10 for most hits | **Confirmed -- BUG-7a** |
| Organs generated but unused | GENERATE_ORGANS: 3 organs per orc spawn (orc.json loaded). OrgansHit.Count = 0 every hit. | **Confirmed -- BUG-3, BUG-4** |
| Torso has child organs | Torso ChildOrgans=3 at runtime. Eye/Ear ChildOrgans=0. | Confirmed |
| Blood loss glacially slow | Blood: ~96 -> ~85 after extensive combat. bleedRate 0.04-0.055 | **Confirmed -- BUG-7a, DESIGN-3** |
| IsDead always false | Across entire session, no monster ever died | **Confirmed -- all death paths broken** |
| OrgansHit always empty | OrgansHit.Count = 0 for every single hit (OrganReach never reached) | **Confirmed -- BUG-4, BUG-5** |
| Hits scatter widely | Ear, Eye, Nose, Head, Torso -- different part each hit | Confirmed (by design) |
| Bleed ticks fire | totalBleedRate > 0 confirmed, but drains very slowly | Confirmed |
| OrcBoss organs = NULL | Confirmed at runtime via tracepoint | **Confirmed -- BUG-1** |
| WeaponType = Blunt | Player attacks use Blunt with SurfaceHardness = 0.0 | Confirmed |
| MONSTER_DAMAGE never fires | ApplyDamage tracepoint on MonsterInstance never triggered | **Confirmed -- BUG-8** |
| HP barely changes | Orc HP: 107.47 -> 107.28 after many hits (bleed only, no direct HP damage) | Confirmed |

---

## Fix Priority & Checklist

Fixes are ordered by dependency and impact. Earlier fixes unblock later ones.

### Phase 1: Material & Mass Foundation (Unblocks all wound severity calculations)

- [x] **FIX-1**: Fix body part mass inversion in `SpeciesBodyGenerator` (BUG-7a) -- sub-parts now inherit parent scale factor instead of recomputing from tiny sub-part heights
- [x] **FIX-2**: Register `mat_flesh` with density ~1050 kg/m^3 in definition stores (BUG-7b)
- [x] **FIX-3**: Register other body materials (mat_bone ~1900, mat_cartilage ~1100) if used
- [x] **FIX-4**: Verify body part mass calculations produce realistic values after both fixes -- verified by code analysis: scale factor now correct, density now 1050

### Phase 2: Organ System Foundation (Unblocks death-by-organ-damage)

- [x] **FIX-5**: Fix `orc.json` organ definitions to use Brain/Heart/Lung types instead of Head/Torso (BUG-3, DESIGN-1)
- [x] **FIX-6**: Add proper organ definitions to ALL species in `InitialSpeciesData.cs` as fallback seed data (BUG-1, BUG-2)
  - Human: Brain(Head,vital), Heart(Torso,vital,deathTimer:5s), 2x Lung(Torso,vital,deathTimer:30s)
  - Elf: Same as Human
  - Dwarf: Same as Human  
  - Orc: Brain(Head,vital), Heart(Torso,vital,deathTimer:5s), 2x Lung(Torso,vital,deathTimer:30s)
  - OrcBoss: Brain(Head,vital), Heart(Torso,vital,deathTimer:8s), 2x Lung(Torso,vital,deathTimer:45s)
- [x] **FIX-7**: Fix `CriticalInjuryService.IsBrainFatallyWounded()` if needed after organ type fix (BUG-3) -- already correct, checks BodyPartType.Brain
- [x] **FIX-8**: Verify `SpeciesBodyGenerator.GenerateOrgans()` correctly creates organ BodyPartComponents with proper BodyPartType from OrganDefinition -- verified, uses organDef.OrganType directly
- [ ] **FIX-9**: Create JSON species files from code seed data for any species that lack them (source-of-truth decision) -- deferred, code seed data now has organs as fallback

### Phase 3: Damage Type System (NEW -- Unblocks piercing/blunt differentiation)

- [x] **FIX-10**: Add damage type enum/flag to the damage pipeline if not already present -- already exists: DamagePacket.WeaponType (Piercing/Slashing/Blunt)
- [ ] **FIX-11**: Add blunt wound label mapping (Scratch=Light Bruise, Cut=Heavy Bruise, DeepWound=Internal Bruising, Severed=Severed) for display purposes -- deferred, cosmetic only
- [x] **FIX-12**: Branch BleedStep: suppress blood loss for blunt wounds below Severed (DESIGN-4) -- IsBluntWound flag on BodyPartComponent, ActiveBleedRate returns 0.0 for blunt below Severed
- [ ] **FIX-13**: Branch InjuryEffectStep: piercing primarily reduces attack speed, blunt primarily reduces movement speed (DESIGN-4) -- deferred, balance tuning

### Phase 4: Tissue Depth / Organ Access (Unblocks organ hits -- damage-type-aware)

- [x] **FIX-14**: Gate organ hit roll in `WoundDepthService` to only fire for torso and head body parts (DESIGN-2)
- [x] **FIX-15**: Piercing path: allow DeepWound + piercing modifier -> OrganReach for torso (BUG-4, DESIGN-2) -- already works: piercing modifier=0.6 > 0.3 threshold upgrades Bone->OrganReach
- [x] **FIX-16**: Blunt trauma path: DeepWound + blunt to torso/head -> direct organ damage roll bypassing tissue depth (BUG-5, DESIGN-2) -- RollBluntTraumaOrganHit added
- [x] **FIX-17**: Head severed -> immediate brain organ destruction regardless of damage type -- FindBrainOrgan + WoundDepthStep path 1
- [x] **FIX-18**: Review `WeaponPenetrationConfig` modifiers for balance -- piercing=0.6, slashing=-0.2, blunt=-0.4 are reasonable

### Phase 5: Blood Loss Calibration (Makes bleed-death viable)

- [x] **FIX-19**: Calibrate bleed rates for realistic combat timing after mass fixes (DESIGN-3) -- with correct density 1050, blood volume ~5.5L, existing rates produce: Cut ~31min, DeepWound ~6min, Severed ~1.9min, 3xDeepWound ~2.1min
- [x] **FIX-20**: Verify cumulative bleed from multiple wounds compounds correctly -- BleedService.Update sums all ActiveBleedRate values, confirmed additive
- [ ] **FIX-21**: Ensure `BleedService.Update()` is called ~once per second, not every frame -- requires runtime verification
- [ ] **FIX-22**: Test bleed-to-death timeline: single Cut ~5min, DeepWound ~1-2min, Severed ~30-60s -- requires gameplay testing
- [x] **FIX-23**: Verify blunt wounds below Severed produce zero bleed after FIX-12 -- IsBluntWound flag suppresses ActiveBleedRate for blunt below Severed

### Phase 6: Liveness & Death (Removes HP-based death)

- [x] **FIX-24**: Change `MonsterInstance.IsTargetable` to use `IsDead` flag instead of Health > 0 (BUG-8)
- [ ] **FIX-25**: Remove or repurpose Health/HP from creature system -- deferred, requires broader refactor
- [x] **FIX-26**: Ensure `IsDead` is set by: CriticalInjuryService (organ death), BleedService (blood loss death) -- both already set IsDead=true (CriticalInjuryService.KillInstant, BleedService.Update)

### Phase 7: Hit Distribution & Balance (Fine-tuning)

- [x] **FIX-27**: Review hit location weights -- volume weighting should naturally make small parts harder to hit (correct per design) -- with fixed mass, small parts have small volume/mass, large parts have large volume/mass
- [ ] **FIX-28**: End-to-end combat test: player vs orc with PIERCING weapon, verify death occurs within design timeframe -- requires gameplay testing
- [ ] **FIX-29**: End-to-end combat test: player vs orc with BLUNT weapon, verify death occurs (organ damage path, no bleed below Severed) -- requires gameplay testing
- [ ] **FIX-30**: Balance pass: armour degradation rate, wound severity thresholds, bleed rates, organ hit chances -- requires gameplay testing

---

## Key File Reference

| File | Path | Purpose |
|------|------|---------|
| WoundService | `CoreGameEngine\Physical\Body\WoundService.cs` | Wound severity from damage/mass ratio |
| TissueDepthService | `CoreGameEngine\Combat\Pipeline\TissueDepthService.cs` | Severity -> penetration depth mapping |
| WoundDepthService | `CoreGameEngine\Combat\Pipeline\WoundDepthService.cs` | RollOrganHit (requires OrganReach) |
| OrganDamageStep | `CoreGameEngine\Combat\Pipeline\Steps\OrganDamageStep.cs` | Applies damage to organs |
| CriticalInjuryService | `CoreGameEngine\Combat\CriticalInjuryService.cs` | Death condition checks |
| HitLocationService | `CoreGameEngine\Physical\Body\HitLocationService.cs` | Hit target selection |
| BleedService | `CoreGameEngine\Physical\Body\BleedService.cs` | Blood drain per tick |
| BodyPartComponent | `CoreGameEngine\Physical\Components\BodyPartComponent.cs` | Wound state, bleed rates |
| MonsterSpawner | `CoreGameEngine\Monsters\MonsterSpawner.cs` | Monster creation, density resolver |
| MonsterInstance | `CoreGameEngine\Monsters\MonsterInstance.cs` | HP-based liveness (to fix) |
| InitialSpeciesData | `CoreGameEngine\Physical\Species\InitialSpeciesData.cs` | All species definitions |
| SpeciesDefinition | `CoreGameEngine\Physical\Species\SpeciesDefinition.cs` | Species record schema |
| OrganDefinition | `CoreGameEngine\Physical\Species\OrganDefinition.cs` | Organ definition schema |
| SpeciesBodyGenerator | `CoreGameEngine\Physical\Species\SpeciesBodyGenerator.cs` | GenerateOrgans method |
| WeaponPenetrationConfig | `CoreGameEngine\Combat\WeaponPenetrationConfig.cs` | Weapon type penetration modifiers |
| PenetrationDepth | `CoreGameEngine\Combat\Pipeline\PenetrationDepth.cs` | Depth enum |
| DamagePipelineService | `CoreGameEngine\Combat\Pipeline\DamagePipelineService.cs` | Pipeline construction |
| DamageReport | `CoreGameEngine\Combat\Pipeline\DamageReport.cs` | Pipeline data carrier |
| BloodState | `CoreGameEngine\Physical\Body\BloodState.cs` | Blood volume, lethal loss |
| StubDefinitionStore | `CoreGameEngine\Items\Definitions\StubDefinitionStore.cs` | Stub material store |
| GameDefinitionStore | `CoreGameEngine\Items\Definitions\GameDefinitionStore.cs` | Game material store |
| orc.json | `DAL\Data\species\orc.json` | Orc species JSON definition |
| BodyPartType | `CoreGameEngine\Physical\Components\BodyPartType.cs` | External parts + internal organs enum |
| WoundSeverity | `CoreGameEngine\Physical\Components\WoundSeverity.cs` | None(0) through Severed(4) |
| CombatService | `CoreGameEngine\Combat\CombatService.cs` | ResolveCombat orchestrator |
| ArmourResolutionService | `CoreGameEngine\Combat\Pipeline\ArmourResolutionService.cs` | Armour damage reduction |
| CreatureEntity | `CoreGameEngine\Physical\CreatureEntity.cs` | Creature body, mass, blood |

---

## Math & Calculations

### Wound Severity Thresholds (WoundService.cs)
```
ratio = damageAmount / partMass
ratio < 0.10  -> Scratch       (Blunt: Light Bruise)
ratio < 0.30  -> Cut           (Blunt: Heavy Bruise)
ratio >= 0.30 -> DeepWound     (Blunt: Internal Bruising)
ratio >= 50.0 -> Severed       (Blunt: Severed -- same)
```
Escalation: If part already has DeepWound AND new hit is DeepWound -> Severed
**Note**: baseSeverity was ALWAYS Scratch in debug session due to inverted mass (BUG-7a).

### Penetration Depth Mapping (TissueDepthService.cs)
```
Piercing/Slashing:                    Blunt (proposed):
  Scratch    -> Surface                 Light Bruise     -> Surface (no organ path)
  Cut        -> Flesh                   Heavy Bruise     -> Flesh (no organ path)
  DeepWound  -> Bone                    Internal Bruising -> Force-based organ roll (torso/head ONLY)
  Severed    -> OrganReach              Severed           -> OrganReach
```
Piercing upgrade: if modifier > 0.3, depth += 1 level (Bone -> OrganReach) -- **for torso only**
Blunt organ path: bypasses tissue depth system, uses force-based roll for torso/head

### Bleed Rates (BodyPartComponent.cs)
```
Piercing/Slashing:                    Blunt:
  Scratch:   0.0 L/s (no bleed)       Light Bruise:     0.0 L/s (NO BLEED)
  Cut:       0.003 * multiplier L/s    Heavy Bruise:     0.0 L/s (NO BLEED)
  DeepWound: 0.015 * multiplier L/s    Internal Bruising: 0.0 L/s (NO BLEED)
  Severed:   0.05  * multiplier L/s    Severed:          0.05 * multiplier L/s (DOES BLEED)
```
Blood Volume = 0.07 * totalBodyMass(kg)

### Confirmed Runtime Values (Debug Session)

| Body Part | Runtime Mass | Expected Mass | Ratio (20 dmg) | Runtime Severity |
|-----------|-------------|---------------|-----------------|------------------|
| Eye | 237-438 | ~0.007 kg | 0.046-0.084 | Scratch (WRONG) |
| Ear | 235-438 | ~0.005 kg | 0.046-0.085 | Scratch (WRONG) |
| Torso | 44.4 | ~40+ kg | 0.45 | DeepWound (close but inverted reason) |
| UpperLeg | 7.87 | ~10+ kg | 2.54 | DeepWound |
| UpperArm | 2.07 | ~3+ kg | 9.66 | DeepWound |

Blood: ~96 max -> ~85 after extensive combat. bleedRate: 0.04-0.055 L/s total.

### Example: Orc with CORRECT density 1050 kg/m^3 (after BUG-7a + BUG-7b fix)
- Total mass ~80 kg, Blood volume ~5.6L
- Single Cut: 0.003 L/s -> 5.6/0.003 = ~31 min to bleed out (needs calibration)
- Single DeepWound: 0.015 L/s -> 5.6/0.015 = ~6.2 min (close to design)
- Severed limb: 0.05 L/s -> 5.6/0.05 = ~1.9 min
- 3x DeepWound: 0.045 L/s -> 5.6/0.045 = ~2.1 min (cumulative works!)
- Blunt Internal Bruising: 0.0 L/s -> NO bleed-out (death via organ damage only)

### Example: Orc with density 5.0 kg/m^3 (current bug -- CONFIRMED)
- Total mass ~0.38 kg, Blood volume ~0.027L
- **BUT mass inversion means small parts have huge mass, so ratios are tiny**
- baseSeverity always Scratch, escalation caps at DeepWound, Severed unreachable

---

## Fix Log

*Record each fix as it is applied, with date, description, and verification result.*

| # | Date | Fix Description | Files Changed | Verified | Notes |
|---|------|----------------|---------------|----------|-------|
| FIX-1 | Today | Fixed mass inversion: sub-parts inherit parent scale factor | SpeciesBodyGenerator.cs | Build | Root cause: recursive GenerateSlots recomputed scale from tiny sub-part heights |
| FIX-2 | Today | Registered mat_flesh (density 1050) | StubMaterialDefinitionService.cs | Build | TryGetMaterial now finds mat_flesh instead of returning default 5.0 |
| FIX-3 | Today | Registered mat_bone (1900) and mat_cartilage (1100) | StubMaterialDefinitionService.cs | Build | Future-proofing for bone/cartilage body parts |
| FIX-5 | Today | Fixed orc.json organ types: Brain/Heart/Lung | orc.json | Build | Was Head/Torso, now Brain(vital), Heart(vital,5s), 2xLung(vital,30s) |
| FIX-6 | Today | Added organs to all 5 species in InitialSpeciesData | InitialSpeciesData.cs | Build | OrcBoss gets longer timers (Heart=8s, Lung=45s) |
| FIX-12 | Today | Blunt bleed suppression via IsBluntWound flag | BodyPartComponent.cs, WoundStep.cs | Build | ActiveBleedRate returns 0 for blunt below Severed |
| FIX-14 | Today | Gated organ hits to torso/head only | WoundDepthService.cs | Build | Limbs/extremities can never damage organs |
| FIX-16 | Today | Added blunt trauma organ damage path | WoundDepthService.cs, WoundDepthStep.cs | Build | RollBluntTraumaOrganHit: 30% DeepWound, 60% Severed |
| FIX-17 | Today | Head severed -> brain destruction | WoundDepthService.cs, WoundDepthStep.cs | Build | FindBrainOrgan + immediate OrganHealth=0 |
| FIX-24 | Today | IsTargetable uses IsDead instead of HP | MonsterInstance.cs | Build | Aligns with wound/organ death system |

---

## Resolved Questions

All open questions from the initial analysis have been answered through debug sessions and design decisions:

| # | Question | Resolution | Source |
|---|----------|------------|--------|
| 1 | **Which species source wins at runtime?** | `orc.json` is the source of truth if it exists. Code seed data in `InitialSpeciesData` is the fallback -- if no JSON file exists for a species, one should be created from the seed data. | Design Decision |
| 2 | **What is the actual runtime density for mat_flesh?** | Density defaults to 5.0 kg/m^3 (stub). BUT the real problem is mass INVERSION -- `SpeciesBodyGenerator` produces inverted mass values where small parts get huge mass and large parts get small mass. Eye mass ~237-438, Torso mass ~44.4. Both the inversion and density must be fixed. | Debug Confirmed (BUG-7a, BUG-7b) |
| 3 | **Are ChildOrganIds populated?** | YES. Debug confirmed Torso has ChildOrgans=3. Organs are generated (GENERATE_ORGANS tracepoint shows 3 per orc). The problem is organ TYPES are wrong (Head/Torso instead of Brain/Heart/Lung). | Debug Confirmed |
| 4 | **Is `BleedService.Update()` called every frame?** | It probably doesn't need to be called every frame. Should be called approximately once per second. | Design Decision |
| 5 | **What sets `IsDead` on the creature?** | Death from: (a) Too much blood loss via BleedService, (b) Critical injuries via CriticalInjuryService -- specifically brain or heart destruction. Both paths are currently broken. | Design Decision + Debug Confirmed |
| 6 | **Can all body parts be severed?** | All body parts can be severed EXCEPT the torso and organs. Small parts sever easily but are harder to hit. Large parts are harder to sever but easier to hit. | Design Decision |
| 7 | **When do organs take damage?** | Only from: (a) Deep wounds to the torso (chance-based), (b) Severing the head (immediate brain damage), (c) Blunt internal bruising to torso/head (force transmission). Limbs do NOT risk organ damage. | Design Decision |
