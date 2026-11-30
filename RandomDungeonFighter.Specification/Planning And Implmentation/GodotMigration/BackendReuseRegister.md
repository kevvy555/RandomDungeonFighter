# Backend reuse register (initial inventory)

All entries pending detailed source/caller audit and implementation verification. Status: planned; update with source paths, target owner, tests authored and evidence. Retain = reuse canonical logic; adapt = extend existing owner; extract = move rules from presentation; replace = presentation only.

| Source area | Target action | Stories |
|---|---|---|
| CoreGameEngine/Physical, Combat, Items, Models, Services | Retain physical, damage, organ, stamina, inventory, definitions; adapt only spatial inputs | S06 S36-S38 |
| CoreGameEngine/Gameplay GameAppController, GameFlowController, GameSessionController | Retain flow, extract mixed orchestration, adapt shared spatial state | S07 S08 S15 |
| GraphicsEngine/Scenes/DungeonGameScene.cs and Arena partial | Extract gameplay coordination; replace UI/render/input | S08 S36-S50 |
| CoreGameEngine/Spatial SpatialManager, SpatialCoordinate, SegmentAddress, LocalPosition, SeedDeriver, Region | Retain canonical sparse 3D grid/IDs/seeds; add render mapping | S11-S16 |
| SegmentTileBuffer, DensityMap, SegmentContent, SegmentWorld, CollisionService | Adapt planar data/queries to sparse 3D | S12-S13 S26-S29 |
| CelestialBodyState, VoxelGeometryState, VoxelStructureState, VoxelMetadataState | Retain authoritative dug/material/structure state | S12 S17-S25 |
| Storage/DungeonGen SphereDungeonGenerator, StairGenerator; DungeonScenarioBuilder | Retain generation, adapt geometry/entrance mapping | S21-S23 S39 |
| CharacterMovement, AStarPathfinder, Monsters | Adapt spatial movement/navigation; retain decisions | S26-S30 |
| AnimationPose, AnimationResolver, JointConstraint, GripAssessmentService | Retain pose/constraint logic; adapt coordinate mapping | S31-S34 |
| GraphicsEngine/Rendering/Animation, Layout, Strategies | Extract reusable hierarchy/clip semantics; replace sprite projection | S31-S35 |
| DAL/Data and repository/storage contracts, Core save serializers | Retain definitions and persistence; adapt schema safely | S09 S56 S58 |
| Core/Networking/MultiplayerManager | Retain supported flows, adapt position payload | S57 |
| GraphicsEngine/Input, SoundService, template storage | Replace engine adapter; extract/reuse portable logic | S10 S40 S55 |
| Stride3D/DungeonBootstrap, ZSliceBaker, DungeonMeshBuilder | Reference only; no duplicated slice simulation | S21-S25 |
| GraphicsEngine.Tests, CoreGameEngine.IntegrationTests, backend tests | Preserve domain coverage; port relevant presentation expectations | S06 S60 |

Audit additional API/ServiceLayer/Desktop/Automation projects and test placeholders in S06; do not assume they are all used by active game. No measured reuse percentage claimed.

## Spatial/rendering batch implementation evidence

- Retain SphereDungeonGenerator, region IDs, seed chain, MaterialResolver and canonical body states. CelestialSystemBlueprint removes duplicated preview seeds (ebc8f32); opt-in StairGenerator bridges use existing allocation and annotation ownership (7235068).
- Adapt CharacterMovement and GameSessionController, extract shared flight and physical movement (8ff2355, 4bc57db, 3ca8b06, 26531b7). WorldEntity.Position is physical authority; legacy host remains on its reference path. Disk serialization, dynamic collision and gameplay orchestration remain pending.
- Replace only rendering with Godot world presentation, combined patches and primitive spheres (1c96796, 90a4445, 15f0f78, 947825b). Voxel mutations remain Core-owned; presentation subscribes and disposes. No tests run. Source coverage is not a measured reuse percentage.

- Reuse DoorSwingCalculator through shared PhysicalDoorPanel (e18c2af); existing planar collision and picking delegate; Godot door meshes derive from same panel, no independent state.
- Adapt AStarPathfinder's bounded-search and stair exclusion concepts in PhysicalPathfinder (631c9ba, 39cd0b6), with real volume and motion queries. Monster decisions remain legacy until S30.
- Preserve mining damage/yield volume convention in physical voxel hit command (68a14b0); existing weapon stress and MiningYieldService wiring pending. GroundGravity and TerrainMotionSolver extend actual canonical movement (6de4616), no Godot simulation authority.
- Existing generator retains allocation/entrance annotations (cf004f8). PhysicalMonsterCoordinates adapts existing level metadata and additive save mapping (1140183), no destructive saved-world migration.

## Creature/animation reuse checkpoint (2026-11-29)

- Shared AnatomicalHierarchy extracted from the existing legacy hierarchy; legacy facade forwards to Core.
- Existing five clip factories and portable animation context extracted to Core/Animation/Clips; compatibility wrappers preserve existing caller names, constants and authored timing/events.
- Godot rig reuses canonical body-part components, existing joint constraints, AnimationResolver, GripCalculator, physical movement/support facts, wound/severance and death state.
- Real ItemInstance part transforms/material/durability reused by reusable 3D item primitive geometry. Graphics owns only visual placement, scale and tint.
- PhysicalPlayerView supplies the active body ID rather than inferring identity from nearest presentation geometry.

No duplicated combat simulation or animation-triggered damage. No new save format. Native compile/runtime validation deferred.

## Mid-migration review checkpoint
Mid-migration audit: preserve existing extracted services but wire them into one canonical physical session (S08 reopened); support-aware path policy (S29 reopened); reuse DerivedStatsService overall condition and part values (S47 reopened). Transform3D currently has only one rotation angle; adapt existing anchor/transform contracts additively as required by actual 3D assembly, with no new crafting rules. See MidMigrationAudit.md.

## Post-audit reuse checkpoint
Retain existing DerivedStatsService.ComputeOverallCondition and IDurabilityService.ConditionLabel, extracted existing legacy HUD carry formula to CharacterCarryState (legacy caller forwards), existing clock and DungeonFrameMaintenance now wired to the physical frame. Supported path nodes share actual WorldVolumeQueries and TerrainMotionSolver. No duplicate simulation or gameplay formula. 57cfab0, 4007c64, d7e5a3c, 5cf3694, f09918b.

## Physical actor/LAN reuse checkpoint
Shared existing CollisionService strength ratio and corpse constants, with canonical 3D sweep and staged pushes. Reuse existing MultiplayerManager, MultiplayerLobbyController, GenerationController, SessionConfig and CelestialSystemBlueprint; no alternate generator or network state authority. Additive local Z and planet radius bounds; explicit physical protocol version. Core owns simulation and network; Godot only composition and presentation.

## Population and lifecycle reuse
Reuse MonsterSpawner, MonsterService, SpeciesDefinitionStore, EquipService, DungeonScenarioBuilder, DungeonObjective, IngotRewardGenerator, BleedService and DeathTimerService. Shared DungeonRewardService and record creator called by legacy and physical hosts. PhysicalDungeonPopulation/PhysicalMonsterLifecycle operate directly on canonical body state; Godot composes services. Save metadata mapper is additive. e54b8b7 through 4dd6a51.

## Live physical combat reuse
Move CreatureRigLayout, CreaturePosePlayer, JointPoseMapping and FootContactAlignment into Core; shared PhysicalRigSnapshot feeds targeting and native joints. Retain MonsterAI constants/state concepts, PhysicalPathfinder/TerrainMotionSolver, CombatAttackBuilder, HitChanceCalculator, CombatService, DamagePipelineService, SeveranceService, StaminaService formula (shared SwingStaminaCost), MiningSwingOrchestrator, MiningYieldService, CharacterService pickup and DoorManager. No second gameplay world. Physical action timeline owns one impact; renderer reads snapshots only. State transition parity remains subject to validation.
