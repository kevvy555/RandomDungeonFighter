# Processing Station

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Material processing UI. Players select raw materials from their inventory, configure processing parameters (heat, magic infusion, process type), queue materials, and execute the Stage 1 processing pipeline to transform raw materials into refined outputs.

## Core Concepts
- **IStage1ProcessingService:** Core service interface driving all processing. Scene is decoupled from implementation.
- **Inventory / Processing Queue:** Two `InventoryTableComponent<MaterialInstance>` panels. Left panel shows character inventory; right panel shows the processing queue. Materials are moved between them.
- **Process Type SelectBox:** Dropdown of available `ProcessType` enum values. Changes the recipe, heat range, required state, min tier, and modifier preview.
- **Heat Slider:** Controls `_currentHeat`. Label shows current value. Recipe defines `HeatRange` and `OptimalHeat`.
- **Magic Slider:** Controls `_currentMagic`. Affects destabilization chance and catastrophic failure chance. Labels update on change.
- **Process All Checkbox:** If checked, processes all queued materials in a batch rather than one at a time.
- **Essence Overlay:** When essence extraction is selected, a special overlay replaces the normal state panel content showing extracted essence amount.
- **MaterialAtlas:** `Content/Images/UI/MaterialAtlas.atlas` loaded for material icons. Load failures are non-fatal.
- **Debug Visualization:** `DebugVisualizationConfig` + `Dictionary<string, Table>` debug tables and an overlay label are part of the scene structure.

## Behaviour
1. `OnStart()` initializes processing service (falls back to `Stage1ProcessingService` if null), loads game definitions (seeds if empty/outdated), loads `ForgeAtlas` and `MaterialAtlas`, initializes debug config, loads fonts (22/28/48pt Cormorant), then builds UI.
2. Material selection: clicking a material in inventory sets `_selectedMaterialInstance` and `_selectedMaterialId`. State detail labels update (Name, Tier, Qty, State, Flexibility, Purity, Stability, Density, Strength, Durability, Essence, Magic Affinity/Conductivity).
3. Process type selection updates recipe labels (heat range, optimal heat, required state, min tier, potential modifiers).
4. Magic slider updates destabilization and catastrophic chance labels.
5. Queue management: add selected material to queue, remove from queue.
6. Process button: executes `IStage1ProcessingService` with current input, recipe, heat, magic. Stores `Stage1ProcessResult` as `_lastProcessingResult`. Updates output image panels (primary, waste, byproduct).
7. Essence extraction: toggling essence process type shows `_essenceOverlay`, hides normal content.

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_processingService` | `IStage1ProcessingService` | Core processing pipeline |
| `_defs` | `IDefinitionStore` | Material and recipe definitions |
| `_character` | `Character` | Owner of the material inventory |
| `_materialInventory` | `List<MaterialInstance>` | All materials with full properties |
| `_processingQueue` | `List<MaterialInstance>` | Materials staged for processing |
| `_selectedMaterialInstance` | `MaterialInstance` | Currently selected material |
| `_currentHeat` | `double` | Heat slider value |
| `_currentMagic` | `double` | Magic slider value |
| `_currentRecipe` | `ProcessingRecipeDef` | Active recipe definition |
| `_lastProcessingResult` | `Stage1ProcessResult` | Result of last processing run |
| `_showingEssenceOverlay` | `bool` | Whether essence overlay is active |

## Rules & Constraints
- R1: If `IDefinitionStore` is null at construction, `OnStart()` loads from `GameDefinitionsStorage.GetDefaultPath()` and seeds if empty or recipe count is below seed doc.
- R2: If `IStage1ProcessingService` is null at construction, falls back to `new Stage1ProcessingService()`.
- R3: `ProcessAllCheckbox` enables batch processing; combining purity errors surfaced via `_combinePurityErrorLabel`.
- R4: Image panels (`ImagePanel`) display: selected input, primary output, waste output, byproduct output. A large preview panel (`_largeImagePanel`) shows detail.

## Open Questions
- OQ1: `_characterService` is accepted as a nullable parameter — it is unclear what functionality depends on it vs. what depends on `_character` alone.
- OQ2: Debug visualization is embedded in the production scene (`_debugConfig`, `_debugTables`, `_debugOverlayLabel`) — no debug/release conditional compilation guard.
- OQ3: `_combinePurityErrorLabel` is visible but the exact conditions triggering purity errors when combining materials in a batch were not fully reviewed.

## Cross-References
- [CraftingHub](../CraftingHub/CraftingHub.md) — parent navigation hub
- [Processing](../../Process/Processing/Processing.md) — processing mechanics and recipes
- [MaterialProperties](../../WorldObject/Material/MaterialProperties/MaterialProperties.md) — material state properties displayed
- [MaterialMagic](../../WorldObject/Material/Magic/MaterialMagic.md) — magic slider and essence extraction
- [GameFlow overview](../README.md) — navigation map
