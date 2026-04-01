# Processing

**Status:** Draft
**Last Updated:** —

## Overview
Transforming raw materials into refined ones through processing stations. Currently implements Stage 1 (basic material processing).

## Core Concepts
- **Stage 1 Processing:** Deterministic material transformation with optional magic augmentation
- **Recipes:** `ProcessingRecipeDef` — defines input/output/process type
- **Stations:** `ProcessingStationDef` — provides capabilities, heat capacity, efficiency
- **Process Types:** Smelting, grinding, etc. (`ProcessType` enum)
- **Material States:** Raw → Processed → Refined (`MaterialState` enum)
- **Quality:** Computed from input purity, station efficiency, and recipe parameters

## Behaviour
_To be populated via code analysis of `Stage1ProcessingService.cs`, `ProcessingRecipeDef.cs`, `ProcessingStationDef.cs`, `MaterialQualityCalculator.cs`, `MaterialInstanceAdapter.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Material Properties](../../WorldObject/Material/MaterialProperties/MaterialProperties.md) — materials being processed
- [Mining](../../Location/Mining/Mining.md) — source of raw materials
- [GameFlow/ProcessingStation](../../GameFlow/ProcessingStation/ProcessingStation.md) — UI for processing
