# Analysis 4 — Image Audit

## Audit Summary

- **Total image files:** 279 PNG files across ~25 directories
- **Other content files:** 3 sprite atlas files, 2 JSON metadata files, 1 RAR archive
- **Root path:** `RandomDungeonFighter.GraphicsEngine/Content/Images/`

---

## Current Directory Structure

```
Content/Images/
├── Characters/              (8 files)
│   └── DwarfFemale.png, HumanWarrior.png, OrcFemale.png, etc.
│
├── Dungeon/
│   ├── CorridoorTiles/      (6 files)   ← TYPO: "Corridoor"
│   ├── Furniture/           (20 files)  Anvil, Barrel, Bookshelf, Chair, Chest, etc.
│   ├── Items/
│   │   └── Keys/            (4 files)   BronzeKey, SilverKey, GoldKey, IronKey
│   ├── RoomTiles/           (4 files)   stone/wood floor tile variants
│   ├── Stairs/              (2 files)   StairsDown, StairsUp
│   ├── WallTiles/           (4 files)   DungeonWall variants
│   └── WorldMaterials/      (5 files)   Coal, Copper, Gold, Iron, Tin
│
├── Items/
│   └── Parts/
│       ├── Augment/         (17 files)  item augment crafting parts
│       │   └── Old/         (17 files)  ← DUPLICATE of Augment/ root
│       ├── Finishing/       (15 files)  item finishing crafting parts
│       └── Structural/      (20 files)  item structural crafting parts
│
├── Materials/               (16 files)  Coal, Copper, Diamond, Gold, Iron, etc.
│
├── Monsters/
│   └── Orc/
│       ├── (root)           (8 files)   OrcIdle, OrcAttack, OrcWalk, OrcDead, etc.
│       ├── Limbs/           (13 files)  Head, Torso, UpperArm, LowerArm, Hand, etc.
│       └── Original/        (13 files)  ← DUPLICATE of Limbs/
│
├── Tiles/
│   ├── (root)               (11 files)  Dirt, Grass, Mountain, Snow, Water, etc.
│   ├── DungeonFloor/        (1 file)
│   ├── DungeonOres/         (5 files)   ore deposit tiles
│   ├── DungeonRock/         (4 files)   rock wall tile variants
│   ├── RepeatingTiles/      (6 files)   AI-generated seamless floor variants
│   └── SurfaceTerrain/      (31 files)  CoastalSand, DeepOcean, etc.
│
├── UI/
│   ├── (root)               (10 files)  compass, heart, portrait frame, bars, etc.
│   └── Backgrounds/         (4 files)   main menu/loading screen backgrounds
│
└── WorldMaterials/          (14 files)  ← NEAR-DUPLICATE of Materials/ and Dungeon/WorldMaterials/
```

---

## Issues Found

### Critical

| Issue | Detail |
|---|---|
| **Missing directory** | `Images/Players/` is referenced in `CharacterCreationAndSelection.cs` (e.g., `"Images/Players/DwarfWarriorFront"`) but the directory does not exist on disk. The code falls back to `Images/Characters/` at runtime, but the dead reference causes confusion. |

### Duplicates (wasted disk space, maintenance burden)

| Duplicate | Original | Notes |
|---|---|---|
| `Monsters/Orc/Original/` (13 files) | `Monsters/Orc/Limbs/` | Identical files — appears to be a pre-rename backup |
| `Items/Parts/Augment/Old/` (17 files) | `Items/Parts/Augment/` | Identical files — appears to be a pre-refactor backup |
| `WorldMaterials/` (14 files) | `Materials/` (16 files) + `Dungeon/WorldMaterials/` (5 files) | Heavy overlap — three directories serve the same material icon purpose |

### Naming & Organisation

| Issue | Detail |
|---|---|
| **Typo** | `CorridoorTiles` — should be `CorridorTiles` |
| **Inconsistent naming convention** | Mix of PascalCase (`OrcIdle`), long AI-generated names (`A_pixel_art_top-down_dungeon_floor_tile_depicts_an`), and descriptive names (`CoastalSandBeach`). No enforced convention. |
| **Dungeon vs Tiles split is ambiguous** | Dungeon-specific tiles exist in both `Dungeon/` (floor, wall, corridor tiles) and `Tiles/` (DungeonFloor, DungeonRock, DungeonOres). There is no clear rule for which directory a new dungeon tile belongs in. |
| **No per-monster substructure for future monsters** | Only `Monsters/Orc/` exists. Adding a second monster type requires establishing a convention from scratch. |
| **UI icons not separated from UI chrome** | Decorative/background art is mixed with functional HUD elements in `UI/`. |

---

## Code References to Image Paths

The following files load images and would need path updates in any reorganisation:

| File | Paths Referenced |
|---|---|
| `SeveredLimbManager.cs` | `Images/Monsters/Orc/Limbs/{PartType}` |
| `DungeonTileRenderer.cs` | `Images/Tiles/*`, `Images/Dungeon/*` |
| `DungeonTileTextureManager.cs` | `Images/Dungeon/RoomTiles/*`, `Images/Dungeon/WallTiles/*`, `Images/Dungeon/CorridoorTiles/*` |
| `MonsterRenderer.cs` | `Images/Monsters/Orc/{animation}` |
| `CharacterRenderer.cs` | `Images/Characters/{name}` |
| `CharacterCreationAndSelection.cs` | `Images/Players/{name}` ← dead reference |
| `ItemPickupHandler.cs` | `Images/Dungeon/Items/Keys/Key{n}` |
| `MaterialTextureService.cs` | `Images/Materials/{materialId}`, `Images/WorldMaterials/{materialId}` |
| `DungeonGameScene.cs` | `Images/Tiles/Grass`, `Images/Tiles/tile_snow`, `Images/Tiles/Stairs`, `Images/UI/*` |
| `ItemRenderer.cs` | `Images/Items/Parts/{category}/{name}` |
| `MainMenuScene.cs` | `Images/UI/Backgrounds/*`, `Images/UI/*` |

---

## Proposed Reorganised Structure

```
Content/Images/
│
├── Characters/
│   ├── Player/                    ← replaces Images/Players/ (fix dead reference)
│   │   ├── DwarfFemale.png
│   │   ├── DwarfWarriorFront.png  ← currently missing, referenced in code
│   │   └── HumanWarrior.png
│   └── NPC/                       ← future NPC portraits
│
├── Monsters/
│   └── Orc/
│       ├── Sprites/               ← idle, attack, walk, dead
│       └── Limbs/                 ← severed part textures (drop Original/)
│   └── {FutureMonster}/           ← same pattern for each new monster type
│       ├── Sprites/
│       └── Limbs/
│
├── Dungeon/
│   ├── Floors/                    ← merge RoomTiles/ + DungeonFloor/
│   ├── Walls/                     ← rename from WallTiles/
│   ├── Corridors/                 ← rename from CorridoorTiles/ (fix typo)
│   ├── Stairs/
│   ├── Furniture/
│   ├── Ores/                      ← merge DungeonOres/ + Dungeon/WorldMaterials/
│   └── Keys/
│
├── Items/
│   ├── Crafting/
│   │   ├── Augment/               ← drop Old/ subdirectory
│   │   ├── Finishing/
│   │   └── Structural/
│   └── Materials/                 ← single source of truth (merge Materials/ + WorldMaterials/)
│
├── Tiles/
│   ├── Overworld/                 ← surface map tiles (Grass, Dirt, Mountain, Water, etc.)
│   ├── SurfaceTerrain/            ← biome terrain tiles (CoastalSand, DeepOcean, etc.)
│   ├── Rock/                      ← underground rock variants (from DungeonRock/)
│   └── Repeating/                 ← seamless/repeating floor variants
│
└── UI/
    ├── HUD/                       ← compass, hearts, portrait frames, bars
    ├── Backgrounds/               ← menu and loading screen backgrounds
    └── Icons/                     ← small UI icons (future)
```

---

## Migration Impact

### Files to Delete (duplicates)

| Path | Reason |
|---|---|
| `Monsters/Orc/Original/` (13 files) | Duplicate of `Monsters/Orc/Limbs/` |
| `Items/Parts/Augment/Old/` (17 files) | Duplicate of `Items/Parts/Augment/` |

### Directories to Rename/Merge

| From | To | Action |
|---|---|---|
| `Dungeon/CorridoorTiles/` | `Dungeon/Corridors/` | Rename (fix typo) |
| `Dungeon/RoomTiles/` + `Tiles/DungeonFloor/` | `Dungeon/Floors/` | Merge |
| `Dungeon/WallTiles/` | `Dungeon/Walls/` | Rename |
| `Tiles/DungeonOres/` + `Dungeon/WorldMaterials/` | `Dungeon/Ores/` | Merge |
| `Materials/` + `WorldMaterials/` | `Items/Materials/` | Merge (single source of truth) |
| `Characters/` (player sprites) | `Characters/Player/` | Move into subdirectory |
| `Monsters/Orc/` (root sprites) | `Monsters/Orc/Sprites/` | Move into subdirectory |

### Code Files Requiring Path Updates

All files listed in the "Code References" section above will need their string paths updated. The recommended approach is to centralise all image paths into a single `ImagePaths` static class or constants file, so future reorganisations only require changing one file.

---

## Recommended Naming Convention

Going forward, all image files should follow:

- **PascalCase** with no spaces or underscores between words: `StoneFloor.png`, `OrcIdle.png`
- **Descriptive but concise** — avoid AI-generated full-sentence filenames
- **No version suffixes** — use source control for history, not `Old/` subdirectories
- **No `Original/` backup directories** — use Git branches/tags for backups

---

## Priority

**Low urgency, medium effort.** No gameplay bugs are caused by the current structure. The main costs are:

- Developer confusion about which directory to add new assets to
- The dead `Images/Players/` reference causing silent fallback behaviour
- The three overlapping material directories making it unclear which to update

The dead `Players/` reference and the `CorridoorTiles` typo are the two items worth fixing in isolation without a full reorganisation.
