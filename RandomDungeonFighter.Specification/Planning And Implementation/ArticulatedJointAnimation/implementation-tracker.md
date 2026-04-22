# Articulated Joint Animation System — Implementation Tracker

## Phase 1: Core Animation Primitives ✅

### Step 1: Create Specification Folder & Documentation ✅
- [x] Create `RandomDungeonFighter.Specification\Planning And Implementation\ArticulatedJointAnimation\`
- [x] Create `specification.md`
- [x] Create `implementation-tracker.md`

### Step 2: Add AnimationKeyframe & AnimationTrack ✅
- [x] Create `RandomDungeonFighter.CoreGameEngine\Animation\AnimationKeyframe.cs`
- [x] Create `RandomDungeonFighter.CoreGameEngine\Animation\AnimationTrack.cs`
- [x] Add linear interpolation logic to `AnimationTrack.Evaluate()`

### Step 3: Add AnimationClip ✅
- [x] Create `RandomDungeonFighter.CoreGameEngine\Animation\AnimationClip.cs`
- [x] Implement `AddTrack()`, `SamplePose()`, `GetEventsInRange()`
- [x] Add support for looping and non-looping clips

### Step 4: Add AnimationPose & PartPose ✅
- [x] Create `RandomDungeonFighter.CoreGameEngine\Animation\AnimationPose.cs`
- [x] Implement `SetPartPose()`, `TryGetPartPose()`, `Blend()`

### Step 5: Add AnimationLayer & BodyPartMask ✅
- [x] Create `RandomDungeonFighter.CoreGameEngine\Animation\AnimationLayer.cs`
- [x] Create `RandomDungeonFighter.CoreGameEngine\Animation\BodyPartMask.cs`
- [x] Implement mask factory methods (UpperBody, LowerBody, LeftArm, RightArm, AllParts)

### Step 6: Add AnimationResolver ✅
- [x] Create `RandomDungeonFighter.CoreGameEngine\Animation\AnimationResolver.cs`
- [x] Implement `AddLayer()`, `RemoveLayer()`, `UpdateLayers()`, `ResolveFinalPose()`

### Step 7: Add JointConstraint ✅
- [x] Create `RandomDungeonFighter.CoreGameEngine\Animation\JointConstraint.cs`
- [x] Implement `Clamp()` method

### Step 8: Add AnimationEvent ✅
- [x] Create `RandomDungeonFighter.CoreGameEngine\Animation\AnimationEvent.cs`
- [x] Add metadata dictionary support
- [x] Create `AnimationEventId.cs` with standard event ID constants (impact, footstep, swing_start, swing_end, release_projectile)

### Step 9: Add GripStyle & GripCalculator ✅
- [x] Create `RandomDungeonFighter.CoreGameEngine\Animation\GripStyle.cs` (enum)
- [x] Create `RandomDungeonFighter.CoreGameEngine\Animation\GripCalculator.cs`
- [x] Implement `DetermineGrip()` algorithm
- [x] Implement `AssignGrips()` for multi-weapon scenarios
- [x] Create `GripAssessment.cs` data carrier
- [x] Create `GripAssessmentService.cs` bridging CreatureEntity + ItemInstance to GripAssessment

---

## Phase 2: GraphicsEngine Animation Infrastructure ✅

### Step 10: Add JointPoseApplier ✅
- [x] Create `RandomDungeonFighter.GraphicsEngine\Rendering\Animation\JointPoseApplier.cs`
- [x] Implement `Apply()` with hierarchical pivot accumulation
- [x] Add `PivotOffset` to `LimbLayoutEntry` for pivot-based transforms

### Step 11: Add AnimationClipFactories ✅
- [x] Create `RandomDungeonFighter.GraphicsEngine\Rendering\Animation\ClipFactories\IAnimationClipFactory.cs`
- [x] Create `WalkClipFactory.cs` — humanoid walk cycle with counter-swing arms, legs, tail, wings
- [x] Create `IdleClipFactory.cs` — subtle sway animation
- [x] Create `SwingClipFactory.cs` — grip-style-aware weapon swing with per-grip profiles

### Step 12: Add CreatureAnimationController ✅
- [x] Create `RandomDungeonFighter.GraphicsEngine\Rendering\Animation\CreatureAnimationController.cs`
- [x] Create `CreatureAnimationContext.cs` for species layout metadata
- [x] Implement `Initialize()`, `SetMoving()`, `PlaySwing()`, `StopSwing()`, `Update()`
- [x] Implement `UpdateGrip()` for dynamic grip changes
- [x] Add `OnAnimationEvent` event hook
- [x] Layer management (base walk/idle + action swing overlay)

---

## Phase 3: Rendering Integration ✅

### Step 13: Extend ILimbDrawStrategy ✅
- [x] Add `DrawEquipment()` signature to `ILimbDrawStrategy.cs`
- [x] Add `DrawHeldItem()` signature for weapon rendering at hand positions
- [x] Add `DrawOrgan()` signature for organ rendering

### Step 14: Implement TextureLimbDrawStrategy ✅
- [x] Implement weapon texture rendering via `DrawHeldItem()` in `TextureLimbDrawStrategy.cs`
- [x] Handle texture rotation and positioning at hand transform
- [x] Implement `DrawEquipment()` and `DrawOrgan()` for texture mode

### Step 15: Implement DebugLimbDrawStrategy ✅
- [x] Implement debug rectangle rendering for held items in `DebugLimbDrawStrategy.cs`
- [x] Use distinct colors for equipment and organs
- [x] Ensure debug mode matches texture mode positioning exactly

### Step 16: Refactor CreatureLimbRenderer ✅
- [x] Add `CreatureAnimationController` field (internally created)
- [x] Replace legacy logic with controller-driven `PlayWalk()` / `PlayIdle()` via `SetMoving()`
- [x] Replace draw logic with `JointPoseApplier.Apply()` + transform iteration
- [x] Add held-item detection and `DrawHeldItem()` calls at hand positions
- [x] Preserve existing layout caching and draw-order sorting
- [x] Forward `OnAnimationEvent` from controller

### Step 17: Update DungeonTileRenderer.DrawPlayerSprite() ✅
- [x] Pass weapon texture from `GetOrRenderWeaponTexture()` to `_limbRenderer.SetHeldItemTexture()`
- [x] Trigger swing animation on player attack input via `_playerLimbRenderer?.PlaySwing()`

### Step 18: Update MonsterRenderer ✅
- [x] Add per-monster `CreatureAnimationController` instances
- [x] Replace legacy swing rotation with `PlaySwing()` calls
- [x] Wire monster swing timer to animation controller

---

## Phase 4: Species Animation Metadata ✅

### Step 19: Extend BodyPartSlotTemplate ✅
- [x] Add `JointConstraint? JointConstraint` parameter to `BodyPartSlotTemplate`
- [x] Verified round-trip through JSON deserialization via `SpeciesDefinitionService`

### Step 20: Update Species JSON Files ✅
- [x] Add `jointConstraint` fields to humanoid slots in `human.json`
- [x] Add `jointConstraint` fields to humanoid slots in `orc.json`
- [x] Define min/max rotation limits and rest rotation for each joint type

### Step 21: Species Animation Metadata (Future Extensions)
- [ ] Design species-specific animation modifier system (e.g., quadrupeds, flying creatures)
- [ ] Add optional animation clip overrides per species
- [ ] Document extension points for custom species animations

---

## Phase 5: Animation Clip Implementation ✅

### Step 22: Implement Walk Clip (Humanoid) ✅
- [x] Define keyframes for left/right leg alternation
- [x] Add arm counter-swing tracks
- [x] Set duration to 0.5s per step (1.0s full cycle)
- [x] Add footstep events at heel-strike moments
- [x] Support multi-limb species (tail sway, wing flap)

### Step 23: Implement Idle Clip ✅
- [x] Define subtle body sway keyframes
- [x] Add torso micro-rotation
- [x] Set looping with low-amplitude motion

### Step 24: Implement Swing Clip (All Grip Styles) ✅
- [x] Define windup, strike, follow-through keyframes
- [x] Add upper arm, lower arm, hand, finger rotation tracks
- [x] Per-grip profiles: OneHandLight, OneHandMedium, OneHandHeavy, TwoHandLight, TwoHandHeavy, DualWield, TripleWield
- [x] Add "windup_start", "impact", "follow_through_complete" events
- [x] Dual wield staggered hand animation

### Step 25-26: Additional Clip Variations (Future)
- [ ] Implement kick animation with leg extension
- [ ] Implement headbutt animation with torso/head thrust
- [ ] Add animation events for kick and headbutt impact

---

## Phase 6: Grip & Weapon Integration ✅

### Step 27: Implement GripCalculator.DetermineGrip() ✅
- [x] Write mass-to-strength ratio logic
- [x] Handle edge cases (too heavy, too light, missing hands)

### Step 28: Implement GripCalculator.AssignGrips() ✅
- [x] Implement single-hand assignment
- [x] Implement two-hand assignment with dominant/support distribution
- [x] Implement dual-wield and triple-wield assignment

### Step 29: Wire Grip Calculation into Animation Pipeline ✅
- [x] Create `GripAssessmentService` bridging `CreatureEntity` + `ItemInstance` to `GripAssessment`
- [x] Add `RecalculatePlayerGrip()` to `DungeonGameScene`
- [x] Wire grip recalculation into player limb renderer initialization
- [x] Add per-frame weapon-change detection via `_lastKnownWeaponId` tracking
- [x] Wire grip recalculation into `invalidateWeaponCache` callback
- [x] Pass grip style to `SwingClipFactory` via `CreatureAnimationContext`

### Step 30: Wire Animation Events to Gameplay ✅
- [x] Subscribe `_playerLimbRenderer.OnAnimationEvent` in `DungeonGameScene`
- [x] Route "impact" events to `GameSoundId.WeaponHit` sound
- [x] Route "footstep" events to `GameSoundId.PlayerFootstep` sound
- [x] Call `InitializeAnimation()` explicitly during player renderer creation

---

## Phase 7: Polish & Validation 🔄

### Step 31: Event ID Constants Migration ✅
- [x] Migrate `SwingClipFactory` hardcoded event strings to `AnimationEventId` constants
- [x] Migrate `WalkClipFactory` hardcoded event strings to `AnimationEventId` constants

### Step 32: Armour & Equipment Rendering ✅
- [x] Remove debug-mode gate on armour/equipment overlay rendering in `CreatureLimbRenderer.DrawWithPose()`
- [x] Implement `TextureLimbDrawStrategy.DrawEquipment()` fallback to debug strategy (was a no-op)
- [x] Update `ILimbDrawStrategy.DrawEquipment()` doc comment (no longer debug-only)
- [x] Equipment now renders in both debug and texture modes
- [ ] Verify organs render with same animation as parent body part
- [ ] Ensure draw order is correct (organ -> body -> armour)

### Step 33: Multi-Species Testing
- [ ] Test walk/swing animations with humanoid species
- [ ] Test 4-armed species with quad-wield weapons
- [ ] Test species with tails (tail animation during walk)
- [ ] Test species with wings (wing flap during idle/walk)
- [ ] Document any species-specific edge cases

### Step 34: Performance & Visual Validation
- [ ] Profile pose computation (target: <1ms per creature)
- [ ] Enable debug rendering and verify joint articulation correctness
- [ ] Switch to texture rendering and verify parity with debug mode
- [ ] Test with 20+ creatures on screen simultaneously
- [ ] Fix any visual glitches or performance bottlenecks

---

## Known Issues & Risks

### Current Blockers
- None

### Resolved Risks
1. **Pivot Point Accuracy:** Solved via `PivotOffset` in `LimbLayoutEntry` and hierarchical accumulation in `JointPoseApplier`.
2. **Per-Entity Animation State:** Solved by giving each creature its own `CreatureAnimationController` instance.
3. **Species Metadata Round-Trip:** Solved by adding `JointConstraint` to `BodyPartSlotTemplate` and verifying JSON deserialization through `SpeciesDefinitionService`.

### Remaining Risks
1. **Performance with Many Creatures:** Pose computation for 50+ creatures may exceed frame budget.
   - *Mitigation:* Clip caching, transform batching, and optional animation LOD.

2. **Species Variation Explosion:** Supporting quadrupeds, flying creatures, and invertebrates may require significant clip factory logic.
   - *Mitigation:* Start with humanoid species, add species-specific overrides incrementally.

3. **Animation Blending Edge Cases:** Blending walk and swing may produce unnatural poses if masks overlap.
   - *Mitigation:* Strict mask definitions and visual testing.

---

## Testing Checklist

### Unit Tests
- [ ] `AnimationTrack.Evaluate()` interpolation
- [ ] `AnimationPose.Blend()` weight mixing
- [ ] `AnimationResolver.ResolveFinalPose()` layer priority
- [ ] `GripCalculator` edge cases
- [ ] `JointConstraint.Clamp()` boundaries

### Integration Tests
- [x] Species definition loading (30/31 passed; 1 pre-existing count mismatch)
- [ ] `JointPoseApplier.Apply()` hierarchy correctness
- [ ] `CreatureAnimationController` layer transitions

### Visual Tests
- [ ] Walk animation: legs alternate, arms counter-swing
- [ ] Swing animation: weapon follows hand arc, timing correct
- [ ] Multi-arm species: all limbs animate independently
- [ ] Armour: follows body part motion exactly
- [ ] Debug vs. texture mode: identical motion

### Performance Tests
- [ ] Single creature pose computation: <1ms
- [ ] 20 creatures on screen: >30 FPS
- [ ] 50 creatures on screen: >20 FPS (acceptable minimum)

---

## Documentation Updates Required

- [ ] Update `GraphicsEngine.instructions.md` with animation architecture guidance
- [ ] Update `Core.instructions.md` with animation primitive usage examples
- [ ] Add animation system diagram to main README
- [x] Document standard animation event IDs (`AnimationEventId.cs`)
- [x] Document grip style determination algorithm (`GripCalculator.cs`, `GripAssessmentService.cs`)
- [ ] Add troubleshooting guide for common animation issues

---

**Document Version:** 2.1  
**Last Updated:** 2025-07-17  
**Status:** Phase 7 Active — Steps 31-32 Complete, Steps 33-34 Remaining
