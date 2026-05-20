# Item visual rendering — HEAD vs refactor parity

## Reference weapon fixture

Standard two-part iron sword used in automated parity tests:

| Part | DefinitionId | Transform (m) | Material |
|------|----------------|---------------|----------|
| Root (handle) | `struct_handle` | (0, 0, 0) | `mat_iron` |
| Finishing (blade) | `finish_blade_short` | (0, 0.3, 0) | `mat_iron` |

See `ItemAssemblyTestFixture` in `RandomDungeonFighter.GraphicsEngine.Tests`.

## Behavioral parity matrix

| Behavior | HEAD (`ItemRenderer` committed) | Target (refactor) | Status |
|----------|--------------------------------|-------------------|--------|
| Union AABB layout | Inline in `RenderItem` | `WeaponAssemblyBounds` + `ItemAssemblyLayout` | Aligned via `ItemPartDisplayExtents` |
| Part width/height | `part.Width * Scale` | Same, with def fallback when zero | Fixed |
| Per-part rotation in bake | `part.Transform.RotationDeg` | `PartLayoutEntry.RotationDeg` | Same |
| Held hand rotation | `CreatureLimbRenderer` / `TextureLimbDrawStrategy` | Unchanged (not in ItemRenderer) | N/A |
| Structural texture | Material swatch path | `ItemPartFlatSpritePathResolver` | Same |
| Finishing texture | `FinishingTextureMap` + sticky assignment | `VisualVariants` + session-stable resolver cache | Fixed |
| Draw order | Dictionary iteration (undefined) | Structural → Finishing → Augment | Improved |
| Bake size (held) | 128 | 1024 master; display scales via `DrawHeldItem` | By design |
| Bake size (floor) | 64 | 1024 master; scaled at draw rect | By design |
| Grip pivot | `WeaponAssemblyLayout` @ RT size | Same formulas @ 1024 | Must use `defs` in bounds |
| Cache invalidation | Per-caller RT + part count | `ItemVisualCacheKey` hash | Replaced |

## Architecture (target)

```
Core: ItemPartDisplayExtents, WeaponAssemblyBounds, ItemPartFlatSpritePathResolver, WeaponAssemblyLayout
GraphicsEngine/Items: ItemContentTextureCache, ItemPartSpriteResolver, ItemAssemblyLayout, ItemRenderer (baker), ItemVisualCacheService
Callers: DungeonTileRenderer, FloorDropRenderer, MonsterRenderer, InventoryPopupPanel
```

## Acceptance

Multi-part weapon on held, floor, monster, and inventory surfaces shows all parts at correct relative scale; grip pivot correct; no missing-texture placeholder when definitions exist.
