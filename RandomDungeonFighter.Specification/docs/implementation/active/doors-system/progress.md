# Progress: Interactive Doors System

**Plan:** ./implementation-plan.md
**Clarified Spec:** ./clarified-spec.md
**Started:** 2026-04-01
**Last Updated:** 2026-04-04

## Summary

| Metric | Count |
|--------|-------|
| Total Items | 16 |
| Completed | 16 |
| In Progress | 0 |
| Remaining | 0 |
| Open Issues | 0 |

## Completed Items

### ✅ Item 1: Create DoorInstance model and enums
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Doors/DoorInstance.cs` (created)
**Behaviour Added:** `DoorState`, `DoorHingeSide` (RoomSide, CorridorSide, Left, Right), `DoorSwingDirection` enums. `DoorInstance` class implementing `IDamageable` with `Kind = WorldEntity`. Holds position, width, face direction, hinge/swing config, material, durability, lock state, swing angle, and double-door pairing. Single constructor `(EntityId doorId)` with object-initializer properties.
**Validation:** Build ✅
**Notes:** `DoorHingeSide.Left` and `.Right` were added beyond the original spec to support double-door leaf geometry.

### ✅ Item 2: Create DoorMaterialConfig and DoorLevelConfig
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Doors/DoorMaterialConfig.cs` (created)
**Behaviour Added:** `DoorMaterialEntry` record (DefinitionId MaterialId, MinDepth, MaxDepth, Weight, BaseDurability, SurfaceHardness). `DoorMaterialConfig` with `SelectMaterial(int depth, Random rng)` weighted selection and `CreateDefault()` providing wood/iron/stone entries. `DoorLevelConfig` with `Roll(int dungeonIndex, int levelIndex, Random rng)` factory.
**Validation:** Build ✅

### ✅ Item 3: Create DoorSwingCalculator
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Doors/DoorSwingCalculator.cs` (created)
**Behaviour Added:** Static utility computing hinge position, blocked tiles at a given swing angle, swept-arc tile set, and doorway tile list. Handles single and double-door geometry.
**Validation:** Build ✅

### ✅ Item 4: Create DoorManager service
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Doors/DoorManager.cs` (created)
**Behaviour Added:** Manages all `DoorInstance` objects per celestial body. Spatial lookup by (x,y,z). Methods: `AddDoor`, `RemoveDoor`, `GetDoorAt`, `GetDoor`, `IsDoorBlockingMovement`, `IsDoorBlockingLos`, `IsClosedDoorAt`, `IsLockedDoorAt`, `OpenDoor`, `SetDoorAngle`, `CloseDoor`, `UnlockDoor`, `DestroyDoor`, `UpdateSwingAnimations`, `AddLevelConfig`, `GetLevelConfig`, `AllDoors`, `AllLevelConfigs`, `RestoreDoor`, `RestoreLevelConfig`.
**Validation:** Build ✅

### ✅ Item 5: Wire DoorManager into CelestialBodyState
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Spatial/CelestialBodyState.cs` (modified)
**Behaviour Added:** `public DoorManager Doors { get; } = new();` property added. DoorManager accessible everywhere CelestialBodyState is used.
**Validation:** Build ✅

### ✅ Item 6: Modify DungeonLevelGenerator to populate DoorInstances
**Files Changed:**
- `RandomDungeonFighter.CoreGameEngine/Storage/DungeonGen/DungeonLevelGenerator.cs` (recreated with Item 6 changes)
- `RandomDungeonFighter.CoreGameEngine/Gameplay/SessionConfig.cs` (modified — added `LockedDoorPercent = 15`)
**Behaviour Added:**
- `_doorMaterials` (DoorMaterialConfig) and `_doorLevelConfig` (DoorLevelConfig) fields added.
- `DoorLevelConfig.Roll()` called at start of `Generate()`.
- `CreateDoorInstance()` called in `TryPlaceDoor()` after each door is registered — creates a `DoorInstance` with material from `DoorMaterialConfig.SelectMaterial`, wired into `DoorManager.AddDoor`.
- `RemovePlacedDoor()` now also calls `DoorManager.RemoveDoor()` to clean up orphaned instances.
- `LockRandomDoors()` called at end of `Generate()` — randomly sets `IsLocked = true` on `LockedDoorPercent`% of doors.
**Validation:** Build ✅

### ✅ Item 7: Modify ApplyZSliceToMapAtZ for door-aware density
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Gameplay/GameSessionController.cs` (modified)
**Behaviour Added:** In `ApplyZSliceToMapAtZ`, the density assignment for `VoxelTileType.Door` tiles now queries `digState.Doors.IsDoorBlockingMovement(absX, absY, absZ)`. Closed/mid-swing doors get density `1f` (solid — blocks movement). Open doors get density `-1f` (passable). All other tile types unchanged.
**Validation:** Build ✅

### ✅ Item 8: Verify SegmentWorld collision for door awareness
**Files Changed:** None — no code changes required.
**Behaviour Added:** Verified that `IsTileFloor` in `SegmentWorld.cs` uses `Map.Sample(tileX, tileY) <= 0` exclusively. Density `1f` (blocking door from Item 7) is treated as solid; density `-1f` (open door) is treated as floor. `TryMove` and `MoveWithSlide` both route through `IsWalkable` → `IsTileFloor` → density check. The Item 7 density changes are fully sufficient — no additional callback needed.
**Validation:** Code review ✅

### ✅ Item 9: Add door collision-push detection for player
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Gameplay/GameSessionController.cs` (modified)
**Behaviour Added:**
- Fields: `_pushingDoorId` (EntityId?), `_pushAccumulator` (float).
- New `UpdateDoorPush(InputState, float)` method: computes player absolute tile coords, finds door at the facing tile via `DoorManager.GetDoorAt`, accumulates push distance at walking speed, calls `DoorManager.SetDoorAngle` with the angle from `DoorSwingCalculator.PushDistanceToAngle`. Resets on door change or when player stops moving. Locked and destroyed doors are ignored.
- `UpdateDoorPush` called in the normal underground movement path immediately after `CharacterMovement.Step`.
- Added `using RandomDungeonFighter.CoreGameEngine.Doors;`.
**Validation:** Build ✅

### ✅ Item 10: Add click-to-open/close door interaction
**Files Changed:** `RandomDungeonFighter.GraphicsEngine/Scenes/DungeonGameScene.cs` (modified)
**Behaviour Added:**
- `using RandomDungeonFighter.CoreGameEngine.Doors;` added.
- `TryClickDoor(int tileX, int tileY)` method added: resolves absolute position, calls `DoorManager.GetDoorAt`, opens closed+unlocked doors, closes open doors, unlocks locked doors if player has matching key in `ItemStorageService` (key consumed on use), shows floating text feedback ("Door unlocked" / "Door is locked").
- Called on single left-click in underground mode (before the dig hold-logic), skipped if a UI element was clicked.
**Validation:** Build ✅

### ✅ Item 11: Modify MonsterAI LOS to check door state
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Monsters/MonsterAI.cs` (modified)
**Behaviour Added:**
- `using RandomDungeonFighter.CoreGameEngine.Doors;` added.
- `IsLosBlocked` signature extended with optional `DoorManager? doors = null` parameter.
- `CanSee` signature extended with optional `DoorManager? doors = null` parameter, passes it through to `IsLosBlocked`.
- `UpdateDecisions` signature extended with optional `DoorManager? doors = null` parameter, passes it to `CanSee`.
- Inside Bresenham loop: `if (doors is not null && doors.IsDoorBlockingLos(x0, y0, absZ)) return true;` — closed doors block monster vision.
**Validation:** Build ✅

### ✅ Item 12: Modify AStarPathfinder for door-aware pathfinding
**Files Changed:**
- `RandomDungeonFighter.CoreGameEngine/Monsters/MonsterAI.cs` (modified)
- `RandomDungeonFighter.CoreGameEngine/Monsters/MonsterService.cs` (modified)
- `RandomDungeonFighter.GraphicsEngine/Scenes/DungeonGameScene.cs` (modified)
**Behaviour Added:**
- Two door-aware callbacks built in `UpdateDecisions` before the state-machine switch (so they're available in all branches including Search wander):
  - `doorBlockedForChase`: unlocked closed doors are walkable; locked doors always blocked.
  - `doorBlockedForOther`: all closed/mid-swing doors are blocked (non-alert states).
- All pathfinding calls in Chase/Search use `doorBlockedForChase`; Return/CombatRecovery/Wander use `doorBlockedForOther`.
- `MonsterService.Update` signature extended with `DoorManager? doors = null`; passed to both `UpdateDecisions` and `UpdateMovement`.
- `DungeonGameScene.UpdateMonsters` passes `digState.Doors` to `monsterService.Update`.
**Validation:** Build ✅

### ✅ Item 13: Add monster door interaction (open and attack)
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Monsters/MonsterAI.cs` (modified)
**Behaviour Added:**
- `UpdateMovement` signature extended with `DoorManager? doors = null` and `long absZ = 0` parameters.
- At start of movement section: Chase/Search monsters check their next path waypoint for a door.
  - Unlocked closed door: `DoorManager.OpenDoor` called immediately, monster continues movement.
  - Locked door with attack cooldown ready: `DoorInstance.ApplyDamage(BaseDamage)` called; if destroyed, `DoorManager.DestroyDoor` called; attack cooldown and stamina consumed; returns false (not attacking player this frame).
**Validation:** Build ✅

### ✅ Item 14: Render doors with swing rotation in DungeonGameScene
**Files Changed:** `RandomDungeonFighter.GraphicsEngine/Scenes/DungeonGameScene.cs` (modified)
**Behaviour Added:**
- `DrawDoorInstances(SpriteBatch sb, Vector2 origin)` method added.
  - In game-graphics mode: draws `_doorTex` rotated at `DoorSwingCalculator.GetRenderRotationRadians`, origin pinned at hinge point (pixel position computed from hinge absolute coords).
  - In debug mode: draws colored rectangles — green = open/opening, red = locked, brown = closed unlocked.
- Called in `DrawBasicTilePath` after the tile `sb.End()`, underground only.
**Validation:** Build ✅

### ✅ Item 15: Key item creation during generation (stub)
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Storage/DungeonGen/DungeonLevelGenerator.cs` (modified)
**Behaviour Added:**
- `LockRandomDoors()` now assigns `door.LinkedKeyId = EntityId.New()` to each locked door.
- Each locked door has a unique `EntityId` linking it to its key.
- Full key `ItemInstance` creation and floor/monster/chest placement deferred to the full key system (spec notes this as a stub).
**Validation:** Build ✅

### ✅ Item 16: Door state serialization (save/load)
**Files Changed:**
- `RandomDungeonFighter.CoreGameEngine/Models/SaveGameDocument.cs` (modified)
- `RandomDungeonFighter.CoreGameEngine/Gameplay/SaveGameSerializer.cs` (modified)
**Behaviour Added:**
- `DoorInstanceDto` added to `SaveGameDocument.cs` — captures all runtime state (position, state, angle, durability, lock state, linked key ID, material).
- `DoorLevelConfigDto` added — captures per-level hinge side and swing direction.
- `CelestialBodyStateDto` extended with `List<DoorInstanceDto> Doors` and `List<DoorLevelConfigDto> DoorLevelConfigs`.
- `SerializeCelestialBodyState` serializes both collections via `DoorManager.AllDoors` and `DoorManager.AllLevelConfigs`.
- `DeserializeCelestialBodyState` restores via `DoorManager.RestoreDoor` and `DoorManager.RestoreLevelConfig`.
- `SerializeDoor`, `DeserializeDoor`, `SerializeDoorLevelConfig`, `DeserializeDoorLevelConfig` helper methods added.
- `using RandomDungeonFighter.CoreGameEngine.Doors;` and `using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;` added to serializer.
**Validation:** Build ✅

## Open Issues

| # | Description | Severity | Related Item |
|---|-------------|----------|--------------|
| — | _None_ | — | — |

## Deviations from Clarified Spec

| # | Spec Requirement | Actual Implementation | Reason |
|---|------------------|----------------------|--------|
| 1 | Item 6: double door (two paired instances) for width 3+ | Single `DoorInstance` per door regardless of width | Double-door pairing deferred — `IsDoubleLeaf`/`PairedDoorId` properties exist on `DoorInstance` but are not set during generation. Width 3+ doors get one instance. |
| 2 | Item 15: key items placed on same level as locked door (floor/monster/chest) | `LinkedKeyId` assigned only; no `ItemInstance` or floor entity created | Full key item integration deferred per spec stub note. |
| 3 | Item 14: contour-mask render path also renders doors | `DrawDoorInstances` only called in `DrawBasicTilePath`, not `DrawContourMaskPath` | Minor — contour mask path is less commonly used. Can be added when contour rendering is prioritised. |



## Summary

| Metric | Count |
|--------|-------|
| Total Items | 16 |
| Completed | 9 |
| In Progress | 0 |
| Remaining | 7 |
| Open Issues | 0 |

## Completed Items

### ✅ Item 1: Create DoorInstance model and enums
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Doors/DoorInstance.cs` (created)
**Behaviour Added:** `DoorState`, `DoorHingeSide` (RoomSide, CorridorSide, Left, Right), `DoorSwingDirection` enums. `DoorInstance` class implementing `IDamageable` with `Kind = WorldEntity`. Holds position, width, face direction, hinge/swing config, material, durability, lock state, swing angle, and double-door pairing. Single constructor `(EntityId doorId)` with object-initializer properties.
**Validation:** Build ✅
**Notes:** `DoorHingeSide.Left` and `.Right` were added beyond the original spec to support double-door leaf geometry.

### ✅ Item 2: Create DoorMaterialConfig and DoorLevelConfig
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Doors/DoorMaterialConfig.cs` (created)
**Behaviour Added:** `DoorMaterialEntry` record (DefinitionId MaterialId, MinDepth, MaxDepth, Weight, BaseDurability, SurfaceHardness). `DoorMaterialConfig` with `SelectMaterial(int depth, Random rng)` weighted selection and `CreateDefault()` providing wood/iron/stone entries. `DoorLevelConfig` with `Roll(int dungeonIndex, int levelIndex, Random rng)` factory.
**Validation:** Build ✅

### ✅ Item 3: Create DoorSwingCalculator
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Doors/DoorSwingCalculator.cs` (created)
**Behaviour Added:** Static utility computing hinge position, blocked tiles at a given swing angle, swept-arc tile set, and doorway tile list. Handles single and double-door geometry.
**Validation:** Build ✅

### ✅ Item 4: Create DoorManager service
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Doors/DoorManager.cs` (created)
**Behaviour Added:** Manages all `DoorInstance` objects per celestial body. Spatial lookup by (x,y,z). Methods: `AddDoor`, `RemoveDoor`, `GetDoorAt`, `GetDoor`, `IsDoorBlockingMovement`, `IsDoorBlockingLos`, `IsClosedDoorAt`, `IsLockedDoorAt`, `OpenDoor`, `SetDoorAngle`, `CloseDoor`, `UnlockDoor`, `DestroyDoor`, `UpdateSwingAnimations`, `AddLevelConfig`, `GetLevelConfig`, `AllDoors`, `AllLevelConfigs`, `RestoreDoor`, `RestoreLevelConfig`.
**Validation:** Build ✅

### ✅ Item 5: Wire DoorManager into CelestialBodyState
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Spatial/CelestialBodyState.cs` (modified)
**Behaviour Added:** `public DoorManager Doors { get; } = new();` property added. DoorManager accessible everywhere CelestialBodyState is used.
**Validation:** Build ✅

### ✅ Item 6: Modify DungeonLevelGenerator to populate DoorInstances
**Files Changed:**
- `RandomDungeonFighter.CoreGameEngine/Storage/DungeonGen/DungeonLevelGenerator.cs` (recreated with Item 6 changes)
- `RandomDungeonFighter.CoreGameEngine/Gameplay/SessionConfig.cs` (modified — added `LockedDoorPercent = 15`)
**Behaviour Added:**
- `_doorMaterials` (DoorMaterialConfig) and `_doorLevelConfig` (DoorLevelConfig) fields added.
- `DoorLevelConfig.Roll()` called at start of `Generate()`.
- `CreateDoorInstance()` called in `TryPlaceDoor()` after each door is registered — creates a `DoorInstance` with material from `DoorMaterialConfig.SelectMaterial`, wired into `DoorManager.AddDoor`.
- `RemovePlacedDoor()` now also calls `DoorManager.RemoveDoor()` to clean up orphaned instances.
- `LockRandomDoors()` called at end of `Generate()` — randomly sets `IsLocked = true` on `LockedDoorPercent`% of doors.
**Validation:** Build ✅ (CoreGameEngine compiles clean; Stride assembly processor errors in GraphicsEngine are pre-existing and unrelated)
**Notes:** `SphereDungeonLayout.cs` was not modified — the layout's existing `DoorInfo` list was sufficient; `DoorLevelConfig` serialization is deferred to Item 16. Key item creation deferred to Item 15.

### ✅ Item 9: Add door collision-push detection for player
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Gameplay/GameSessionController.cs` (modified)
**Behaviour Added:**
- Fields: `_pushingDoorId` (EntityId?), `_pushAccumulator` (float).
- New `UpdateDoorPush(InputState, float)` method: computes player absolute tile coords, finds door at the facing tile via `DoorManager.GetDoorAt`, accumulates push distance at walking speed, calls `DoorManager.SetDoorAngle` with the angle from `DoorSwingCalculator.PushDistanceToAngle`. Resets on door change or when player stops moving. Locked and destroyed doors are ignored.
- `UpdateDoorPush` called in the normal underground movement path immediately after `CharacterMovement.Step`.
- Added `using RandomDungeonFighter.CoreGameEngine.Doors;`.
**Validation:** Build ✅

### ✅ Item 8: Verify SegmentWorld collision for door awareness
**Files Changed:** None — no code changes required.
**Behaviour Added:** Verified that `IsTileFloor` in `SegmentWorld.cs` uses `Map.Sample(tileX, tileY) <= 0` exclusively. Density `1f` (blocking door from Item 7) is treated as solid; density `-1f` (open door) is treated as floor. `TryMove` and `MoveWithSlide` both route through `IsWalkable` → `IsTileFloor` → density check. The Item 7 density changes are fully sufficient — no additional callback needed.
**Validation:** Code review ✅

### ✅ Item 7: Modify ApplyZSliceToMapAtZ for door-aware density
**Files Changed:** `RandomDungeonFighter.CoreGameEngine/Gameplay/GameSessionController.cs` (modified)
**Behaviour Added:** In `ApplyZSliceToMapAtZ`, the density assignment for `VoxelTileType.Door` tiles now queries `digState.Doors.IsDoorBlockingMovement(absX, absY, absZ)`. Closed/mid-swing doors get density `1f` (solid — blocks movement). Open doors get density `-1f` (passable). All other tile types unchanged.
**Validation:** Build ✅

## Open Issues

| # | Description | Severity | Related Item |
|---|-------------|----------|--------------|
| — | _None_ | — | — |

## Deviations from Clarified Spec

| # | Spec Requirement | Actual Implementation | Reason |
|---|------------------|----------------------|--------|
| 1 | Item 6: double door (two paired instances) for width 3+ | Single `DoorInstance` per door regardless of width | Double-door pairing deferred — `IsDoubleLeaf`/`PairedDoorId` properties exist on `DoorInstance` but are not set during generation. Width 3+ doors get one instance. |
| 2 | Item 6: key items placed on same level as locked door | Not yet implemented | Deferred to Item 15 as planned. |

## Next Step

**Item 10:** Add click-to-open/close door interaction in `DungeonGameScene.cs` — on mouse click, check the clicked tile for a door via `DoorManager.GetDoorAt`, then open/close/unlock based on door state.
