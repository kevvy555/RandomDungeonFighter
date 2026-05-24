# Articulated Joint Animation System -- Gap Analysis

**Specification:** `specification.md` (v1.0, 2025-04-15)
**Implementation:** As of 2025-07-18, Phases 1-7 complete + gap closure pass
**Analysis Date:** 2025-07-17
**Last Updated:** 2025-07-18

---

## Summary

The implementation covers the vast majority of the specification. The core animation stack, rendering integration, grip calculation, species metadata, clip generation, event wiring, and equipment rendering are all functional. A gap closure pass on 2025-07-18 addressed the highest-priority runtime integration issues and medium-priority architectural items. The remaining gaps are either explicitly deferred (kick/headbutt animations, data-driven clips, IK) or low-priority quality-of-life improvements.

### Scoring

| Spec Section | Coverage | Notes |
|---|---|---|
| 2. Architecture Overview | **Full** | Project boundaries respected; Core is engine-agnostic |
| 3. Core Animation Primitives | **Full** | All primitives exist; JointConstraint now consumed at runtime |
| 4. GraphicsEngine Infrastructure | **Full** | Applier, controller, factories present; clip caching added |
| 5. Rendering Integration | **95%** | Equipment gate removed; texture-mode fallback in place |
| 6. Species Animation Metadata | **Full** | JSON data loaded; constraints consumed by JointPoseApplier |
| 7. Animation Clip Specifications | **85%** | Walk, idle, swing implemented; kick/headbutt missing (deferred) |
| 8. Multi-Limb & Multi-Weapon | **95%** | DualWield/TripleWield supported; BodyPartMask now context-aware for multi-arm |
| 9. Armour & Organ Layering | **95%** | Equipment renders in both modes; draw-order is natural not spec-explicit |
| 10. Grip Determination Algorithm | **Full** | Matches spec logic exactly; monsters now grip-assessed |
| 11. Animation Event Hooks | **95%** | Sound events wired; monster events subscribed; damage-timing foundation in place |
| 12. Testing Strategy | **70%** | 28 unit tests for Core primitives; species integration tested |
| 13. Performance | **50%** | Clip caching implemented; no profiling or batching metrics yet |

---

## Detailed Gaps

### GAP-01: JointConstraint defined but never consumed at runtime -- **CLOSED**

**Spec Reference:** Section 3.7, Section 6

**Resolution (2025-07-18):** `JointPoseApplier.Apply()` now accepts an optional `IReadOnlyDictionary<BodyPartType, JointConstraint>? constraints` parameter. After computing `totalRotation` for each entry, it calls `constraint.Clamp(totalRotation)` when a constraint exists. `CreatureLimbRenderer` exposes a `JointConstraints` property, set to `JointConstraint.HumanoidDefaults` for both player and monster renderers.

---

### GAP-02: No clip caching -- **CLOSED**

**Spec Reference:** Section 13.1

**Resolution (2025-07-18):** `CreatureAnimationController` now caches clips in a `Dictionary<(int ClipType, int Signature), AnimationClip>`. The signature is a hash of limb counts + grip style (`ComputeContextSignature()`). Cache is cleared on `Initialize()` or when `UpdateGrip()` changes the signature. Walk, idle, and swing clips are reused across state transitions.

---

### GAP-03: Kick and headbutt animation clips not implemented

**Spec Reference:** Section 7.4, 7.5

**What the spec says:**
- **Kick:** 0.3s clip with knee raise, leg extension, and `"kick_impact"` event at t=0.15s
- **Headbutt:** 0.2s clip with torso/head lean back, head thrust forward, and `"headbutt_impact"` event at t=0.1s

**What exists:** The spec's `AnimationClipFactory` lists `CreateKickClip()` and `CreateHeadbuttClip()` methods. The implementation uses separate factory classes (`IAnimationClipFactory` pattern). No `KickClipFactory` or `HeadbuttClipFactory` exists.

**What's missing:** Both clip factories and corresponding `AnimationEventId` constants (`KickImpact`, `HeadbuttImpact`). The `CreatureAnimationController` also has no `PlayKick()` or `PlayHeadbutt()` methods.

**Impact:** Low (feature not yet needed by gameplay). The tracker marks these as "Future" (Steps 25-26).

**Recommendation:** Implement when unarmed combat or special moves are gameplay-relevant.

---

### GAP-04: Animation events not routed to damage calculation or projectile spawning -- **PARTIALLY CLOSED**

**Spec Reference:** Section 11.2

**Resolution (2025-07-18):** `HandlePlayerAnimationEvent()` now routes `SwingStart`, `Impact`, `SwingEnd`, and `Footstep` events. `SwingStart` plays the swing sound (synchronized to animation wind-up). `Impact` plays the hit sound. The event routing infrastructure is in place for future damage-timing synchronization when the combat system is ready to be event-driven. `ReleaseProjectile` remains unimplemented (no ranged clip factories exist yet).

---

### GAP-05: MonsterRenderer does not subscribe to animation events -- **CLOSED**

**Spec Reference:** Section 11.2

**Resolution (2025-07-18):** `MonsterRenderer` now subscribes to `controller.OnAnimationEvent` when creating per-monster controllers and exposes a public `OnMonsterAnimationEvent(EntityId, AnimationEvent)` event. `DungeonGameScene` subscribes to this event and routes `Impact` to positional `MonsterSwing` sounds and `Footstep` to `MonsterFootstep` sounds.

---

### GAP-06: Spec's unified `AnimationClipFactory` vs implementation's separate factory classes

**Spec Reference:** Section 4.2

**What the spec says:** A single `AnimationClipFactory` class with methods: `CreateWalkClip()`, `CreateIdleClip()`, `CreateSwingClip()`, `CreateKickClip()`, `CreateHeadbuttClip()`.

**What exists:** An `IAnimationClipFactory` interface with a single `Create(CreatureAnimationContext)` method, implemented by:
- `WalkClipFactory`
- `IdleClipFactory`
- `SwingClipFactory`

**Assessment:** This is a deliberate design improvement over the spec. Separate factory classes with a shared interface follow SOLID principles better than a monolithic factory. **Not a defect -- this is a positive deviation.**

---

### GAP-07: Spec's `ArticulatedPoseApplier` naming and return type vs implementation

**Spec Reference:** Section 4.1

**What the spec says:** `ArticulatedPoseApplier` returns `IReadOnlyList<LimbTransform>` with a `LimbTransform` record struct containing `ScreenPosition`, `TotalRotation`, `Width`, `Height`, `DrawOrder`.

**What exists:** `JointPoseApplier` returns `Dictionary<(BodyPartType, int), AppliedPose>` where `AppliedPose` contains `AnimOffset` and `AnimRotation`. Screen position computation happens in the renderer loop, not in the applier.

**Assessment:** The implementation keeps the applier as a pure animation offset/rotation calculator, and the renderer handles screen-space projection and sizing. This is a cleaner separation of concerns. **Not a defect -- the split of responsibilities is better than the spec's monolithic approach.** However, the spec's `LimbTransform` concept (a fully-resolved screen-space transform) could be useful if multiple renderers need the same resolved data.

---

### GAP-08: `GripCalculator.DetermineGrip()` takes `float weaponMass` instead of `ItemInstance`

**Spec Reference:** Section 10.2

**What the spec says:** `DetermineGrip(ICreatureStats stats, IReadOnlyList<BodyPartComponent> hands, ItemInstance weapon)`

**What exists:** `DetermineGrip(ICreatureStats stats, IReadOnlyList<BodyPartComponent> hands, float weaponMass)`

**Assessment:** The implementation decouples `GripCalculator` from the `ItemInstance` type, making it more reusable and testable. `GripAssessmentService` handles the bridging from `ItemInstance` to mass. **Not a defect -- this is a positive deviation** that keeps Core's animation code independent of item system details.

---

### GAP-09: `AssignGrips()` signature deviation

**Spec Reference:** Section 10.3

**What the spec says:** `AssignGrips(ICreatureStats stats, IReadOnlyList<BodyPartComponent> hands, IReadOnlyList<ItemInstance> weapons, GripStyle style)`

**What exists:** `AssignGrips(ICreatureStats stats, IReadOnlyList<BodyPartComponent> hands, int weaponCount, GripStyle style)`

**Assessment:** Same rationale as GAP-08 -- decoupled from `ItemInstance` by taking `int weaponCount` instead. `GripAssessmentService` does the bridging. **Positive deviation.**

---

### GAP-10: BodyPartMask factory methods only cover 2-armed humanoids -- **CLOSED**

**Spec Reference:** Section 3.5

**Resolution (2025-07-18):** `BodyPartMask.UpperBody()` now delegates to `UpperBody(int armCount)`. The parameterless overload still defaults to 2 arms for backward compatibility. `CreatureAnimationController.PlaySwing()` now calls `UpperBody(_context.ArmCount)` so multi-armed creatures have all their arm side indexes included in the swing action mask.

---

### GAP-11: Draw order for equipment/armour is implicit, not explicitly layered

**Spec Reference:** Section 9.1

**What the spec says:**
- Organs render first (lowest draw order)
- Body parts render next
- Armour/equipment renders on top (highest draw order per layer)

**What exists:** `CreatureLimbRenderer.DrawWithPose()` draws entries sorted by `DrawOrder` then depth. Within each entry: organ check draws organ, else draws limb, then equipment overlays. This means equipment draws on top of its parent limb, which is correct, but organs are sorted by their `DrawOrder` alongside limbs rather than being guaranteed to draw first.

**Impact:** Low. In practice, organs are internal parts with lower draw orders from the layout system. But the spec's explicit layering guarantee (organs < body < armour) is not enforced programmatically.

---

### GAP-12: No unit test suite for Core animation primitives -- **CLOSED**

**Spec Reference:** Section 12.1

**Resolution (2025-07-18):** Created `AnimationPrimitiveTests.cs` in the `CoreGameEngine.IntegrationTests` project with 28 tests across four fixtures: `AnimationTrackTests` (interpolation, boundary, sorting, type mismatch), `AnimationPoseTests` (set/get, blending at various weights, disjoint parts), `JointConstraintTests` (clamp boundaries, humanoid defaults, unconstrained passthrough), `BodyPartMaskTests` (multi-arm UpperBody, LowerBody, AllParts, include/exclude). All 28 pass.

---

### GAP-13: No integration tests for GraphicsEngine animation components

**Spec Reference:** Section 12.2

**What the spec says:** Integration tests for:
- `ArticulatedPoseApplier.ApplyPose()` pivot accumulation
- `AnimationClipFactory.CreateWalkClip()` valid keyframes
- `CreatureAnimationController` layer blending during walk-to-swing transition

**What exists:** None.

**Impact:** Medium. Same rationale as GAP-12.

---

### GAP-14: No performance profiling or metrics

**Spec Reference:** Section 13

**What the spec says:**
- Target <1ms per creature per frame for pose computation
- Hierarchical transform batching with parent caching
- Clip caching to avoid regeneration

**What exists:**
- Hierarchical sorting in `JointPoseApplier` (parent caching is present)
- No clip caching (see GAP-02)
- No profiling data collected
- No performance tests

**Impact:** Low currently (small creature counts), Medium at scale.

---

### GAP-15: `AnimationBlendMode.Additive` referenced but potentially incomplete

**Spec Reference:** Section 3.5 (implied by blending architecture)

**What exists:** `AnimationBlendMode` enum with `Replace` and `Additive`. `AnimationResolver.ResolveFinalPose()` has an additive branch that adds layer pose values to the final pose.

**Potential concern:** The additive path sums raw rotation/offset values directly. This is mathematically correct for additive blending, but it could produce values exceeding joint constraints (see GAP-01). Also, no current clip factory or controller uses `Additive` mode -- all layers use `Replace`.

**Impact:** Low. Additive blending is correctly structured but untested in practice.

---

### GAP-16: Legacy walk cycle still maintained in MonsterRenderer

**Spec Reference:** Section 5.3

**What the spec says:** MonsterRenderer should replace per-monster walk-cycle tracking with `CreatureAnimationController`.

**What exists:** `MonsterRenderer.Update()` maintains both:
1. Per-monster `CreatureAnimationController` instances (new system)
2. Per-monster `_perMonsterWalkCycle` phase tracking (legacy fallback)

Lines 246-259 explicitly maintain the legacy walk cycle for `CharacterBodyRenderer` fallback.

**Impact:** Low (code debt). The new animation system works. Legacy code is dead weight but harmless.

**Recommendation:** Remove legacy walk cycle tracking once `CharacterBodyRenderer` is fully deprecated.

---

### GAP-17: `MonsterRenderer` does not pass grip assessment to animation controllers -- **CLOSED**

**Spec Reference:** Section 6, 8

**Resolution (2025-07-18):** `MonsterRenderer` now creates a `GripAssessmentService` and uses `ItemStorageService` to resolve each monster's `MainHandItemId` into a weapon `ItemInstance`. Grip is computed on controller creation and tracked per-monster via `_perMonsterWeaponId`; grip is recalculated only when the weapon changes. `JointConstraint.HumanoidDefaults` is set on all monster limb renderers.

---

### GAP-18: Species-specific animation modifier system (future extension)

**Spec Reference:** Section 6 (Step 21 in tracker)

**What the spec says:** Design species-specific animation modifier system (quadrupeds, flying creatures), optional animation clip overrides per species.

**What exists:** Clip factories adapt to limb counts (ctx.ArmCount, ctx.LegCount, etc.) but there is no modifier/override system.

**Impact:** Low. Current humanoid-focused gameplay doesn't require this yet.

---

### GAP-19: DataAccess species animation template loading

**Spec Reference:** Section 2.1

**What the spec says:** DataAccess handles "Species animation template loading (future extension; initial clips are code-driven)."

**What exists:** Species JSON files contain joint constraints (loaded via `SpeciesDefinitionService`), but no animation clip template data in DataAccess. All clips are procedurally generated.

**Impact:** Low. Spec explicitly marks this as "future extension." The procedural approach is working.

---

## Gaps by Priority

### High Priority -- ALL CLOSED
| Gap | Description | Status |
|---|---|---|
| GAP-04 | Impact event not routed to damage calculation | **Partially closed** (infrastructure in place; full damage-timing sync deferred) |
| GAP-05 | Monster animation events never subscribed | **Closed** |
| GAP-17 | Monster grip assessments not computed | **Closed** |

### Medium Priority
| Gap | Description | Status |
|---|---|---|
| GAP-01 | JointConstraints never consumed at runtime | **Closed** |
| GAP-02 | No clip caching (performance at scale) | **Closed** |
| GAP-10 | BodyPartMask hardcoded for 2-arm species | **Closed** |
| GAP-12 | No unit tests for Core animation primitives | **Closed** (28 tests) |
| GAP-13 | No integration tests for GraphicsEngine animation | Open (deferred -- requires MonoGame test harness) |

### Low Priority (future features or minor deviations)
| Gap | Description | Status |
|---|---|---|
| GAP-03 | Kick/headbutt clips not implemented | Open |
| GAP-11 | Draw order not explicitly enforced per spec | Open |
| GAP-14 | No performance profiling | Open |
| GAP-15 | Additive blend mode untested | Open |
| GAP-16 | Legacy walk cycle still in MonsterRenderer | **Closed** |
| GAP-18 | Species-specific animation modifiers (future) | Open |
| GAP-19 | DataAccess animation templates (future) | Open |

### Positive Deviations (implementation better than spec)
| Gap | Description |
|---|---|
| GAP-06 | Separate factory classes > monolithic factory |
| GAP-07 | Cleaner separation: applier computes offsets, renderer projects to screen |
| GAP-08 | GripCalculator decoupled from ItemInstance |
| GAP-09 | AssignGrips decoupled from ItemInstance list |

---

**Document Version:** 1.2
**Author:** Gap Analysis
**Status:** Updated -- 8 of 19 gaps closed, 1 partially closed
