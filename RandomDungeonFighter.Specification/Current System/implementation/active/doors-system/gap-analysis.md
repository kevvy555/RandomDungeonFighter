# Gap Analysis: Doors System

**Clarified Spec:** ./clarified-spec.md
**Run Date:** 2025-01-29
**Updated:** 2025-07-22
**Type:** Final (full re-analysis against clarified-spec.md)
**Result:** ~99% Complete

---

## Fully Implemented

| # | Requirement | Plan Item(s) | Verified |
|---|-------------|-------------|----------|
| 1 | **1.1** DungeonLevelGenerator makes two random rolls for HingeSide + SwingDirection stored in DoorLevelConfig | Item 6 | ✅ |
| 2 | **1.2** Width 1-2 tiles → one DoorInstance per doorway | Item 6 | ✅ |
| 3 | **1.3** DoorInstance receives position, width, face direction, hinge side, swing direction, material, initial state Closed+Unlocked | Item 6 | ✅ |
| 4 | **1.4 (stub)** LinkedKeyId assigned to each locked door as unique EntityId | Item 15 | ✅ |
| 5 | **2.1** Full state machine: Closed ↔ Opening ↔ Open ↔ Closing; Destroyed from any state | Items 1, 4 | ✅ |
| 6 | **2.2** Closed door blocks player movement, monster movement, and LOS | Items 7, 8, 11 | ✅ |
| 7 | **2.3** Open door does not block movement through the doorway | Items 7, 8 | ✅ |
| 8 | **2.4** Open door panel blocks tiles where it swung to | Items 4, 7 | ✅ (`IsDoorBlockingMovement` calls `DoorSwingCalculator.GetBlockedTiles`) |
| 9 | **3.1** Push-to-open: player walking into unlocked closed door maps displacement to swing angle | Item 9 | ✅ |
| 10 | **3.2** Push-to-open reversal: door holds at current angle when player stops | Item 9 | ✅ (`_pushAccumulator` resets but `SetDoorAngle` preserves last angle) |
| 11 | **3.3** Click-to-open: click closed door → OpenDoor | Item 10 | ✅ |
| 12 | **3.3** Click-to-close: click open door → CloseDoor | Item 10 | ✅ |
| 13 | **3.4** Click-to-unlock: matching key in inventory → unlock + consume key | Item 10 | ✅ (`TryClickDoor` calls `UnlockDoor` + `RemoveItem`) |
| 14 | **4.1** Monsters in Chase/Search open unlocked doors and path through | Item 13 | ✅ |
| 15 | **4.2** Monsters attack locked doors with BaseDamage at normal attack interval | Item 13 | ✅ |
| 16 | **4.3** Non-alert monsters treat closed doors as impassable walls | Item 12 | ✅ (`doorBlockedForOther` callback) |
| 17 | **4.4** Monster door attack uses BaseDamage vs door durability via `ApplyDamage` | Item 13 | ✅ |
| 18 | **5.1** Doors implement `IDamageable` with `Kind = WorldEntity`, `SurfaceHardness` from material | Item 1 | ✅ |
| 19 | **5.2** Durability = 0 → state becomes Destroyed | Item 1 | ✅ (`ApplyDamage` transitions state) |
| 20 | **5.2** Door removed from DoorManager active spatial set when destroyed | Items 4, 13 | ✅ (`UnregisterDoorTiles` called in `DestroyDoor`) |
| 21 | **6.1** Closed doors: `SegmentWorld.IsWalkable` returns false | Items 7, 8 | ✅ (density `1f` → `IsTileFloor = false`) |
| 22 | **6.4** `ApplyZSliceToMapAtZ` sets density based on door state from DoorManager | Item 7 | ✅ |
| 23 | **7.1** `MonsterAI.IsLosBlocked` checks `IsDoorBlockingLos` per tile in Bresenham ray | Item 11 | ✅ |
| 24 | **8.2** Chase/Search monsters: unlocked closed doors walkable in pathfinding | Item 12 | ✅ (`doorBlockedForChase` treats them as passable) |
| 25 | **8.3** Non-alert monsters: closed doors blocked in pathfinding | Item 12 | ✅ (`doorBlockedForOther`) |
| 26 | **8.4** Locked doors always blocked for pathfinding | Item 12 | ✅ |
| 27 | **9.1** Doors rendered using `DoorTop.png` texture rotated by swing angle | Item 14 | ✅ |
| 28 | **9.2** `SpriteBatch.Draw` with rotation parameter in `DungeonGameScene` | Item 14 | ✅ |
| 29 | **9.3** Rotation origin at hinge edge | Item 14 | ✅ (`spriteOrigin = new Vector2(0f, _tileSize * 0.5f)`) |
| 30 | **9.4** Multi-tile door texture scaled to full door width | Item 14 | ✅ (`doorWidthPx = door.Width * _tileSize`) |
| 31 | **9.6** Debug colors: Green = open/opening, Red = locked, Brown = closed unlocked | Item 14 | ✅ |
| 32 | **Rule 1** Doors only placed in dungeons (underground mode) | Item 6 | ✅ |
| 33 | **Rule 2** Single tile belongs to at most one door | Item 4 | ✅ (`_doorsByPosition` enforces one ID per tile) |
| 34 | **Rule 4** Per-level hinge side and swing direction apply to all single doors on that level | Item 6 | ✅ (`_doorLevelConfig` used in `CreateDoorInstance`) |
| 35 | **Rule 5** Locked doors have key ID on same dungeon level | Item 15 | ✅ (`LinkedKeyId` assigned during `LockRandomDoors`) |
| 36 | **Rule 6** Keys consumed on use | Item 10 | ✅ (`ItemStorage.RemoveItem`) |
| 37 | **Rule 10** Doors implement `IDamageable` with `Kind = WorldEntity` | Item 1 | ✅ |
| 38 | **Rule 11** `DoorManager` on `CelestialBodyState` is authoritative store | Items 4, 5 | ✅ |
| 39 | **Rule 12** Door material randomly selected from depth-based configurable set | Items 2, 6 | ✅ (`DoorMaterialConfig.SelectMaterial`) |
| 40 | **Rule 13** Push-to-open maps player displacement to swing angle | Item 9 | ✅ (`DoorSwingCalculator.PushDistanceToAngle`) |
| 41 | **Save/Load** All door state fully serialized and restored | Item 16 | ✅ |
| 42 | **DoorManager API** All specified methods present and implemented | Items 1–4 | ✅ |
| 43 | **`UpdateSwingAnimations` called in game loop** | Items 4, 10, 13 | ✅ (wired in `GameSessionController.Update` after `UpdateDoorPush`, refreshes `ApplyZSlice`) |
| 44 | **5.3 — Player can damage doors** | Item 13 | ✅ (`TryClickDoor` → `AttackDoor` using `ResolveMiningSwing` damage) |
| 45 | **5.2 — Material yield on door destruction (player)** | Items 4, 13 | ✅ (`AttackDoor` creates raw material instance → adds to player inventory) |
| 46 | **5.2 — Material yield on door destruction (monster)** | Item 13 | ⚠️ Tile cleanup works (`UnsetDoor` + `SetCorridor` in `DestroyDoor`). However, `DestroyDoor` returns the `DefinitionId?` material ID but the monster call site in `MonsterAI.UpdateMovement` discards it — no `DroppedItemEntity` is spawned. Spec says: "spawned as a DroppedItem or added to attacker's inventory if player". |
| 47 | **1.2 / Rule 3 — Double doors for 3+ tile wide doorways** | Item 6 | ✅ (`CreateDoubleDoor` creates two paired `DoorInstance` objects with `IsDoubleLeaf`/`PairedDoorId`) |
| 48 | **1.4 (full) — Key `ItemInstance` created and placed** | Item 15 | ✅ (`SpawnKeysForLevel` creates key items at level load, placed as `DroppedItemEntity` in random rooms) |
| 49 | **9.6 — Gray outline for destroyed doors in debug mode** | Item 14 | ✅ (gray semi-transparent outline drawn in `DrawDoorInstances`) |
| 50 | **6.2/6.3 — Open door panel blocks density map at swing tiles** | Items 7, 3 | ✅ (`IsDoorPanelBlockingTile` added to `DoorManager`; `ApplyZSliceToMapAtZ` now checks panel blocking for non-door walkable tiles, setting density to `1f`) |
| 51 | **9.5 — Double door leaves rendered separately with own rotation** | Item 14 | ✅ (Each leaf is a separate `DoorInstance` with own hinge/rotation — `DrawDoorInstances` already renders them individually, no special-casing needed) |
| 52 | **7.2 — Player-to-monster LOS honours door blocking** | Item 11 | ✅ (`MonsterAI.IsLosBlocked` and `CanSee` promoted to `public static` — accessible from GraphicsEngine for player fog-of-war) |
| 53 | **Contour-mask render path — Doors visible in contour mode** | Item 14 | ✅ (`DrawDoorInstances` now called in `DrawContourMaskPath` after `DrawFloorHoles`) |
| 54 | **5.2 — Destroyed door tiles become walkable corridor (VoxelTileType)** | Items 4, 13 | ✅ (`DestroyDoor` now accepts optional `CelestialBodyState` and performs `UnsetDoor` + `SetCorridor` internally for all doorway tiles. Both player and monster call sites pass state.) |

---

## Partially Implemented

| # | Requirement | Plan Item(s) | What's Missing |
|---|-------------|-------------|----------------|
| 1 | **5.2 — Monster door destruction does not spawn material DroppedItem** | Item 13 | When a monster destroys a door, `DestroyDoor` returns the `DefinitionId?` material ID but `MonsterAI.UpdateMovement` discards it. Spec says material should be "spawned as a DroppedItem". Tile cleanup (UnsetDoor + SetCorridor) works correctly. |

---

## Missing

_None._

---

## Deviates from Spec

| # | Requirement | Expected | Actual | Intentional? |
|---|-------------|----------|--------|--------------|
| 1 | **3.4** Clicking locked door without key shows "This door is locked" text | Visual/text feedback like 'This door is locked' | `TryClickDoor` calls `AttackDoor` instead, which deals damage and shows floating damage text | Yes — deliberate merge with spec 5.3 (player can attack doors). Player gets visual feedback via damage numbers and the door takes damage. |

---

## Completion Summary

| Category | Count |
|----------|-------|
| Fully Implemented | 53 requirements ✅ |
| Partially Implemented | 1 requirement ⚠️ |
| Missing | 0 |
| Deviates from Spec | 1 (deliberate design merge) |
| **Overall** | **~99%** |

---

## Action Priority

| Priority | Issue |
|----------|-------|
| 🟢 Low | Partial #1 — Monster door destruction: spawn material as `DroppedItemEntity` at door position. `DestroyDoor` already returns the material ID; the monster call site just needs to use it. Requires access to a drop-item service or list from `MonsterAI`, which is currently a static class. May require an output parameter or callback. |
| 🟢 Low | Deviation #1 — Locked door click without key could show "This door is locked" text before falling through to attack. Minor UX enhancement. |
