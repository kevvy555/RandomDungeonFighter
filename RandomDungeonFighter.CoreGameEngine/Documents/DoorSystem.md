# Door System – Complete Technical Reference

> Auto-generated documentation of all door logic across the codebase.
> Last updated: Cycle 22 multi-bug-fix session.

---

## Table of Contents

1. [Architecture Overview](#1-architecture-overview)
2. [Key Types & Enums](#2-key-types--enums)
3. [Door Generation (DungeonLevelGenerator)](#3-door-generation-dungeongenerator)
4. [DoorInstance – Data Model](#4-doorinstance--data-model)
5. [DoorManager – Runtime State Management](#5-doormanager--runtime-state-management)
6. [DoorSwingCalculator – Geometry & Physics](#6-doorswingcalculator--geometry--physics)
7. [Player Interaction (DungeonGameScene)](#7-player-interaction-dungeongamescene)
8. [Lock & Key System](#8-lock--key-system)
9. [Double Door System](#9-double-door-system)
10. [Door Damage & Destruction](#10-door-damage--destruction)
11. [Monster AI & Door Interaction](#11-monster-ai--door-interaction)
12. [Rendering](#12-rendering)
13. [Legacy Door System (Unused)](#13-legacy-door-system-unused)
14. [File Index](#14-file-index)

---

## 1. Architecture Overview

The door system uses a **voxel-based DoorManager/DoorInstance** architecture that operates on the absolute tile grid of a celestial body. It is the **active system** used by `DungeonGameScene` via the `CreateOnCelestialBody` path.

### Data Flow

```
DungeonLevelGenerator.TryPlaceDoor()
  → Creates VoxelTileType.Door tiles in geometry
  → Creates DoorInstance objects
  → Registers in DoorManager (spatial index)
  → DoorSwingCalculator.AnalyseSwingSpace() determines swing config

DungeonGameScene (runtime)
  → Player walk-into: push-to-open (distance-based angle)
  → Right-click: click-to-open (smooth animation)
  → Left-click (attack): door takes damage via IDamageable
  → DoorManager.UpdateSwingAnimations() advances swing each frame
  → DoorSwingCalculator.GetBlockedTiles() for collision
  → DoorSwingCalculator.GetRenderRotationRadians() for drawing
```

### Two Door Systems (Historical)

| System | Location | Status |
|--------|----------|--------|
| **Voxel DoorManager** | `CoreGameEngine/Doors/*` | **Active** — used by DungeonGameScene |
| **TileLayer PlaceDoors** | `GameSession.PlaceDoors()` | **Legacy/Unused** — only in `GameSession.Create()` path, not used by celestial body dungeons |

The old `TileLayer`-based system (`TryOpenDoor`/`TryCloseDoor`) and `DrawDoorOverlays()` (defined but never called, 0 references) are effectively dead code.

---

## 2. Key Types & Enums

### DoorState
```
Closed → Opening → Open → Closing → Closed  (normal lifecycle)
                                   → Destroyed  (combat damage)
```

| Value | Description |
|-------|-------------|
| `Closed` | Fully closed, blocks movement and LOS |
| `Opening` | Swing animation in progress (toward target angle) |
| `Open` | Fully open, doorway is clear |
| `Closing` | Swing animation returning to 0° |
| `Destroyed` | Door removed, tiles become walkable corridor |

### DoorHingeSide

| Value | Usage |
|-------|-------|
| `RoomSide` | Single door, hinge on room side |
| `CorridorSide` | Single door, hinge on corridor side |
| `Left` | Left leaf of a double door |
| `Right` | Right leaf of a double door |

### DoorSwingDirection

| Value | Description |
|-------|-------------|
| `Left` | Swings counterclockwise (toward face-normal side) |
| `Right` | Swings clockwise (away from face-normal side) |

### DoorSwingMode (User Setting)

| Value | Description |
|-------|-------------|
| `BothWays` | All doors swing both ways (push from either side) |
| `OneWay` | Doors only swing from face side |
| `Random` | Per-level random choice between BothWays/OneWay |

---

## 3. Door Generation (DungeonLevelGenerator)

**File:** `CoreGameEngine/Storage/DungeonGen/DungeonLevelGenerator.cs`

### TryPlaceDoor (line ~706)

Called during dungeon generation to place a door at a room entrance.

1. Computes door tile bounds using **asymmetric half-widths**: `halfLo = width / 2`, `halfHi = (width - 1) / 2`
2. Sets `VoxelTileType.Door` on all tiles in the doorway
3. Creates a `DoorInstance` with position, width, face direction, material
4. Calls `DoorSwingCalculator.AnalyseSwingSpace()` to determine swing direction and max angle
5. Registers the door in `DoorManager`
6. For width ≥ 3: calls `CreateDoubleStore()` to create a paired double door

### RemovePlacedDoor (line ~754)

Removes a door when its target room placement fails. Uses the same `halfLo`/`halfHi` pattern to clear the correct tiles. Calls `DoorManager.RemoveDoor()`.

### CreateDoubleStore (line ~825)

Creates a symmetric double door from a single doorway:
- **Left leaf**: `HingeSide = Left`, `SwingDirection = Left`
- **Right leaf**: `HingeSide = Right`, `SwingDirection = Right`
- Both leaves reference each other via `PairedDoorId`
- Each leaf has `Width = totalWidth / 2`

### LockRandomDoors (line ~906)

Locks a percentage of doors (configurable `LockedDoorPercent`):
- Sets `door.IsLocked = true`
- Assigns `door.LinkedKeyId = EntityId.New()` (a unique key ID)
- Keys are spawned separately by `DungeonGameScene.SpawnKeysForLevel()`

---

## 4. DoorInstance – Data Model

**File:** `CoreGameEngine/Doors/DoorInstance.cs`

Implements `IDamageable` for combat integration.

### Key Properties

| Property | Type | Description |
|----------|------|-------------|
| `DoorId` | `EntityId` | Unique identifier |
| `AbsX`, `AbsY`, `AbsZ` | `long` | Absolute tile position (center) |
| `Width` | `int` | Width in tiles |
| `FaceDirection` | `CardinalDirection` | Which way the door faces (perpendicular to wall) |
| `SwingDirection` | `DoorSwingDirection` | Left or Right swing |
| `IsTwoWaySwing` | `bool` | Can be pushed from either side |
| `MaxSwingDegrees` | `float` | Max arc (90° or 180°) |
| `SwingSpeedDegreesPerSecond` | `float` | Animation speed (default 120°/s) |
| `CurrentAngleDegrees` | `float` | Current swing angle (0 = closed) |
| `TargetAngleDegrees` | `float` | Target for animation |
| `IsClickOpening` | `bool` | True during right-click smooth open |
| `IsLocked` | `bool` | Requires key to unlock |
| `LinkedKeyId` | `EntityId?` | The specific key that unlocks this door |
| `IsDoubleLeaf` | `bool` | Part of a double door |
| `PairedDoorId` | `EntityId?` | Other leaf's ID |
| `Durability` / `MaxDurability` | `double` | Health for combat damage |
| `MaterialSurfaceHardness` | `double` | Causes weapon wear on impact |

### Computed Properties

- `IsBlocking`: `Closed || Opening || Closing`
- `IsAlive`: `State != Destroyed`
- `IsTargetable`: `IsAlive` (via `IDamageable`)

---

## 5. DoorManager – Runtime State Management

**File:** `CoreGameEngine/Doors/DoorManager.cs`

Owned by `CelestialBodyState`. Manages all doors for one celestial body.

### Storage

- `_doors`: `Dictionary<EntityId, DoorInstance>` — all doors by ID
- `_doorsByPosition`: `Dictionary<(long,long,long), EntityId>` — spatial index (doorway tiles → door ID)
- `_levelConfigs`: Per-level door configuration

### Key Methods

| Method | Purpose |
|--------|---------|
| `AddDoor(door)` | Register a door + its doorway tiles |
| `RemoveDoor(doorId)` | Unregister a door (generation cleanup) |
| `GetDoorAt(x,y,z)` | Get door at exact tile position |
| `GetDoorNearPoint(absX,absY,absZ)` | Get nearest door panel within 0.6 tiles (for click interaction) |
| `OpenDoor(doorId)` | Start open animation; syncs paired leaf swing direction |
| `SetDoorAngle(doorId, angle)` | Direct angle set (push-to-open); mirrors on paired leaf |
| `CloseDoor(doorId)` | Start close animation; mirrors on paired leaf |
| `UnlockDoor(doorId, keyId)` | Unlock door + paired leaf |
| `DestroyDoor(doorId, bodyState?)` | Destroy door, convert tiles to corridor |
| `UpdateSwingAnimations(dt)` | Frame update — advances all door angles |
| `IsDoorBlockingMovement(x,y,z)` | Collision check for movement |
| `IsDoorBlockingLos(x,y,z)` | LOS check (blocks when angle < 30°) |
| `BuildPanelBlockedSet(absZ)` | Pre-frame batch: all swung panel tiles at a Z level |

### IsDirty Flag

Set whenever any door's panel geometry changes. Consumers (density map rebuild) check this flag and call `ClearDirty()` after processing.

---

## 6. DoorSwingCalculator – Geometry & Physics

**File:** `CoreGameEngine/Doors/DoorSwingCalculator.cs`

Static utility class for all door swing geometry calculations.

### Coordinate System

- North = (0, −1), South = (0, +1), East = (+1, 0), West = (−1, 0)
- N/S doors span along X axis, E/W doors span along Y axis

### Hinge Position

`GetHingePosition(door)`: Computes hinge tile from door center, width, and swing direction.
- Left swing: hinge at negative perpendicular end
- Right swing: hinge at positive perpendicular end

### Blocked Tiles

`GetBlockedTiles(door)` / `AddBlockedTiles(door, set)`:
- **Closed** (angle < 0.5°): returns doorway tiles
- **Open/Swinging**: traces door panel from hinge using rotation, returns tiles under the panel

### Swept Tiles

`GetSweptTiles(door, fromAngle, toAngle)`: Samples the arc at 5° increments, returns all tiles the door passes through during animation.

### Swing Space Analysis (Generation-Time)

`AnalyseSwingSpace(absX, absY, absZ, width, faceDirection, state)`:

1. Probes tiles in both directions (face-normal and back) across the door width
2. Takes minimum depth across all columns (entire arc must be clear)
3. Picks the direction with more open space
4. Sets `MaxSwingDegrees`:
   - **90°** if only 1 tile of depth
   - **180°** if 2+ tiles AND swept arc from 95°–180° is clear of walls

### Push-to-Open Helpers

- `IsPlayerOnFaceSide(door, playerX, playerY)`: Dot-product test using sub-tile positions
- `CanPushFrom(door, playerX, playerY, out swingDir)`:
  - Two-way: door swings away from player (face side → Left, back side → Right)
  - One-way: only opens from face side
  - Already-open: continues current direction
- `PushDistanceToAngle(pushDist, maxDeg)`: Linear 90°/tile, clamped

### Rendering

`GetRenderRotationRadians(door)`: Returns total rotation for sprite rendering (base angle + swing offset).

---

## 7. Player Interaction (DungeonGameScene)

**File:** `GraphicsEngine/Scenes/DungeonGameScene.cs`

### Push-to-Open (Walk Into Door)

During player movement update:
1. Detect door tile at player's position
2. Call `DoorSwingCalculator.CanPushFrom()` to check side and get effective swing direction
3. Compute push distance from player to door surface
4. Map to angle via `PushDistanceToAngle()`
5. Call `DoorManager.SetDoorAngle()` (direct angle, no animation)
6. When player walks away, angle returns to 0 (door closes)

### Right-Click to Open (TryClickDoor, line ~4375)

1. `DoorManager.GetDoorNearPoint()` finds nearest door panel
2. If door is locked → show "Locked, find a key..." floating text
3. If door is closed → compute swing direction via `CanPushFrom()`, set `SwingDirection`, call `OpenDoor()` (full swing animation)
4. If door is mid-swing (Opening) → call `OpenDoor()` to complete to full swing
5. If door is fully open → call `CloseDoor()`
6. Play door creak sound effect

### Left-Click (Attack Door)

Only processes attack when the left mouse button is pressed AND the cursor is over a door. Applies weapon damage via the combat resolution pipeline (`IDamageable.ApplyDamage`).

---

## 8. Lock & Key System

### Locking (Generation-Time)

`DungeonLevelGenerator.LockRandomDoors()`:
- Selects a percentage of doors based on `LockedDoorPercent` setting
- Sets `IsLocked = true` and assigns a unique `LinkedKeyId`

### Key Spawning (Runtime)

`DungeonGameScene.SpawnKeysForLevel()`:
- Finds all locked doors on the current level
- Creates key `ItemInstance` objects with randomized scale (0.12–0.19) for realistic weight (0.1–0.28 kg)
- Distributes ~50% to monsters (as `CarriedKeyId`) and ~50% to floor positions
- Floor keys use `usedDropPositions` HashSet to prevent overlapping pickups

### Unlocking

1. Player right-clicks a locked door → "Locked, find a key..." text
2. Player picks up key item (floor or corpse loot)
3. Player right-clicks locked door while holding matching key
4. `DoorManager.UnlockDoor(doorId, keyId)` → clears `IsLocked` on door + paired leaf
5. Key is consumed from inventory

---

## 9. Double Door System

Doors with width ≥ 3 tiles are split into two paired leaves.

### Generation

`CreateDoubleStore()` in `DungeonLevelGenerator`:
- Left leaf: `HingeSide = Left`, `SwingDirection = Left`
- Right leaf: `HingeSide = Right`, `SwingDirection = Right`
- Cross-linked via `PairedDoorId`

### Runtime Synchronization

All `DoorManager` state transitions sync to the paired leaf:

| Method | Synced Properties |
|--------|-------------------|
| `OpenDoor` | `SwingDirection`, `TargetAngleDegrees`, `State`, `IsClickOpening` |
| `SetDoorAngle` | `CurrentAngleDegrees`, `TargetAngleDegrees`, `State` |
| `CloseDoor` | `TargetAngleDegrees`, `State`, `IsClickOpening` |
| `UnlockDoor` | `IsLocked`, `LinkedKeyId` |

**Key Fix (Cycle 22, Step 4):** `OpenDoor` now copies `SwingDirection` from the initiating leaf to the paired leaf, ensuring both leaves swing the same direction instead of one left/one right.

---

## 10. Door Damage & Destruction

Doors implement `IDamageable` with:
- `CurrentHealth` → `Durability`
- `SurfaceHardness` → `MaterialSurfaceHardness` (causes weapon wear)
- `ApplyDamage(amount)` → reduces durability, transitions to `Destroyed` at 0

### Destruction Flow

`DoorManager.DestroyDoor(doorId, bodyState)`:
1. Sets `State = Destroyed`, angle to 0, durability to 0
2. Converts doorway tiles from `Door` to `Corridor` in voxel grid (spec 5.2)
3. Unregisters from spatial index

---

## 11. Monster AI & Door Interaction

**File:** `CoreGameEngine/Monsters/MonsterAI.cs`

### Door-Aware Pathfinding

- `IsLosBlocked()`: Checks if a closed/nearly-closed door blocks line of sight between two points
- Chase pathfinding uses `doorBlockedForChase` lambda: monsters in Chase state treat closed doors as passable (they can open them)
- Other states use `doorBlockedForOther`: closed doors block pathing

### Monster Door Opening

When a monster in Chase state reaches a closed door tile:
- The door is opened via `DoorManager.OpenDoor()` with the monster's approach direction determining swing
- Doors block other AI states (Wander, Search, Return) — monsters won't path through closed doors unless chasing

---

## 12. Rendering

**File:** `GraphicsEngine/Scenes/DungeonGameScene.cs`

Doors are rendered as textured panels:
- Rotation: `DoorSwingCalculator.GetRenderRotationRadians(door)`
- Origin: hinge position with face-normal offset for correct pivot
- Panel segment: line from hinge to tip (width tiles long)
- Hover highlight: door under cursor gets colored tint
- Destroyed doors: not rendered (filtered by `IsAlive`)

### Door Textures

Door textures are loaded per-material (e.g., wood door, iron door) and rendered as rotated sprites at the hinge position.

---

## 13. Legacy Door System (Unused)

### GameSession.PlaceDoors() (line ~723)

- Only called from `GameSession.Create()`, NOT from `CreateOnCelestialBody()`
- Uses `TileLayer` system with `TileType.Door`
- `TryOpenDoor`/`TryCloseDoor` on `TileLayer`
- `DrawDoorOverlays()`: defined but **never called** (0 references)
- `VoxelTileType.Door` renders as corridor floor (no visible door panel in voxel system without DoorInstance)

This system is effectively dead code for the celestial body dungeon path.

---

## 14. File Index

| File | Contents |
|------|----------|
| `CoreGameEngine/Doors/DoorInstance.cs` | DoorInstance class + all door enums (DoorState, DoorHingeSide, DoorSwingDirection, DoorSwingMode) |
| `CoreGameEngine/Doors/DoorManager.cs` | Runtime door management: spatial index, state transitions, animation, destruction |
| `CoreGameEngine/Doors/DoorSwingCalculator.cs` | Static geometry: hinge position, blocked tiles, swept tiles, swing analysis, push-to-open |
| `CoreGameEngine/Storage/DungeonGen/DungeonLevelGenerator.cs` | Door generation: TryPlaceDoor, RemovePlacedDoor, CreateDoubleStore, LockRandomDoors |
| `GraphicsEngine/Scenes/DungeonGameScene.cs` | Player interaction: TryClickDoor, push-to-open, key spawning, door rendering |
| `CoreGameEngine/Monsters/MonsterAI.cs` | Monster door pathfinding and LOS blocking |
| `CoreGameEngine/Gameplay/GameSession.cs` | Legacy PlaceDoors (unused for celestial body path) |
| `CoreGameEngine/WorldObjects/TileLayer.cs` | Legacy TileLayer door system (unused) |
