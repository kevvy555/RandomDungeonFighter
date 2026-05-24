# Architecture Discovery — Universe Features & Material Integration

> Captured from analysis sessions. No implementation yet — this document preserves
> the architectural decisions and future work items so nothing is lost.

---

## 1. VoxelDigState Split

The current `VoxelDigState` class (15 collections) is doing too much. Agreed to split
into three focused classes wrapped by a coordinator.

### Target Structure

```
CelestialBodyState                       (coordinator — replaces VoxelDigState in GameSession.SphereDigStates)
├── VoxelGeometryState                   (subtractive: what was carved/opened)
│   ├── _dugVoxels           HashSet     (absolute tile coords dug out)
│   ├── _dugSurfaceGrid      HashSet     (surface grid cells dug)
│   ├── _surfaceEntryGrid    HashSet     (surface dungeon entry grid cells)
│   ├── _surfaceEntries      List        (entry positions with spherical coords)
│   ├── _shaftVoxels         HashSet     (vertical shaft tiles)
│   └── _stairsVoxels        HashSet     (staircase tiles)
│
├── VoxelStructureState                  (additive: generated + player-placed content)
│   ├── _roomVoxels          HashSet     (room tiles)
│   ├── _corridorVoxels      HashSet     (corridor tiles)
│   ├── _doorVoxels          HashSet     (door tiles)
│   ├── _junctionVoxels      Dictionary  (junction tiles with subtype byte)
│   ├── _structureInfos      Dictionary  (structure ID → display info)
│   ├── _dungeonEntrances    Dictionary  (dungeon index → entrance position)
│   ├── _nextStructureId     int         (ID allocator)
│   ├── _voxelMaterialIds    Dictionary  (position → ushort materialId)  [NEW — material integration]
│   ├── _placedBlocks        Dictionary  (position → materialId)         [FUTURE — player building]
│   ├── _structureGroups     Dictionary  (groupId → StructureGroupInfo)  [FUTURE — named groupings]
│   └── _blockStates         Dictionary  (position → BlockStateData)     [FUTURE — interactive blocks]
│
└── VoxelMetadataState                   (per-voxel annotations)
    ├── _voxelDirections     Dictionary  (position → CardinalDirection byte)
    ├── _voxelMarkers        Dictionary  (position → marker byte)
    └── _voxelStructureIds   Dictionary  (position → structure ID)
```

### Key Rules
- `CelestialBodyState` exposes the same public API as current `VoxelDigState`
  (delegate methods) so callers don't all need to change at once.
- Each sub-state class is independently serialisable.
- Existing tests continue to pass through the coordinator.

---

## 2. Heightmap — Procedural Noise on CelestialBody

- Heightmap is **procedural noise**, not stored data.
- Parameters: seed (from `Region.DerivedSeed`), octaves, frequency, amplitude,
  lacunarity, min/max elevation offset.
- Stored as a small config record on the CelestialBody region (or its metadata).
- Evaluated at generation time: `Radius + noise(lat, lon)` replaces flat `Radius`
  in `SphereRegionShape` / content provider solid-vs-space decisions.
- `VoxelDigState` (now `VoxelGeometryState`) unchanged — still tracks deltas
  from the default solid state; the heightmap changes what "default solid" means.
- DensityMap and surface arrays unchanged — they are views/slices.
- **2D now:** surface mode already uses lat/lon projection; heightmap just means
  some tiles are at different Z. `ApplyZSliceToMapAtZ` handles Z already.
- **3D later:** same noise function generates sphere mesh vertex displacement.
- **No architectural change needed** — this is a generation-time input, not a new
  spatial data structure.

---

## 3. Player-Built Structures — Block-Based

### Decisions
- **Block-based:** All structures (player-built or prebuilt templates) are composed
  of individual blocks. A "house" is a set of placed blocks.
- **Permanent:** Structures persist to disk. If the player builds a house and flies
  to the other side of the galaxy, the house is still there on return.
- **Grid-snapped:** Blocks snap to the segment tile grid (same grid as voxels).

### On Celestial Bodies
- Placed blocks tracked in `VoxelStructureState._placedBlocks` (position → materialId).
- Prebuilt templates are just stamp functions that place multiple blocks.
- Structure groups (`_structureGroups`) optionally track "this set of blocks is a house".
- Interactive blocks (furnaces, containers) tracked in `_blockStates`.

### In Free Space (Orbit, Between Bodies)
- Segments above the surface are just normal space segments — the flat grid handles this.
- Need a `SegmentModificationState` for player edits in segments not belonging to a body.
- Same `_placedBlocks` / `_structureGroups` / `_blockStates` dictionaries.
- Could share the same class as `VoxelStructureState`, just keyed differently
  (per-body vs per-segment).

---

## 4. 2D-Now / 3D-Later

### Why This Is Safe
- `VoxelDigState` stores 3D coordinates (long X, Y, Z) — this IS 3D data.
- `SphereRegionShape` does 3D sphere math — this IS 3D data.
- `SegmentAddress` is 3D (long SegX, SegY, SegZ) — this IS 3D data.
- The 2D rendering is a **projection/slice** of 3D data:
  - Surface mode → lat/lon rolling-ball projection
  - Underground mode → Z-slice of VoxelDigState → 2D DensityMap
  - Space mode → top-down/side-view projection

### What to Protect
- Keep all authoritative state in 3D coordinates (already doing this).
- Don't bake 2D assumptions into the data model. The surface arrays in
  `GameSessionController` are rendering caches, not authoritative state — this is correct.
- Store heightmap as noise parameters + seed, not pre-baked 2D arrays.

---

## 5. Material Integration into Dungeon Generation (Priority — Current Focus)

### The Problem
- Tiles have no material reference.
- `VoxelDigState` tracks structure types, not material composition.
- Content providers use hardcoded durability (Wall=100, Floor=50, Door=60).
- `SegmentTileKind` is too coarse (Space/Rock/Open) for material variation.
- `MaterialDef` has perfect properties for mining (Durability, Density,
  StructuralStrength, InherentEssence) but nothing connects them to tiles.

### The Gap
The crafting pipeline has a complete material system (19 seed materials with
8 properties each, processing recipes, stations) but dungeon generation
produces material-less tiles. The player needs a source of materials from
mining dungeon rock.

### Key Design Decision — One Material System, No Categories
All materials use the same `MaterialDef` record. There is no `IsWorldBlock` flag
or `MaterialCategory` enum. Steel is Steel whether it's a natural deposit, a
crafted bar, or a placed wall block. What appears naturally in a planet is
controlled by the `BodyMaterialProfile` configuration, not by the material
definition itself. Any material can exist anywhere if placed or configured.

The crafting pipeline produces `MaterialInstance` objects (with state, purity,
tier, tags). When a player places a crafted material as a block, it becomes a
voxel with that material's ID. When mined again, it yields a new
`MaterialInstance`. The material identity is preserved through the full cycle:
mine → process → craft → place → mine again.

### Integration Approach (Hybrid — Option D from earlier analysis)

**Layer 1 — VoxelStructureState (authoritative 3D):**
- New `_voxelMaterialIds` Dictionary: `(long X, long Y, long Z) → ushort materialId`
- Assigned during dungeon generation. Each rock voxel gets a material based on
  depth, noise, ore veins, biome, etc.
- Sparse: only voxels that differ from the body's default material need an entry.

**Layer 2 — DensityMap (2D rendering slice):**
- New SoA array: `ushort[] TileMaterialIds` (parallel to existing arrays).
- New accessor: `ref ushort AtMaterialId(int x, int y)`.
- Populated by `ApplyZSliceToMapAtZ` from VoxelStructureState.

**Layer 3 — CelestialBody Region (BodyMaterialProfile):**
- `DefaultMaterialId` — the base material for undifferentiated rock.
- `DepthBands` — ordered list of depth ranges with primary material + vein entries.
- Fully configurable per celestial body: percentages, primary materials,
  secondary materials, and vein chance are all data-driven.
- Allows different planets to have completely different rock compositions.

**Layer 4 — Generation Pipeline:**
- `SphereDungeonGenerator` / `DungeonLevelGenerator` assign materials during carving.
- Material is determined by **position** (depth band + ore vein noise), not by
  structure type. A room carved through Iron Ore has Iron Ore walls.
- Content providers (`RockContentProvider`) assign the body's default material.

**Layer 5 — Mining Yield:**
- When player digs a voxel, look up its material ID.
- Convert to `MaterialInstance` and add to inventory.
- Material properties determine mine time (Durability), tool tier (Density),
  explosion resistance (StructuralStrength), magical value (InherentEssence).

### BodyMaterialProfile Structure
```
BodyMaterialProfile
├── DefaultMaterialId       (ushort — base rock when no band/vein matches)
├── DepthBands              (ordered list, fully configurable per body)
│   └── DepthBand
│       ├── MinDepthPercent  (float 0-1, distance from surface as % of radius)
│       ├── MaxDepthPercent  (float 0-1)
│       ├── PrimaryMaterialId (ushort — main rock type in this band)
│       └── VeinEntries      (list of possible ore/secondary veins)
│           └── VeinEntry
│               ├── MaterialId      (ushort — the vein material)
│               ├── Chance          (float 0-1 — vein probability)
│               ├── NoiseFrequency  (float — controls vein size)
│               └── NoiseThreshold  (float — controls rarity)
```

### Room Theming (Future — Not Current Scope)
Currently all rooms are natural caves — floor and walls are whatever rock exists
at that position. A room carved in granite has granite walls and granite floor.
Future room templates (`RoomTemplateDef`) can override materials for themed rooms
(e.g., throne room with marble floor, wood walls). This uses the same
`_voxelMaterialIds` dictionary — template-driven values instead of natural rock.
No architectural change needed to support this later.

### Furniture (Future — Not Current Scope)
Furniture (chairs, torches, chests) is a separate layer — entities placed within
rooms, not voxel modifications. Will be tracked in a separate collection, not in
`_voxelMaterialIds`. The material channel answers "what is this block made of?",
not "what's sitting on this block?". No changes needed now.

### World-Block Materials Needed
New `MaterialDef` entries for mineable rock (same record, same definition store):
- Granite, Sandstone, Limestone, Obsidian, Basalt (common rock)
- Coal, Copper Ore, Gold Ore (ore variants — existing Mithril Ore already present)
- Dirt, Clay, Gravel (soft materials near surface)

---

## 6. Free-Space Structure Persistence (Future)

- `SegmentModificationState` per-segment for non-body segments.
- Keyed by `SegmentAddress` in a persistence store.
- Same serialisation format as `CelestialBodyState` sub-states.
- Loaded when segment activates, saved when segment suspends/evicts.

---

## Implementation Order (Agreed Priority)

1. **Split VoxelDigState** → `CelestialBodyState` wrapper with 3 sub-states.
   Refactor only, no new features. All existing callers work through coordinator.
2. **World-block materials in GameDataSeeder** → new rock/ore material definitions.
   Same `MaterialDef` record, no category flags.
3. **Material ID on voxels** → `_voxelMaterialIds` in `VoxelStructureState`.
   Sparse dictionary with `GetMaterialId` / `SetMaterialId`.
4. **BodyMaterialProfile** → depth band config per CelestialBody. Default profile
   created, full per-body config structure in place. Fully configurable: percentages,
   primary materials, secondary materials, vein chance — all data-driven per body.
5. **Material ID on DensityMap** → new `TileMaterialIds` SoA array + accessors.
6. **Wire ApplyZSliceToMapAtZ** → read material from state/profile, write to DensityMap.
7. **Material assignment during generation** → dungeon generator assigns materials
   from depth bands. Ore veins as fast-follow.
8. **Mining yield** → dig resolves material → `MaterialInstance` → inventory.
   `MaterialProps.Durability` replaces hardcoded dig times.
9. **Rendering** → `DrawBasicTilePath` reads `TileMaterialIds` → colour lookup.

Items 2–9 are the "Material Integration" track.

### Deferred (separate future tracks)
- Ore vein noise generation (after basic depth bands work end-to-end)
- Room templates / themed rooms with material overrides
- Furniture layer (entities within rooms, not voxel modifications)
- Heightmap (procedural noise on surface — Section 2)
- Player building / block placement (Section 3)
- Free-space structures (Section 6)
