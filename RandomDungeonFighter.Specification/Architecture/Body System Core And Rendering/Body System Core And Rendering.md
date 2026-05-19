# Body System Core And Rendering Deep Dive

Date: 2026-05-19

Scope:
- RandomDungeonFighter.CoreGameEngine/Physical
- RandomDungeonFighter.CoreGameEngine/Animation
- RandomDungeonFighter.GraphicsEngine/Services/Rendering

## Executive Summary

The current body system is split cleanly by responsibility, but not yet by a single shared movement authority.

- Core is authoritative for anatomy, damageable body-part state, organs, bleed, severance, equipment occupancy, corpse orientation, and per-hand grip metadata.
- Core is not authoritative for per-frame limb transforms. Limb positions are computed in GraphicsEngine from body-part dimensions, side indexes, severed state, animation clips, and renderer-local hierarchy/layout rules.
- The animation stack itself is split across projects: Core owns pose data structures and blending primitives, while GraphicsEngine owns runtime controller state, clip factories, and pose-to-layout projection.
- The player path has a partial render-to-gameplay sync bridge for weapon collision and timing. The monster path is weaker and currently does not carry the same full pose information back into gameplay.
- There are several verified gaps that prevent this from being a fully authoritative body-movement system: duplicated but divergent hierarchy rules, animation context not rebuilding after anatomy changes, species/body-plan articulation data not wired through, and no active consumer for whole-body offset feedback.

## Short Answer

Is the whole body system in sync with animation?

Not fully.

- Anatomy, wounds, severance, equipment occupancy, corpse orientation, and grip metadata are in sync.
- The rendered player weapon pose is partially in sync with gameplay collision.
- Whole-body locomotion pose is still render-owned rather than core-owned.
- Monster pose-to-collision sync is incomplete.
- Full-body authority breaks down around hierarchy duplication, anatomy changes at runtime, and unsupported species/body plans.

## Ownership Split

### What Core Owns

Core owns the live body model and almost all gameplay-relevant state.

- `SpeciesDefinition` and `BodyPartSlotTemplate` define what a species can have.
- `SpeciesBodyGenerator` materializes a creature body as a flat list of `BodyPartComponent` instances.
- `CreatureEntity` owns the resulting body parts, blood state, orientation, held/worn state, death state, and per-hand grip values.
- `HitLocationService`, `BleedService`, and `SeveranceService` mutate the body over time.
- `CompactCombatConditionSnapshotBuilder` turns core body state into a UI-facing snapshot.
- Core animation primitives (`AnimationClip`, `AnimationLayer`, `AnimationResolver`, `AnimationPose`, `JointConstraint`, `DeathPoseFactory`) define how poses are represented and blended.

### What GraphicsEngine Owns

GraphicsEngine owns the runtime pose controller and all actual spatial projection.

- `CreatureAnimationController` chooses and advances clips for idle, walk, swing, leg kick, dungeon nod, and mining recovery.
- `CreatureAnimationContext` reduces a live body to counts and grip state for clip generation.
- `CreatureBodyLayout` turns the flat body list into a normalized 2-D rest layout.
- `JointPoseApplier` converts a pose into per-entry offsets, rotations, foreshortening, and optional whole-body offset.
- `CreatureLimbRenderer` renders the articulated body and exposes cached anchors and weapon pose summaries.
- `DungeonTileRenderer` and `MonsterRenderer` bridge selected render outputs back into gameplay systems.

## Core Body System

### 1. Body Generation

The body starts as species metadata and becomes runtime anatomy through this path:

1. `SpeciesDefinition` declares body slots, organ definitions, wear capabilities, bleed-on-severance values, and aimed-strike penalties.
2. `SpeciesBodyGenerator` creates a flat list of `BodyPartComponent` instances.
3. `CreatureFactory.GenerateBody` pushes those parts into `CreatureEntity.SetBodyParts`, attaches density resolvers, and initializes hand slots.

Important characteristics of the generated body model:

- The body is flat, not a stored transform hierarchy.
- Each part is keyed mainly by `BodyPartType` and `SideIndex`.
- Organs are body parts too, but are marked by `ParentBodyPartId` and `IsOrgan`.
- Physical dimensions drive mass, blood volume, hit weighting, and some later rendering scale.

### 2. Runtime Body State

`BodyPartComponent` is the authoritative source for per-part gameplay state.

Each part can hold:

- anatomy metadata: `PartType`, `JointType`, `SideIndex`
- physical dimensions and mass-derived blood volume
- wound counters and active bleed rate
- severed state
- held item and worn items
- contained organ relationships
- render hint data such as `SpritePathTemplate`

At the creature level, `CreatureEntity` adds:

- the full `BodyParts` collection
- blood pool and blood-loss derived health
- death orientation (`Standing`, `Prone`, `Supine`)
- `RecentlySeveredParts`
- per-hand `WeaponHoldTiltByHandSideIndex`
- per-hand `WeaponHandGripRotationByHandSideIndex`
- dominant hand resolution

### 3. Combat, Bleeding, and Severance

The body system is not only a render source. It is the combat substrate.

- `HitLocationService` picks a part by zone and weighted volume.
- `BleedService` sums `ActiveBleedRate` across body parts and drains creature blood volume.
- `SeveranceService` detaches worn items, destroys child organs, applies stump bleed, subtracts detached blood, and creates a severed-limb world object.
- `CreatureEntity.TryCommitDeath` flips orientation to `Prone` or `Supine` and commits corpse state.

### 4. Equipment and Grip

Equipment and weapon handling are body-aware.

- `EquipService` mutates `WornItems` and `HeldItemId` on specific body parts.
- `GripAssessmentService` reads non-severed hands and the equipped weapon to decide grip style and participating hand side indexes.
- `CreatureEntity` stores the runtime hand tilt and hand grip rotation that the renderer later consumes.

### 5. UI and VFX Snapshots

Core also exports body state into consumers that are not the articulated renderer.

- `CompactCombatConditionSnapshotBuilder` builds per-part status snapshots for the compact body UI.
- `CreatureBleedSnapshot` and `HitBloodBurstRequest` feed drip and hit VFX.
- That means the core body model already drives combat UI and blood effects even when it does not drive the actual pose.

## How Limb Position Is Actually Driven

Core does not keep a live world-space transform per limb. Limb position is derived every frame from a mix of core state and graphics rules.

### Position Driver by Category

| Category | Core data that drives it | Graphics computation that turns that into position |
| --- | --- | --- |
| Torso and head roots | Part dimensions, presence, severed state, body orientation, pose tracks | `CreatureBodyLayout` places rest offsets; `JointPoseApplier` applies torso/head pose; `CreatureLimbRenderer` converts to screen space |
| Arm chain | `UpperArm`, `LowerArm`, `Hand` parts, side indexes, severed state, grip assessment, hand tilt, hand grip rotation, pose tracks | layout builds the chain; pose applier accumulates parent pivots and hand grip rotation; renderer draws held weapon from hand result |
| Finger cluster | Finger parts, side indexes, severed state, optional finger pose tracks | layout spreads fingers across the hand; each finger then follows the hand chain with shared side-based pose lookup |
| Leg chain | `UpperLeg`, `LowerLeg`, `Foot` parts, side indexes, severed state, pose tracks, orientation | layout builds the chain; foreshortening strategies compress/project it; optional body offset can be produced from planted legs |
| Toe cluster | Toe parts, side indexes, severed state | layout distributes toes across the foot; toes mostly inherit foot-driven chain motion because there are no dedicated toe tracks |
| Head sub-parts | Ear, nose, eye, antenna, mandible parts, severed state | layout attaches them statically to the head; they follow head rotation/offset indirectly |
| Tail and wings | Tail and wing parts, severed state, pose tracks | layout attaches them to torso; walk/idle clips provide limited motion |
| Internal organs | Organ health and containment links | layout can place them inside their container for debug/UI-style rendering, but they have no runtime animation tracks |
| Held weapon | Hand side index, hold tilt, hand grip rotation, equipped item state | renderer uses the resolved hand pose plus grip metadata to compute weapon anchor, rotation, width scale, and length foreshortening |

### Detailed Pose Pipeline

1. `CreatureAnimationContext.FromBodyParts` counts live external parts and grip participants.
2. `CreatureAnimationController` chooses active clips and layers based on movement and actions.
3. `AnimationResolver.ResolveFinalPose` blends those layers into one `AnimationPose`.
4. `CreatureBodyLayout.ComputeLayout` rebuilds the current rest layout from live, non-severed parts.
5. `JointPoseApplier.Apply` accumulates parent transforms, applies joint constraints, applies render-side foreshortening strategies, and injects core hand grip rotation into hand joints.
6. `CreatureLimbRenderer.DrawWithPose` turns normalized rest offset plus applied pose into screen positions and caches anchors and weapon pose summaries.
7. `DungeonTileRenderer` and `MonsterRenderer` selectively pass the resulting anchor and weapon information back into gameplay systems.

## Animation Ownership Split

The animation system itself is not entirely in one project.

### Core Animation Layer

Core already owns the engine-agnostic pose model.

- `AnimationPose` stores per-part rotation, offsets, pitch, yaw, and roll.
- `AnimationClip` and `AnimationTrack` sample keyframes into poses.
- `AnimationLayer` and `AnimationResolver` blend multiple clips.
- `JointConstraint` defines articulation limits.
- `DeathPoseFactory` produces corpse poses for prone and supine bodies.
- `GripAssessmentService` bridges body/equipment state into animation-friendly grip semantics.

### Graphics Runtime Layer

Graphics owns the actual runtime animation state machine.

- `CreatureAnimationController` owns layers, clip playback, walk/idle transitions, action swings, additive leg kicks, and event dispatch.
- Clip factories under `Services/Rendering/Animation/ClipFactories` author the actual motion data.
- `JointPoseApplier` and the foreshortening strategies are the last-mile conversion from abstract pose to visible body layout.

That means the pose format is core-owned, but the active controller state is still renderer-owned.

## What Is Working Well Today

| Area | Status | Notes |
| --- | --- | --- |
| Anatomy generation | Strong | Species metadata becomes body parts deterministically through `SpeciesBodyGenerator`. |
| Damageable body model | Strong | Body parts own wound, bleed, organ, and severance state. |
| Equipment occupancy | Strong | Wear and hold state live on the parts that actually carry the equipment. |
| Engine-agnostic pose primitives | Strong | Core animation data structures are reusable and not tied to MonoGame/Nez. |
| Render layout from live anatomy | Strong | Articulated render path recomputes layout from the live body each draw, so missing parts disappear visually. |
| Player weapon pose sync | Partial but meaningful | Hand anchor, weapon width scale, weapon length scale, and weapon animation rotation are copied back for player collision. |
| Corpse orientation sync | Good | Core corpse orientation feeds `DeathPoseFactory` and orientation-specific constraints. |
| UI and blood effects from body state | Good | Body snapshots and bleed snapshots already feed HUD and VFX consumers. |

## Verified Gaps

### 1. Core and Graphics keep two different hierarchy rule sets

This is the highest-risk structural mismatch.

- Core `BodyPartHierarchyRules` says `UpperArm -> Shoulder -> Torso`.
- Graphics `LimbHierarchyRules` says `UpperArm -> Torso` and treats `Shoulder` as a separate torso child.

Why it matters:

- severance cascade uses the core hierarchy
- layout and animation propagation use the graphics hierarchy
- a severed shoulder and an animated shoulder do not mean the same thing in both systems

This is not just duplication. It is duplication with different parentage.

### 2. Animation context is not rebuilt when anatomy changes at runtime

`CreatureAnimationContext.FromBodyParts` deliberately counts only non-severed parts, which is good. The problem is when it runs.

- Player animation is initialized once during bootstrap.
- Monster animation controllers are initialized when the monster first appears.
- After that, body layout is invalidated on draw, but animation controllers are not reinitialized when limbs are severed or regrown.

Consequences:

- arm/leg/head counts in the controller can go stale
- grip participation can go stale after a hand is lost unless another event forces a grip refresh
- clip generation can continue assuming limbs that no longer exist

### 3. Body-plan support exists only as scaffolding

There is a `BodyPlan` enum and a `ForeshorteningStrategyFactory` that supports `Humanoid`, `Quadruped`, and `Spider`.

However:

- `SpeciesDefinition` does not currently carry body-plan selection
- `CreatureLimbRenderer` constructs `JointPoseApplier` with the default humanoid body plan
- player and monster renderers hardwire `JointConstraint.HumanoidDefaults`, `HumanoidProneDefaults`, and `HumanoidSupineDefaults`

Result:

- non-humanoid support is present in code structure but not actually wired into runtime species data

### 4. Species joint metadata is not wired through

`BodyPartSlotTemplate` has an optional `JointConstraint` field, but the active renderers do not read species-provided per-slot constraints.

Instead, renderers assign shared humanoid defaults directly.

Result:

- species can describe articulation metadata in theory
- the articulated runtime does not currently consume it

### 5. Whole-body offset feedback exists as a contract but has no active consumer

The render path can compute `LastBodyOffset` and `DungeonTileRenderer` can forward it through `IBodyOffsetReceiver`.

What is missing:

- no concrete assignment of `BodyOffsetReceiver`
- no implementation found that applies this offset into collision, hitboxes, or interaction volumes

Result:

- rendered body shift from planted-leg foreshortening is effectively visual-only right now

### 6. Monster pose-to-collision sync is weaker than the player path

Player path:

- current hand anchor is queried directly
- width scale is synced
- length foreshortening is synced
- animation rotation offset is synced

Monster path:

- only a cached hand offset is written back to `MonsterService`
- monster weapon collision uses width scale derived from core hold tilt
- monster weapon collision does not receive render-time length foreshortening
- monster weapon collision does not receive render-time animation rotation offset
- the hand offset comes from cached last-draw anchors, so it can lag the latest pose

Result:

- monster weapon collision is only translation-synced, not fully pose-synced

### 7. Legacy renderer fallback is a divergent movement path

`CharacterBodyRenderer` is still used as a fallback for some player/monster rendering paths.

It has its own legacy sine-wave walk/swing behavior and does not participate in the same articulated pose bridge.

Result:

- the codebase still contains two different body rendering/movement models
- any fallback path reduces sync with the articulated movement system

### 8. Runtime grip state is not persisted

`WeaponHoldTiltByHandSideIndex` and `WeaponHandGripRotationByHandSideIndex` are explicitly runtime-only.

Result:

- save/load restores anatomy and equipment state, but not the full in-hand presentation state

## Body Part Control Matrix

This table answers the direct question: what controls each body part today?

| Body part | Core authoritative state | Position source today | Explicit animation control | Current control state |
| --- | --- | --- | --- | --- |
| Head | Anatomy, wound/severance state, organ container, corpse orientation | Root child of torso from `CreatureBodyLayout`, then pose-applied | Walk, Idle, Swing, Dungeon Nod, Death Pose | Good visual coverage, but pose is still render-owned rather than core-owned |
| Torso | Anatomy, blood-volume driver, wound state, corpse orientation | Layout root, then pose-applied | Walk, Idle, Swing, Death Pose | Core owns body state; root motion/body offset is not fully consumed back into gameplay |
| Shoulder | Anatomy, wound/severance state | Static torso child in layout | None | Gap: static render cap only, plus hierarchy disagrees with core severance rules |
| UpperArm | Anatomy, wound/severance state, wearable surface | Arm chain from torso/shoulder line, then pose-applied | Walk, Idle, Swing, Death Pose, Mining Recover | Strong render behavior, but controller does not rebuild automatically after limb loss |
| LowerArm | Anatomy, wound/severance state, wearable surface | Child of upper arm, then pose-applied | Walk, Idle, Swing, Death Pose, Mining Recover | Same as upper arm |
| Hand | Anatomy, wound/severance state, held item, wearable surface, hand tilt, hand grip rotation | Child of lower arm, then pose-applied | Walk, Idle, Swing, Death Pose, Mining Recover | Best current bridge: render hand pose partially feeds gameplay weapon collision |
| Finger | Anatomy, wound/severance state, ring wear | Static spread from hand layout plus shared side-based pose | Idle, Swing | Partial: no unique per-digit control, shared side pose across same-hand fingers |
| UpperLeg | Anatomy, wound/severance state, wearable surface | Child of torso, then leg foreshortening strategy | Walk, Leg Kick, Death Pose | Strong locomotion support, but body offset generated from legs is not wired back into gameplay |
| LowerLeg | Anatomy, wound/severance state, wearable surface | Child of upper leg, then leg foreshortening strategy | Walk, Leg Kick, Death Pose | Same as upper leg |
| Foot | Anatomy, wound/severance state, wearable surface | Child of lower leg, then leg foreshortening strategy | Walk, Leg Kick, Death Pose | Good visual locomotion support |
| Toe | Anatomy, wound/severance state | Static spread from foot layout, follows foot chain | None | Gap: no authored toe motion; toes only inherit parent movement |
| Ear | Anatomy, wound/severance state | Static head child in layout | None | Static render attachment only |
| Nose | Anatomy, wound/severance state | Static head child in layout | None | Static render attachment only |
| Eye | Anatomy, wound/severance state, can also be represented as contained content depending on species data | Usually static head child; layout also supports internal placement patterns | None | Static render attachment only; no independent pose control |
| Tail | Anatomy, wound/severance state | Static torso child plus pose-applied sway | Walk, Idle | Partial: limited clip coverage only |
| Wing | Anatomy, wound/severance state | Static torso child plus pose-applied flap | Walk | Partial: minimal motion coverage and no species body-plan wiring |
| Antenna | Anatomy, wound/severance state | Static head child in layout | None | Static render attachment only |
| Mandible | Anatomy, wound/severance state | Static head child in layout | None | Static render attachment only |
| Brain | Organ health and fatality state | Internal organ placement inside container only | None | Gameplay-only organ state; no movement control |
| Heart | Organ health and fatality state | Internal organ placement inside container only | None | Gameplay-only organ state; no movement control |
| Lung | Organ health and fatality state | Internal organ placement inside container only | None | Gameplay-only organ state; no movement control |
| Liver | Organ health and internal warning state | Internal organ placement inside container only | None | Gameplay-only organ state; no movement control |
| Kidney | Organ health and internal warning state | Internal organ placement inside container only | None | Gameplay-only organ state; no movement control |
| Stomach | Organ health and internal warning state | Internal organ placement inside container only | None | Gameplay-only organ state; no movement control |

## Current Clip Coverage Summary

This is the practical authored-motion coverage at the moment.

| Part family | Explicit clips today |
| --- | --- |
| Torso | Walk, Idle, Swing, Death Pose |
| Head | Walk, Idle, Swing, Dungeon Nod, Death Pose |
| Shoulders | None |
| UpperArm / LowerArm / Hand | Walk, Idle, Swing, Death Pose, Mining Recover |
| Fingers | Idle, Swing |
| UpperLeg / LowerLeg / Foot | Walk, Leg Kick, Death Pose |
| Toes | None |
| Tail | Walk, Idle |
| Wings | Walk |
| Ears / Nose / Eyes / Antennae / Mandibles | None |
| Organs | None |

What is notably missing for a full body-movement stack:

- run-specific locomotion
- strafe-specific locomotion
- jump or airborne pose clips tied into the articulated controller
- hit-reaction and stagger layers
- prone and supine live movement states beyond corpse pose
- shoulder, toe, and head-feature animation
- any species-specific locomotion families wired from data

## Class Diagram

```mermaid
classDiagram
    class SpeciesDefinition {
        +BodyPartSlots
        +Organs
        +WearCapabilities
        +SeveranceBleedRates
    }

    class BodyPartSlotTemplate {
        +PartType
        +MinCount
        +MaxCount
        +JointConstraint
    }

    class SpeciesBodyGenerator {
        +Generate(species, seed)
    }

    class CreatureEntity {
        +BodyParts
        +Orientation
        +WeaponHoldTiltByHandSideIndex
        +WeaponHandGripRotationByHandSideIndex
        +SetBodyParts(parts)
        +TryCommitDeath()
    }

    class BodyPartComponent {
        +PartType
        +SideIndex
        +IsSevered
        +HeldItemId
        +WornItems
        +ChildOrganIds
        +AppliedSeveranceBleedLitresPerSec
    }

    class BodyPartHierarchyRules
    class LimbHierarchyRules
    class EquipService
    class GripAssessmentService
    class AnimationPose
    class AnimationResolver
    class CreatureAnimationController
    class CreatureBodyLayout
    class JointPoseApplier

    class CreatureLimbRenderer {
        +LastBodyOffset
        +LastWeaponForeshorteningScale
        +LastWeaponWidthForeshorteningScale
        +LastWeaponAnimationRotationOffset
    }

    class DungeonTileRenderer
    class GameSessionController
    class MonsterRenderer
    class MonsterService

    SpeciesDefinition --> BodyPartSlotTemplate
    SpeciesBodyGenerator --> SpeciesDefinition
    SpeciesBodyGenerator --> CreatureEntity : creates body parts
    CreatureEntity o-- BodyPartComponent
    BodyPartHierarchyRules --> BodyPartComponent : severance cascade
    LimbHierarchyRules --> BodyPartComponent : render hierarchy
    EquipService --> BodyPartComponent : mutates hold and wear state
    GripAssessmentService --> CreatureEntity : reads live hands and weapon
    AnimationResolver --> AnimationPose : resolves final pose
    CreatureAnimationController --> AnimationResolver
    CreatureLimbRenderer --> CreatureAnimationController
    CreatureLimbRenderer --> CreatureBodyLayout
    CreatureLimbRenderer --> JointPoseApplier
    JointPoseApplier --> AnimationPose
    DungeonTileRenderer --> CreatureLimbRenderer
    DungeonTileRenderer --> GameSessionController : writes player pose sync values
    MonsterRenderer --> CreatureLimbRenderer
    MonsterRenderer --> MonsterService : writes monster hand offsets
```

## Data Flow Diagram

```mermaid
flowchart LR
    Species[SpeciesDefinition and BodyPartSlotTemplate]
    BodyGen[SpeciesBodyGenerator]
    Creature[CreatureEntity]
    Parts[BodyPartComponent collection]
    Combat[HitLocationService / Damage Pipeline / BleedService / SeveranceService]
    Equip[EquipService]
    Grip[GripAssessmentService]
    Snapshot[CompactCombatConditionSnapshotBuilder]
    HUD[CompactSegmentedBodyView]
    AnimCtx[CreatureAnimationContext]
    AnimCtrl[CreatureAnimationController]
    Pose[AnimationResolver and AnimationPose]
    Layout[CreatureBodyLayout]
    Apply[JointPoseApplier]
    Render[CreatureLimbRenderer]
    PlayerSync[DungeonTileRenderer to GameSessionController]
    MonsterSync[MonsterRenderer to MonsterService]
    VFX[CreatureDripManager / blood bursts / severed limb effects]

    Species --> BodyGen --> Creature --> Parts
    Parts --> Combat
    Parts --> Equip
    Creature --> Grip
    Grip --> AnimCtx
    Parts --> AnimCtx
    AnimCtx --> AnimCtrl --> Pose
    Parts --> Layout
    Pose --> Apply
    Layout --> Apply
    Apply --> Render
    Creature --> Render
    Combat --> Snapshot --> HUD
    Combat --> VFX
    Render --> PlayerSync
    Render --> MonsterSync
```

## Sequence Diagram: Player Pose to Gameplay Sync

```mermaid
sequenceDiagram
    participant Scene as DungeonGameScene
    participant Creature as CreatureEntity
    participant Grip as GripAssessmentService
    participant Controller as CreatureAnimationController
    participant Resolver as AnimationResolver
    participant Layout as CreatureBodyLayout
    participant Applier as JointPoseApplier
    participant Limb as CreatureLimbRenderer
    participant Tile as DungeonTileRenderer
    participant Session as GameSessionController
    participant Collision as WeaponWorldObbBuilder

    Scene->>Grip: Assess(creature, equipped weapon)
    Grip-->>Limb: UpdateGrip(...)
    Scene->>Limb: Update(delta, isMoving, movementSpeed)
    Limb->>Controller: SetMoving, SetMovementSpeed, Update
    Controller->>Resolver: ResolveFinalPose()
    Resolver-->>Controller: AnimationPose

    Scene->>Tile: DrawPlayerSprite()
    Tile->>Limb: Draw(body parts, hold tilt, hand grip rotation)
    Limb->>Layout: ComputeLayout(live parts)
    Limb->>Applier: Apply(pose, layout, constraints, orientation)
    Applier-->>Limb: Applied poses and body offset
    Limb-->>Tile: Screen anchors and weapon pose snapshots

    Scene->>Tile: TryGetPlayerWeaponGripWorldTiles(...)
    Tile->>Limb: TryGetCurrentScreenAnchor(Hand)
    Tile-->>Session: PlayerHandTileOffset
    Tile-->>Session: PlayerWeaponWidthForeshorteningScale
    Tile-->>Session: PlayerWeaponForeshorteningScale
    Tile-->>Session: PlayerWeaponAnimationRotationOffset

    Session->>Collision: BuildRelativePartObbs(...)
```

## Sequence Diagram: Damage and Severance Flow

```mermaid
sequenceDiagram
    participant Combat as CreatureMeleeCombatService and Damage Pipeline
    participant HitLoc as HitLocationService
    participant Creature as CreatureEntity
    participant Part as BodyPartComponent
    participant Sever as SeveranceService
    participant Snapshot as CompactCombatConditionSnapshotBuilder
    participant Render as CreatureLimbRenderer and MonsterRenderer

    Combat->>HitLoc: SelectHitTarget(creature, zone)
    HitLoc-->>Combat: Hit body part
    Combat->>Creature: ApplyDamage or ProcessOutcome
    Creature->>Part: Update wound and bleed state

    alt severing hit
        Combat->>Sever: ProcessSeverance(creature, part, species)
        Sever->>Part: Mark severed stump and destroy child organs
        Sever->>Creature: Remove blood and inject severed part info
    end

    Creature->>Snapshot: Build body and blood snapshot
    Snapshot-->>Render: UI and VFX-facing state
    Render->>Render: InvalidateLayout on draw

    Note over Render: Layout updates from current body parts immediately.
    Note over Render: Animation controller context does not currently rebuild automatically after anatomy changes.
```

## What A Fully Body Movement System Needs

### 1. One shared anatomy hierarchy contract

Replace the duplicated rule sets with one shared topology definition consumed by:

- severance and stump logic
- render layout
- animation propagation
- HUD/body-silhouette mapping
- future IK or hit-reaction systems

The first concrete fix is to remove the current shoulder-parent mismatch.

### 2. Species-owned body plan and articulation metadata

Promote runtime body-motion metadata into species data and actually use it.

Needed changes:

- add active `BodyPlan` selection to `SpeciesDefinition`
- pass that into `JointPoseApplier` and the controller pipeline
- consume `BodyPartSlotTemplate.JointConstraint` instead of hardwiring humanoid defaults

That is the minimum step needed to make quadruped and spider support real instead of scaffold-only.

### 3. A real pose-sync contract between rendering and gameplay

The current bridges are ad hoc and asymmetric.

Needed changes:

- define a per-creature `PoseSyncSnapshot` or equivalent core-friendly contract
- include root/body offset, key anchors, per-hand weapon pose, and optionally planted-foot state
- stop relying on renderer caches for monsters and optional callbacks for whole-body offset

### 4. Rebuild animation context when anatomy or equipment changes

The controller must refresh when these events happen:

- severance
- regeneration
- equip or unequip
- held weapon swap
- death orientation transition

At minimum, that refresh needs to rebuild:

- limb counts
- head count
- participating hand list
- clip cache keys
- any body-plan-specific controller state

### 5. Finish pose-to-collision sync for monsters

Monsters need the same collision fidelity as the player.

Needed changes:

- use live current-frame anchors instead of last-draw cached anchors
- export render-time weapon rotation offset per monster
- export render-time weapon length foreshortening per monster
- optionally export whole-body offset if monster hitboxes should track planted-leg shift

### 6. Expand motion coverage beyond the current clip set

For a full-body system, the movement set needs to cover more than walk, idle, swing, kick, and corpse poses.

Priority additions:

1. run and strafe clips
2. jump and airborne states
3. hit-reaction and stagger layers
4. prone and supine non-corpse locomotion if gameplay needs it
5. shoulder and toe motion where visual fidelity matters
6. optional secondary motion for ears, antennae, mandibles, and wings

### 7. Decide whether pose authority should remain render-owned

Right now the renderer computes the final pose and gameplay samples pieces of it afterward.

If the game needs deterministic full-body combat, IK, network sync, or save/load continuity, core should likely own a lightweight pose state or pose snapshot contract rather than treating the renderer as the pose authority.

## Recommended Implementation Order

1. Unify the hierarchy rules and remove the shoulder/upper-arm mismatch.
2. Add anatomy-change refresh hooks so animation context rebuilds after severance/regeneration.
3. Wire body plan and species joint constraints from species data into the articulated runtime.
4. Complete monster pose-to-collision sync and wire whole-body offset consumption.
5. Only after the above, expand the clip set into full-body locomotion and reactions.

## Bottom Line

The current system is a strong anatomy-and-damage model with a capable articulated renderer attached to it, not yet a single authoritative full-body movement system.

What already exists is useful and substantial:

- anatomy generation
- damageable parts
- organs, bleed, and severance
- equipment-aware hands
- layered pose blending
- articulated rendering with foreshortening
- partial gameplay sync for the player weapon path

What is still missing is the authoritative glue:

- one topology source
- one refresh story for anatomy changes
- one species-driven articulation story
- one complete pose-to-gameplay sync path for every creature

That is the difference between a good body model with a render stack and a fully body-driven movement system.