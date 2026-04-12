# Mining

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

`MiningYieldService` converts a successful `MineVoxelResult` into a raw `MaterialInstance`
that can be added to inventory or fed into the processing pipeline. Material identity is
determined by `MaterialResolver` from voxel position + `BodyMaterialProfile`. Purity and yield
are derived deterministically from a spatial hash of deposit region coordinates — all voxels
in the same 8×8×8 region share the same purity and yield values.

## Core Concepts

| Term | Definition |
|------|------------|
| **MineVoxelResult** | Result of a mining swing: Success flag, MaterialId, AbsX/Y/Z |
| **MiningYieldService** | Converts MineVoxelResult → MaterialInstance using defs for material ranges |
| **MaterialResolver** | Maps (absX, absY, absZ) → DefinitionId using BodyMaterialProfile depth bands |
| **Deposit Region** | 8×8×8 voxel grid cell (coordinates >> 3) — shares purity/yield within region |
| **Purity** | Deterministic hash [0, 1); mapped to [MinRawPurity, MaxRawPurity]; default 0.3–1.0 |
| **Yield** | Deterministic hash [0, 1); mapped to [MinYield, MaxYield]; default 0.01–1.0 |
| **YieldPerVoxel** | Fixed at 1.0 — quantity of material per mined voxel |
| **EstimatedYieldGrade** | Display-only: High ≥ 0.67, Medium ≥ 0.34, Low < 0.34 |

## MaterialResolver

Resolves material for a voxel at (absX, absY, absZ):

1. Compute `depthFraction = distance from sphere surface / radius` (0 = surface, 1 = centre).
2. Walk `BodyMaterialProfile.DepthBands` to find matching band.
3. Within band, test each `VeinEntry` via Worley-noise-like 3×3×3 cell neighbourhood:
   - Divide world into coarse grid of `CellSize` tiles.
   - For each neighbouring cell: hash to decide if vein center spawns and its radius.
   - Radius follows inverse-power distribution; rarity scales spawn probability.
4. If inside a vein clump: return vein `MaterialId`.
5. If no vein: return band `PrimaryMaterialId`.
6. If no band: return `profile.DefaultMaterialId` (mat_granite).

## MiningYieldService — Yield Computation

```
regionX = absX >> 3   (8-voxel deposit region)
regionY = absY >> 3
regionZ = absZ >> 3

purity = DeriveNormalisedHash(regionX, regionY, regionZ, seed=7919)
purity = purityRange.Min + purity × (purityRange.Max - purityRange.Min)
purity = round(purity, 2)

yield  = DeriveNormalisedHash(regionX, regionY, regionZ, seed=6271)
yield  = yieldRange.Min + yield × (yieldRange.Max - yieldRange.Min)
yield  = round(yield × 100) / 100
```

Hash uses 64-bit Murmur-like mixing (XOR-shift chains), normalised to `[0, 1)`.

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | Purity and yield are deterministic — same voxel always produces same values |
| 2 | All voxels in the same 8×8×8 deposit region share purity and yield values |
| 3 | Per-material `MiningPurityRange` and `MiningYieldRange` override service defaults |
| 4 | Service defaults: purity 0.3–1.0; yield 0.01–1.0 |
| 5 | YieldPerVoxel = 1.0 (fixed); Quantity of output MaterialInstance = 1.0 |
| 6 | Returns null if MineVoxelResult.Success = false or MaterialId is unknown |
| 7 | Exact yield value is hidden from player; only grade (High/Medium/Low) is displayed |

## Open Questions

| # | Question |
|---|----------|
| 1 | Where is ore resistance computed (`CombatDamageService.ComputeOreResistance`)? Not read in this pass. |
| 2 | How does the mined MaterialInstance enter the player's inventory — what is the pickup flow? |
| 3 | Is there a mining tool requirement (weapon type, material hardness) checked before yield? |

## Cross-References

- `MiningYieldService.cs` — yield computation
- `MaterialResolver.cs` — material identity from voxel position
- `BodyMaterialProfile.cs` — depth-banded material layout
- docs/spec/WorldObject/Material/MaterialProperties/MaterialProperties.md — material definitions
- docs/spec/Location/World/World.md — CelestialBodyState voxel geometry modified by mining
- docs/spec/Process/Processing/Processing.md — raw MaterialInstance fed into processing pipeline
