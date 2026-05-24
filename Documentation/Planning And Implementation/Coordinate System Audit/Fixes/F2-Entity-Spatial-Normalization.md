# F2 - Entity Spatial Normalization

**Status:** Proposed  
**Priority:** High  
**Depends on:** `F1-Coordinate-Space-Contracts.md`

## Problem

Several active gameplay entities use coordinate data that does not match the semantics of their types.

Most important examples:

- `MonsterInstance` stores absolute dungeon coordinates in `WorldEntity.X/Y` through an Origin-based `SpatialCoordinate`.
- `ResourceChunkEntity` stores absolute `X/Y/Z` in a `WorldEntity` that is meant to be segment-local.
- `PlacedObject` stores absolute floor coordinates in a `LocalPosition` field whose comment says the opposite.
- persistence code preserves those mixed meanings instead of normalizing them.

## Goal

Make each active entity store its position in the correct coordinate space, then update rendering, pickup, collision, and save/load to consume that canonical representation.

## Target state by entity family

### Monsters and corpses

Target:

- `MonsterInstance.Position` is a real `SpatialCoordinate`.
- `MonsterInstance.X/Y/Z` are true local values.
- any code that needs absolute tiles computes them via a shared converter.

Required changes:

1. Change monster spawn to convert room/corridor absolute tile coordinates into `SegmentAddress + LocalPosition` based on session segment size.
2. Update monster AI, collision, corpse stacking, and render/pickup code to use shared absolute conversion helpers instead of assuming `monster.X/Y` are already absolute.
3. Remove the Origin hack from `CreatureFactory`.
4. Update the monster save/load fallback path so legacy flat fields convert to a true `SpatialCoordinate` rather than `Origin + absX/absY`.

### Resource chunks

Target:

- `ResourceChunkEntity.Position` is canonical.
- serialization upgrades from flat `X/Y/Z` to a spatial DTO or an explicit absolute-tile DTO.

Required changes:

1. Update `WorldDropService.DropResourceChunk` to assign a canonical position using a converter, not direct `X/Y/Z` absolute writes.
2. Update pickup and rendering to compute absolute or local values through shared helpers.
3. Add a migration path from existing flat `ResourceChunkEntityDto` saves.

### Placed objects

Target:

- `PlacedObject` uses a position model that matches the archived design guidance: one floor-object model with location context plus universal position.

Recommended shape:

```text
PlacedObject
    PlacedLocationContext Location
    SpatialCoordinate Position
    int DepthLevel
    int DungeonIndex
```

Required changes:

1. Replace `LocalPosition Position` with `SpatialCoordinate Position`.
2. Update `WorldDropService` to convert absolute landing locations into canonical segment/local coordinates.
3. Update `PlacedObjectMapper` to persist the full spatial coordinate.
4. Update pickup and draw code to compute local view coordinates from `PlacedObject.Position` through shared helpers.

### Doors and tiles

This fix does not force doors or tiles into `SpatialCoordinate`.

Instead:

- doors should migrate to an explicit `AbsoluteTileCoordinate`,
- tiles should move to an explicit grid index type or stop relying on `WorldEntity` spatial semantics.

These are part of the same normalization effort because they remove the remaining semantic overloads that would keep confusing generic code.

## Files that will need coordinated change

Core hotspots identified during the audit:

- `Creatures/CreatureFactory.cs`
- `Creatures/Monsters/MonsterSpawner.cs`
- `Creatures/Monsters/MonsterService.cs`
- `Gameplay/Persistence/SaveGameSerializer.cs`
- `Models/SaveGameDocument.cs`
- `World/PlacedObjects/PlacedObject.cs`
- `Gameplay/Mappers/PlacedObjectMapper.cs`
- `World/PlacedObjects/WorldDropService.cs`
- `World/Entities/ResourceChunkEntity.cs`
- relevant pickup helpers under `Services/World/Pickup`

Graphics hotspots identified during the audit:

- `Rendering/DungeonTileRenderer.cs`
- `Rendering/FloorDropRenderer.cs`
- `Rendering/PickupClickResolver.cs`
- `Handlers/DoorInteractionHandler.cs`
- `Rendering/DebugOverlayRenderer.cs`

## Migration risks

### Save compatibility

This is the main technical risk.

Legacy saves currently preserve the mixed coordinate meanings. The migration must:

1. detect old flat fields,
2. convert them to the new canonical format at load time,
3. write only the new format on subsequent saves.

### Hidden helper assumptions

Many consumers do not say whether they expect local or absolute coordinates. The migration must remove those assumptions explicitly rather than hoping the new type names are enough.

## Acceptance criteria

1. Monster and corpse positions round-trip through save/load without Origin hacks.
2. Resource chunks, placed objects, and pickups still render and resolve correctly after segment changes.
3. No active floor-object pipeline stores absolute tiles inside `LocalPosition`.
4. No active entity collision code assumes `WorldEntity.X/Y` are absolute unless the value was explicitly converted.

## Required tests

1. Monster spawn tests that assert `Position.Segment` and `Position.Local` are correct for non-origin segments.
2. Save/load round-trip tests for monsters, resource chunks, and placed objects across segment boundaries.
3. Pickup tests for placed items and chunks when the player is in a non-origin segment.
4. Corpse and monster render-location tests using canonical positions.