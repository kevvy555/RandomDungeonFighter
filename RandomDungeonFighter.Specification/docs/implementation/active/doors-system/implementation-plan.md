# Implementation Plan: Interactive Doors System

**Clarified Spec:** ./clarified-spec.md
**Created:** 2026-04-01
**Status:** Pending Approval
**Total Items:** 16

## Plan Items

### 1. Create DoorInstance model and enums
**Action:** Create
**Files:** `CoreGameEngine/Doors/DoorInstance.cs`
**Behaviour:** Defines `DoorInstance` class implementing `IDamageable`, plus `DoorState`, `DoorHingeSide`, `DoorSwingDirection` enums. DoorInstance holds all per-door state: position, width, face direction, hinge/swing config, material, durability, lock state, swing angle, and double-door pairing. Implements `IDamageable` with `Kind = WorldEntity`.
**Depends on:** None

### 2. Create DoorMaterialConfig and DoorLevelConfig
**Action:** Create
**Files:** `CoreGameEngine/Doors/DoorMaterialConfig.cs`
**Behaviour:** Defines `DoorMaterialConfig` (depth-weighted material selection), `DoorMaterialEntry` (materialId, minDepth, maxDepth, weight), and `DoorLevelConfig` (per-level hinge side and swing direction). Provides `SelectMaterial(int depth, Random rng)` method for weighted random material selection.
**Depends on:** None

### 3. Create DoorSwingCalculator
**Action:** Create
**Files:** `CoreGameEngine/Doors/DoorSwingCalculator.cs`
**Behaviour:** Static utility that computes: hinge position from door position/face/hingeSide, blocked tiles for a given swing angle, the swept-arc tile set, and angle-to-tile mapping for push-to-open. Handles both single and double-door geometry.
**Depends on:** Item 1

### 4. Create DoorManager service
**Action:** Create
**Files:** `CoreGameEngine/Doors/DoorManager.cs`
**Behaviour:** Manages all `DoorInstance` objects per celestial body. Dictionary by ID and spatial lookup by (x,y,z). Methods: `GetDoorAt`, `IsDoorBlockingMovement`, `IsDoorBlockingLos`, `OpenDoor`, `CloseDoor`, `UnlockDoor`, `UpdateSwingAnimations`, `DestroyDoor`, `AddDoor`, `GetBlockedTilesForDoor`. Handles state transitions, animation updates (angle interpolation per delta time), and destruction with material yield.
**Depends on:** Items 1, 2, 3

### 5. Wire DoorManager into CelestialBodyState
**Action:** Modify
**Files:** `CoreGameEngine/Spatial/CelestialBodyState.cs`
**Behaviour:** Add `DoorManager Doors { get; }` property (initialized in constructor). This makes DoorManager accessible everywhere CelestialBodyState is available (GameSessionController, MonsterAI, rendering).
**Depends on:** Item 4

### 6. Modify DungeonLevelGenerator to populate DoorInstances
**Action:** Modify
**Files:** `CoreGameEngine/Storage/DungeonGen/DungeonLevelGenerator.cs`, `CoreGameEngine/Storage/DungeonGen/Models/SphereDungeonLayout.cs`
**Behaviour:** At level generation start, roll `DoorLevelConfig` (hinge side, swing direction). In `TryPlaceDoor`: create `DoorInstance`(s) via `DoorManager.AddDoor` — single door for width 1-2, double door (two instances, paired) for width 3+. Select material from `DoorMaterialConfig` based on level depth. Add `DoorLevelConfig` to layout for serialization. After all doors placed, randomly lock a configurable percentage and create key items placed on same level.
**Depends on:** Items 4, 5

### 7. Modify ApplyZSliceToMapAtZ for door-aware density
**Action:** Modify
**Files:** `CoreGameEngine/Gameplay/GameSessionController.cs`
**Behaviour:** In `ApplyZSliceToMapAtZ`, after checking `IsDoor()`, query `DoorManager.IsDoorBlockingMovement(x, y, z)` to set density. Closed doors: positive density (solid). Open doors: negative density at doorway tiles, positive density where panel rests. Mid-swing: compute blocked tiles from `DoorSwingCalculator`.
**Depends on:** Items 4, 5

### 8. Modify SegmentWorld collision for door awareness
**Action:** Modify
**Files:** `CoreGameEngine/Spatial/SegmentWorld.cs`
**Behaviour:** Add optional `Func<int, int, bool>` door-blocking callback to `IsWalkable` or use existing density approach from Item 7. If density-based approach from ApplyZSlice is sufficient (closed doors already get positive density), this may be minimal. Verify that `TryMove`/`MoveWithSlide` correctly blocks on closed door density values.
**Depends on:** Item 7

### 9. Add door collision-push detection for player
**Action:** Modify
**Files:** `CoreGameEngine/Gameplay/GameSessionController.cs`
**Behaviour:** In the Update loop, detect when the player is pushing against a closed unlocked door. Track push displacement from the door position. Map displacement to swing angle via `DoorSwingCalculator`. Call `DoorManager.OpenDoor(doorId, angle)` with the computed angle. When player stops pushing, door holds at current angle.
**Depends on:** Items 4, 5, 7, 8

### 10. Add click-to-open/close door interaction
**Action:** Modify
**Files:** `GraphicsEngine/Scenes/DungeonGameScene.cs`
**Behaviour:** On mouse click, ray-cast to the clicked tile. If tile contains a door (via `DoorManager.GetDoorAt`): if closed+unlocked, trigger full swing open; if open, trigger close; if locked and player has matching key, unlock and give feedback; if locked without key, show 'door is locked' feedback. Calls into `DoorManager` methods.
**Depends on:** Items 4, 5

### 11. Modify MonsterAI LOS to check door state
**Action:** Modify
**Files:** `CoreGameEngine/Monsters/MonsterAI.cs`
**Behaviour:** In `IsLosBlocked` (Bresenham ray), add a check at each tile: if `DoorManager.IsDoorBlockingLos(x, y, z)` returns true, LOS is blocked. This makes closed doors block monster vision.
**Depends on:** Items 4, 5

### 12. Modify AStarPathfinder for door-aware pathfinding
**Action:** Modify
**Files:** `CoreGameEngine/Pathfinding/AStarPathfinder.cs`, `CoreGameEngine/Monsters/MonsterAI.cs`
**Behaviour:** Add a `Func<int, int, bool>` isDoorBlocked callback to `FindPath` (or use existing `isExtraBlocked`). In MonsterAI, when building the pathfinding call: if monster is in Chase/Search state, closed unlocked doors are walkable (callback returns false for them); locked doors and doors for non-alert monsters are blocked (callback returns true).
**Depends on:** Items 4, 5, 11

### 13. Add monster door interaction (open and attack)
**Action:** Modify
**Files:** `CoreGameEngine/Monsters/MonsterAI.cs`
**Behaviour:** In `UpdateMovement`, when a monster in Chase/Search reaches a door tile: if door is closed+unlocked, call `DoorManager.OpenDoor(doorId, fullSwing: true)`. If door is locked, switch to attacking the door using `BaseDamage` at normal `AttackCooldownRemaining` interval via `IDamageable.ApplyDamage`. When door is destroyed, resume pathfinding.
**Depends on:** Items 4, 5, 12

### 14. Render doors with swing rotation in DungeonGameScene
**Action:** Modify
**Files:** `GraphicsEngine/Scenes/DungeonGameScene.cs`
**Behaviour:** Replace existing flat door tile rendering with rotated sprite rendering. Use `SpriteBatch.Draw` with rotation parameter. Rotation origin is the hinge point (edge of sprite, not center). Scale texture for multi-tile doors. Render double doors as two separate rotated sprites. Debug mode: colored rectangles (brown=closed unlocked, red=locked, green=open).
**Depends on:** Items 1, 4, 5

### 15. Key item creation during generation (stub)
**Action:** Modify
**Files:** `CoreGameEngine/Storage/DungeonGen/DungeonLevelGenerator.cs`
**Behaviour:** For each locked door, create a key `ItemInstance` with a unique `EntityId` matching the door's `LinkedKeyId`. Place the key via one of three randomly chosen methods: (a) dropped on floor in a random room on same level, (b) added to a random monster's drop list on same level, (c) placed in a treasure chest (fallback to floor if chests don't exist yet). Keys use the existing `ItemInstance`/`PartInstance` system with a 'key' tag.
**Depends on:** Item 6

### 16. Door state serialization (save/load)
**Action:** Modify
**Files:** `CoreGameEngine/Doors/DoorManager.cs`, `CoreGameEngine/Spatial/CelestialBodyState.cs`
**Behaviour:** Add serialization accessors to `DoorManager` (read-only collections for all door instances, level configs). Add corresponding restore methods. Integrate with existing `CelestialBodyState` serialization flow so door state persists across save/load. Includes door state, angle, durability, lock state, and key linkage.
**Depends on:** Items 4, 5, 6
