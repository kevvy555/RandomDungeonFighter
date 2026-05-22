# Unit Test Gap Analysis

Date: 2026-05-20

## Scope

This document audits unit test coverage gaps across:

- RandomDungeonFighter.CoreGameEngine
- RandomDungeonFighter.GraphicsEngine
- RandomDungeonFighter.DAL

This was a static audit only. No code was implemented. The analysis compared source `.cs` files against existing test projects and reviewed representative tests to judge whether coverage is direct behavioral coverage or only shallow/configuration checks.

## Method Used

- Count source files per project, excluding `bin` and `obj`.
- Count test files in the corresponding test project.
- Compare source and test coverage by top-level and second-level folders.
- Review representative tests where coverage quality looked uncertain.

## Executive Summary

- CoreGameEngine has broad integration coverage, especially around dungeon generation, combat, and world interactions, but it does not have a dedicated unit test project. Several top-level areas have no tests at all, and some large domains still have a low test-to-source ratio.
- GraphicsEngine has a meaningful test suite around rendering math, animation strategies, and controller logic, but startup, scene composition, UI infrastructure, and several service slices remain lightly tested or untested. Some existing tests are shallow constant/configuration assertions rather than behavior-focused tests.
- DAL has effectively no direct unit coverage of DAL implementation. One test is a placeholder, and the only other test round-trips `GameSettings` JSON without instantiating a DAL production type.

## Inventory Summary

| Project | Source files | Test files | Main observation |
| --- | ---: | ---: | --- |
| RandomDungeonFighter.CoreGameEngine | 547 | 118 | Only integration tests exist; no unit test assembly |
| RandomDungeonFighter.GraphicsEngine | 158 | 60 | Coverage is concentrated in rendering/services; scene and UI coverage is thin |
| RandomDungeonFighter.DAL | 21 | 2 | No meaningful direct DAL behavioral coverage |

## RandomDungeonFighter.CoreGameEngine

### High-level gap

- There is no dedicated `RandomDungeonFighter.CoreGameEngine.Tests` unit test project.
- Existing coverage lives in `RandomDungeonFighter.CoreGameEngine.IntegrationTests`, which is useful for end-to-end behavior but leaves many pure logic slices without isolated unit tests.

### Areas with zero visible test coverage

- `Debugging` - 1 source file, 0 tests
- `Doors` - 4 source files, 0 tests
- `Input` - 8 source files, 0 tests
- `Networking` - 2 source files, 0 tests
- `Sound` - 2 source files, 0 tests
- `Storage` - 3 source files, 0 tests

### Large areas with comparatively thin coverage

- `Items` - 165 source files, 14 tests
- `Combat` - 80 source files, 20 tests
- `Physical` - 69 source files, 20 tests
- `World` - 63 source files, 10 tests
- `Gameplay` - 33 source files, 8 tests
- `Animation` - 22 source files, 3 tests
- `Creatures` - 28 source files, 6 tests
- `Services` - 29 source files, 7 tests

### Concrete subareas that appear untested

- `Doors`: `DoorInstance`, `DoorManager`, `DoorMaterialConfig`, `DoorSwingCalculator`
- `Input`: `AssemblyKeyMap`, `DungeonKeyMap`, `GameKey`, `InputAction`, `InputModifier`, `ProcessingKeyMap`
- `Networking`: `MultiplayerManager`, `MultiplayerModels`
- `Storage`: `ICharacterStore`, `IGameSettingsStore`, `IItemStore`
- `Items/Common` - 4 source files, 0 tests
- `Items/Crafting` - 14 source files, 0 tests
- `Items/Events` - 2 source files, 0 tests
- `Items/Facade` - 3 source files, 0 tests
- `Items/Magic` - 10 source files, 0 tests
- `Items/Materials` - 5 source files, 0 tests
- `Items/Multiplayer` - 1 source file, 0 tests
- `Items/Simulation` - 11 source files, 0 tests
- `Items/Validation` - 3 source files, 0 tests
- `Services/Characters` - 2 source files, 0 tests
- `Services/Persistence` - 1 source file, 0 tests
- `Services/Time` - 1 source file, 0 tests
- `World/Adapters` - 1 source file, 0 tests
- `World/ContentProviders` - 3 source files, 0 tests
- `World/Entities` - 7 source files, 0 tests
- `World/Navigation` - 1 source file, 0 tests
- `World/Regions` - 8 source files, 0 tests

### Coverage quality note

- Dungeon generation is one of the best covered areas in the solution. The gap is not broad absence of tests; it is the lack of isolated unit tests for pure logic and zero-coverage slices outside the main integration-heavy flows.

### Highest-priority additions

- Create a dedicated CoreGameEngine unit test project for pure logic.
- Add focused unit tests for `DoorSwingCalculator`, input key map translation, networking model validation, and storage abstractions.
- Expand unit coverage for `Items` subdomains that currently have no direct tests, especially crafting, magic, materials, and simulation.
- Add narrow tests around world adapters, regions, navigation, and entity helpers that currently only have indirect integration coverage, if any.

## RandomDungeonFighter.GraphicsEngine

### High-level gap

- Coverage is strongest in `Services/Rendering` and adjacent animation/rendering math.
- Coverage is much thinner for startup, scene composition, UI infrastructure, input wiring, storage/world-facing services, and engine-bound orchestration.

### Broad coverage distribution

- `Scenes` - 34 source files, 3 tests
- `Services` - 105 source files, 50 tests
- `UI` - 17 source files, 2 tests
- Root files - 2 source files, 0 tests (`Game1`, `Program`)

### Concrete subareas with little or no visible coverage

- Root startup: `Game1.cs`, `Program.cs`
- `Scenes/BaseScene.cs` - 1 source file, 0 tests
- `Scenes/EmptyScene.cs` - 1 source file, 0 tests
- `Scenes/MainMenu` - 31 source files, 2 tests
- `UI/Helpers` - 5 source files, 0 tests
- `UI/HudPanelChrome.cs` - 1 source file, 0 tests
- `Services/GameInput` - 2 source files, 0 direct tests
- `Services/Mining` - 2 source files, 0 tests
- `Services/Models` - 2 source files, 0 tests
- `Services/World` - 4 source files, 0 direct tests
- `Services/HeldBodyPartDisplayMapper.cs` - 1 source file, 0 tests
- `Services/ItemTemplate.cs` - 1 source file, 0 tests
- `Services/SoundService.cs` - 1 source file, 0 tests
- `Services/TemplateStorageService.cs` - 1 source file, 0 tests

### Coverage quality note

- `MainMenuSceneTest` currently verifies a single constant (`ButtonRowHeightPixels`) rather than scene behavior.
- `DungeonRenderCoordinatorTest` explicitly documents that full instantiation is difficult because of MonoGame/Nez infrastructure, so the current tests focus on constants and a private helper method. That is useful, but it leaves orchestration behavior largely unverified.
- This indicates a seam-design gap as well as a test gap: some engine-bound classes may need more testable abstractions around content loading, scene assembly, and runtime services.

### Test organization note

- The test project contains both `Services/Contollers` and `Services/Controllers`. That split suggests naming drift in the test layout, which makes audits harder and increases the risk of coverage blind spots.

### Highest-priority additions

- Add startup/bootstrap tests around `Game1` and scene selection flow.
- Add scene composition tests for main menu settings, transitions, and failure handling beyond constant assertions.
- Add unit tests for UI helpers and HUD chrome behaviors.
- Add direct tests for non-rendering service slices: world-facing services, mining services, template storage, sound service, and held body part display mapping.

## RandomDungeonFighter.DAL

### High-level gap

- The DAL test project does not provide meaningful direct coverage of DAL implementation.

### Existing tests reviewed

- `UnitTest1` is a placeholder that only calls `Assert.Pass()`.
- `GameSettingsJsonRoundTripTest` round-trips `GameSettings` using `System.Text.Json`, but it does not instantiate `DesktopStorageClient`, `LocalGameSettingsStore`, a repository, the DbContext, or any other DAL production type.

### Practical conclusion

- Effective direct unit coverage of DAL implementation is currently zero.

### Untested DAL areas

- `Abstractions/Repositories` - 5 source files, 0 tests
- `Context/RandomDungeonFighterDbContext.cs` - 1 source file, 0 tests
- `Entities/BaseEntity.cs` - 1 source file, 0 tests
- `Exceptions/DalException.cs` - 1 source file, 0 tests
- `Models` - 3 source files, 0 tests
- `Repositories` - 5 source files, 0 tests
- `Storage/DesktopStorageClient.cs` - 1 source file, 0 direct tests
- `Storage/LocalCharacterStore.cs` - 1 source file, 0 tests
- `Storage/LocalGameSettingsStore.cs` - 1 source file, 0 direct tests
- `Storage/LocalItemStore.cs` - 1 source file, 0 tests

### Highest-priority additions

- Replace the placeholder test with direct DAL tests.
- Add repository behavior tests using temporary file system state or other local fixtures.
- Add direct tests for `DesktopStorageClient` and the local stores, including missing-file, invalid-data, and round-trip scenarios.
- Add DbContext and UnitOfWork tests for creation, save behavior, and exception handling.

## Recommended Order Of Work

1. Create a dedicated `RandomDungeonFighter.CoreGameEngine.Tests` project for isolated unit tests, keeping integration tests for broader workflows.
2. Replace the DAL placeholder coverage with direct tests of DAL production types.
3. Add GraphicsEngine tests for startup, scenes, UI helpers, and non-rendering services.
4. Backfill the zero-coverage Core areas before expanding already well-covered integration domains.

## Final Assessment

- CoreGameEngine has useful breadth, but it is missing a true unit-test layer and still has several completely uncovered areas.
- GraphicsEngine has a respectable rendering-focused suite, but orchestration and UI-facing logic are under-tested.
- DAL is the clearest gap in the solution and should be treated as effectively untested until DAL production types are exercised directly.

---

## Implementation status (2026-05-22)

Phases 0-5 of the gap-closure plan are in progress. See [TestLayerConventions.md](TestLayerConventions.md).

| Phase | Status | Notes |
| --- | --- | --- |
| 0 Infrastructure | Done | `RandomDungeonFighter.CoreGameEngine.Tests` added; integration csproj renamed to `RandomDungeonFighter.CoreGameEngine.IntegrationTests.csproj`; `Services/Contollers` test folder fixed |
| 1 DAL | Done | `DesktopStorageClient(string? appDataRoot)`; placeholder removed; 26 DAL behavioral tests |
| 2 Core zero-coverage | Done | Doors, Input, Networking, Debugging, Sound, Storage, Crafting graph; migrated pure tests from IntegrationTests |
| 3 Core backfill | Partial (continued) | Facade factory/facade, `LifeforceService`, `WorldAdapter`, `PickupTileBounds`, `PersistenceWriteGate`, `CharacterService`; ~99 Core unit tests |
| 4 Graphics | Done (suite green) | Fixed 7 stale tests (key map, shift-inspect routing, weapon foreshortening, `ButtonStyle` clone, floor inspect stub defs); Gfx suite 452 pass |
| 5 Tracking | Updated | Gate (2026-05-22 pass 2): DAL 26; Core unit 80; Integration 800; Gfx 452 |

### Integration fixes (catalog alignment)

- `DefaultWeaponCatalog.FinishPickHead` uses `finish_pick_head_medium` (matches stub/definitions).
- `CharacterSelectionStarterBlueprintTest` expects catalog weapon plus three starter mining picks (4 finishing items in inventory).
- Mining balance: `CombatTuning.MiningDamageScale` / `MiningJointDamageScale` set to `0.00115` (~0.49 kg/min starter small pick, STR 50, iron ore).

### Test project layout (after)

| Project | Role |
| --- | --- |
| `RandomDungeonFighter.CoreGameEngine.Tests` | Fast unit tests (~99) |
| `RandomDungeonFighter.CoreGameEngine.IntegrationTests` | Workflow/integration tests (~800) |
| `RandomDungeonFighter.DAL.Tests` | Direct DAL tests (~26) |
| `RandomDungeonFighter.GraphicsEngine.Tests` | Graphics unit tests (~452) |

### Remaining backlog

- Core: Simulation depth (`EffectsEngine`, `DetachCascadeService`), World entity types beyond adapters, `GameSaveService` orchestration.
- Graphics: optional scene-bootstrap policy extraction (Phase 4b).