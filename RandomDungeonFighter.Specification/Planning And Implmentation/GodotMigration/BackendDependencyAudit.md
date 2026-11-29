# S06 backend dependency and dimensional-assumption audit

Baseline source: Development 50d47ee2d93feabbe8762086f14ed31adb40a0bb; host branch through S05 43231b8. Static inspection only; no build or test executed.

## Project and dependency boundary
- CoreGameEngine is net8.0 with nullable/implicit usings and no project or package references. Keep it independent; its namespace RandomDungeonFighter.Application.DungeonGen is actually implemented inside Core under Storage/DungeonGen, not a dependency on the old web project.
- DAL is net8.0 and references Core; existing desktop stores are the concrete ICharacterStore, IItemStore and IGameSettingsStore implementations. Godot Game composition owns these. Legacy DAL repository/API models are not the authoritative desktop gameplay definitions.
- ServiceLayer references DAL; API references ServiceLayer. The Blazor project references Core and DAL. These are ancillary, not referenced by the Godot runtime; preserve and assess existing external callers before changing shared contracts. Common, Automation, Specification remain independent of presentation; no removal authorised.
- Legacy GraphicsEngine references Nez and Core/DAL; Stride3D references Core. Neither is referenced by the new Godot projects. Legacy GraphicsEngine is behavioural reference, Stride3D is supplementary geometry reference.
- The solution retains legacy projects. Separate Godot.Game resource root and graphics/UI helper libraries reference Core; only Game references DAL. Godot.Tests references the new projects. No existing backend project reference change needed for this story.

## Source inventory and migration responsibility
Counts are tracked C# files by directory at the inspected branch, not lines or test counts.

| Core directory | Files | Action and owner |
|---|---:|---|
| Animation | 21 | Retain pose resolver, clip/track, joint constraints and grip; adapt 3D transform at graphics boundary (S31-S34) |
| Arena | 6 | Retain configurations and rules, migrate scene orchestration S40 |
| Combat | 50 | Retain attack, material, outcome, injury, death, severance pipelines; adapt hit/contact geometry S36-S37 |
| Commands | 6 | Reuse dispatch/handlers S07/S38 |
| Debugging | 1 | Reuse log/state, native view S50 |
| Doors | 4 | Keep instance/manager/material/swing policy, adapt physical collision S24/S27 |
| Dungeon | 11 | Preserve scenario, completion, role, reward and objectives S21/S39 |
| Gameplay | 20 | Reuse flow and session; extract mixed coordination and adapt spatial state S07/S08/S15/S56 |
| Input | 9 | Preserve action/key maps; Godot adapter S10 |
| Items | 140 | Retain combat, common, containers, crafting, definitions, derived, events, facades, instances, magic, materials, persistence, processing, simulation, utilities and validation; 3D geometry at S54/S55 |
| Models | 11 | Retain existing documents/settings/entities; version save adaptation S56 |
| Monsters | 11 | Preserve spawn/behaviour, adapt movement/range S30/S39 |
| Networking | 2 | Preserve discovery/lobby, adapt PlayerState Z S57 |
| Pathfinding | 1 | Extend A* to connected 3D graph S29 |
| Physical | 49 | Retain anatomy, body plan, species, physical/equipment/resource state S31/S37 |
| Providers | 3 | Preserve content-provider contracts; adapt 3D generation S12 |
| Services | 15 | Reuse character, item, save, combat swing, stamina, time, mining and pickup services S09/S36-S38/S56 |
| Sound | 2 | Preserve abstraction; Godot audio adapter S40 |
| Spatial | 36 | Retain sparse address/region/voxel metadata; adapt planar maps/collisions S11-S15 |
| Storage | 13 | Retain store contracts and procedural generators S09/S21/S56 |
| World | 1 | Adapt WorldAdapter planar overloads S13/S26 |
| WorldObjects | 14 | Retain IDs, entity and placed object semantics; adapt positions S24/S38 |

## Specific source findings
- GameAppController already owns settings initialization/persistence and GameFlowController. Game1 still manually wires navigation and domain services; migrate those to a composition root and existing flow rather than copying Nez Scene classes.
- GameFlowScreen currently includes 12 routes; Processing, Arena, Save and GameOver are not enumerated. Preserve their actual Game1/scene routes; extend canonical flow as needed in their stories rather than invent parallel navigators.
- GameSessionStore is existing static session authority (legacy Create, CreateWithSpatial, CreateOnCelestialBody). GenerationController already builds config and starts celestial sessions. Use existing session rather than create a second one. GameSessionController owns runtime update and snapshot.
- GameSession contains planar Map, TileMap, TileLayer, LevelMaps, GeneratedLayers and ExposedLayerDepth as well as Spatial and SphereDigStates. SegmentContent and SegmentTileBuffer similarly planar. Migrate these consumers coherently in S12-S15, not merely render slices in Godot.
- SegmentAddress uses long coordinates, LocalPosition uses tile-space floats. Preserve both; no globally flattened float. SpatialCoordinate.None is invalid sentinel. Establish signed conversion and bounds S11.
- SegmentWorld exposes TryMove/MoveWithSlide(dx,dy), 2D neighbor maps and distance field. CollisionService exposes X/Y result, circle/line door collision and strength/corpse effects. Preserve strength and collision semantics when moving to 3D.
- AStarPathfinder uses four neighbours, single absZ, max 2000 expansions, optional extra-blocked predicate and explicit excludeStairsAndShafts for monsters (spec 2.9). S29 must preserve caller-specific restrictions: connected vertical paths are supported only when movement policy allows them. Do not grant monsters stair access silently.
- ControllerSnapshot persists separate mode flags, spherical coordinates, dig-entry projection, space position/velocity and planar PlayerX/Y. S15/S56 must safely map to canonical 3D state; no destructive overwrite or assumed old-save compatibility.
- MultiplayerModels.PlayerState stores segment Z but local Z is hardcoded to zero in ToSpatialCoordinate; MultiplayerManager.UpdateLocalPlayer(SpatialCoordinate) also drops local Z. S57 must adapt both send and receive with backward compatibility considered.
- AnimationPose has rotation, planar offsets and pitch/yaw/roll. Existing GraphicsEngine animation and layout classes hold presentation and some reusable hierarchy/clip logic; extract only real portable behaviour (S31-S34).
- Game1 initializes GameDefinitionsStorage/seed document, StubPartDefinitionService, species store, crafting services, processing, save callbacks and desktop stores. S09 should use canonical services and preserve existing definitions; avoid silently overwriting user data as part of migration.
- DungeonGameScene (~3,828 lines) owns presentation and some time/AI/combat/loot coordination. GameSessionController (~3,720 lines) owns mixed movement modes. S08/S15 must extract cohesive owners; avoid unrelated wholesale rewrite.
- No .github/workflows files were present in the inspected tree. No test trigger was added. Recheck before implementation changes if workflows appear.

## Test inventory and verification
CoreGameEngine.IntegrationTests has 31 C# test-source files (24 DungeonGen, 6 Physical, 1 Animation); GraphicsEngine.Tests has 17 Rendering files. API/Common/DAL/ServiceLayer/Automation test projects each have UnitTest1.cs; inspect actual assertions rather than count them as meaningful coverage. Existing NUnit packages reused. S60 will enumerate actual test cases and decide which legacy visual tests port or remain reference. Do not run yet.

## Scope limitation
This is a project/module-level and targeted source audit, not an exhaustive per-method proof of all 410+ backend files. S08 and subsequent owner stories must inspect actual call sites and relevant tests before editing; S59 is the full parity gate. No engine-specific dependency was found in Core's project declaration; no claim of a compiled dependency scan. No backend code change justified by this audit alone. No new tests required for documentation-only audit.
