# Material Properties

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

Materials are defined by `MaterialDef` records, each with a `MaterialProps` of 8 properties,
a category, rarity, mining stat ranges, map colour, and icon. `MaterialAggregationService`
computes effective properties per part by blending a primary material with optional additionals,
applying MQ/AQ quality modifiers, and scaling for durability degradation. All 8 properties
participate in the same quality and combat pipelines.

## Core Concepts

| Term | Definition |
|------|------------|
| **MaterialDef** | Data definition: Id, DisplayName, BaseProps, Category, MapColor, mining ranges, WorldRarity |
| **MaterialProps** | 8 base property values: physical (4) + magical (4) |
| **MaterialCategory** | Raw / Processed / Refined (progression category) |
| **WorldRarity** | 0 = never spawns; 1 = common; higher = rarer vein occurrence |
| **MiningPurityRange** | Per-material override for purity roll (0–1); null = service default (0.3–1.0) |
| **MiningYieldRange** | Per-material override for yield roll (0–1); null = service default (0.01–1.0) |
| **MapColor** | Packed ARGB uint for 2D tile map rendering |
| **MaterialAggregationService** | Blends primary + additionals, applies MQ/AQ, applies durability scaling |

## MaterialDef Fields

| Field | Type | Default | Purpose |
|-------|------|---------|---------|
| Id | DefinitionId | — | Unique key |
| DisplayName | string | — | Human-readable name |
| BaseProps | MaterialProps | — | 8 base property values |
| Category | MaterialCategory | Raw | Raw / Processed / Refined |
| IconPath | string? | null | UI sprite path |
| MapColor | uint | 0 | Packed ARGB (0 = use default) |
| MiningPurityRange | MiningStatRange? | null | Purity min/max override |
| MiningYieldRange | MiningStatRange? | null | Yield min/max override |
| WorldRarity | float | 1.0 | Vein occurrence frequency |

## MaterialProps — 8 Properties

| Property | Physical/Magical | Key Usage |
|----------|-----------------|-----------|
| Density | Physical | Mass calculation, handling demand |
| StructuralStrength | Physical | Joint tolerance (20% quality weight) |
| Durability | Physical | Wear resistance (20% quality weight) |
| Flexibility | Physical | Deformation (15% quality weight) |
| MagicalAffinity | Magical | Reinforcement efficiency (25% weight), quality (15%) |
| MagicalConductivity | Magical | Reinforcement efficiency (75% weight), quality (15%) |
| Stability | Magical | Heat window bonus, quality (15%) |
| InherentEssence | Magical | Extraction output, quality |

## MaterialAggregationService

### AggregateForPart

1. Resolve primary material from `part.MaterialId`.
2. Blend with additional materials (if any): max 35% influence, weighted by quantity, ordered by MaterialId for determinism.
3. Apply MQ/AQ quality modifiers via `ApplyQuality(blended, MQ, AQ, limits)` — bounded by `HardLimitsDef`.
4. Apply durability scaling: degraded durability reduces all effective properties.
5. Return `AggregatedMaterialResult(primaryId, effectiveProps)`.

### AggregateForMaterialProcessing

- Output material provides the base props.
- Input materials blend in as additionals (for refining/alloying).
- No AQ in raw processing (AQ = 0).

## Default Earth-like Material Profile (BodyMaterialProfile.CreateDefault)

| Depth Band | Primary Material | Vein Materials |
|-----------|-----------------|----------------|
| 0–5% | mat_dirt | mat_gravel, mat_clay |
| 5–20% | mat_sandstone | mat_coal, mat_copper_ore |
| 20–50% | mat_limestone | mat_iron_ore, mat_copper_ore |
| 50–80% | mat_granite | mat_iron_ore, mat_gold_ore, mat_basalt |
| 80–100% | mat_basalt | mat_obsidian_ore, mat_gold_ore |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | All 8 properties are affected equally by MQ/AQ quality modifiers |
| 2 | Additional materials contribute max 35% blend influence (diminishing returns) |
| 3 | Blend ordering is deterministic: additionals sorted by MaterialId string |
| 4 | WorldRarity = 0 means material never generates in the world |
| 5 | MiningPurityRange and MiningYieldRange null → service-wide defaults applied |
| 6 | MapColor = 0 means use a default colour for rendering |

## Open Questions

| # | Question |
|---|----------|
| 1 | How are the quality modifier curves in `ApplyQuality` shaped — linear, diminishing returns? |
| 2 | Is there a maximum number of additional materials that can be blended? |

## Cross-References

- `MaterialDef.cs` — material definition record
- `MaterialAggregationService.cs` — effective property computation
- docs/spec/WorldObject/Material/Magic/MaterialMagic.md — magic property details
- docs/spec/Location/Mining/Mining.md — purity/yield used at extraction
- docs/spec/Process/Processing/Processing.md — material transformed through processing
- docs/spec/Process/Crafting/Crafting.md — material used for part fabrication
