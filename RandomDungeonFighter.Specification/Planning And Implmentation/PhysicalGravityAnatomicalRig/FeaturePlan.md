# Feature #80 - Physical gravity and anatomical 3D rig

Approved 2026-12-01. Branch feature/physical-gravity-anatomical-rig. Dependency #1 / PR #62. Base SHA e5b106c3881d69aea5f212b147378303e30df299. Development SHA 50d47ee2d93feabbe8762086f14ed31adb40a0bb. Stacked branch is a deliberate exception to direct Development branching because migration is unmerged and must not be merged before acceptance. Retarget only after migration accepted. Child issues are ordered checklist links.

## Approved decisions
- D01: Core authority over movement/collision
- D02: Open shafts provide no automatic support
- D03: Only actual climbing mechanics suspend falling
- D04: Anatomy-aware collision dimensions
- D05: Retain dynamic anatomy
- D06: Symmetrical paired limb dimensions
- D07: Procedural anatomical meshes
- D08: Native 3D joint movement instead of legacy 2D conventions
- D09: IK for feet and hands
- D10: Compare native Godot skeleton with existing hierarchy in isolated POC before choosing
- D11: Future modular GLB support; no assets required now
- D12: Core injury/combat/severance authority retained
- D13: Shared pose for rendering and physical combat contact
- D14: All species, not just player
- S05 numerical decision (approved 2026-12-01): 3 metres per canonical tile; activate in desktop production composition. Existing movement tuning unchanged. Save incompatibility is not separately approved; incompatible populated unmarked worlds remain preserved and rejected with explicit error.

## Source review and sequencing
- GroundGravity already sweeps collision; PhysicalPlayerMotion explicitly resets it in connector cells; PhysicalPlayerMotionTest asserts old idle hold. Change that contract rather than adding a second physics engine.
- UpdatePhysical suppresses gravity on any vertical input and uses prescribed jump arc; snapshot and mapper cap fall speed at 6. S02-S04 coordinate these contracts.
- Entrance connectors can bend; gravity must not teleport around bends. Stair motion uses directional annotated treads; test full frames to detect gravity undoing stair lifts.
- TerrainMotionSolver uses cube clearance; PhysicalActorCollision clamps radius to .49 and renderer fits anatomy to diameter. S05 needs scale/clearance and pathfinding/door/camera audit before changing physical sizes.
- SpeciesBodyGenerator independently draws part dimensions and sums template heights. S06 fixes symmetric generation, not existing stored anatomy. CreatureRigLayout uses inferred side/parent and parent-relative pivots; S09 preserves stable IDs and detached branch rules.
- PrimitiveCreatureRig uses boxes and rounded spheres, LegacyCreatureTextures uses first image for sphere. S07/S08 fix UV and geometry separately. PhysicalRigSnapshot shared contact geometry must remain coherent.
- JointPoseMapping maps legacy foreshortening to Euler rotation and offsets; JointConstraint hinge limits reflect legacy conventions. Native pose path must not change legacy rendering semantics. PhysicalCreaturePoses is canonical sampler; no second runtime animation clock. S11 compares skeleton adapter without external assets.
- CreaturePosePlayer bob vertically scales the whole rig; replace with native gait and root translation; IK in Core for shared hit/visual consistency. PhysicalCombatSession owns timeline/impact and grip; S14 retains gameplay timing and aligns visible/contact pose.
- PhysicalCombatDrops currently stores root dimensions and hit location; existing equipment cascade and stable placed object identity must survive S16. Optional branch pose metadata needs persistence review; no duplicate loot or gameplay rigidbody.

## Story links
- [ ] S01 #81 — Restore gravity in open shafts
- [ ] S02 #82 — Explicit ground, airborne and climbing state
- [ ] S03 #83 — Validate generated entrances and stair traversal under gravity
- [ ] S04 #84 — Unify jump and fall velocity integration
- [ ] S05 #85 — Introduce anatomy-aware collision and world scale
- [ ] S06 #86 — Generate symmetrical limbs and accurate assembled proportions
- [ ] S07 #87 — Correct character forward axis and face UV mapping
- [ ] S08 #88 — Generate anatomical mesh profiles instead of boxes
- [ ] S09 #89 — Correct rest transforms and anatomical joint attachments
- [ ] S10 #90 — Introduce true 3D joint pose and constraints
- [ ] S11 #91 — POC native Godot Skeleton3D versus joint Node3D hierarchy
- [ ] S12 #92 — Replace walk/run and idle animation with 3D gait
- [ ] S13 #93 — Foot placement and terrain-aware inverse kinematics
- [ ] S14 #94 — Native 3D weapon swings and grip IK
- [ ] S15 #95 — Jump, falling, landing and climbing animation
- [ ] S16 #96 — Severance, detached limb meshes and lifecycle parity
- [ ] S17 #97 — All-species, camera, equipment and inspection parity
- [ ] S18 #98 — Full regression, performance and release validation

## Exclusions and gates
Fall damage, ragdolls, external GLB assets, unrelated balance/redesign deferred. Preserve saved state where practical; incompatible changes require explicit approval. Record evidence on each ticket; final tests/runtime/export required. No merge before acceptance. POC result and collision scale are explicit decision gates.