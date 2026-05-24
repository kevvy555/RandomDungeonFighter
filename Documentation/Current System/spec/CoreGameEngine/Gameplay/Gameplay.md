# Gameplay

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The `CoreGameEngine.Gameplay` namespace is the **central coordinator** of the game. It owns screen-state transitions, the runtime game session (world, maps, player position), dungeon generation configuration, and player movement physics. It is the bridge between the presentation layer (`Game1`) and all domain services.

## Components

### GameAppController

Top-level application entry point. Owned by `Game1`. Composes `GameFlowController` and `IGameSettingsStore`.

```csharp
public sealed class GameAppController
{
    public GameFlowController Flow { get; }
    public Task InitializeAsync(CancellationToken ct)  // loads settings on startup
    public Task PersistAsync(CancellationToken ct)     // saves settings on shutdown
}
```

---

### GameFlowController

Manages which screen is active. Raises `StateChanged` when the screen changes; `Game1` subscribes and triggers a scene transition.

**State machine transitions:**

| Method | From | To |
|---|---|---|
| `GoToMainMenu()` | any | `MainMenu` |
| `GoToCharacterSelection()` | any | `CharacterSelection` |
| `GoToMultiplayerLobby()` | any | `MultiplayerLobby` |
| `GoToDungeonGeneration(characterId, returnScreen)` | any | `DungeonGeneration` |
| `GoToDungeon()` | `DungeonGeneration` | `Dungeon` |
| `BackFromDungeonGeneration()` | `DungeonGeneration` | `_lastDungeonReturnScreen` |
| `BackFromDungeon()` | `Dungeon` | `DungeonGeneration` (with character) |
| `StartSinglePlayer()` | any | `DungeonGeneration` (loads current character) |

**`GameFlowState`** is an immutable record: `{ Screen, CharacterId?, ReturnScreen? }`.

**`GameFlowScreen`** enum values: `MainMenu`, `CharacterSelection`, `MultiplayerLobby`, `DungeonGeneration`, `Dungeon`, `CraftingHub`, `PartLibrary`, `AssemblyCanvas`, `TemplateBrowser`, `PartAuthoring`, `Forge`, `Settings`.

> ⚠️ `CraftingHub`, `PartLibrary`, `AssemblyCanvas`, `TemplateBrowser`, `PartAuthoring`, `Forge` are in the enum but `GameFlowController` has no `GoTo*` methods for them — those screens are navigated directly by `Game1` without going through `GameFlowController`.

---

### GameStartRequest

Immutable data bag assembled by `DungeonGenerationScene` from UI fields. Contains `CharacterId`, `SessionSeed`, `Config`, `MinPlanetSize`, `MaxPlanetSize`. Passed to `GameStartPipeline.ExecuteAsync` as the single input for starting a new game.

---

### GameStartPipeline

Orchestrates the full game-start sequence: pre-game loading (items, character) followed by world generation. Constructed with `CharacterService`. Returns a ready-to-play `GameSession`.

**Pipeline steps:**

| Step | Method | Description |
|---|---|---|
| 1 | `LoadItems` | Loads persisted items via `ItemStorage.LoadAsync()` |
| 2 | `LoadCharacter` | Reloads character from store, sets current |
| 3 | `CreateSpatialManager` | Creates `SpatialManager` from config seed |
| 4-5 | `BuildRegionHierarchy` | Builds galaxy/solar system/celestial body regions using `CelestialBodyDefinitions` |
| 6 | `RegisterContentProviders` | Registers rock and space content providers |
| 7 | `ActivateSpawnSegment` | Activates the origin segment for spawning |
| 8-9 | `GenerateDungeonsAndScenarios` | Generates dungeons in each sphere, builds scenarios |
| 10 | `PreloadNeighbours` | Preloads neighbour segments for edge collision |
| 11 | `LoadSpawnSegment` | Gets spawn segment content |
| 12 | `SetPlayerSpawnPosition` | Places player at segment centre |
| 13 | `AssembleSession` | Constructs `GameSession` with all generated data |

---

### CelestialBodyDefinitions

Shared static helper defining the six celestial bodies (positions, names, seed GUIDs). Used by both `GameStartPipeline` and `GenerationController.GeneratePreview` to eliminate duplication.

---

### GameSession

The runtime container for a single play session. Created via `GameStartPipeline`, the `GameSession` constructor (arena), or save hydration; stored in `GameSessionStore.Current`.

**Creation paths:**

| Path | Description |
|---|---|
| `GameStartPipeline.ExecuteAsync(request)` | Sphere-planet session (primary desktop start) |
| `GameSession` constructor | Arena and other minimal sessions |
| Save load | `SaveGameSerializer` rebuilds session state |

**Key properties:**

| Property | Type | Notes |
|---|---|---|
| `CharacterId` | `EntityId` | Active player character |
| `Config` | `SessionConfig` | Generation parameters |
| `Spatial` | `SpatialManager?` | Populated for celestial body and loaded saves; may be null for arena |
| `Layout` | `DungeonLayout?` | Typically null for celestial-body sessions |
| `Map` / `TileMap` | `DensityMap` / `TileMap` | Active layer |
| `LevelMaps[]` | `DensityMap[]` | All layers (lazily generated) |
| `TotalLayers` | `int` | Random depth |
| `ExposedLayerDepth[][]` | `int[][]` | Per-(X,Y) topmost broken layer |
| `SphereDigStates` | `Dictionary<Guid, CelestialBodyState>` | Per-sphere voxel dig state |

---

### GameSessionStore

Static singleton holding `Current` session. Provides `Clear()`. Session is set by the caller after `GameStartPipeline.ExecuteAsync` returns.

> ⚠️ Global mutable static — not thread-safe. Only one session can exist at a time.

---

### GameSessionController

The **per-frame update engine** for the dungeon gameplay scene. Manages player position, multi-mode navigation, and voxel mining.

**Three navigation modes:**

| Mode | Field | Description |
|---|---|---|
| Flat dungeon | default | Standard top-down grid movement |
| Surface mode | `_surfaceMode` | Rolling-ball on sphere surface; spherical coordinates (θ, φ) |
| Space mode | `_spaceMode` | Free-flight with gravity + friction above atmosphere |
| Underground mode | `_undergroundMode` | Cross-section mining view inside sphere |

**Surface mode constants:**

| Constant | Value |
|---|---|
| `SpaceTransitionAltitude` | 10.0 tiles |
| `SurfaceReentryDistance` | 0.3 |
| `SpaceSpeedMultiplier` | 10× |
| `GravityStrength` | 0.1 |
| `SpaceFriction` | 0.5 /sec |
| `MaxSpaceSpeed` | 5.0 segment-units/sec |
| `SpaceEntryGracePeriod` | 2.0 sec |

**Voxel mining:**
- `MineVoxelResult` record: `{ Success, MaterialId, AbsX/Y/Z, VoxelBroken, RemainingHp }`.
- Per-voxel HP tracked in `_voxelHp` dictionary — supports multi-hit mining.
- Returns `MaterialId` on voxel break; caller creates `MaterialInstance` and adds to inventory.

---

### GenerationController

Validates and holds all dungeon generation parameters for the `DungeonGenerationScene` UI. Exposes `SettingCount = 7` named settings navigable via `SettingIndex`. All parameters are range-clamped on set.

Key parameter groups: room count/size/spacing, passage width, corridor length/width, junction percentages, door parameters, polygon vertices, monster budget.

---

### SessionConfig

Immutable `record` holding all dungeon generation parameters for session creation and `DungeonLayout.Generate`. ~50 parameters with defaults. Notable fields:

| Field | Default | Notes |
|---|---|---|
| `SegmentSizeTiles` | — | Required |
| `Seed` | — | Required |
| `PlayerSpeedTilesPerSecond` | — | Required |
| `RoomCount` | 44 | |
| `StairChancePercent` | 50 | % chance stairs placed per room/corridor |
| `MinDungeonLevels` / `MaxDungeonLevels` | 1 / 144 | Per-dungeon vertical range |
| `MinLevel` / `MaxLevel` | -64 / 192 | Z-slice absolute tile range |
| `AllSegments` | true | |

---

### DungeonGenerationPreset

Serialisable class mirroring `SessionConfig` fields. Used to save/load generation presets from `DesktopStorageClient`. Adds named metadata: `GalaxyName`, `SolarSystemName`, `CelestialBodyName`, `DungeonName`.

---

### CharacterMovement

Pure static utility. Translates `InputState` + facing angle into `SegmentWorld.MoveWithSlide()` calls.

- **360° mode**: `Step(world, input, facingAngle, speed, dt)` — W/S = forward/back along facing; Q/E = strafe.
- **Legacy mode**: `Step(world, input, speed, dt)` — four-directional axis-aligned movement.

---

### InputState

Immutable `record struct`. Snapshot of directional + action inputs for one frame.

```csharp
record struct InputState(
    bool Up, bool Down, bool Left, bool Right,
    bool TurnLeft, bool TurnRight,
    bool StrafeLeft, bool StrafeRight,
    bool Run, bool Jump)
```

Built by `NezInputActionSource` each frame and passed to `CharacterMovement.Step`.

## Component Relationships

```
GameAppController
  └── GameFlowController          (screen state machine)
        └── GameFlowState         (immutable screen snapshot)

GameSessionStore.Current
  └── GameSession                 (session container)
        ├── SpatialManager        (spatial engine, nullable)
        ├── DensityMap[]          (level maps, lazily generated)
        └── SphereDigStates       (per-sphere voxel HP)

GameSessionController             (per-frame update, owned by DungeonGameScene)
  ├── GameSession                 (reads/writes session state)
  └── CharacterMovement           (static movement helper)

GenerationController              (owned by DungeonGenerationScene)
  └── GameStartRequest            (immutable output → GameStartPipeline.ExecuteAsync)

GameStartPipeline                 (created by Game1, injected with CharacterService)
  ├── LoadItems / LoadCharacter   (pre-game loading)
  ├── CelestialBodyDefinitions    (shared body positions/names)
  └── GameSession                 (output → GameSessionStore.Current)
```

## Rules & Constraints

- R1: `GameSessionStore.Current` is a global static — only one active session at a time.
- R2: `GameFlowController` only handles main-flow screens; crafting sub-screens are navigated directly by `Game1`.
- R3: `SessionConfig` is immutable once created; generation parameters cannot change during a session.
- R4: `GameSession.LevelMaps` are generated lazily — accessing an un-generated index triggers generation.
- R5: `CharacterMovement.Step` is side-effect free except for calling `world.MoveWithSlide`.

## Known Gaps

| Gap | Detail |
|---|---|
| `GameFlowController` missing crafting transitions | `CraftingHub`, `PartLibrary` etc. in enum but no `GoTo*` methods |
| `GameSessionStore` is a global static | Not injectable; difficult to test or have multiple sessions |
| `GenerationController` duplicates `SessionConfig` fields | Two sources of truth for generation parameters |

## Cross-References

- [GameFlow/DungeonGeneration](../../GameFlow/DungeonGeneration/DungeonGeneration.md) — UI layer over `GenerationController` + `SessionConfig`
- [GameFlow/DungeonGame](../../GameFlow/DungeonGame/DungeonGame.md) — scene that owns `GameSessionController`
- [CoreGameEngine/Spatial](../Spatial/Spatial.md) — `SpatialManager`, `SegmentWorld`, `DensityMap`
- [CoreGameEngine/Monsters](../Monsters/Monsters.md) — monster budget parameters in `SessionConfig`
- [DAL](../../DAL/DAL.md) — `DungeonGenerationPreset` serialised via `DesktopStorageClient`
