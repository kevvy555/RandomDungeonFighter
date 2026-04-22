# Articulated Joint Animation System — Full Specification

## 1. Executive Summary

This specification defines a complete, extensible articulated joint animation system for RandomDungeonFighter2 that replaces the current flat sine-wave walk animation and whole-sprite swing rotation with a hierarchical, pose-based animation architecture.

**Core Requirements:**
- Engine-agnostic Core animation primitives for 3D portability
- Hierarchical joint poses with pivot-based transform accumulation
- Support for walk, idle, swing, and custom animation clips
- Multi-arm, multi-weapon, multi-species extensibility
- Automatic weapon grip style determination based on creature stats and weapon properties
- Animation blending and layering
- Debug and texture rendering parity
- Armour, organ, and worn-item compatibility
- No multi-frame sprites; all animation is code-driven procedural joint articulation

---

## 2. Architecture Overview

### 2.1 Project Boundaries

| Project | Responsibility |
|---------|----------------|
| **Core** | Animation primitives, keyframes, clips, poses, constraints, grip calculation, species-specific animation metadata |
| **GraphicsEngine** | Pose applier, clip factories, pivot accumulation, render-mode strategies, MonoGame/Nez integration |
| **DataAccess** | Species animation template loading (future extension; initial clips are code-driven) |

### 2.2 Layered Architecture

```
┌─────────────────────────────────────────────────────┐
│          GraphicsEngine (Rendering Layer)           │
│  ┌───────────────────────────────────────────────┐  │
│  │  CreatureLimbRenderer (Pose Consumer)         │  │
│  │    ↓                                           │  │
│  │  ArticulatedPoseApplier (Pivot Accumulation)  │  │
│  │    ↓                                           │  │
│  │  AnimationClipFactory (Clip Generation)       │  │
│  └───────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────┘
						 ↓
┌─────────────────────────────────────────────────────┐
│          Core (Animation Primitives)                │
│  ┌───────────────────────────────────────────────┐  │
│  │  AnimationResolver (Layer Blending)           │  │
│  │    ↓                                           │  │
│  │  AnimationClip (Keyframe Collection)          │  │
│  │    ↓                                           │  │
│  │  AnimationPose (Per-Part Transform)           │  │
│  │    ↓                                           │  │
│  │  GripCalculator (Weapon Hold Style)           │  │
│  └───────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────┘
```

---

## 3. Core Animation Primitives (CoreGameEngine)

### 3.1 AnimationKeyframe

Represents a single keyframe for one body part at a specific time.

```csharp
namespace RandomDungeonFighter.CoreGameEngine.Animation;

public sealed record AnimationKeyframe
{
	public required BodyPartType PartType { get; init; }
	public required int SideIndex { get; init; }
	public required float TimeSeconds { get; init; }
	public required float RotationRadians { get; init; }
	public float OffsetX { get; init; } = 0f;
	public float OffsetY { get; init; } = 0f;
}
```

### 3.2 AnimationTrack

A sorted collection of keyframes for a single body part, with interpolation support.

```csharp
public sealed class AnimationTrack
{
	public required BodyPartType PartType { get; init; }
	public required int SideIndex { get; init; }
	private readonly List<AnimationKeyframe> _keyframes = new();

	public void AddKeyframe(AnimationKeyframe keyframe);
	public AnimationKeyframe Evaluate(float timeSeconds); // Linear interpolation
}
```

### 3.3 AnimationClip

A reusable animation clip composed of multiple tracks.

```csharp
public sealed class AnimationClip
{
	public required string ClipId { get; init; }
	public required float DurationSeconds { get; init; }
	public required bool IsLooping { get; init; }
	private readonly Dictionary<(BodyPartType, int), AnimationTrack> _tracks = new();

	public void AddTrack(AnimationTrack track);
	public AnimationPose SamplePose(float timeSeconds);
	public IReadOnlyCollection<AnimationEvent> GetEventsInRange(float startTime, float endTime);
}
```

### 3.4 AnimationPose

A snapshot of per-part transforms at a specific moment.

```csharp
public sealed class AnimationPose
{
	private readonly Dictionary<(BodyPartType, int), PartPose> _partPoses = new();

	public void SetPartPose(BodyPartType partType, int sideIndex, float rotation, float offsetX = 0f, float offsetY = 0f);
	public bool TryGetPartPose(BodyPartType partType, int sideIndex, out PartPose pose);
	public AnimationPose Blend(AnimationPose other, float weight); // For layering
}

public readonly record struct PartPose(float RotationRadians, float OffsetX, float OffsetY);
```

### 3.5 AnimationLayer

Represents a blendable animation layer with priority and weight.

```csharp
public sealed class AnimationLayer
{
	public required string LayerId { get; init; }
	public required int Priority { get; init; } // Higher = overrides lower
	public required AnimationClip Clip { get; init; }
	public required float Weight { get; set; } // 0.0 to 1.0 for blending
	public required float CurrentTime { get; set; }
	public required BodyPartMask AffectedParts { get; init; } // Which parts this layer controls
}

public sealed class BodyPartMask
{
	private readonly HashSet<(BodyPartType, int)> _parts = new();

	public void Include(BodyPartType partType, int sideIndex);
	public void Exclude(BodyPartType partType, int sideIndex);
	public bool Contains(BodyPartType partType, int sideIndex);

	public static BodyPartMask UpperBody(); // Head, torso, arms
	public static BodyPartMask LowerBody(); // Legs, tail
	public static BodyPartMask LeftArm();
	public static BodyPartMask RightArm();
	public static BodyPartMask AllParts();
}
```

### 3.6 AnimationResolver

Manages multiple layers and produces a final blended pose.

```csharp
public sealed class AnimationResolver
{
	private readonly List<AnimationLayer> _layers = new();

	public void AddLayer(AnimationLayer layer);
	public void RemoveLayer(string layerId);
	public void UpdateLayers(float deltaTime);
	public AnimationPose ResolveFinalPose(); // Blend all active layers by priority/weight
}
```

### 3.7 JointConstraint

Defines articulation limits for a body part joint.

```csharp
public sealed record JointConstraint
{
	public required JointType JointType { get; init; }
	public float MinRotationRadians { get; init; } = float.MinValue;
	public float MaxRotationRadians { get; init; } = float.MaxValue;
	public float RestRotationRadians { get; init; } = 0f;

	public float Clamp(float rotation) => Math.Clamp(rotation, MinRotationRadians, MaxRotationRadians);
}
```

### 3.8 AnimationEvent

Animation events for gameplay synchronization (e.g., "impact", "footstep", "release_projectile").

```csharp
public sealed record AnimationEvent
{
	public required string EventId { get; init; }
	public required float TimeSeconds { get; init; }
	public Dictionary<string, object>? Metadata { get; init; }
}
```

### 3.9 GripStyle & GripCalculator

Determines how a creature holds a weapon based on stats and weapon properties.

```csharp
public enum GripStyle
{
	None,
	OneHandLight,   // Dagger, wand
	OneHandMedium,  // Sword, axe
	OneHandHeavy,   // Maul (if strong enough)
	TwoHandLight,   // Staff, spear
	TwoHandHeavy,   // Greatsword, warhammer
	DualWield,      // Two light weapons
	TripleWield     // Three+ weapons (multi-armed species)
}

public sealed class GripCalculator
{
	public GripStyle DetermineGrip(
		ICreatureStats stats,
		IReadOnlyList<BodyPartComponent> hands,
		ItemInstance weapon);

	public IReadOnlyList<(BodyPartComponent Hand, float GripStrength)> AssignGrips(
		ICreatureStats stats,
		IReadOnlyList<BodyPartComponent> hands,
		IReadOnlyList<ItemInstance> weapons,
		GripStyle style);
}
```

---

## 4. GraphicsEngine Animation Infrastructure

### 4.1 ArticulatedPoseApplier

Converts an `AnimationPose` into screen-space positions with hierarchical pivot accumulation.

```csharp
namespace RandomDungeonFighter.GraphicsEngine.Animation;

public sealed class ArticulatedPoseApplier
{
	public IReadOnlyList<LimbTransform> ApplyPose(
		AnimationPose pose,
		IReadOnlyList<LimbLayoutEntry> restLayout,
		LimbHierarchyRules hierarchy,
		float facingAngle);
}

public readonly record struct LimbTransform(
	BodyPartType PartType,
	int SideIndex,
	Vector2 ScreenPosition,
	float TotalRotation,
	float Width,
	float Height,
	int DrawOrder);
```

**Algorithm:**
1. Sort parts by hierarchy (roots first: torso, then arms, legs, tail, etc.)
2. For each part:
   - Start with rest layout offset/size
   - Apply animation pose rotation + offset
   - Accumulate parent transform (parent position + parent rotation applied to child pivot)
   - Apply global facing angle
   - Store final screen position + total rotation

### 4.2 AnimationClipFactory

Factory for generating procedural animation clips.

```csharp
public sealed class AnimationClipFactory
{
	public AnimationClip CreateWalkClip(SpeciesDefinition species, float stepDurationSeconds = 0.5f);
	public AnimationClip CreateIdleClip(SpeciesDefinition species);
	public AnimationClip CreateSwingClip(
		SpeciesDefinition species,
		GripStyle gripStyle,
		BodyPartComponent[] participatingHands,
		float swingDurationSeconds = 0.25f,
		float arcDegrees = 90f);
	public AnimationClip CreateKickClip(SpeciesDefinition species, int legIndex);
	public AnimationClip CreateHeadbuttClip(SpeciesDefinition species);
}
```

### 4.3 CreatureAnimationController

Per-creature animation state manager (lives in GraphicsEngine, wraps `AnimationResolver`).

```csharp
public sealed class CreatureAnimationController
{
	private readonly AnimationResolver _resolver = new();
	private readonly AnimationClipFactory _clipFactory;

	public void PlayWalk();
	public void PlayIdle();
	public void PlaySwing(GripStyle gripStyle, BodyPartComponent[] hands, float duration, float arc);
	public void StopSwing();
	public void Update(float deltaTime);
	public AnimationPose GetCurrentPose() => _resolver.ResolveFinalPose();
}
```

---

## 5. Rendering Integration

### 5.1 CreatureLimbRenderer Refactor

**Before:** Flat sine-wave per-part animation in `ComputeAnimation()`.

**After:** Hierarchical pose consumer.

```csharp
public sealed class CreatureLimbRenderer
{
	private readonly ArticulatedPoseApplier _poseApplier = new();
	private readonly CreatureAnimationController _animController;

	public void Update(float deltaTime, bool isMoving)
	{
		if (isMoving)
			_animController.PlayWalk();
		else
			_animController.PlayIdle();

		_animController.Update(deltaTime);
	}

	public void Draw(SpriteBatch sb, Vector2 screenPos, float facingAngle, ...)
	{
		var pose = _animController.GetCurrentPose();
		var transforms = _poseApplier.ApplyPose(pose, _layout, _hierarchy, facingAngle);

		foreach (var transform in transforms.OrderBy(t => t.DrawOrder))
		{
			_drawStrategy.DrawLimb(sb, ..., transform.ScreenPosition, transform.TotalRotation, ...);

			// Draw held item if present
			if (HasHeldItem(transform.PartType, transform.SideIndex))
				_drawStrategy.DrawEquipment(sb, ..., weaponTexture, transform.ScreenPosition, transform.TotalRotation, ...);
		}
	}
}
```

### 5.2 ILimbDrawStrategy Extension

Add weapon/equipment rendering:

```csharp
public interface ILimbDrawStrategy
{
	void DrawLimb(...);
	void DrawOrgan(...);
	void DrawEquipment(
		SpriteBatch sb,
		Vector2 screenPos,
		Texture2D equipmentTexture,
		float rotation,
		float transparency);
}
```

**TextureLimbDrawStrategy:**
- Implement `DrawEquipment()` to render weapon textures at hand positions.

**DebugLimbDrawStrategy:**
- Implement `DrawEquipment()` to draw a colored rectangle representing the weapon.

### 5.3 Weapon Texture Integration

**DungeonTileRenderer:**
- Remove old `swingRot` computation (line 824-830).
- Pass `_limbRenderer` the weapon texture from `GetOrRenderWeaponTexture()`.
- `_limbRenderer` will internally call `_drawStrategy.DrawEquipment()` when drawing hands with held items.

**MonsterRenderer:**
- Replace per-monster walk-cycle tracking with `CreatureAnimationController`.
- Replace legacy swing rotation with articulated swing animation.

---

## 6. Species Animation Metadata

### 6.1 Data Model Extension

**BodyPartSlotTemplate (Core):**
Add optional joint constraints.

```csharp
public sealed record BodyPartSlotTemplate
{
	// Existing fields...
	public JointConstraint? JointConstraint { get; init; }
}
```

**human.json (DataAccess):**
```json
{
  "bodyParts": [
	{
	  "partType": "UpperArm",
	  "jointConstraint": {
		"jointType": "BallSocket",
		"minRotationRadians": -2.0,
		"maxRotationRadians": 2.0,
		"restRotationRadians": 0.0
	  }
	}
  ]
}
```

---

## 7. Animation Clip Specifications

### 7.1 Walk Cycle

**Duration:** 0.5 seconds per step (1.0 second full cycle)

**Keyframes (Humanoid):**
- **t=0.0s:** Left leg forward, right leg back, arms counter-swing
- **t=0.25s:** Both legs neutral, arms neutral
- **t=0.5s:** Right leg forward, left leg back, arms counter-swing
- **t=0.75s:** Both legs neutral, arms neutral
- **t=1.0s:** Loop to t=0.0s

**Parts Animated:**
- Upper leg (hip rotation)
- Lower leg (knee hinge)
- Foot (ankle hinge)
- Upper arm (shoulder counter-swing)
- Lower arm (elbow follow)

### 7.2 Idle Animation

**Duration:** 2.0 seconds looping

**Keyframes:**
- Subtle head bob (±2°)
- Torso slight rotation (±1°)
- Arms hang naturally with micro-sway

### 7.3 Swing Animation

**Duration:** 0.25 seconds (configurable)

**Grip Styles:**

| Grip Style | Participating Hands | Arc | Phases |
|------------|---------------------|-----|--------|
| OneHandLight | 1 | 90° | Windup (30%) → Strike (20%) → Follow-through (50%) |
| OneHandHeavy | 1 | 120° | Windup (40%) → Strike (20%) → Follow-through (40%) |
| TwoHandLight | 2 | 100° | Both hands move in sync, wider arc |
| TwoHandHeavy | 2 | 140° | Slower windup, more follow-through |
| DualWield | 2 | 80° each | Alternating or synchronized arcs |

**Keyframes (OneHandMedium example):**
- **t=0.0s:** Rest position, hand at side
- **t=0.075s (30%):** Windup peak, arm back 45°, upper arm rotated back, lower arm cocked
- **t=0.125s (50%):** Strike point, arm extended forward 45°, weapon tip at maximum velocity
- **t=0.25s (100%):** Follow-through, arm sweeps down, returns to near-rest

**Animation Events:**
- `"windup_start"` at t=0.0s
- `"impact"` at t=0.125s (when damage calculation should occur)
- `"follow_through_complete"` at t=0.25s

### 7.4 Kick Animation

**Duration:** 0.3 seconds

**Keyframes:**
- **t=0.0s:** Leg at rest
- **t=0.1s:** Knee raise, hip flexion
- **t=0.15s:** Leg extension, foot forward (impact point)
- **t=0.3s:** Leg return to rest

**Event:** `"kick_impact"` at t=0.15s

### 7.5 Headbutt Animation

**Duration:** 0.2 seconds

**Keyframes:**
- **t=0.0s:** Head neutral
- **t=0.05s:** Torso/head lean back
- **t=0.1s:** Head thrust forward (impact point)
- **t=0.2s:** Return to neutral

**Event:** `"headbutt_impact"` at t=0.1s

---

## 8. Multi-Limb & Multi-Weapon Support

### 8.1 Four-Armed Species

**Grip Assignment:**
- `GripCalculator.AssignGrips()` distributes weapons across available hands based on strength and weapon mass.
- Example: A four-armed creature with high strength might dual-wield two heavy weapons (one per pair of arms).

**Animation Clips:**
- `AnimationClipFactory.CreateSwingClip()` accepts an array of `BodyPartComponent[]` hands.
- Each hand gets its own `AnimationTrack` with offset timing for coordinated strikes.

### 8.2 Dual-Wield & Triple-Wield

**Grip Styles:**
- `DualWield`: Two hands, two weapons, alternating or synchronized arcs.
- `TripleWield`: Three hands, three weapons (requires species with 3+ arms).

**Animation Strategy:**
- Stagger swing timing by 0.1s per weapon for alternating strikes.
- Or synchronize all hands for a simultaneous power strike.

---

## 9. Armour & Organ Layering

### 9.1 Rendering Order

**Existing:** `LimbLayoutEntry.DrawOrder` already supports layered rendering.

**Extension:**
- Organs render first (lowest draw order).
- Body parts render next.
- Armour/equipment renders on top (highest draw order per layer).

### 9.2 Armour Animation

**Requirement:** Armour must follow body-part animation exactly.

**Implementation:**
- `WornItemEntry` already exists in Core with `LayerIndex`.
- `ILimbDrawStrategy.DrawEquipment()` is called for each worn item after drawing the underlying body part.
- Armour inherits the same `transform.ScreenPosition` and `transform.TotalRotation` as the body part it covers.

---

## 10. Weapon Grip Determination Algorithm

### 10.1 Input

- `ICreatureStats.Strength`
- `BodyPartComponent.Width` and `BodyPartComponent.Depth` (hand size)
- `ItemInstance.Mass` (weapon weight)
- `ItemInstance.RequiredStrength` (optional metadata)
- Available hands count

### 10.2 Logic

```csharp
public GripStyle DetermineGrip(ICreatureStats stats, IReadOnlyList<BodyPartComponent> hands, ItemInstance weapon)
{
	var handCount = hands.Count;
	var weaponMass = weapon.Mass;
	var strength = stats.Strength;

	// Calculate effective carry capacity per hand
	var carryCapacityPerHand = strength * 2.0f; // Example scaling

	if (weaponMass <= carryCapacityPerHand * 0.3f)
		return GripStyle.OneHandLight;

	if (weaponMass <= carryCapacityPerHand * 0.7f)
		return GripStyle.OneHandMedium;

	if (weaponMass <= carryCapacityPerHand)
		return GripStyle.OneHandHeavy;

	// Too heavy for one hand, require two hands
	if (handCount >= 2 && weaponMass <= carryCapacityPerHand * 2.0f * 0.7f)
		return GripStyle.TwoHandLight;

	if (handCount >= 2 && weaponMass <= carryCapacityPerHand * 2.0f)
		return GripStyle.TwoHandHeavy;

	// Weapon too heavy even for two hands
	return GripStyle.None;
}
```

### 10.3 Multi-Weapon Assignment

```csharp
public IReadOnlyList<(BodyPartComponent Hand, float GripStrength)> AssignGrips(
	ICreatureStats stats,
	IReadOnlyList<BodyPartComponent> hands,
	IReadOnlyList<ItemInstance> weapons,
	GripStyle style)
{
	var assignments = new List<(BodyPartComponent, float)>();

	switch (style)
	{
		case GripStyle.OneHandLight:
		case GripStyle.OneHandMedium:
		case GripStyle.OneHandHeavy:
			assignments.Add((hands[0], 1.0f)); // Single hand, full grip
			break;

		case GripStyle.TwoHandLight:
		case GripStyle.TwoHandHeavy:
			assignments.Add((hands[0], 0.6f)); // Dominant hand
			assignments.Add((hands[1], 0.4f)); // Support hand
			break;

		case GripStyle.DualWield:
			assignments.Add((hands[0], 1.0f)); // Right hand
			assignments.Add((hands[1], 1.0f)); // Left hand
			break;

		case GripStyle.TripleWield:
			for (int i = 0; i < Math.Min(3, hands.Count); i++)
				assignments.Add((hands[i], 1.0f));
			break;
	}

	return assignments;
}
```

---

## 11. Animation Event Hooks

### 11.1 Event Dispatch

**AnimationClip:**
```csharp
public IReadOnlyCollection<AnimationEvent> GetEventsInRange(float startTime, float endTime)
{
	return _events.Where(e => e.TimeSeconds >= startTime && e.TimeSeconds < endTime).ToList();
}
```

**CreatureAnimationController:**
```csharp
public void Update(float deltaTime)
{
	var oldTime = _currentTime;
	_currentTime += deltaTime;

	var events = _currentClip.GetEventsInRange(oldTime, _currentTime);
	foreach (var evt in events)
		OnAnimationEvent?.Invoke(evt);

	_resolver.UpdateLayers(deltaTime);
}

public event Action<AnimationEvent>? OnAnimationEvent;
```

### 11.2 Gameplay Integration

**DungeonTileRenderer (or combat orchestrator):**
```csharp
_limbRenderer.AnimationController.OnAnimationEvent += HandleAnimationEvent;

void HandleAnimationEvent(AnimationEvent evt)
{
	switch (evt.EventId)
	{
		case "impact":
			// Trigger damage calculation
			_combatService.ResolveMeleeStrike(...);
			break;

		case "footstep":
			// Play footstep sound
			_audioService.PlaySound("footstep");
			break;

		case "release_projectile":
			// Spawn projectile entity
			_projectileService.Fire(...);
			break;
	}
}
```

---

## 12. Testing Strategy

### 12.1 Unit Tests (Core)

- `AnimationTrack.Evaluate()` interpolation correctness
- `AnimationPose.Blend()` weight mixing
- `AnimationResolver.ResolveFinalPose()` layer priority
- `GripCalculator.DetermineGrip()` edge cases (zero strength, massive weapon, etc.)
- `JointConstraint.Clamp()` boundary validation

### 12.2 Integration Tests (GraphicsEngine)

- `ArticulatedPoseApplier.ApplyPose()` pivot accumulation correctness
- `AnimationClipFactory.CreateWalkClip()` produces valid keyframes
- `CreatureAnimationController` layer blending during walk-to-swing transition

### 12.3 Visual Validation

- Enable debug rendering (`DebugLimbDrawStrategy`) and verify:
  - Arms swing opposite to legs during walk
  - Weapon arc follows hand rotation during swing
  - Multi-armed creatures animate all limbs independently
  - Armour follows body part motion exactly
- Switch to texture rendering (`TextureLimbDrawStrategy`) and verify identical motion

---

## 13. Performance Considerations

### 13.1 Clip Caching

- `AnimationClipFactory` caches generated clips per species.
- Clips are lightweight (just keyframe data) and can be shared across all creatures of the same species.

### 13.2 Pose Computation

- `AnimationResolver.ResolveFinalPose()` is called once per creature per frame.
- Typical creature: ~20 body parts × 2-3 active layers = ~60 keyframe lookups per frame.
- Target: <1ms per creature on modest hardware.

### 13.3 Hierarchical Transform Batching

- `ArticulatedPoseApplier.ApplyPose()` sorts parts once by hierarchy depth, then iterates in order.
- Parent transforms are cached during iteration to avoid redundant calculations.

---

## 14. Future Extensions

### 14.1 Data-Driven Animation Clips

- Move clip generation from `AnimationClipFactory` to JSON/YAML definitions in `DataAccess`.
- Support custom keyframe sequences per species without code changes.

### 14.2 Inverse Kinematics (IK)

- Add IK solver for foot placement on uneven terrain.
- Add IK solver for hand positioning when holding large/awkward items.

### 14.3 Physics-Based Ragdoll

- On creature death, switch from keyframe animation to physics-driven ragdoll.
- Reuse `JointConstraint` as physics joint limits.

### 14.4 3D Engine Migration

- Core animation primitives (`AnimationClip`, `AnimationPose`, `GripCalculator`) remain unchanged.
- Replace `ArticulatedPoseApplier` with a 3D skeletal animation applier.
- Replace `ILimbDrawStrategy` with a 3D mesh/bone renderer.

---

## 15. Success Criteria

1. ✅ Walk animation uses hierarchical joint poses (no flat sine-wave per-part logic).
2. ✅ Swing animation rotates weapon-holding hands through a configurable arc with windup/follow-through.
3. ✅ Debug and texture rendering modes produce identical visual motion.
4. ✅ Multi-armed species (e.g., 4-arm creatures) animate all limbs independently.
5. ✅ Weapon grip style is automatically determined by creature strength and weapon mass.
6. ✅ Armour and organs follow body-part animation exactly.
7. ✅ Animation events trigger gameplay logic (damage calculation at "impact" event).
8. ✅ System supports blending (e.g., walk animation in lower body, swing animation in upper body).
9. ✅ Core animation primitives contain zero MonoGame/Nez dependencies.
10. ✅ Performance target: <1ms per creature per frame for pose computation.

---

## 16. Glossary

| Term | Definition |
|------|------------|
| **Articulated Joint** | A connection point between two body parts that allows rotation within defined constraints |
| **Keyframe** | A snapshot of a body part's rotation/offset at a specific time |
| **Clip** | A reusable collection of animation tracks that defines a complete animation sequence |
| **Pose** | A snapshot of all body parts' transforms at a single moment in time |
| **Layer** | An independent animation sequence that can be blended with other layers |
| **Grip Style** | The way a creature holds a weapon (one-handed, two-handed, dual-wield, etc.) |
| **Pivot Accumulation** | The process of computing child part positions by applying parent rotations and offsets hierarchically |
| **Animation Event** | A tagged moment in an animation timeline that triggers gameplay logic |

---

**Document Version:** 1.0  
**Last Updated:** 2025-04-15  
**Status:** Active Implementation
