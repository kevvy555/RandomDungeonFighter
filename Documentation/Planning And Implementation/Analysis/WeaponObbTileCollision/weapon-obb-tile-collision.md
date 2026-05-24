# OBB weapon vs tile collision

## How it works

### High-level flow

1. **Build OBBs** — Each physical weapon part becomes a rotated rectangle in **tile space**, relative to the wielder (grip offset, facing, optional foreshortening / animation rotation).
2. **Try a move** — At the proposed player position `(nx, ny)`, shift each OBB by that base.
3. **Tile test** — For **each part OBB**, take its **four corners**, map each corner to an **integer tile** with `Floor(x)` / `Floor(y)`, and require **every** sampled tile to be **floor** (density <= 0, including neighbor segments at edges).
4. **Optional entity test** — If that passes, a separate OBB-vs-OBB check can block against monsters/furniture (`WorldObb` list).

There is **no** line-segment or continuous "inside tile" test. The weapon can visually overlap a wall between corners and still pass if all four corners floor into floor cells.

The **player body** is checked separately first via `IsWalkable` (distance field + tile margins) — that is **not** the OBB corner logic.

```mermaid
flowchart LR
    input[Input / AI] --> build[BuildRelativePartObbs]
    build --> move[TryMoveWithWeapon at nx ny]
    move --> walk[IsWalkable body]
    walk --> tiles[IsWeaponClear / IsObbClearOfTiles]
    tiles --> floor[IsTileFloor per corner tile]
```

### Corner sampling (the actual tile rule)

For one part OBB at world centre `(cx, cy)` with half sizes and rotation:

- `GetCorners` produces four world positions in tiles.
- For each corner: `tileX = (int)Floor(corner.X)`, `tileY = (int)Floor(corner.Y)`.
- `tileFloorCheck(tileX, tileY)` must be true for **all four** corners.

On `SegmentWorld`, `tileFloorCheck` is **`IsTileFloor`**: local `DensityMap.Sample(x,y) <= 0`, or the matching tile on a **neighbor** segment when out of bounds.

### What the debug overlay shows

F6 collision debug draws the teal OBB outline plus **dots at those same four corners** and **highlights the tile cell** each corner floors into (green = floor, red = wall). The circles are **visual only**; simulation uses the corner coordinates and `Floor`.

---

## Files involved

| Role | File |
|------|------|
| **OBB shape + tile/obstacle tests** | `RandomDungeonFighter.CoreGameEngine/World/Collision/WeaponWorldObbBuilder.cs` — `PartRelativeObb`, `BuildRelativePartObbs`, `GetCorners`, `IsObbClearOfTiles`, `IsWeaponClear`, `IsWeaponClearOfObstacles` |
| **Movement entry + tile delegate** | `RandomDungeonFighter.CoreGameEngine/World/Spatial/SegmentWorld.cs` — `TryMoveWithWeapon`, `MoveWithWeaponSlide`, private `IsTileFloor`, public `IsFloorTile` (debug/tools wrapper) |
| **Player movement wiring** | `RandomDungeonFighter.CoreGameEngine/Gameplay/Player/CharacterMovement.cs` — calls `MoveWithWeaponSlide` |
| **Build OBBs each frame (player)** | `RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs` — `BuildRelativePartObbs` + `CharacterMovement.Step` |
| **Monster movement (same tile rules)** | `RandomDungeonFighter.CoreGameEngine/Creatures/Monsters/MonsterAI.cs`, `MonsterService.cs` |
| **Wall/floor data** | `DensityMap` (sampled by `IsTileFloor`) |
| **Debug draw (F6)** | `RandomDungeonFighter.GraphicsEngine/Services/Rendering/DebugOverlayRenderer.cs` — `DrawWeaponObbDebug`, `DrawWeaponObbTileCornerSamples` |
| **When overlay draws** | `RandomDungeonFighter.GraphicsEngine/Services/DungeonRenderCoordinator.cs` — `DrawCollisionDebug` when collision render mode is Debug (F6) |
| **Tests** | `RandomDungeonFighter.CoreGameEngine.IntegrationTests/World/Collision/WeaponWorldObbBuilderTest.cs`, `.../World/Spatial/SegmentWorldWeaponMovementTest.cs` |

**Related but separate:** torso OBB / entity pushes use `TorsoCollisionBounds.cs` and `CollisionService.cs`; doors use density + line-segment collision elsewhere, not the weapon corner grid test.
