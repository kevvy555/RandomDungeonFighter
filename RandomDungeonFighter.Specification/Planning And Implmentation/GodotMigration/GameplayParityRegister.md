# Gameplay parity register (initial; all planned)

For each row record old source, target, story, implementation SHA, authored test, eventual runtime evidence, divergence or approved retirement. Existing Nez game is behavioural reference; Stride is supplementary geometry reference. S06/S08 expand to method and command coverage; S59 closes gaps.

| Capability | Stories |
|---|---|
| Startup, menu, character creation/selection and session routes | S05 S07 S42 |
| World generation, seeds, regions, segments, spawn and travel | S11-S21 |
| Surface, underground, space, approach/landing/takeoff | S15-S20 |
| Dungeon rooms, corridors, stairs, shafts, doors and entry | S21-S24 |
| Mining, materials, yield, excavation and geometry edits | S18 S25 S38 |
| Movement, collisions, running, jump, exhaustion, pathfinding | S26-S30 |
| Monster spawn, decisions and targeting | S30 S39 |
| Anatomy, joint pose, grip, weapon actions, species gait | S31-S35 |
| Combat hit, armour, materials, wound, organ, bleeding, death | S36-S37 |
| Item pickup/drop/equip/examine, placed objects, corpses | S24 S35 S38 S46 |
| Objectives, rewards, dungeon completion and arena | S39-S40 S49 |
| Sound, feedback, attributes, resource/condition HUD | S40 S45 S47 |
| Crafting, parts, processing, forge, assembly, templates | S51-S55 |
| Save/load, settings, multiplayer, data packaging | S09 S43 S56-S58 |
| Debug, limb inspection and existing control utilities | S50 S59 |

## Implementation checkpoint (source → target; validation deferred)

- S15/S19/S26: GameSessionController + CharacterMovement → PhysicalPlayerMotion + SpaceFlightPhysics + TerrainMotionSolver, enabled through PhysicalWorldBinding. 8ff2355, 4bc57db, 3ca8b06, 26531b7. PhysicalPlayerMotionTest, SpaceFlightPhysicsTest, TerrainMotionSolverTest, CharacterMovementDirectionTest authored. In-memory snapshot preserves context/position/velocity; disk save, full collision and jump landing pending.
- S16-S18/S20/S22: SpaceRenderer and slice presentation → CelestialBodyVisual/Renderer, StarField, VoxelPatchMesher/Renderer, TerrainChangeSubscription, SurfaceEntryRenderer, WorldCameraPose and PhysicalWorldPresentation. 1c96796, 90a4445, 15f0f78, 947825b. Managed geometry, material, mutation and camera tests authored; native rendering/debug controls unverified.
- S21/S23: SphereDungeonGenerator and StairGenerator retained; CelestialSystemBlueprint shared by preview/session; opt-in new connected stair geometry. ebc8f32, 7235068. Seed and stair/config tests authored. Surface tunnel, existing-world stairs, body-scoped scenarios and traversal remain pending.
- S25/S27/S28: geometry notification and terrain collision foundation implemented, but mining commands/yield, dynamic collision, gravity and jump landing parity open. See ImplementationCheckpoints.md.

## Collision/navigation and physical interaction checkpoint

- S20: WorldCameraControls and WorldDebugOverlay (144b6e4, 39cd0b6), camera test authored. Diagnostic input and lighting runtime unverified.
- S23-S25/S38: PhysicalEntranceConnector (cf004f8), PhysicalDoorPanel/Renderer (e18c2af), VoxelRaycast/PhysicalExcavation (68a14b0). Door geometry, entry tunnel and mining HP authored with regression cases; real mouse/weapon/yield/furniture/door interaction and traversal remain open.
- S27-S29: TerrainMotionSolver contact refinement, GroundGravity, session PhysicalPathfinder (631c9ba, 39cd0b6, 6de4616). Live door and excavation link revalidation; jump support and landing authored. Monster/corpse collision and AI use remain open.
- S30/S56: PhysicalMonsterCoordinates and additive position/depth encoding (1140183), mapping tests authored. Live population, decisions, attacks, save/load integration pending. All runtime evidence deferred.

## Creature presentation parity checkpoint (2026-11-29)

| Story | Implementation checkpoint | Remaining |
|---|---|---|
| S31 / #32 | Actual anatomical primitives, joint tree, stable IDs, all seeded species | Native visual verification |
| S32 / #33 | Existing constraints and pose mapping, actual held/worn component attachments and grip rules | Visual contact and runtime verification |
| S33 / #34 | Idle/walk/run, facing, jump and support-derived pose correction | Native gait/contact verification |
| S34 / #35 | Assembled equipment visuals, authoritative monster swing sampling | Physical attack commands/timing, first-person weapon, kick/block/mining |
| S35 / #36 | Wound tint, severed/missing parts, physical dead-creature presentation | Detached parts and corpse lifecycle/cleanup |

S30 live monster spawning/conversion/AI is not complete. Only existing entities with physical positions are rendered. No tests run under D10.

## Mid-migration review checkpoint
Mid-migration audit: single physical session must drive all existing Core clock/AI/combat/loot/objective services (S08 reopened). Ground path support is not equivalent to clearance (S29 reopened). Complete body-scoped identity and existing behavior via owning stories; no separate live planar simulation. See MidMigrationAudit.md and enhanced tickets for behavior-specific scenarios.

## Physical frame integration checkpoint
S08 in progress: PhysicalSessionFrame invokes canonical clock, movement and shared post-frame maintenance; carry capacity/mass shared by both hosts. Existing between-swing resource regeneration retained; pause gates frame and timers. AI/action cooldown, combat, death transition/loot, objectives and arena remain unconnected. S29 support-aware pathfinding checkpoint complete; S23/S27 still open. No tests executed.

## LAN and physical actor checkpoint
S57 implemented pending validation for baseline LAN position/lobby scope: full normalized XYZ, same seed/config/radius, explicit compatible protocol, stable remote IDs and removal. No new synchronized combat/inventory/world-edit protocol. S27 player/corpse collision progressed; S30 live monster-side integration remains. See ImplementationCheckpoints.md.

## Physical population and progression checkpoint
S39 backend implementation complete pending validation: body-local scenario identity, real level entry, boss and key placement, once-only KillBoss completion/reward/record and additive save metadata. S30/S35/S37/S38 remain open for AI, physical combat, corpse visuals, key/pickup/claim actions. S49 objective display remains open. See ImplementationCheckpoints.md.

## Physical AI/combat checkpoint
S36 physical target geometry implemented pending validation; S30/S34/S35/S37/S38 progressed to live session calls. Shared pose snapshot, nearest directional anatomical contact, canonical occlusion and reach, original attack/damage/bleed/death pipeline, mining and door actions, key/loot pickup. Explicit remaining action parity, inventory/inspect/drop/limb, knockback, armour scrap and native verification in ImplementationCheckpoints.md. New-save persistence required; old-save conversion waived D17.

## Physical stair traversal checkpoint
S23/S27 progressed: normal walking can follow generated stairs in either direction without teleport; blocked physical routes are rejected at generation, existing room and stair annotations preserved. Explicit shaft climbing remains. Tests authored for both directions across segment, obstruction, shaft distinction, actual surface marker, missing entrance and allocation/sphere boundaries. Sparse allocation surface connectivity and complete collision/traversal parity remain open; no execution under D10.

## Native objectives and part-library checkpoint
S49 implemented pending validation: body-local dungeon browser, objective HUD and completion display, actual remaining boss loot, tracked entrance, explicit same-body surface fast travel via Core physical clearance, no floor teleport. S45 progressed. S51 and S54 progressed: real part-library filters/selection/details and reusable interactive native 3D definition/planar anchor preview; assembly handoff and authoring remain open. See ImplementationCheckpoints.md.

## Native part authoring and physical assembly checkpoint
S54 implementation complete pending validation: actual part CRUD and validated drafts, material constraints, editable dimensions XYZ, anchor placement/selection and fields, reusable interactive 3D preview, existing library/definition services and persistence. S51 library authoring return and selected identity; S55 actual full assembly editor still outstanding, now has 3-axis orientation and XYZ anchor proximity query using existing feasibility. S56 rotation DTO mapping, S58 non-destructive first-run seed and strict library load progressed. See ImplementationCheckpoints.md. Thirteen cases authored; none run.

## Native assembly canvas and templates checkpoint
S55 implementation complete pending validation: actual current-character fabrication reservations, 3D root/parts/anchors, spatial snap/rotation, connected group transforms, validated attach/detach/remove, actual named finalized item, shared derived/analysis summaries, persisted 3D design templates and material-checked fresh rebuild. S51 library handoff and template route now functional; processing remains open. S56 name and awaited ordered item persistence progressed. See ImplementationCheckpoints.md for legacy material cost/unit mismatch, inventory/save risk and deliberate differences. Ten managed cases authored; none run.

## Material processing and workshop completion
S52 implementation complete pending validation: real inventory-based processing queue, recipes/heat/force/magic, Stage1 results, essence, scrap recovery, persisted material state, 3D primitive material preview, save/retry UI. S51 implementation complete pending validation: every original workshop destination and return route mounted, stable part identity and actual assembly handoff, living character prerequisite. S56 resource metadata, density, precision and awaited item-save errors progressed. See ImplementationCheckpoints.md for conservation corrections, preserved baseline gaps and split-file recovery limitation. Thirteen regression cases authored; zero run.

## Offline resources, audio and diagnostic checkpoint
S58 implementation complete pending validation: five required definition JSONs, 28 original WAV variants mapped to ten sound IDs, strict resource/definition checks, output/publish content and Windows export resource staging, no legacy graphics runtime dependency. S40 actual physical action cues and positional Godot playback progressed; arena and remaining feedback outstanding. S50 native control-testing, canonical live voxel/pose/log inspection and isolated articulated limb preview progressed; runtime walk tuning and full render-mode parity outstanding. S60 Windows export preparation progressed. Fourteen authored cases; zero executed. See ImplementationCheckpoints.md for evidence and limitations.

## Arena and generation UI completion checkpoint
S40 implementation complete pending validation: temporary physical voxel arena, shared canonical combat/AI/clock, isolated character/items/session, original config/log and terminal/repeat flow, native result/HUD and event-driven feedback, AI door audio. S44 implementation complete pending validation: existing generation configuration, persistent preset CRUD and actual generated physical volume preview with body and Z-layer selection; same immutable seed/config/topology as real session. S08/S30/S45 progressed; other domain parity and final gate remain open. See ImplementationCheckpoints.md for exact evidence and residual risks. Twenty regression cases authored across both batches; none executed.

## Terrain mining checkpoint
S25 implementation complete pending validation: existing mining pipeline and physical first-hit ray, sparse partial damage persists across controller recreation and split world save, exact-volume yield, safe nearby placement, geometry-driven invalidation, local shadowed lighting. S23/S27 terminal stair alignment progressed; S24/S38 door click/key/salvage parity progressed; S56 partial damage persistence progressed. Remaining door push/obstruction, placed-object semantics, sparse entrance allocation and full save transaction consistency are not complete. Twelve cases authored; zero run. See ImplementationCheckpoints.md.

## Door and placed-object checkpoint
S24 implementation complete pending validation for actual baseline runtime: fixed registered hinge/width, paired key/geometry, canonical click/push, obstructed swept rotation, exact-once destruction, shared stable-ID portable bounds and selection, examine and configured deferred-content identity/once-only registry contract. No concrete furniture/deferred generator existed in audited baseline; no speculative content added. S27/S30/S38/S56 progressed; limb pickup, manual drop, capacity/equipment and full persistence consistency remain open. 17 new cases authored; zero executed. See ImplementationCheckpoints.md.

## Detached grip and contact checkpoint
S35/S37/S38 progressed: canonical anatomical descendant grips released, surviving shared grip retained, physical drop ownership persisted and duplicate report guarded; hand selection and grip assessment reject lost descendants; stale sampled pose cannot target a severed branch. Worn equipment, held limb persistence, manual drop and full corpse/interaction parity remain open. Three authored cases; none executed. See ImplementationCheckpoints.md.

## Physical inventory, container and persistence checkpoint

S35/S38/S46/S56 progressed: stable typed held-limb payload, actual usable-hand pickup, repeat severance drop, carry mass and save mapping; native item/resource/limb inspection/drop connected to Core clearance checks and full save. Capacity-aware compartment placement, nested ownership pickup/drop, ancestor load correction, graph rejection, persisted compartments/armour metadata and related item snapshots implemented. Worn/scrap/corpse pathways, nested equip/explicit transfer parity, remaining native inventory controls and split-file atomicity remain open. Seventeen authored regression cases, zero executed. See ImplementationCheckpoints.md (99aa974..6c8d5d1).

## Worn equipment and corpse checkpoint

S35/S37/S38/S56 progressed: authoritative worn identities survive severance reporting; descendant armour conversion and intact non-armour drops, actual half-mass scrap, removed component geometry/connections, persisted coverage damage and loaded component ejection. Shared validated item-tree transfer releases held gear on death and remaining gear/contents on corpse destruction. Key-first corpse loot and no-space retry preserved, empty corpses excluded from loot targeting. Six authored regression cases, zero executed. Remaining multi-component armour/attachment/equip-mode/visual parity, nested equip, native inventory controls, malformed-state recovery and save atomicity. See ImplementationCheckpoints.md (fa1ad4f..d158da7).

## Native inventory and equipment completion checkpoint

S46 implementation complete pending validation: actual item, material group/chunk, body-part tabs, legacy summary stats and canonical 3D previews, hold/release, wear/component and multi-part mapping, ring/slot/layer checks, nested extraction, physical drop, confirmed safe delete, stable selection and save error reporting. S37/S38/S56 progressed through actual worn component coverage, nested ownership and full save binding. Ten regression cases authored, zero executed. Remaining interaction/corpse/armour visuals, broader combat and new-save atomicity tracked separately. See ImplementationCheckpoints.md (6ae3935..e651598).

## Equipment and attack animation completion checkpoint

S34 implementation complete pending validation: shared grip clip event timing and accepted action identity, exactly-once impact crossing, grip/weapon cancellation, held-repeat mining/attack input, legacy visual kick controls, unarmed monster pose, actual hand/worn/item/limb first-person projection and broken/severed geometry update. Baseline has no implemented combat-block mechanic or kick damage. No renderer damage or extra supporting-hand hit. S08/S35/S37/S56 progressed; orphan restored monster timers cleared without impact replay; complete action/RNG restoration remains S56. Ten authored regression cases, none executed. See ImplementationCheckpoints.md (bdfa364..81d03b8).

## Injuries, severance and corpse completion checkpoint

S35 implementation complete pending validation: live stack collision/sight/pathfinding, shared corpse pose layers/facing/support, blood-colour and hit-count visuals, exact-once severance after pickup, held-limb death drop, terminal metadata, body-scoped scrap cleanup and clock-driven decay, split-save typed monster-held anatomy. Ten new regression cases, one existing case extended, zero executed. Remaining broader combat, collision, AI, drop interaction, UI/debug and save consistency in their own stories. See ImplementationCheckpoints.md (13a9f9a..cee9736).

## Damage and injury orchestration checkpoint

S37 implementation complete pending validation. Canonical anatomical pipeline, existing weapon impact effects/stress/wear/magic, species injury modifiers, swept knockback, exactly-once detached outcomes, partial armour condition and vital-organ countdown handling connected. Seven authored regressions, none executed. Campaign and arena share composition. Creature environmental damage is explicitly unimplemented in baseline; no new hazards/status scheduler. Pending action/RNG persistence and detached container recovery remain S56/S38. See ImplementationCheckpoints.md (063920e..b0b1fc5).

## Physical item and environment interaction checkpoint

S38 implementation complete pending validation. Existing stable physical selection, pickup/drop/equip/inspect/deferred/door/mining paths retained; strict independent tree ownership, one-snapshot item adoption, key consumption precondition, resource replay protection and loaded detached component transfer now connected. Seven authored regression cases, none executed. Baseline lacks concrete deferred loot generators; no new gameplay introduced. Cross-file save atomicity and cross-body malformed-state recovery remain S56/S59. See ImplementationCheckpoints.md (057cfa5..51e8721).

## Physical save generation completion checkpoint

S56 implementation complete pending validation. Single atomic versioned generation embeds canonical session/world/player/items using existing DTOs; validates identity, ownership, containment and physical coordinates before capture/resume. Live stamina/essence/death timers, item stress/magic, fall/jump, accepted attack and consumed-impact state, combat/reward/AI random streams, active-body AI path/cadence and per-body scrap cleanup now mapped. D17: old saves need not be converted; originals preserved. Settings remain independently atomic. Sixteen new regression cases authored; none executed. See ImplementationCheckpoints.md (8000950..7e910bd).

## Physical collision, sliding and gravity completion checkpoint

S27 implementation complete pending validation. Shared terrain/door/actor sweeps, strength-based player pushing, equal monster separation, stationary overlap recovery, supported ground pushing, canonical corpse stack clearance/escape, unified radii, surface step-up sweeps and first-path flight approach connected. Existing loose portable objects remain nonblocking; furniture deferred in baseline. Thirteen authored regression cases, none executed. See ImplementationCheckpoints.md (2bcab3c..ae39223).

## Monster movement and AI completion checkpoint

S30 implementation complete pending validation. Original state transitions, stamina gates, movement/decision cadence, distance tiers, reactive facing, room/corridor navigation and ally obstruction retained in canonical physical world. Live path revalidation, swept direct chase, intended door strikes and accepted attack floor/ally checks connected. Earlier seeded population/boss/key/loot and lifecycle paths retained. Active and inactive body AI checkpoints preserve path and random continuation. Twenty-one new regression cases authored, none executed. See ImplementationCheckpoints.md (3b47b36..7619f10).

S23/S12 progressed: exact physical exterior marker and same-body travel, inward face alignment with canonical swept clearance, child stair landing preservation, deterministic sparse-generation retries and exact integer segment allocation. Generated one-/three-level topology and movement fixture cases authored. No full generated player traversal claim. See ImplementationCheckpoints.md; no validation executed.

## Physical shaft and stride checkpoint (2026-11-30)

S23/S50 progressed: bounded swept shaft turns, prior-dungeon isolation, actual generated entrance round-trip fixture, live per-session reference speed/stride/bob feeding shared movement and contact pose. Six new regression cases authored across batch, none executed. Full multi-level player traversal and diagnostic parity remain open. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/42a2b51d702e453e3f52dc5e4fd887ad183924c7...40375e7fac30879bd808604c21e677fe064656d8).

## Physical startup and shortcut checkpoint (2026-11-30)

S08/S12/S45/S50 progressed: shared physical-only carrier, physical restore, body-local entrance cycling, bounded walk speed, actual death cause and keyboard route, read-only canonical collision/AI sight/combat inspection. Nine new regression cases authored across batch; two existing save cases strengthened. S12 non-spherical mapping, S23 generated multi-level traversal and final orchestration/UI parity audit remain open. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/e76b3a2647e87efacdc1450552805bc99bf736c5...3c0edf60265df00836f37456df58f68d8ddb6c3a). No tests executed.

## Generated traversal and runtime attachment checkpoint (2026-11-30)
S23 implementation complete pending validation: physical level separation, early shaft reservation, actual generated multi-level input traversal and exit fixtures. S45/S50 implementation complete pending validation: location HUD, camera restoration, transition input guard, shared nod timeline and diagnostics. S08 progressed: attach runtime before first input/capture, preserve same-session actions, reset pending input across sessions. S12/S08 audit and S59 final parity audit remain. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/27ab82453e763924dd88e7b58bba78270fac57b7...6ddf97e36308beb3864b0093a58bcdff01b2cb82). No validation executed.


## Terminal persistence and floor blood checkpoint (2026-11-30)
S08 implementation complete pending validation: one authoritative frame, no further terminal ticks, native game-over persistence with explicit retry and guarded return, earlier world preserved but dead/deleted character cannot resume. PhysicalBloodMarks/PhysicalBloodRenderer restore baseline session floor splatter and quarter-second bleeding trail functionality using sparse body-local supported cells; aggregate intensity and primitive appearance replace random planar splats, no gameplay state or disk save addition. Prior S35/S45/S56 completion statuses retained pending validation. S12 direct-start canonical position fixed, old AABB topology divergence still open. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/9c047687fbb6918c5b60983211a4f980ead4da05...d0d7da179bfe92e4849e8097df5002731fa7c8f2). No tests executed.


## Final source sign-off (S59)
See FinalParityMatrix.md for the consolidated source-to-production mapping, evidence and validation scenario for each feature family. All implementation stories complete pending validation; D18 resolves standalone AABB distribution by retaining both entry choices in the single physical generator. No test/runtime proof at this stage. Reopen owning scope if validation finds defects.
