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
