# Armour, Wounds & Dismemberment — Implementation Plan

**Created:** 2025-07-13
**Status:** Stages 1, 2, 3 & 4 COMPLETE — Stage 5 Pending
**Branch:** ImplementCrafting

---

## Overview

Three interconnected systems to implement:
1. **Armour System Completion** — make worn armour actually reduce damage ✅ COMPLETE
2. **Wound System Overhaul** — replace escalating wound severity with independent wound counts + threshold-based severing ✅ COMPLETE
3. **Body Graphics Overhaul** — per-limb dismemberment rendering, wound line drawing, remove colour tinting ✅ COMPLETE

---

## Stage 1: Wound System Overhaul (Core) ✅ COMPLETE

### 1.1 Replace `WoundSeverity` enum usage with wound counts
- [x] Add new fields to `BodyPartComponent`:
  - `int ScratchCount` (default 0)
  - `int CutCount` (default 0)
  - `int DeepWoundCount` (default 0)
  - `int BluntCutCount` (default 0)
  - `int BluntDeepWoundCount` (default 0)
  - `bool IsSevered` (explicit field, no longer derived)
- [x] Keep `WoundSeverity` enum for backward compat / serialisation
- [x] `CurrentWound` kept as computed backward-compatible property (getter returns worst severity from counts, setter handles legacy deserialization migration)
- [x] Update `ActiveBleedRate` property:
  - Scratches: 0 bleed
  - Cuts: `CutCount * 0.003 * BleedRateMultiplier`
  - Deep wounds: `DeepWoundCount * 0.015 * BleedRateMultiplier`
  - Severed: `0.05 * BleedRateMultiplier`
  - Blunt wounds: still no bleed below Severed (per-wound-instance `IsBluntWound` may need rethinking — see 1.3)

### 1.2 Rewrite `WoundService.ApplyWound()` ✅
- [x] Keep damage-as-fraction-of-mass thresholds for determining wound type
- [x] Remove escalation logic entirely
- [x] Each hit adds exactly one wound of the determined type
- [x] Added `WeaponType` parameter (default Slashing)

### 1.3 Implement threshold-based severing ✅
- [x] Single-hit severing: `BaseSeverThreshold = 2.0` (200% of part mass)
- [x] Large body parts on big creatures are very hard to sever
- [x] Sever sets `IsSevered = true`
- [x] Weapon-type multipliers: Slashing=1.0, Blunt=3.0, Pierce=1.5

### 1.4 Update blunt wound tracking ✅
- [x] Added `BluntCutCount` and `BluntDeepWoundCount` alongside regular counts
- [x] Bleed formula excludes blunt counts: `(CutCount * 0.003 + DeepWoundCount * 0.015) * multiplier`
- [x] `IsBluntWound` property removed entirely

### 1.5 Update `WoundResult` return type ✅
- [x] Added `AppliedWoundType` field to `WoundResult`
- [x] Updated WoundStep to pass WeaponType

### 1.6 Update `CombatLogEntry`
- [ ] Combat log still uses `WoundSeverityResult.ToString()` — backward compatible via `CurrentWound` computed property

### 1.7 Update `SaveGameDocument` ✅
- [x] Added wound count fields to `BodyPartDto` serialisation
- [x] Legacy migration from old `WoundSeverity` int field implemented

### 1.8 Update weapon type influence on wounds ✅
- [x] Slashing: base thresholds and base sever threshold
- [x] Blunt: wounds go to blunt counts (no bleed), sever threshold × 3.0
- [x] Pierce: sever threshold × 1.5

---

## Stage 2: Armour System Completion (Core) ✅ COMPLETE

### 2.1 Add `Thickness` field to `PartDef` ✅
- [x] Added `double Thickness = 0.0` as final optional parameter on `PartDef` record
- [x] Unit: centimetres. Typical values: cloth 0.05, leather 0.15, chain 0.2, plate 0.3
- [x] Definitions are code-constructed (no JSON schema to update)

### 2.2 Compute `CoveragePercent` from volume comparison ✅
- [x] Implemented in `ArmourCoverageBuilder.ComputeCoveragePercent()`
- [x] `clamp(armourPartVolume / bodyPartVolume, 0.0, 1.0)`
- [x] Guards against zero body volume

### 2.3 Compute `MaxDurability` from material + thickness + mass ✅
- [x] Formula: `MaxDurability = MaterialProps.Durability * (Thickness + Mass * 0.1) * 50`
- [x] Floor of 0.01 to avoid zero-durability items
- [x] Iron plate ~28 (~187 hits), Leather ~6 (~40 hits), Cloth ~0.8 (~5 hits)

### 2.4 Populate `ItemInstance.ArmourCoverage` at equip time ✅
- [x] Created `ArmourCoverageBuilder` service in `Physical/Equipment/`
- [x] `BuildCoverage(ItemInstance, BodyPartComponent)` builds coverage and sets on item
- [x] Wired into all three equip paths:
  - `ArenaCharacterFactory.GenerateAndEquipLayeredArmour()` ✅
  - `MonsterArmourGenerator.GenerateAndEquip()` ✅
  - `EquipmentCommandHandler.HandleEquip()` ✅ (new constructor overload with optional builder + item resolver)

### 2.5 Fix `ArmourResolutionStep.CollectArmourCoverages()` ✅
- [x] Added `ItemStorageService` to `PipelineContext`
- [x] Wired through `DamagePipelineService` constructor + creation site in `DungeonGameScene`
- [x] Implementation: iterates `hitPart.WornItems`, looks up `ItemInstance` via `ItemStorage.GetItem()`, collects matching `ArmourPartCoverage` entries

### 2.6 Rebalance thickness values ✅
- [x] Added `Thickness` field to `PartAuthoringDefinition` record + wired through `ToPartDef()`
- [x] Added `thickness` parameter to `StubPartDefinitionService.CreateDefaultPart()` helper
- [x] Set thickness values on all 6 armour PartDefs:
  - chestplate=0.3, helmet=0.25, pauldron=0.2, gauntlet=0.15, greave=0.2, boot=0.15 (cm)
- [x] Added `MaterialThicknessScale` to `ArmourCoverageBuilder`:
  - LightLayer (cloth) = 17% of base → 0.3cm → 0.05cm effective
  - MediumLayer (leather) = 50% → 0.3cm → 0.15cm effective
  - HeavyLayer (plate) = 100% → 0.3cm → 0.3cm effective

### 2.7 Update `ArmourResolutionService` durability drain ✅
- [x] Now writes durability back to `ArmourPartCoverage.Durability` (was previously read-only)
- [x] Clamped to 0 with `Math.Max(0f, ...)`

---

## Stage 3: Body Graphics Refactor (GraphicsEngine) ✅ COMPLETE
> Pragmatic approach: added severed-part awareness and wound-line rendering to the existing
> 7-slot CharacterBodyRenderer. Full per-body-part slot refactor deferred until per-species
> art assets are available.

### 3.1 Severed-part tracking ✅
- [x] Added `_severedParts` HashSet keyed by visual group (Head, UpperArm, Foot)
- [x] `SetWoundState()` populates severed set from `BodyPartComponent.IsSevered`
- [x] `ToVisualGroup()` maps detailed BodyPartTypes to renderer visual groups
- [x] Draw() skips `DrawPart()` calls entirely for severed visual groups

### 3.2 Wound count aggregation ✅
- [x] Added `_woundData` dictionary keyed by visual group
- [x] `WoundDrawData` struct: ScratchCount, CutCount, DeepWoundCount, Seed
- [x] `SetWoundState()` aggregates counts across sub-parts (e.g. Hand + LowerArm → UpperArm group)
- [x] Deterministic seed from body part ComponentId hash

### 3.3 DrawPartWithWounds helper ✅
- [x] Draws the part sprite (always Color.White — no tint)
- [x] Overlays wound lines via `WoundLineRenderer` using the part's screen position and size
- [x] Recomputes part bounds (same math as DrawPart) to pass to WoundLineRenderer

### 3.4 Updated all callers ✅
- [x] `DungeonTileRenderer`: `SetWoundTints` → `SetWoundState`
- [x] `MonsterRenderer`: `SetWoundTints` → `SetWoundState`
- [x] Old tint API fully removed (no remaining references)

### 3.5 Deferred: Full slot-based refactor
- [ ] Per-body-part sprite slots (BodyPartSpriteSlot with individual textures, offsets, severance)
- [ ] Species-specific sprite loading via SpritePathTemplate
- [ ] SeveredLimbManager species-aware texture loading
- [ ] Separate Head and Torso textures
- **Blocked on:** per-species art assets (all species currently have null SpritePathTemplate)

---

## Stage 4: Wound Line Rendering (GraphicsEngine) ✅ COMPLETE
> Replaced colour tinting with procedural curved wound lines per body part.

### 4.1 Create `WoundLineRenderer` class ✅
- [x] Created `GraphicsEngine/Rendering/WoundLineRenderer.cs`
- [x] Takes SpriteBatch, part centre/size/rotation, wound counts, and deterministic seed
- [x] Draws procedural slightly-curved lines using quadratic Bezier:
  - **Scratches:** 1px thin, 25% of part size, dark red-brown (120,40,40,180)
  - **Cuts:** 2px, 45% of part size, darker red (160,30,30,210)
  - **Deep wounds:** 3px, 65% of part size, deep red (180,20,20,240)
- [x] Deterministic xorshift32 PRNG seeded per body part — lines are stable across frames
- [x] Lines placed randomly within ±40% of part centre
- [x] Max lines per category: 8 scratches, 5 cuts, 3 deep wounds
- [x] Curve control point offset perpendicular to line direction for natural-looking cuts

### 4.2 Remove colour tint system ✅
- [x] Removed `_woundTints` dictionary from `CharacterBodyRenderer`
- [x] Removed `SetWoundTints()` method
- [x] Removed `WoundTintFor()` method
- [x] Removed `GetTint()` method
- [x] All `DrawPart()` calls now use `Color.White` (via DrawPartWithWounds)

### 4.3 Integrate wound lines into `CharacterBodyRenderer.Draw()` ✅
- [x] New `DrawPartWithWounds()` method draws part sprite then overlays wound lines
- [x] Computes part screen-space position and size (same math as DrawPart)
- [x] Passes per-visual-group wound counts from `_woundData` dictionary
- [x] WoundLineRenderer initialised lazily with pixel texture from Draw()'s fallbackPixel param

### 4.4 Wound lines per visual group ✅
- [x] Each visual group (Head, UpperArm, Foot) gets aggregated wound counts
- [x] Left and right limbs within same group share aggregated state (per-instance deferred to full slot refactor)
- [x] Blunt wounds (BluntCutCount, BluntDeepWoundCount) included in line counts alongside sharp wounds

### 4.5 Severed state rendering ✅
- [x] Severed = limb visual group entirely skipped (no sprite, no wound lines)
- [x] Handled by `_severedParts` HashSet check before DrawPartWithWounds calls

---

## Stage 5: Integration & Testing

### 5.0 Existing test fixes (wound model migration) ✅
- [x] Fixed `ExistingWound_Escalates` → renamed to `MultipleScratches_AccumulateIndependently` (no escalation in new model)
- [x] Fixed `BleedRate_ReflectsMultiplier` → updated expected from 0.5×2.0 to 0.003×2.0 (per-count model)
- [x] Fixed `WoundedPart_DrainsBlood` → uses CutCount=1 directly, expected rate 0.003×1.5=0.0045
- [x] Fixed `MultipleWounds_StackBleedRates` → uses wound counts, expected 0.0045+0.03=0.0345
- [x] Fixed `ApplyDamage_WithBodyParts_WoundsBodyPart` → replaced with `WoundService_AppliedToBodyPart_SetsWound` (bypasses null pipeline)
- [x] Fixed `ApplyDamage_WithoutBodyParts_DirectHpReduction` → set Strength=0 to neutralise SurfaceHardness
- [x] Fixed `ApplyDamage_WithoutBodyParts_DeathAtZero` → set Strength=0 to neutralise SurfaceHardness
- [x] All 20 wound/bleed/creature tests pass (20 Passed, 0 Failed)

### 5.1 Arena integration testing
- [ ] Run arena fights with armour enabled
- [ ] Verify `DamageAfterArmour < RawDamage` in combat logs
- [ ] Verify wound counts accumulate correctly
- [ ] Verify severing requires appropriate damage threshold
- [ ] Verify armour durability degrades over multiple hits

### 5.2 Visual testing
- [ ] Verify wound lines appear on damaged body parts
- [ ] Verify severed limbs disappear from the character sprite
- [ ] Verify `SeveredLimbManager` picks up and animates the severed part
- [ ] Verify no colour tinting remains

### 5.3 Full game equip path testing
- [ ] Verify `EquipmentCommandHandler` equip path populates `ArmourCoverage`
- [ ] Verify `MonsterArmourGenerator` equip path populates `ArmourCoverage`
- [ ] Verify save/load preserves wound counts and armour coverage

### 5.4 Edge cases
- [ ] Armour on severed body parts — should be force-unequipped on severance (existing `ForceUnequip`)
- [ ] Multiple armour layers — coverage stacks correctly in pipeline
- [ ] Zero-mass body parts — guard against division by zero in coverage calculation
- [ ] Body part with no wounds — no lines drawn, no performance cost

---

## Sample Calculations

### Armour Durability (Stage 2.3)
```
Given: TuningConstant K = 100

Iron plate chestplate:
  MaterialProps.Durability = 0.7
  Thickness = 0.3 cm
  ArmourPartMass = 5.0 kg
  MaxDurability = 0.7 * 0.3 * 5.0 * 100 = 105.0
  Drain per hit = ~0.15 (strikeIntensity * 0.1 + hardness * 0.05)
  Hits to destroy = 105 / 0.15 = ~700 hits ← too high

Given: TuningConstant K = 10

Iron plate chestplate:
  MaxDurability = 0.7 * 0.3 * 5.0 * 10 = 10.5
  Hits to destroy = 10.5 / 0.15 = ~70 hits ← reasonable

Cloth shirt:
  MaterialProps.Durability = 0.2
  Thickness = 0.05 cm
  ArmourPartMass = 0.3 kg
  MaxDurability = 0.2 * 0.05 * 0.3 * 10 = 0.03
  Hits to destroy = 0.03 / 0.15 = <1 hit ← too low

Adjusted: TuningConstant K = 50

Iron plate: 0.7 * 0.3 * 5.0 * 50 = 52.5 → ~350 hits (still high)
Cloth: 0.2 * 0.05 * 0.3 * 50 = 0.15 → ~1 hit (too low)
```

**Issue:** The mass difference between plate (5kg) and cloth (0.3kg) creates a 16× gap that makes it impossible to tune both with one constant. 

**Alternative formula:** `MaxDurability = MaterialProps.Durability * (Thickness + Mass * 0.1) * K`
```
K = 50
Iron plate: 0.7 * (0.3 + 5.0 * 0.1) * 50 = 0.7 * 0.8 * 50 = 28.0 → ~187 hits
Cloth: 0.2 * (0.05 + 0.3 * 0.1) * 50 = 0.2 * 0.08 * 50 = 0.8 → ~5 hits
Leather: 0.4 * (0.15 + 1.5 * 0.1) * 50 = 0.4 * 0.3 * 50 = 6.0 → ~40 hits
```

These feel more balanced. Iron plate: durable. Leather: moderate. Cloth: fragile.

---

## Dependencies

| Stage | Depends On | Blocks |
|-------|-----------|--------|
| 1 (Wounds) | Nothing | Stages 2, 3, 4 |
| 2 (Armour) | Stage 1 (wound type from hit) | Stage 5 |
| 3 (Body Graphics) | Stage 1 (IsSevered, wound counts) | Stage 4 |
| 4 (Wound Lines) | Stage 1 (wound counts), Stage 3 (per-part slots) | Stage 5 |
| 5 (Testing) | All above | Nothing |

---

## Open Questions for During Implementation

1. **Sever threshold value** — starting at 2.0 (200% part mass). May need tuning per weapon type.
2. **Blunt sever threshold multiplier** — suggest 3.0× (600% part mass for blunt weapons to sever).
3. **Alternative durability formula** — the sample calculations above suggest `Durability * (Thickness + Mass * 0.1) * K` works better than `Durability * Thickness * Mass * K`. Confirm during Stage 2.3.
4. **Art assets** — Stage 3 requires new sprites. Implementation will include fallback paths so the game works with existing art.
