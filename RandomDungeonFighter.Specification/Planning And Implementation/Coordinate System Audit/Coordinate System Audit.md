# Coordinate System Audit

**Status:** Audit complete  
**Date:** 2026-05-21  
**Scope:** `RandomDungeonFighter.CoreGameEngine`, `RandomDungeonFighter.GraphicsEngine`, relevant tests, and existing specification notes.

## Executive summary

The codebase does not have one effective coordinate system today. It has several legitimate coordinate spaces, but some subsystems encode those spaces through the wrong types or through duplicated ad hoc math:

1. The **player and active segment simulation** use `SpatialCoordinate` correctly: `SegmentAddress` identifies the active segment and `LocalPosition` is local tile-space within that segment.
2. The **celestial-body voxel and dungeon layout systems** use **absolute tile coordinates**, which is coherent for dig geometry, room layout, and door queries.
3. Several **runtime entities and floor-object systems** mix those models by storing absolute tile values inside types that claim to be segment-local (`LocalPosition`, `WorldEntity.X/Y/Z`, and parts of `SpatialCoordinate`).
4. The **render layer** uses multiple world-to-screen formulas and many repeated segment-offset calculations. Multiplayer is only partially segment-aware.

The result is not one obvious crash point. It is a broad semantic drift problem:

- some systems are correct but hard to compose,
- some systems work only because all cooperating code makes the same hidden assumption,
- and some systems already disagree on how to project the same world position.

## What is coherent today

### 1. Universal sparse-grid model

The intended universal model is clear in Core spatial types:

- `World/Spatial/SegmentAddress.cs`
- `World/Spatial/LocalPosition.cs`
- `World/Spatial/SpatialCoordinate.cs`

`SpatialCoordinate` is documented as the universal coordinate, with `SegmentAddress + LocalPosition`.

### 2. Player movement and segment traversal

The player path is internally coherent:

- `GameStartPipeline` spawns the player with a real `SpatialCoordinate`.
- `SaveGameSerializer` restores the player as `playerSegment + local offset`.
- `SegmentWorld` moves the player in **segment-local tile coordinates**.
- `GameSessionController` computes absolute tile position as:

```text
absX = seg.SegX * segmentSize + World.Player.X
absY = seg.SegY * segmentSize + World.Player.Y
```

- `GameSessionController.DetectAndHandleBoundaryCrossing` wraps local coordinates and swaps segments when the player crosses segment edges.

### 3. Voxel and dungeon structure space

`CelestialBodyState` and related dungeon-generation systems consistently describe the underground world in **absolute tile coordinates**:

- `World/Regions/CelestialBodyState.cs`
- `DungeonGen` layout files
- `DoorManager` / `DoorSwingCalculator`

This is a reasonable coordinate space for voxel digging, layout metadata, and absolute body queries.

### 4. Segment-local tile arrays

The static map and collision surfaces are also internally coherent:

- `TileMap` and `DensityMap` are per-segment local arrays.
- `SegmentWorld.IsTileFloor` and neighbor-map lookup assume local tile indices within the active segment.
- `DungeonTileRenderer.DrawNeighborSegments` explicitly projects neighbor segments into the current view.

## Coordinate spaces that actually exist

The code currently uses at least four spaces:

| Space | Actual meaning | Primary owners | Current types / formulas |
|---|---|---|---|
| Universal segment-local | Segment index plus local tile-space offset | player, spatial engine, save/load, multiplayer payload | `SpatialCoordinate`, `SegmentAddress`, `LocalPosition` |
| Absolute tile world | Celestial-body tile grid across segments | voxel geometry, dungeon layout, doors, many monster/drop systems | raw `absX/absY/absZ`, repeated `seg * segmentSize + local` math |
| Active-segment local tile | Tile-space local to the currently active segment | `SegmentWorld`, tile maps, rendering before projection | raw `localX`, `localY`, `TileMap` indices |
| Screen pixel | 2D render coordinates | rendering, particles, hit feedback, pickup UI | `origin + local * tileSize`, `WorldToScreen`, `DungeonTileScreenMath` |

Multiple spaces are not the problem by themselves. The problem is that some spaces are encoded through **types that mean something else**.

## System-by-system usage map

### Player

**Current model:** correct `SpatialCoordinate` with segment-local `X/Y/Z`.

Evidence:

- `Gameplay/Flow/GameStartPipeline.cs`
- `Gameplay/Persistence/SaveGameSerializer.cs`
- `Gameplay/Session/GameSessionController.cs`
- `World/Spatial/SegmentWorld.cs`

**Assessment:** good baseline; use this as the reference contract.

### Monsters and corpses

**Current model:** absolute tile `X/Y` stored inside `WorldEntity` local accessors.

Evidence:

- `Creatures/Monsters/MonsterSpawner.cs` creates blueprints from room/corridor absolute coordinates.
- `Creatures/CreatureFactory.cs` writes monster position as:

```text
new SpatialCoordinate(SegmentAddress.Origin, new LocalPosition(blueprint.X, blueprint.Y, blueprint.DepthLevel))
```

- `DungeonTileRenderer.DrawMonsters` renders monsters as `monster.X - seg.SegX * segSize`.
- `MonsterService.CreatePlayerCollisionResolver` converts the player from local to absolute because monsters/corpses are already treated as absolute.

**Assessment:** high-severity semantic mismatch. The `WorldEntity` contract says `X/Y/Z` are local to the current segment; monsters do not honor that contract.

### Resource chunks

**Current model:** absolute world tiles stored in `WorldEntity.X/Y`, absolute Z stored in `WorldEntity.Z`.

Evidence:

- `World/PlacedObjects/WorldDropService.cs` sets chunk `X`, `Y`, and `Z` directly from absolute/drop-level values.
- `PickupClickResolver` subtracts `seg * segSize` from `chunk.X/Y` to get view-local coordinates.
- `SaveGameSerializer` still serializes resource chunks as flat `X/Y/Z` values rather than a canonical spatial DTO.

**Assessment:** same contract violation as monsters, plus persistence has not been upgraded to a canonical spatial model.

### Dropped items (legacy entity path)

**Current model:** `DroppedItemEntity` inherits `WorldEntity`, so its `X/Y/Z` imply segment-local coordinates, but the active floor-item path no longer relies on this type.

Evidence:

- `World/Entities/DroppedItemEntity.cs`
- `SaveGameSerializer` explicitly comments that legacy `DroppedItems` are ignored and floor items persist through `PlacedObjects`.

**Assessment:** not the primary active problem today, but still part of the semantic debt in the entity layer.

### Placed objects (floor items, debris, body parts)

**Current model:** absolute tile coordinates stored in `PlacedObject.Position`, but `Position` is typed as `LocalPosition` and documented as being "within the current segment".

Evidence:

- `World/PlacedObjects/PlacedObject.cs`
- `WorldDropService` writes `new LocalPosition(location.WorldX, location.WorldY, location.DepthLevel)`.
- `PlacedObjectMapper` persists only `PositionX/PositionY`; it reconstructs `LocalPosition(dto.PositionX, dto.PositionY, 0f)` and relies on separate `DepthLevel` / `DungeonIndex` fields.
- `FloorDropRenderer` and `PickupClickResolver` convert `obj.Position.X/Y` back to segment-local view coordinates by subtracting `seg * segSize`.

**Assessment:** medium-to-high severity semantic mismatch. The type and comment are wrong for the stored data. Persistence also silently drops `Position.Z`.

### Doors

**Current model:** absolute tile address stored inside `SpatialCoordinate.Position.Segment`, with `LocalPosition.Zero`.

Evidence:

- `Doors/DoorInstance.cs`
- `DungeonLevelGenerator` constructs doors as `new SpatialCoordinate(new SegmentAddress(absX, absY, absZ), LocalPosition.Zero)`.
- `DoorInteractionHandler` and `DoorSwingCalculator` treat doors as absolute tile geometry.
- Existing door spec under `Archive/CoreGameEngine/Doors/DoorSystem.md` also documents the active system in absolute tile terms.

**Assessment:** mostly intentional for the door system, but misleading in the type system. `SpatialCoordinate` is not acting as segment-local world presence here; it is being used as a disguised absolute-tile holder.

### Tiles and tile layers

**Current model:** tile maps and density maps are segment-local arrays, but `Tile` reuses `WorldEntity.Position.Segment` to expose `GridX/GridY/LayerDepth`.

Evidence:

- `World/Spatial/TileMap.cs`
- `World/Entities/TileLayer.cs`
- `World/Entities/Tile.cs`

`Tile.GridX`, `Tile.GridY`, and `Tile.LayerDepth` delegate to `Position.Segment.SegX/Y/Z`.

**Assessment:** lower runtime risk than monster/drop issues, but another example of semantic overload. `SegmentAddress` means at least three different things in the current codebase.

### Rendering and screen projection

**Current model:** more than one absolute-world-to-screen formula, plus widespread inline segment-offset math.

Evidence:

- `Services/Rendering/PlayerContext.cs`
- `Services/Rendering/DungeonTileScreenMath.cs`
- `Services/Rendering/DungeonTileRenderer.cs`
- `Services/Handlers/DoorInteractionHandler.cs`
- `Services/Rendering/DebugOverlayRenderer.cs`

Important split:

- `DrawPlayerSprite` and `DrawMonsters` use `origin + local * tileSize` for centre positions.
- `PlayerContext.WorldToScreen` subtracts `tileSize * 0.5f` on Y.
- `DungeonTileScreenMath.WorldTileToScreenPixel` does not.

Because `MonsterRenderer.DrawMonster` explicitly expects a **screen-space centre position**, this is a real contract split, not just a naming difference.

### Multiplayer

**Current model:** payload supports segment-aware coordinates, but some sending and rendering paths still behave as if all players live in origin space.

Evidence:

- `Networking/PlayerState` includes `SegX/SegY/SegZ` and can reconstruct a `SpatialCoordinate`.
- `MultiplayerManager.UpdateLocalPlayer(SpatialCoordinate)` correctly transmits segment-local player position.
- `GameSessionController` still falls back to `UpdateLocalPlayer(World.Player.X, World.Player.Y)` when `Spatial` is null.
- `DungeonTileRenderer.DrawRemotePlayers` renders remote players using only `player.X` and `player.Y`, ignoring `SegX/SegY/SegZ`.

**Assessment:** verified functional gap. Remote players render incorrectly once their segment differs from the local origin assumptions.

## Main findings

### C1. Coordinate semantics are overloaded instead of explicit

**Severity:** High

`SegmentAddress`, `LocalPosition`, `WorldEntity.X/Y/Z`, and `SpatialCoordinate` do not keep a single meaning across the codebase.

Examples:

- `SegmentAddress` means real segment address in the spatial engine.
- `SegmentAddress` means absolute tile coordinate in `DoorInstance`.
- `SegmentAddress` means tile grid index in `Tile`.
- `LocalPosition` means segment-local player position in `WorldEntity`.
- `LocalPosition` means absolute floor-item position in `PlacedObject`.

This is the root architectural issue behind most other findings.

### C2. Monster and corpse positions violate the `WorldEntity` contract

**Severity:** High

Monsters are created from absolute dungeon positions, but their `Position` is written as `SegmentAddress.Origin + LocalPosition(absX, absY, depthLevel)`.

Consequences:

- generic `WorldEntity` code cannot trust that `X/Y/Z` are local,
- future segment-crossing logic for monsters is blocked or error-prone,
- persistence and multiplayer code are forced to work around the mismatch.

### C3. Resource chunks and floor proxies use misleading types

**Severity:** High

`ResourceChunkEntity` and `PlacedObject` both carry world positions that are treated as absolute, but neither uses a type that states that explicitly.

`PlacedObjectMapper` also drops `Position.Z` on round-trip, which confirms that the current `LocalPosition` field is not truly acting as a coherent 3D coordinate.

### C4. Door and tile systems reuse spatial types for non-spatial meanings

**Severity:** Medium

Doors are coherent as absolute tile entities, but they should not need to encode that through `SpatialCoordinate.Position.Segment`.

Tiles are coherent as grid cells inside `TileMap` / `TileLayer`, but they should not need to encode that through `SegmentAddress` either.

These two systems increase cognitive load and make generic spatial code unsafe.

### C5. Rendering has duplicated segment-offset math and at least one projection mismatch

**Severity:** High

There are many inline copies of:

```text
segOffsetX = seg.SegX * segSize
segOffsetY = seg.SegY * segSize
```

and at least two competing world-to-screen contracts:

- draw-centre style: `origin + local * tileSize`
- `PlayerContext.WorldToScreen`: `origin + local * tileSize - (0, tileSize * 0.5)`

This is already enough to put combat feedback, particle anchors, and remote-player rendering at risk of drift.

### C6. Multiplayer is only partially segment-aware

**Severity:** Medium

The networking DTO is better than the renderer that consumes it.

- sending can be segment-aware,
- reconstruction can be segment-aware,
- remote draw is not.

That is a concrete near-term bug if multiplayer is exercised away from origin assumptions.

### C7. Persistence has upgraded only part of the model

**Severity:** Medium

The player, doors, and monsters now have canonical `SpatialCoordinateDto` support, but legacy flat fields still exist and some systems never upgraded:

- monsters still have a legacy fallback that reconstructs the Origin hack,
- resource chunks remain flat `X/Y/Z`,
- placed objects remain `PositionX/PositionY` plus extra context fields.

Persistence is therefore preserving mixed semantics rather than correcting them.

### C8. Test coverage does not protect the live failure modes

**Severity:** Medium

Existing tests prove that some helper pieces compile and some structs behave, but they do not protect the cross-system contracts.

Existing coverage found during the audit:

- `GraphicsEngine.Tests/Services/Rendering/DungeonTileScreenMathTest.cs`
- `GraphicsEngine.Tests/Services/Rendering/PickupClickResolverTest.cs`
- `CoreGameEngine.IntegrationTests/Physical/Phase1FoundationTests.cs`

Missing protection includes:

- `PlayerContext.WorldToScreen`
- remote-player segment rendering
- monster spawn/persist/load coordinate contract
- resource chunk and placed-object coordinate round-trips
- cross-segment rendering and pickup behavior

## Duplication hotspots

The most repeated conversion is: absolute world tile <-> segment-local tile.

Repeated examples were found in:

- `DungeonMonsterController`
- `DungeonTileRenderer`
- `DoorInteractionHandler`
- `DebugOverlayRenderer`
- `MiningSwingHandler`
- `FloorDropRenderer`
- `PickupClickResolver`
- Core pickup helpers and collision adapters

The duplication is not just cosmetic. It increases the chance that one path adopts a different anchor rule, different rounding rule, or different segment-size assumption.

## Recommended target model

Do **not** try to pretend the game only needs one numeric space. It needs several, but they must be explicit and sanctioned:

1. `SpatialCoordinate` for movable world entities and any object with universal world presence.
2. An explicit **absolute tile coordinate type** for voxel geometry, dungeon layout, and doors.
3. An explicit **local tile coordinate type** or clear helper boundary for active-segment map/collision work.
4. One canonical **screen projection service** for world/screen conversion.

That target matches both the current spatial-engine intent and earlier specification work that recommended a single floor-object model with location context plus universal position.

## Recommended implementation order

1. Establish explicit coordinate contracts and sanctioned types.
2. Normalize monsters, corpses, chunks, and floor proxies so their stored coordinate type matches their actual meaning.
3. Unify render projection and segment-offset helpers.
4. Finish the multiplayer segment-aware rendering path and remove the legacy sender path where possible.
5. Add focused tests before further coordinate refactors.

## Fix documents

- `Fixes/F1-Coordinate-Space-Contracts.md`
- `Fixes/F2-Entity-Spatial-Normalization.md`
- `Fixes/F3-Rendering-And-Multiplayer-Alignment.md`

## Diagrams

See `Coordinate System Diagrams.md` for current-state and target-state diagrams.