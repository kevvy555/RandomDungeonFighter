# RDFCatalog — Feature #124

## Approved scope and source boundary
Branch: RDFCatalog, from Development at 50d47ee2d93feabbe8762086f14ed31adb40a0bb. Only files at this Development baseline may supply game facts or assets. No other game feature branches. All D01–D24, A01–A17 and F01–F18 approved, subject to subsequent constraints: read-only static website, JSON files maintained by AI through Git, no database, no game dependency, no game changes. Website-specific export only. No runtime data. MineIT Universe is design reference only.

Development has no root AGENTS.md. Read in full: .github/copilot-instructions.md and .cursor/rules/random-dungeon-fighter.mdc. Relevant rules: preserve project boundaries, use focused code, ASCII UI, matching tests for new code and planning folder. Do not import instructions from other game branches.

## Implementation boundary
Proposed standalone root RDFCatalog/ with HTML/CSS/JS, data/manifest.json, per-category JSON, scripts and matching tests. Existing game assets referenced by repo-relative paths and pinned source SHA; no game assets copied into tracked catalogue. Publishing may stage allowlisted files only after licence review. No game solution/project/CI changes. Website-only workflow, hosting not yet configured. Review changed paths before merge.

## Preliminary source audit
Tree verified complete (3,199 tracked blobs). The following is a path-level candidate matrix, not a completed semantic audit; each source needs inspection before creating facts. No numerical values inferred. No records from other branches. The body-damage Godot POC is present (RandomDungeonFighter.POC.Godot/); newer body-generation POC is not. GraphicsEngine Content contains 454 PNG/JPG/etc image files, 62 audio files and 6 fonts by inspected extensions; counts do not establish active usage. ThirdPersonPlatformer is reference/sample content unless usage verified. Exclude Nez vendor/sample trees from game content classification. Unknown or unavailable data stays empty with explicit status.

| Category | Development source candidates / gaps |
|---|---|
| D01 Materials | RandomDungeonFighter.CoreGameEngine/Items/Definitions/GameDataSeeder.cs; RandomDungeonFighter.CoreGameEngine/Items/Definitions/MaterialDef.cs; RandomDungeonFighter.CoreGameEngine/Items/Definitions/StubMaterialDefinitionService.cs |
| D02 Item components | RandomDungeonFighter.CoreGameEngine/Items/Definitions/PartAuthoringDefinition.cs; RandomDungeonFighter.CoreGameEngine/Items/Definitions/PartDef.cs; RandomDungeonFighter.CoreGameEngine/Items/Definitions/StubPartDefinitionService.cs |
| D03 Weapons | RandomDungeonFighter.CoreGameEngine/Items/DefaultWeaponCatalog.cs; RandomDungeonFighter.CoreGameEngine/Monsters/MonsterWeaponGenerator.cs |
| D04 Armour | RandomDungeonFighter.CoreGameEngine/Monsters/MonsterArmourGenerator.cs; RandomDungeonFighter.CoreGameEngine/Physical/Equipment/ArmourCoverageBuilder.cs; RandomDungeonFighter.CoreGameEngine/Physical/Equipment/WearLayerConfig.cs |
| D05 Tools | RandomDungeonFighter.CoreGameEngine/Items/Definitions/PartDef.cs; RandomDungeonFighter.CoreGameEngine/Items/Definitions/StubPartDefinitionService.cs; RandomDungeonFighter.CoreGameEngine/Services/MiningDamageService.cs |
| D06 Containers | RandomDungeonFighter.CoreGameEngine/Items/Containers/ContainerService.cs; RandomDungeonFighter.CoreGameEngine/Items/Containers/IContainer.cs |
| D07 Processing recipes | RandomDungeonFighter.CoreGameEngine/Items/Definitions/GameDataSeeder.cs; RandomDungeonFighter.CoreGameEngine/Items/Processing/Definitions/ExampleProcessingRecipes.cs; RandomDungeonFighter.CoreGameEngine/Items/Processing/Definitions/ProcessingRecipeDef.cs |
| D08 Crafting stations | RandomDungeonFighter.CoreGameEngine/Items/Definitions/GameDataSeeder.cs; RandomDungeonFighter.CoreGameEngine/Items/Processing/Definitions/ProcessingStationDef.cs |
| D09 Species | RandomDungeonFighter.CoreGameEngine/Physical/Species/InitialSpeciesData.cs; RandomDungeonFighter.CoreGameEngine/Physical/Species/SpeciesDefinition.cs; RandomDungeonFighter.DAL/Data/species/ |
| D10 Anatomy | RandomDungeonFighter.CoreGameEngine/Physical/Species/BodyPartSlotTemplate.cs; RandomDungeonFighter.CoreGameEngine/Physical/Species/OrganDefinition.cs; RandomDungeonFighter.CoreGameEngine/Physical/Species/SpeciesBodyGenerator.cs |
| D11 Creature profiles | RandomDungeonFighter.CoreGameEngine/Physical/Species/InitialSpeciesData.cs; RandomDungeonFighter.CoreGameEngine/Physical/Species/SpeciesCombatProfile.cs; RandomDungeonFighter.CoreGameEngine/Physical/Species/SpeciesSpawnProfile.cs |
| D12 Character appearance | RandomDungeonFighter.GraphicsEngine/Content/Images/Creatures/; RandomDungeonFighter.CoreGameEngine/Physical/Species/SpeciesDefinition.cs |
| D13 Skills | RandomDungeonFighter.CoreGameEngine/Items/Definitions/SkillDef.cs; RandomDungeonFighter.CoreGameEngine/Items/Definitions/StubDefinitionStore.cs |
| D14 Magic and effects | RandomDungeonFighter.CoreGameEngine/Items/Definitions/EffectDef.cs; RandomDungeonFighter.CoreGameEngine/Items/Definitions/MaterialDef.cs |
| D15 Injuries | RandomDungeonFighter.DAL/Data/InjuryEffects/; RandomDungeonFighter.CoreGameEngine/Combat/Injuries/InjuryEffectDefinition.cs |
| D16 Combat actions | RandomDungeonFighter.CoreGameEngine/Combat/AttackDefinition.cs; RandomDungeonFighter.CoreGameEngine/Combat/WeaponType.cs |
| D17 Terrain | RandomDungeonFighter.GraphicsEngine/Content/Images/Tiles/; RandomDungeonFighter.GraphicsEngine/Content/Images/Dungeon/WorldMaterials/ |
| D18 Resource deposits | RandomDungeonFighter.CoreGameEngine/Items/Definitions/MaterialDef.cs; RandomDungeonFighter.CoreGameEngine/Services/MiningDamageService.cs; RandomDungeonFighter.CoreGameEngine/Services/MiningYieldService.cs |
| D19 Dungeon generation | RandomDungeonFighter.CoreGameEngine/Gameplay/DungeonGenerationPreset.cs; RandomDungeonFighter.CoreGameEngine/Storage/DungeonGen/Models/DungeonStructures.cs; RandomDungeonFighter.CoreGameEngine/Storage/DungeonGen/RoomShapeGenerator.cs |
| D20 Dungeon objects | RandomDungeonFighter.CoreGameEngine/Doors/DoorMaterialConfig.cs; RandomDungeonFighter.CoreGameEngine/Storage/DungeonGen/StairGenerator.cs; RandomDungeonFighter.GraphicsEngine/Content/Images/Dungeon/Furniture/ |
| D21 Dungeon objectives | RandomDungeonFighter.CoreGameEngine/Dungeon/DungeonObjective.cs; RandomDungeonFighter.CoreGameEngine/Dungeon/ObjectiveType.cs |
| D22 Loot tables | RandomDungeonFighter.CoreGameEngine/Monsters/MonsterService.cs; RandomDungeonFighter.CoreGameEngine/Physical/Species/SpeciesCombatProfile.cs |
| D23 World generation | RandomDungeonFighter.CoreGameEngine/Spatial/CelestialBodyState.cs; RandomDungeonFighter.CoreGameEngine/Spatial/SeedDeriver.cs |
| D24 Game balance | RandomDungeonFighter.CoreGameEngine/Items/Definitions/DefaultHardLimits.cs; RandomDungeonFighter.CoreGameEngine/Items/Definitions/HardLimitsDef.cs |
| A01 3D models | ThirdPersonPlatformer/Resources/Models/; reference only, usage not confirmed |
| A02 Textures | RandomDungeonFighter.GraphicsEngine/Content/Images/Tiles/; ThirdPersonPlatformer/Resources/Textures/ |
| A03 Surface materials | RandomDungeonFighter.GraphicsEngine/Content/Images/Dungeon/WorldMaterials/; no PBR record verified |
| A04 Icons and images | RandomDungeonFighter.GraphicsEngine/Content/Images/ |
| A05 Base body meshes | No game body mesh confirmed; reference models are not production assets. |
| A06 Morph targets | No Development source identified. |
| A07 Hair and fur | No Development source identified. |
| A08 Skeletons and rigs | RandomDungeonFighter.CoreGameEngine/Animation/JointConstraint.cs; code-based rig candidate, not imported mesh |
| A09 Animations | ; ThirdPersonPlatformer/Resources/Animation/ |
| A10 Sound effects | RandomDungeonFighter.GraphicsEngine/Content/Sounds/; RandomDungeonFighter.CoreGameEngine/Sound/GameSoundId.cs |
| A11 Music and ambience | Sound inventory needs classification; no dedicated source confirmed. |
| A12 Visual effects | RandomDungeonFighter.GraphicsEngine/Content/Effects/; usage not verified |
| A13 Fonts | RandomDungeonFighter.GraphicsEngine/Content/Fonts/ |
| A14 Shaders | RandomDungeonFighter.GraphicsEngine/Content/Effects/ |
| A15 Procedural geometry | RandomDungeonFighter.CoreGameEngine/Physical/Species/SpeciesBodyGenerator.cs; RandomDungeonFighter.CoreGameEngine/Storage/DungeonGen/RoomShapeGenerator.cs; procedural source candidates, no mesh output verified |
| A16 Collision geometry | RandomDungeonFighter.CoreGameEngine/Doors/DoorMaterialConfig.cs; actual collision source needs review |
| A17 Legacy assets | RandomDungeonFighter.GraphicsEngine/Content/Images/; current/legacy distinction requires reference audit; sample directories excluded from production classification. |

## Ordered work
- [ ] #125 — Source audit and boundary
- [ ] #126 — Static foundation and schema
- [ ] #127 — Materials/items/crafting/combat
- [ ] #128 — Species/anatomy/appearance
- [ ] #129 — World/dungeons/resources
- [ ] #130 — Asset inventory
- [ ] #131 — Read-only browser
- [ ] #132 — Asset previews
- [ ] #133 — Validation and publishing
- [ ] #134 — Acceptance

## Status
Source tree and repository rules verified. Semantic audit, data extraction, website implementation, tests and deployment pending. No game changes. No tests run; planning only.
