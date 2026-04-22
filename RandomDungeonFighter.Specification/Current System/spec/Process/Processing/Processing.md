# Processing

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

`Stage1ProcessingService` transforms `MaterialInstance` inputs into refined outputs using
data-driven `ProcessingRecipeDef` and `ProcessingStationDef`. Five process types are supported:
Mechanical, Thermal, Purification, Stabilisation, and Extraction. Optional magic augmentation
adds a catastrophic failure risk. Outputs can be per-item or combined (multi-input merge mode).
Quality is computed deterministically by `MaterialQualityCalculator` — no stored MQ on output.

## Core Concepts

| Term | Definition |
|------|------------|
| **Stage1ProcessingService** | Main processing entry point; dispatches by ProcessType |
| **ProcessingRecipeDef** | Author-defined recipe: input material, process type, output spec, heat window |
| **ProcessingStationDef** | Station: supported process types, efficiency multiplier, heat capacity, magic params |
| **ProcessType** | Mechanical / Thermal / Purification / Stabilisation / Extraction |
| **MaterialState** | Raw → Processed → Refined (progression) |
| **ProcessingTag** | Flags: Warped, Stabilized, Purified, Waste |
| **CombineOutputs** | When true: each input processed individually, outputs merged by group |
| **MagicAugmentationAmount** | If > 0, a catastrophic failure risk is computed before processing |
| **HeatWindowDef** | H_min / H_opt / H_max for Thermal/Purification; quality degrades quadratically from H_opt |
| **MaterialQualityCalculator** | Computes 0–1 quality score from 6 material properties (weighted sum) |

## Processing Flow

1. Validate request (purity 0–1, yield > 0, quantity > 0, station supports process type).
2. Resolve recipe from `RecipeId`.
3. Compute magic params from station + recipe.
4. If `MagicAugmentationAmount > 0`: compute catastrophic risk; roll — if triggered, return `CatastrophicFailure` result.
5. Dispatch to process-type handler.
6. In `CombineOutputs` mode: run steps 1–5 per input, then merge Primary / Waste / Byproduct groups.

## Process Types

| Type | Key Behaviour |
|------|--------------|
| Mechanical | Grinding/crushing; quantity multiplier; may produce waste output |
| Thermal | Heat-window quality curve; underheat = failure; overheat = failure |
| Purification | Heat-window + purity improvement; Purified tag applied on success |
| Stabilisation | Reduces WarpedSeverity; Stabilized tag applied on success |
| Extraction | Extracts essence/magic component; bypasses magic risk path |

## Quality Score Formula (MaterialQualityCalculator)

Weights (default): StructuralStrength 20%, Durability 20%, Flexibility 15%, MagicalAffinity 15%, MagicalConductivity 15%, Stability 15%.
Each property normalised to 0–1 against a fixed max (100 for all). Weighted sum clamped to [0, 1].
Grades: Excellent (≥0.8), Good (≥0.6), Average (≥0.4), Poor (≥0.2), Terrible (<0.2).

## Heat Window Quality (HeatWindowDef)

- `ComputeQualityFactor(heat, stabilityBonus)`: 1.0 at H_opt, 0 at H_min/H_max.
- Degradation is quadratic: `1 - normalizedDistance²`.
- Stability bonus widens effective window: `effectiveDistance = normalized × (1 - stabilityBonus × 0.5)`.

## Data Model

### MaterialInstance (processing primitive)

| Field | Type | Purpose |
|-------|------|---------|
| MaterialId | DefinitionId | Material species |
| State | MaterialState | Raw / Processed / Refined |
| Quantity | double | Amount |
| Purity | double | 0–1 quality indicator |
| ProcessedTier | int | Processing depth (0 = raw) |
| Tags | ProcessingTag | Warped / Stabilized / Purified / Waste flags |
| EffectiveProps | ProcessedMaterialProps | 8 computed properties after processing |
| WarpedSeverity | double? | 0–1 warp severity (null = not warped) |
| Yield | double | 0–1 yield factor (display-only: High/Medium/Low) |

### ProcessingStationDef

| Field | Default | Purpose |
|-------|---------|---------|
| SupportedProcessTypes | — | Which process types this station can run |
| BaseEfficiencyMultiplier | 1.0 | Scales output quantity |
| MaxHeatCapacity | 1000.0 | Maximum heat the station can sustain |
| MagicParams | — | Catastrophic risk params for magic augmentation |

## Rules & Constraints

| # | Rule |
|---|------|
| 1 | No stored MQ on output — quality is always computed from effective properties |
| 2 | Magic augmentation with amount > 0 rolls catastrophic failure before processing |
| 3 | Thermal and Purification processes require heat within [H_min, H_max] or they fail |
| 4 | Purity must be 0–1 and quantity > 0 or validation fails |
| 5 | In CombineOutputs mode each input is processed independently; outputs merged by group |
| 6 | WarpedSeverity, if present, must be 0–1 |
| 7 | Extraction bypasses the magic risk computation path |

## Open Questions

| # | Question |
|---|----------|
| 1 | `ProcessingRecipeDef` fields beyond `ProcessType` not fully read — what are the complete output specs? |
| 2 | `MagicAugmentationParams.ComputeCatastrophicRisk` formula — what inputs drive it? |
| 3 | Stage 2+ processing — planned but not implemented? |

## Cross-References

- `Stage1ProcessingService.cs` — main processing logic
- `ProcessingRecipeDef.cs` — recipe definition
- `ProcessingStationDef.cs` — station definition
- `MaterialQualityCalculator.cs` — quality score computation
- docs/spec/WorldObject/Material/MaterialProperties/MaterialProperties.md — material properties processed
- docs/spec/Location/Mining/Mining.md — source of raw MaterialInstances
- docs/spec/Process/Crafting/Crafting.md — crafting uses processed materials
