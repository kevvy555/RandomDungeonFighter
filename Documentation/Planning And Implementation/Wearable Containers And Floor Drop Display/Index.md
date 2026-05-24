# Wearable containers and floor drop display

## Part definitions

- Container parts expose `WearableOnBodyParts` on `PartDef` (e.g. cloth bag -> Torso).
- Pickup and procedural equip wear the container on the first free slot in that list.

## Floor drop display

- Item draw/pickup half-extent in tiles: `0.5 * assemblySpanMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile`.
- Body parts use species limb textures (`Images/Creatures/{SpeciesId}/Limbs/{PartType}`), not material swatches.
- Graphics `FloorDropRenderer` and Core `PickupTileBounds` share `FloorDropDisplayMetrics`.

## Scatter

- `FloorDropScatterResolver` in Core; wired into `WorldDropService` for all creature drops when a scatter delegate is provided.
- Order: scatter around actor origin, then optional ballistic walkability snap.

## Inventory UI

- Items inside a worn container: `Name (Container Display Name)`.
- Selected container items show capacity: `remaining L / max L` in the summary panel.
