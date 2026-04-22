# Material Magic

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

Magic properties are part of the core `MaterialProps` record on `MaterialDef`. Every material has
`MagicalAffinity`, `MagicalConductivity`, `Stability`, and `InherentEssence` alongside the four
physical properties. These values flow into `MaterialAggregationService` to compute effective
properties per part, which in turn drive reinforcement cost, instability scaling, and quality scoring.

## Core Concepts

| Term | Definition |
|------|------------|
| **MagicalAffinity** | How receptive a material is to magic; secondary cost reduction (25% weight in efficiency formula) |
| **MagicalConductivity** | How well the material transmits magic; primary cost reduction (75% weight in efficiency formula) |
| **Stability** | Resistance to magical instability; widens heat-window tolerance in processing; 15% weight in quality score |
| **InherentEssence** | Natural magical energy in the material; contributes to processing outputs and quality |

## Where These Values Are Used

| Property | Usage |
|----------|-------|
| MagicalConductivity | `MagicalReinforcementService`: `efficiency = 1 + conductivity × 0.75 + affinity × 0.25` |
| MagicalAffinity | Same efficiency formula (25% weight) |
| Stability | `HeatWindowDef.ComputeQualityFactor(heat, stabilityBonus)` — wider window; also 15% of quality score |
| InherentEssence | `ProcessedMaterialProps` — fed into quality score and extraction outputs |

## MaterialProps Record

All 8 properties live in a single record on `MaterialDef.BaseProps`:

| Property | Type | Purpose |
|----------|------|---------|
| Density | double | Physical weight/mass |
| StructuralStrength | double | Joint tolerance contribution (20% quality weight) |
| Durability | double | Wear resistance (20% quality weight) |
| Flexibility | double | Deformation response (15% quality weight) |
| MagicalAffinity | double | Magic receptiveness (15% quality weight) |
| MagicalConductivity | double | Magic transmission (15% quality weight) |
| Stability | double | Instability resistance (15% quality weight) |
| InherentEssence | double | Natural magical energy |

## Material Aggregation (MaterialAggregationService)

When computing effective properties for a part:

1. Primary material provides the base `MaterialProps`.
2. Additional materials (if any) blend in at ≤ 35% influence (diminishing contribution).
3. MQ modifier applied via `ApplyQuality(blended, MQ, AQ, limits)` — bounded by `HardLimitsDef`.
4. Durability scaling applied: degraded parts have reduced effective properties.
5. All 8 properties (including magic ones) are affected by this pipeline.

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | All 8 material properties live in `MaterialProps` — no separate magic record |
| 2 | MagicalConductivity has 3× the reinforcement efficiency weight of MagicalAffinity |
| 3 | Additional materials can influence magic properties via blending (≤ 35% influence) |
| 4 | MQ modifiers are applied to magic properties the same as physical ones |
| 5 | Durability degradation reduces effective magic properties proportionally |

## Open Questions

| # | Question |
|---|----------|
| 1 | InherentEssence — how is it consumed or converted to lifeforce in practice? |
| 2 | Are there per-material magic category restrictions (e.g. only certain materials can be conductors)? |
| 3 | Stability bonus in processing: how is the value passed from material to HeatWindowDef? |

## Cross-References

- `MaterialDef.cs` — defines MaterialProps with all 8 properties
- `MaterialAggregationService.cs` — blends and applies quality to all properties
- `MagicalReinforcementService.cs` — uses conductivity and affinity for efficiency
- `MaterialQualityCalculator.cs` — uses stability and affinity in quality score
- `ProcessingRecipeDef.cs` / `HeatWindowDef.cs` — stability widens heat window
- docs/spec/WorldObject/Material/MaterialProperties/MaterialProperties.md — full material system
- docs/spec/Magic/MagicSystem/MagicSystem.md — conductivity/affinity model in magic flow
