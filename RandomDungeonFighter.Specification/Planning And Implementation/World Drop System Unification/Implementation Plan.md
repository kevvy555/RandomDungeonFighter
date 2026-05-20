# World Drop System Unification — Implementation Record

**Status:** Implemented  
**Relates to:** [ArchitectureFindings.md](../Analysis/Item%20Drop%20System%20Deep%20Dive/ArchitectureFindings.md)

## Goals delivered

1. `WorldDropService` is the sole planet-level drop writer for items, body parts, salvage debris, and resource chunks.
2. Severed limbs register once on ballistic landing (no Core `PlacedObjectSink` on sever).
3. Species and `PrimaryMaterialId` flow sever → projectile → `DropBodyPart`.
4. Surface and dungeon drops share one `CelestialBodyState.PlacedObjects` list with `PlacedLocationContext`.
5. `DungeonWorldDropProvider` is the single Graphics factory; inventory body-part drops use lazy `GetOrCreate()`.
6. Mining salvage uses `DropSalvageItem` into `PlacedObjects`.
7. Pickup, render, and persistence read `PlacedObjects` only; legacy `DroppedItems` save data is not loaded (old saves discarded).

## Architecture

```mermaid
flowchart TB
    subgraph producers [Drop producers]
        Inv[DungeonInventoryController]
        Combat[CombatOutcomeProcessor]
        Monster[MonsterService scrap]
        Limb[SeveredLimbManager on land]
        Mine[MiningSwingHandler]
    end

    subgraph factory [Graphics]
        Provider[DungeonWorldDropProvider]
        Resolver[BallisticDropLandingResolver]
    end

    subgraph core [Core]
        WDS[WorldDropService]
    end

    subgraph body [CelestialBodyState]
        PO[PlacedObjects]
        RC[ResourceChunks]
    end

    producers --> Provider
    Provider --> WDS
    Resolver --> WDS
    WDS --> PO
    WDS --> RC
```

## Invariants

- Floor item identity: `ItemStorage` + `ItemId`; floor row is `PlacedObject` with `Category.Item` and `LinkedItemId`.
- `DropActorContext.Location` is `Surface` or `Dungeon` from `GameSessionController.IsSurfaceMode`.
- Ballistic landing uses spiral walkability search on `SegmentWorld` (max radius 6 tiles).

## Acceptance criteria

1. Sever goblin limb → one pick-uppable body part at landing; correct `SpeciesId` / material on `PlacedObject`.
2. Drop sword on surface, pick up, drop in dungeon → same `ItemId`; both rows in `PlacedObjects` with correct `Location`.
3. Inventory body-part drop works when service was not created at scene start.
4. Mined detached part in `PlacedObjects`, pickable after crafting menu.
5. No normal-play entries in `DungeonDropRuntime.DroppedParts` / `DroppedLimbs`.
6. `dotnet test` green for changed areas.

## Primary files

| Area | Files |
|------|--------|
| Core drop | `WorldDropService.cs` |
| Severance | `CreatureMeleeCombatService.cs`, `SeveredLimbInfo.cs`, `SeveranceReport.cs` |
| Pickup | `PlacedItemPickupTarget.cs`, `PickupTileContext.cs`, `WorldPickupCoordinator.cs` |
| Graphics | `DungeonWorldDropProvider.cs`, `BallisticDropLandingResolver.cs`, `DungeonGameScene*.cs`, `MiningSwingHandler.cs`, `FloorDropRenderer.cs`, `PickupClickResolver.cs` |
| Tests | `WorldDropServiceTest.cs`, `MonsterServiceDropTest.cs`, integration pickup tests |
