# Godot validation source inventory

Static inventory reconciled from the earlier Git tree inventory at b827f196c9ee1f5ba9a3dd050cdb7a37cfe69f8a and paginated PR #62 changed-source paths through 60a6dad3a3335d6b869b2b6428decdc3d00d7aad. Each newly listed source was verified present. Counts are source files (including helpers), not discovered or executed tests; confirm with git ls-files and test discovery on the validation checkout. No tests executed at implementation sign-off.

| Project | C# source files | Validation role |
|---|---:|---|
| RandomDungeonFighter.API.Tests | 1 | Existing Assert.Pass placeholder only; no functional coverage |
| RandomDungeonFighter.Automation.Tests | 1 | Existing Assert.Pass placeholder only; no functional coverage |
| RandomDungeonFighter.Common.Tests | 1 | Existing Assert.Pass placeholder only; no functional coverage |
| RandomDungeonFighter.CoreGameEngine.IntegrationTests | 119 | Core domain and integration regressions |
| RandomDungeonFighter.DAL.Tests | 2 | Storage regressions plus UnitTest1 placeholder |
| RandomDungeonFighter.Godot.Tests | 32 | Managed Godot adapter/regression suite; native scene interaction separately |
| RandomDungeonFighter.GraphicsEngine.Tests | 17 | Windows Nez baseline/reference suite; separate from Godot solution |
| RandomDungeonFighter.ServiceLayer.Tests | 1 | Existing Assert.Pass placeholder only; no functional coverage |

## Managed migration suite source paths

### RandomDungeonFighter.CoreGameEngine.IntegrationTests

- Animation/AnimationPrimitiveTests.cs
- Animation/CreaturePosePlayerTest.cs
- Animation/GripAssessmentServiceTest.cs
- Animation/PortableClipFactoryTest.cs
- Arena/ArenaFightLifecycleTest.cs
- Arena/ArenaFightOutcomeTest.cs
- Arena/PhysicalArenaBuilderTest.cs
- Combat/CombatOutcomeProcessorTest.cs
- Combat/CombatServiceTest.cs
- Combat/PhysicalCombatDropsTest.cs
- Combat/PhysicalEnvironmentImpactTest.cs
- Combat/PhysicalEquipmentDropsTest.cs
- Combat/PhysicalMeleeTargetingTest.cs
- Combat/PhysicalSwingTimelineTest.cs
- Commands/EquipmentCommandHandlerTest.cs
- Commands/Handlers/EquipmentCommandHandlerTest.cs
- Debugging/PhysicalVoxelInspectionTest.cs
- Debugging/PhysicalWorldDiagnosticsTest.cs
- Doors/PhysicalDoorMotionTest.cs
- Doors/PhysicalDoorPanelTest.cs
- DungeonGen/BasicDungeon2PresetTests.cs
- DungeonGen/BasicGenerationTests.cs
- DungeonGen/BoundsValidationTests.cs
- DungeonGen/ConnectedStairGenerationTest.cs
- DungeonGen/ConnectivityTests.cs
- DungeonGen/CorridorAndDoorTests.cs
- DungeonGen/CorridorWidthEdgeCaseTests.cs
- DungeonGen/DungeonSeedTests.cs
- DungeonGen/EdgeCaseTests.cs
- DungeonGen/GenerationTestHelper.cs
- DungeonGen/JunctionDistributionTests.cs
- DungeonGen/JunctionTests.cs
- DungeonGen/MultiLevelStairTests.cs
- DungeonGen/MultipleDungeonDetailTests.cs
- DungeonGen/PhysicalEntranceConnectorTest.cs
- DungeonGen/PlacementConfigTests.cs
- DungeonGen/RoomConstraintTests.cs
- DungeonGen/RoomShapeTests.cs
- DungeonGen/SeedReproducibilityTests.cs
- DungeonGen/SingleDungeonStairTest2Tests.cs
- DungeonGen/StairChainTests.cs
- DungeonGen/StairMarkerValidationTests.cs
- DungeonGen/StructureIdConsistencyTests.cs
- DungeonGen/SurfaceEntryTests.cs
- DungeonGen/VoxelDigStateConsistencyTests.cs
- DungeonGen/ZLevelConstraintTests.cs
- Gameplay/CelestialSystemBlueprintTest.cs
- Gameplay/CharacterCarryStateTest.cs
- Gameplay/CharacterMovementDirectionTest.cs
- Gameplay/CharacterSelectionControllerTest.cs
- Gameplay/DungeonCombatCoordinatorTest.cs
- Gameplay/DungeonFrameMaintenanceTest.cs
- Gameplay/DungeonPopulationCoordinatorTest.cs
- Gameplay/DungeonPresetLibraryTest.cs
- Gameplay/DungeonPreviewGeometryTest.cs
- Gameplay/GameSessionTest.cs
- Gameplay/GroundGravityTest.cs
- Gameplay/Mappers/DungeonMetadataSaveMapperTest.cs
- Gameplay/Mappers/PhysicalActorSaveRoundTripTest.cs
- Gameplay/Mappers/PhysicalMovementSaveMapperTest.cs
- Gameplay/PhysicalDungeonBrowserTest.cs
- Gameplay/PhysicalDungeonStartTest.cs
- Gameplay/PhysicalExcavationTest.cs
- Gameplay/PhysicalMiningYieldPlacementTest.cs
- Gameplay/PhysicalPlayerMotionTest.cs
- Gameplay/PhysicalRandomTest.cs
- Gameplay/PhysicalSaveMapperTest.cs
- Gameplay/PhysicalSessionFrameTest.cs
- Gameplay/PhysicalStairMotionTest.cs
- Gameplay/PhysicalWorldInteractionTest.cs
- Gameplay/SaveGameSerializerTest.cs
- Gameplay/SessionConfigTest.cs
- Gameplay/SpaceFlightPhysicsTest.cs
- Gameplay/WorkshopFlowTest.cs
- Items/Containers/ContainerServiceTest.cs
- Items/Crafting/PhysicalAssemblyDraftTest.cs
- Items/Crafting/Queries/PhysicalAssemblySnapTest.cs
- Items/Definitions/PartAuthoringEditorTest.cs
- Items/Persistence/Mapping/DtoMapping_CharacterTest.cs
- Items/Persistence/Mapping/DtoMapping_ItemTest.cs
- Items/Processing/Services/ProcessingWorkspaceTest.cs
- Monsters/PhysicalCorpseLootTest.cs
- Monsters/PhysicalMonsterBrainTest.cs
- Monsters/PhysicalMonsterCoordinatesTest.cs
- Monsters/PhysicalMonsterLifecycleTest.cs
- Monsters/PhysicalMonsterNavigationTest.cs
- Monsters/PhysicalMonsterSimulationTest.cs
- Monsters/PhysicalPopulationPlacementTest.cs
- Networking/MultiplayerManagerTest.cs
- Networking/MultiplayerModelsTest.cs
- Pathfinding/PhysicalPathfinderDoorTest.cs
- Pathfinding/PhysicalPathfinderTest.cs
- Physical/AnatomyPersistenceTest.cs
- Physical/Equipment/ArmourCoverageBuilderTest.cs
- Physical/Phase1FoundationTests.cs
- Physical/Phase3SpeciesTests.cs
- Physical/Phase5EntityHierarchyTests.cs
- Physical/Phase6BloodWoundTests.cs
- Physical/Phase7ResourceChunkTests.cs
- Physical/Phase9SpawnBodyAndBleedTests.cs
- Services/CharacterServiceTest.cs
- Services/MiningSwingOrchestratorTest.cs
- Services/PlacedPickupServiceTest.cs
- Sound/PhysicalSoundCueTest.cs
- Spatial/CelestialSegmentVolumeTest.cs
- Spatial/ComposedSegmentVolumeTest.cs
- Spatial/PhysicalActorCollisionTest.cs
- Spatial/PhysicalBloodMarksTest.cs
- Spatial/PhysicalCorpseStacksTest.cs
- Spatial/PhysicalObjectBoxTest.cs
- Spatial/PhysicalPlayerViewTest.cs
- Spatial/SpatialCoordinateMathTest.cs
- Spatial/SpatialVolumeStreamTest.cs
- Spatial/TerrainMotionSolverTest.cs
- Spatial/VoxelGeometryStateTest.cs
- Spatial/VoxelRaycastTest.cs
- Spatial/VoxelTypeClassifierTest.cs
- Spatial/WorldVolumeQueriesTest.cs
- WorldObjects/DeferredContentGeneratorRegistryTest.cs

### RandomDungeonFighter.DAL.Tests

- Storage/DesktopStorageClientTest.cs
- UnitTest1.cs

### RandomDungeonFighter.Godot.Tests

- Application/ArenaRuntimeTest.cs
- Application/GameDataCatalogTest.cs
- Application/GameServicesTest.cs
- Application/PackagedGameResourcesTest.cs
- Application/PhysicalSaveBindingTest.cs
- Application/SessionBindingTest.cs
- Creatures/CreaturePosePlayerTest.cs
- Creatures/CreatureRigLayoutTest.cs
- Creatures/FootContactAlignmentTest.cs
- Creatures/JointPoseMappingTest.cs
- Gameplay/GameFlowControllerTest.cs
- Gameplay/MultiplayerLobbyControllerTest.cs
- Input/GodotInputActionSourceTest.cs
- Input/GodotPhysicalKeyTranslatorTest.cs
- Items/ItemPrimitiveGeometryTest.cs
- Navigation/ScreenRoutesTest.cs
- Screens/AnatomyViewTest.cs
- Screens/CharacterConditionViewTest.cs
- Screens/ProcessingDebugStateTest.cs
- Screens/SettingsDraftTest.cs
- Spatial/RenderCoordinateMapperTest.cs
- Spatial/RenderOriginControllerTest.cs
- Storage/AssemblyTemplateStoreTest.cs
- Storage/DungeonPresetPersistenceTest.cs
- World/CelestialBodyVisualTest.cs
- World/PhysicalRenderStateTest.cs
- World/StarFieldTest.cs
- World/TerrainChangeSubscriptionTest.cs
- World/VoxelPatchMesherTest.cs
- World/VoxelPatchTest.cs
- World/WorldCameraControlsTest.cs
- World/WorldCameraPoseTest.cs

### RandomDungeonFighter.GraphicsEngine.Tests

- Rendering/Animation/ClipFactories/LegKickClipFactoryTest.cs
- Rendering/Animation/ClipFactories/NodDungeonClipFactoryTest.cs
- Rendering/Animation/ClipFactories/WalkClipFactoryTest.cs
- Rendering/Animation/CreatureAnimationControllerTest.cs
- Rendering/Animation/JointPoseApplierTest.cs
- Rendering/Animation/SimpleGroundContactProviderTest.cs
- Rendering/Animation/Strategies/ArmForeshorteningStrategyTest.cs
- Rendering/Animation/Strategies/BodyOrientationTest.cs
- Rendering/Animation/Strategies/LegBodyOffsetTest.cs
- Rendering/Animation/Strategies/LegChainLayoutProjectionTest.cs
- Rendering/Animation/Strategies/LegForeshorteningStrategyTest.cs
- Rendering/CreatureLimbRendererTest.cs
- Rendering/Layout/CreatureBodyLayoutTest.cs
- Rendering/LimbInspectorRuntimeStateTest.cs
- Rendering/Strategies/BoxProjectionRendererTest.cs
- Rendering/Strategies/DebugLimbDrawStrategyTest.cs
- Rendering/Strategies/TextureLimbDrawStrategyTest.cs

The API, Automation, Common and ServiceLayer UnitTest1.cs files were read and contain unconditional Assert.Pass; DAL UnitTest1.cs is also a placeholder. DAL DesktopStorageClientTest.cs contains substantive persistence cases. Legacy GraphicsEngine.Tests remain behavioural reference tests, not Godot native UI tests. No test discovery has been run. Do not report placeholder passes as functional coverage.

## Inventory delta (2026-11-30)
Six implementation commits through 6ddf97e add ten authored cases and strengthen generated traversal/topology coverage. New Core integration file Gameplay/SessionConfigTest.cs; existing PhysicalEntranceConnectorTest, PhysicalPlayerMotionTest, PhysicalSaveMapperTest, PhysicalSessionFrameTest, CreaturePosePlayerTest, PhysicalVoxelInspectionTest and Godot World/WorldCameraControlsTest extended. This is source inspection, not discovery or execution. Final inventory reconciliation remains S60.


## Physical frame lifecycle audit delta (2026-11-30)

Through 9e67a8d42ff8cc22565e2c9b88987570583ed8ea: one new authored case in existing Core integration source Gameplay/PhysicalSessionFrameTest.cs (`FailedRuntimeAttachmentCanBeRetriedWithoutCapturingPartialState`); no new project/source files, no change to prior source-file inventory counts. Static review only; no test discovery/execution, build, runtime, export or CI. Final inventory and gate remain S60.


## Unified entry source delta (2026-11-30)
Through 8c6b9239f3908aa3f88fdc2f8d9e0209e0d6b0b0: new Core integration Gameplay/PhysicalDungeonStartTest.cs (two cases); existing Gameplay/SessionConfigTest.cs extended with two JSON cases; Godot Application/SessionBindingTest.cs extended with one case. Core test source count +1 relative to previous inventory; no executed tests or discovered counts. Add manual comparison of Start Game vs Explore Planet and host/join entry choice to final validation matrix. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/0c3c9439400fc14b67791aca5e609bdf6e2fb629...8c6b9239f3908aa3f88fdc2f8d9e0209e0d6b0b0).


## Terminal persistence and floor blood source delta (2026-11-30)
Through d0d7da179bfe92e4849e8097df5002731fa7c8f2: two new test-source files (Core integration Spatial/PhysicalBloodMarksTest.cs and Godot Application/PhysicalSaveBindingTest.cs), two cases each; existing PhysicalSessionFrameTest and PhysicalDungeonStartTest strengthened. Static test-source count +1 Core and +1 Godot relative to preceding checkpoint; zero executed. V07/V08 add actual floor impacts/trails/body isolation/toggle, V12/V15 add terminal save failure/retry, keyboard/close gating and stale world rejection for dead/deleted profiles. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/9c047687fbb6918c5b60983211a4f980ead4da05...d0d7da179bfe92e4849e8097df5002731fa7c8f2).


## Final reconciliation (S60)
119 Core integration sources, 32 Godot managed test sources, 2 DAL test sources, 17 legacy GraphicsEngine test sources and four other placeholder-only sources. Added two focused managed regressions for complete route registration and processing diagnostic modes. Assembly keyboard and native rendering/layout remain manual checks V12–V14; existing PhysicalAssemblyDraftTest covers connected-group transforms and removal. Source inventory is the union of prior verified tree and current PR file listing, not an independent new tree scan or runtime count. No tests executed at gate preparation.
