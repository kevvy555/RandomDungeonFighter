# CoreGameEngine — Folder Structure Reorganisation Plan

## Overview

The project has 24 top-level folders. Several suffer from logical scatter, misspelling, documentation mixed into the C# source tree, single-file folders, and two large catch-all folders (`Services/`, `Gameplay/`) that make navigation and ownership unclear.

This plan addresses only **structural changes** — file moves and namespace updates. Zero logic changes in any phase.

Each phase is independently verifiable: build must pass after every phase before the next begins.

---

## Current vs Proposed Top-Level

| Current Folder | Status | Outcome |
|---|---|---|
| `Animation/` | Keep | Unchanged |
| `Arena/` | Keep | Unchanged |
| `Combat/` | Keep | Internal structure only (see Plan 2) |
| `Commands/` | Keep | Unchanged |
| `Creatures/` | Fix typo in subfolder | `Persistance` → `Persistence` |
| `Debugging/` | Keep | Unchanged |
| `Documentation/` | **Remove from project** | Move to Specification |
| `Documents/` | **Remove from project** | Move to Specification |
| `Doors/` | Keep | Unchanged |
| `Dungeon/` | Merge into `DungeonGen/` | Deleted after merge |
| `Gameplay/` | Subdivide | Sub-groups within Gameplay |
| `Input/` | Keep, relocate one file | `ComponentRenderMode` moves out |
| `Items/` | Clean up root strays | 6 loose files moved to sub-folders |
| `Models/` | Keep | Unchanged |
| `Networking/` | Keep | Unchanged |
| `Pathfinding/` | Absorb into `World/Navigation/` | Deleted after move |
| `Physical/` | Keep | Unchanged |
| `Providers/` | Absorb into `World/ContentProviders/` | Deleted after move |
| `Services/` | Subdivide | Sub-groups within Services |
| `Sound/` | Keep | Unchanged |
| `Spatial/` | Absorb into `World/` | Deleted after move |
| `Storage/` | Shrink | DungeonGen moves out; 3 interfaces remain |
| `Storage/DungeonGen/` | Move to `DungeonGen/Generation/` | Deleted after move |
| `World/` | Expand into World mega-group | New sub-groups added |
| `WorldObjects/` | Absorb into `World/` | Deleted after move |
| `Class1.cs` (root) | **Delete** | — |

---

## Phase 1 — Delete Empty Files and Move Documentation Out of Project

**Goal**: Remove noise with zero code impact.

### Empty files to delete

| # | Task | Done |
|---|---|---|
| 1.1 | Delete `Class1.cs` (root — empty project template leftover) | ☐ |
| 1.2 | Delete `WorldObjects/WorldObjectBase.cs` (empty, no content) | ☐ |
| 1.3 | Delete `Spatial/RockContentProvider.cs` (empty stub — real implementation exists in `Providers/RockContentProvider.cs`) | ☐ |
| 1.4 | Delete `Spatial/SpaceContentProvider.cs` (empty stub — real implementation exists in `Providers/SpaceContentProvider.cs`) | ☐ |
| 1.5 | Delete `Dungeon/DungeonContentProvider.cs` (empty stub — real implementation exists in `Providers/DungeonContentProvider.cs`) | ☐ |

### Documentation to move out of the C# source tree

| # | Task | Done |
|---|---|---|
| 1.6 | Move entire `Documentation/` folder → `RandomDungeonFighter.Specification/CoreGameEngine/Documentation/` | ☐ |
| 1.7 | Move `Documents/DoorSystem.md` → `RandomDungeonFighter.Specification/CoreGameEngine/Doors/DoorSystem.md` | ☐ |
| 1.8 | Move `Items/README.txt` → `RandomDungeonFighter.Specification/CoreGameEngine/Items/README.txt` | ☐ |
| 1.9 | Verify none of the above appear in `.csproj` as explicit includes that would cause a build error | ☐ |

**Verification**: Project builds clean. No tests affected.

---

## Phase 2 — Fix `Creatures/Persistance` Typo

**Goal**: Correct the folder and namespace misspelling from `Persistance` to `Persistence`.

Old namespace: `RandomDungeonFighter.CoreGameEngine.Creatures.Persistance`
New namespace: `RandomDungeonFighter.CoreGameEngine.Creatures.Persistence`

**Files affected (all inside `Creatures/Persistance/`):**
- `Dto/AptitudesDto.cs`
- `Dto/AttributesDto.cs`
- `Dto/CharacterDto.cs`
- `Dto/CraftingDto.cs`
- `Dto/DeathTimerDto.cs`
- `Dto/DungeonCompletionRecordDto.cs`
- `Dto/EquipmentDto.cs`
- `Dto/InventoryDto.cs`
- `Dto/LifeforceDto.cs`
- `Dto/MaterialStackDto.cs`
- `Dto/StaminaDto.cs`
- `Mapping/DtoMapping_Character.cs`
- `Snapshots/CharacterSnapshotDto.cs`
- `Snapshots/CombatSnapshotDtos.cs`

| # | Task | Done |
|---|---|---|
| 2.1 | Rename folder `Creatures/Persistance/` → `Creatures/Persistence/` | ☐ |
| 2.2 | Update namespace declaration in all 14 files above | ☐ |
| 2.3 | Grep entire solution for `Creatures.Persistance` and update all `using` directives found | ☐ |
| 2.4 | Check `RandomDungeonFighter.DAL`, `RandomDungeonFighter.API`, `RandomDungeonFighter.GraphicsEngine`, and `RandomDungeonFighter.ServiceLayer` for references | ☐ |

**Verification**: Solution-wide build passes. No `Persistance` (typo) remains anywhere in the solution.

---

## Phase 3 — Fix `Storage/DungeonGen` Namespace Mismatch

**Goal**: Files in `Storage/DungeonGen/` declare namespace `RandomDungeonFighter.Application.DungeonGen` — a completely wrong assembly prefix. The project is `CoreGameEngine`, not `Application`.

**Files affected:**
- `Storage/DungeonGen/DungeonDensityGenerator.cs`
- `Storage/DungeonGen/DungeonLevelGenerator.cs`
- `Storage/DungeonGen/DungeonPreviewData.cs`
- `Storage/DungeonGen/PlacementGrid.cs`
- `Storage/DungeonGen/RoomShapeGenerator.cs`
- `Storage/DungeonGen/SegmentAllocation.cs`
- `Storage/DungeonGen/SphereDungeonGenerator.cs`
- `Storage/DungeonGen/StairGenerator.cs`
- `Storage/DungeonGen/Models/DungeonStructures.cs`
- `Storage/DungeonGen/Models/SphereDungeonLayout.cs`

| # | Task | Done |
|---|---|---|
| 3.1 | Change namespace in all 10 files: `RandomDungeonFighter.Application.DungeonGen` → `RandomDungeonFighter.CoreGameEngine.DungeonGen` | ☐ |
| 3.2 | Grep entire solution for `RandomDungeonFighter.Application.DungeonGen` and update all `using` directives | ☐ |

**Verification**: No `RandomDungeonFighter.Application` namespace remains in the CoreGameEngine project. Solution-wide build passes.

---

## Phase 4 — Consolidate `DungeonGen/` Domain

**Goal**: Merge `Dungeon/` and `Storage/DungeonGen/` into one unified `DungeonGen/` top-level folder with clear sub-groups. These are all dungeon-generation and dungeon-runtime concerns split across two unrelated locations.

### New `DungeonGen/` structure

```
DungeonGen/
  Generation/           ← moved from Storage/DungeonGen/
    DungeonDensityGenerator.cs
    DungeonLevelGenerator.cs
    DungeonPreviewData.cs
    PlacementGrid.cs
    RoomShapeGenerator.cs
    SegmentAllocation.cs
    SphereDungeonGenerator.cs
    StairGenerator.cs
  Models/               ← moved from Storage/DungeonGen/Models/
    DungeonStructures.cs
    SphereDungeonLayout.cs
  Layout/               ← moved from Dungeon/
    DungeonLayout.cs
    DungeonTheme.cs
    DungeonScenario.cs
    DungeonScenarioBuilder.cs
    RoomFlowDirection.cs
    RoomRoleAssigner.cs
    DungeonCompletionRecord.cs
  Objectives/           ← moved from Dungeon/
    DungeonObjective.cs
    ObjectiveState.cs
    ObjectiveType.cs
    IngotRewardGenerator.cs
```

| # | Task | Done |
|---|---|---|
| 4.1 | Create `DungeonGen/Generation/` and move 8 files from `Storage/DungeonGen/` | ☐ |
| 4.2 | Create `DungeonGen/Models/` and move 2 files from `Storage/DungeonGen/Models/` | ☐ |
| 4.3 | Create `DungeonGen/Layout/` and move 7 files from `Dungeon/` | ☐ |
| 4.4 | Create `DungeonGen/Objectives/` and move 4 files from `Dungeon/` | ☐ |
| 4.5 | Update namespace declarations in all moved files to match new paths: `...DungeonGen.Generation`, `...DungeonGen.Models`, `...DungeonGen.Layout`, `...DungeonGen.Objectives` | ☐ |
| 4.6 | Update all callers across solution | ☐ |
| 4.7 | Delete now-empty `Dungeon/` folder | ☐ |
| 4.8 | Delete now-empty `Storage/DungeonGen/` and `Storage/DungeonGen/Models/` folders | ☐ |

**Open question**: `DungeonGenerationPreset.cs` is currently in `Gameplay/`. It is a dungeon generation configuration type. Should it move to `DungeonGen/`? Document decision before executing.

**Verification**: Solution-wide build passes. `Dungeon/` and `Storage/DungeonGen/` folders no longer exist.

---

## Phase 5 — Build `World/` Mega-Group

**Goal**: `Spatial/`, `WorldObjects/`, `Providers/`, `Pathfinding/`, and the existing `World/WorldAdapter.cs` are deeply intertwined. They describe the same conceptual domain (the game world's spatial representation, entities within it, and how segments are populated). Merging them into one `World/` folder with clear sub-groups makes this domain readable and navigable.

### New `World/` structure

```
World/
  Spatial/              ← Core spatial primitives (from Spatial/)
    ISegmentContent.cs
    ISegmentContentProvider.cs
    Segment.cs
    SegmentAddress.cs
    SegmentContent.cs
    SegmentGenerationContext.cs
    SegmentSize.cs
    SegmentState.cs
    SegmentTileBuffer.cs
    SegmentTileKind.cs
    SegmentWorld.cs
    SpatialCoordinate.cs
    SpatialEvents.cs
    SpatialManager.cs
    LocalPosition.cs
    TileMap.cs
    DensityMap.cs
    WorldLayoutConstants.cs

  Regions/              ← Region/hierarchy types (from Spatial/)
    Region.cs
    RegionBounds.cs
    RegionType.cs
    AabbRegionShape.cs
    IRegionShape.cs
    SphereRegionShape.cs
    CelestialBodyState.cs
    BodyMaterialProfile.cs

  Collision/            ← Collision utilities (from Spatial/)
    AabbSeparation2D.cs
    CollisionService.cs
    ObbCollision2D.cs
    TorsoCollisionBounds.cs
    BorderConstraints.cs

  Generation/           ← World-gen utilities (from Spatial/)
    MaterialResolver.cs
    SpawnFinder.cs
    SeedDeriver.cs
    VoxelGeometryState.cs
    VoxelMetadataState.cs
    VoxelStructureState.cs
    MaterialColorLookup.cs

  Entities/             ← Runtime entities (from WorldObjects/)
    GameEntity.cs
    WorldEntity.cs
    DroppedItemEntity.cs
    PlaceholderEntity.cs
    ResourceChunkEntity.cs
    Tile.cs
    TileLayer.cs

  PlacedObjects/        ← Placed world objects (from WorldObjects/)
    PlacedObject.cs
    PlacedObjectCategory.cs
    PlacedObjectDetail.cs
    PlacedLocationContext.cs
    PickupResult.cs
    WorldDropService.cs
    DeferredContentGeneratorRegistry.cs
    IDeferredContentGenerator.cs

  ContentProviders/     ← Segment content providers (from Providers/)
    DungeonContentProvider.cs
    RockContentProvider.cs
    SpaceContentProvider.cs

  Navigation/           ← Pathfinding (from Pathfinding/)
    AStarPathfinder.cs

  Adapters/             ← World adapter utilities (from World/)
    WorldAdapter.cs
```

| # | Task | Done |
|---|---|---|
| 5.1 | Create `World/Spatial/` and move 18 files (core spatial primitives and interfaces) | ☐ |
| 5.2 | Create `World/Regions/` and move 8 region/hierarchy files | ☐ |
| 5.3 | Create `World/Collision/` and move 5 collision files | ☐ |
| 5.4 | Create `World/Generation/` and move 7 generation/voxel files (including `MaterialColorLookup`) | ☐ |
| 5.5 | Create `World/Entities/` and move 7 entity files from `WorldObjects/` | ☐ |
| 5.6 | Create `World/PlacedObjects/` and move 8 placed-object files from `WorldObjects/` | ☐ |
| 5.7 | Create `World/ContentProviders/` and move 3 provider files from `Providers/` | ☐ |
| 5.8 | Create `World/Navigation/` and move `AStarPathfinder.cs` from `Pathfinding/` | ☐ |
| 5.9 | Create `World/Adapters/` and move `WorldAdapter.cs` from `World/` | ☐ |
| 5.10 | Update namespace declarations in all moved files to match new paths | ☐ |
| 5.11 | Update all callers across the entire solution | ☐ |
| 5.12 | Delete now-empty `Spatial/`, `WorldObjects/`, `Providers/`, `Pathfinding/`, and `World/` (old root) folders | ☐ |

**Note on `MaterialColorLookup`**: This is a rendering-support utility (materialId → ARGB colour). It belongs in `World/Generation/` for now but is flagged for a future review of whether it should move entirely to `GraphicsEngine`. It has no MonoGame dependency so it can remain in Core safely.

**Verification**: Solution-wide build passes. `dotnet test` passes across all test projects. None of `Spatial/`, `WorldObjects/`, `Providers/`, `Pathfinding/` folders remain.

---

## Phase 6 — Reorganise `Services/` Catch-all

**Goal**: `Services/` contains 14+ services spanning character management, mining, combat swing, world interaction, time, persistence, and stamina. Split into focused sub-groups.

### New `Services/` structure

```
Services/
  Characters/
    CharacterService.cs
    ItemStorageService.cs
  Mining/
    MiningDamageService.cs
    MiningYieldService.cs
    CombatSwingModels.cs          ← misnamed; see Plan 2 Issue 9 for rename discussion
    CombatSwingOrchestrator.cs
    CombatTuning.cs
    ICombatSwingOrchestrator.cs
  World/
    PlacedExamineService.cs
    PlacedPickupService.cs
    CorpseDecayService.cs
  Time/
    GameTimeService.cs
  Persistence/
    GameSaveService.cs
  Stamina/
    IStaminaService.cs
    StaminaService.cs
```

| # | Task | Done |
|---|---|---|
| 6.1 | Create `Services/Characters/` and move `CharacterService.cs`, `ItemStorageService.cs` | ☐ |
| 6.2 | Create `Services/Mining/` and move `MiningDamageService.cs`, `MiningYieldService.cs`, `CombatSwingModels.cs`, `CombatSwingOrchestrator.cs`, `CombatTuning.cs`, `ICombatSwingOrchestrator.cs` | ☐ |
| 6.3 | Create `Services/World/` and move `PlacedExamineService.cs`, `PlacedPickupService.cs`, `CorpseDecayService.cs` | ☐ |
| 6.4 | Create `Services/Time/` and move `GameTimeService.cs` | ☐ |
| 6.5 | Create `Services/Persistence/` and move `GameSaveService.cs` | ☐ |
| 6.6 | Create `Services/Stamina/` and move `IStaminaService.cs`, `StaminaService.cs` | ☐ |
| 6.7 | Update namespace declarations in all moved files | ☐ |
| 6.8 | Update all callers across solution | ☐ |

**Verification**: Solution-wide build passes.

---

## Phase 7 — Reorganise `Gameplay/` Catch-all

**Goal**: `Gameplay/` contains 20+ files mixing controllers, serialisers, models, state, and utilities. Split into focused sub-groups.

### New `Gameplay/` structure

```
Gameplay/
  Session/
    GameSession.cs
    GameSessionController.cs
    GameSessionStore.cs           ← see Plan 2 Issue 4 for static-state refactor
    SessionConfig.cs
    SessionConfigSerializer.cs
    ControllerSnapshot.cs
    GenerationController.cs
    DungeonGenerationPreset.cs    ← open question: should this move to DungeonGen/?
  Flow/
    GameAppController.cs
    GameFlowController.cs
    GameFlowScreen.cs
    GameFlowState.cs
    CharacterSelectionController.cs
    CharacterSelectionMode.cs
    MultiplayerLobbyController.cs
  Persistence/
    SaveGameSerializer.cs
  Player/
    CharacterMovement.cs
    InputState.cs
    PlayerLoadoutBlueprint.cs
    PostCombatRosterNormalization.cs
    TrainingCharacterNameGenerator.cs
  Mappers/
    PlacedObjectMapper.cs         ← already in Mappers/, no change
```

| # | Task | Done |
|---|---|---|
| 7.1 | Create `Gameplay/Session/` and move 8 session files | ☐ |
| 7.2 | Create `Gameplay/Flow/` and move 7 flow/controller files | ☐ |
| 7.3 | Create `Gameplay/Persistence/` and move `SaveGameSerializer.cs` | ☐ |
| 7.4 | Create `Gameplay/Player/` and move 5 player/movement files | ☐ |
| 7.5 | Update namespace declarations in all moved files | ☐ |
| 7.6 | Update all callers across solution | ☐ |

**Open question**: Should `SaveGameSerializer` long-term move to a top-level `Persistence/` namespace (alongside `Storage/`)? Flagged for post-restructure review.

**Verification**: Solution-wide build passes.

---

## Phase 8 — Clean Up `Items/` Root Stray Files

**Goal**: Six loose `.cs` files sit at the `Items/` root level with no sub-folder home. Move each to the correct sub-folder.

| File | Target Sub-Folder | Reason |
|---|---|---|
| `DefaultWeaponCatalog.cs` | `Items/Assembly/` | Assembly-time weapon defaults |
| `WeaponAssemblyBounds.cs` | `Items/Assembly/` | Assembly geometry bounds |
| `WeaponAssemblyLayout.cs` | `Items/Assembly/` | Assembly layout helpers |
| `ItemPartLibraryExtents.cs` | `Items/Assembly/` | Part library dimension sync |
| `ItemPartFlatSpritePathResolver.cs` | `Items/Utilities/` | Path resolution utility |
| `LifecycleState.cs` | `Items/Common/` | See Plan 2 Issue 3 for rename discussion before moving |

| # | Task | Done |
|---|---|---|
| 8.1 | Move `DefaultWeaponCatalog.cs`, `WeaponAssemblyBounds.cs`, `WeaponAssemblyLayout.cs`, `ItemPartLibraryExtents.cs` → `Items/Assembly/` | ☐ |
| 8.2 | Move `ItemPartFlatSpritePathResolver.cs` → `Items/Utilities/` | ☐ |
| 8.3 | Move `LifecycleState.cs` → `Items/Common/` (confirm rename in Plan 2 first) | ☐ |
| 8.4 | Update namespace declarations and all callers | ☐ |

**Verification**: No `.cs` files remain at `Items/` root. Solution-wide build passes.

---

## Phase 9 — Move `Input/ComponentRenderMode.cs`

**Goal**: `ComponentRenderMode` is a three-state rendering toggle (`FullGraphics`, `Debug`, `Invisible`). It is unrelated to input handling and should not live in the `Input/` namespace.

**Recommended target**: `Physical/Components/ComponentRenderMode.cs` — alongside existing component types.

**Open question**: Does this enum belong in Core at all? Currently, `ComponentRenderState` lives in `GraphicsEngine.Rendering` and `ComponentRenderMode` is the Core-defined enum it wraps. The Core only defines the enum; GraphicsEngine uses it. No MonoGame dependency so it can remain in Core. Move from `Input/` to `Physical/Components/` unless a better target is agreed before implementation.

| # | Task | Done |
|---|---|---|
| 9.1 | Move `Input/ComponentRenderMode.cs` → `Physical/Components/ComponentRenderMode.cs` | ☐ |
| 9.2 | Update namespace declaration: `...CoreGameEngine.Input` → `...CoreGameEngine.Physical.Components` | ☐ |
| 9.3 | Update all callers across solution | ☐ |

**Verification**: No `ComponentRenderMode` remains in the `Input/` namespace. Solution-wide build passes.

---

## Phase 10 — Verify `Storage/` After Cleanup

**Goal**: After Phase 4 removed `DungeonGen/` from `Storage/`, the folder contains only 3 interface files. Confirm these are fine to leave in place.

Remaining: `ICharacterStore.cs`, `IGameSettingsStore.cs`, `IItemStore.cs`

No moves needed. Namespace stays `RandomDungeonFighter.CoreGameEngine.Storage`. This phase is a verification-only checkpoint.

| # | Task | Done |
|---|---|---|
| 10.1 | Confirm `Storage/` contains only the 3 interface files and nothing else | ☐ |
| 10.2 | Confirm no other references to `Storage/DungeonGen` remain anywhere | ☐ |

---

## Execution Principles

1. **One phase at a time** — do not begin a phase until the previous phase builds clean.
2. **No logic changes** — this plan is pure structural reorganisation. Any logic issue found during execution is out of scope and must be tracked separately.
3. **Namespace conventions** — new namespace must exactly match the new folder path: `RandomDungeonFighter.CoreGameEngine.{Folder}.{SubFolder}`.
4. **Grep discipline** — after every namespace change, grep the entire solution to ensure no old namespace string remains.
5. **Test gate at Phase 5** — run the full `dotnet test` suite after Phase 5 (the largest move) before continuing.
6. **Documentation files** — move to `RandomDungeonFighter.Specification/`, not deleted.

---

## Final Verification Checklist

- [ ] `dotnet build` passes (solution-wide)
- [ ] `dotnet test` passes (all test projects — no regressions)
- [ ] No `RandomDungeonFighter.Application.DungeonGen` namespace remains anywhere
- [ ] No `...Persistance...` (typo) remains anywhere
- [ ] No empty `.cs` files remain in the project
- [ ] No `Documentation/`, `Documents/`, or `README.txt` remain inside the C# source tree
- [ ] `Class1.cs` is gone
- [ ] `Spatial/`, `WorldObjects/`, `Providers/`, `Pathfinding/` folders no longer exist
- [ ] `Dungeon/` and `Storage/DungeonGen/` folders no longer exist
- [ ] `Items/` root contains no loose `.cs` files

---

## Implementation Status

| Phase | Description | Status |
|-------|-------------|--------|
| Phase 1 | Delete empty files + move docs out of project | COMPLETE |
| Phase 2 | Fix Creatures/Persistance typo | COMPLETE |
| Phase 3 | Fix Storage/DungeonGen namespace mismatch | COMPLETE |
| Phase 4 | Consolidate DungeonGen/ domain | COMPLETE |
| Phase 5 | Build World/ mega-group | COMPLETE |
| Phase 6 | Reorganise Services/ catch-all | COMPLETE |
| Phase 7 | Reorganise Gameplay/ catch-all | COMPLETE |
| Phase 8 | Clean up Items/ root stray files | COMPLETE |
| Phase 9 | Move Input/ComponentRenderMode.cs | COMPLETE |
| Phase 10 | Verify Storage/ after cleanup | COMPLETE |

All 10 phases implemented. Full solution builds with 0 errors.
CoreGameEngine: 0 errors. GraphicsEngine: 0 errors. DAL: 0 errors.
