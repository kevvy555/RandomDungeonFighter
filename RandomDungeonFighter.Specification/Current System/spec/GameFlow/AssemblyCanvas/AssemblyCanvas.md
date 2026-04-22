# Assembly Canvas

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Interactive visual workspace for building items from parts. Players place parts on a 2D canvas, connect them via anchor snapping, assign materials, name the item, view a live derived stats summary, and finalize the item into an `ItemInstance`.

## Core Concepts
- **IItemAssemblyService / IAssemblyQueryService:** Core services for item mutations (add/remove/move parts) and read queries (derived stats, validation state).
- **SnapBuilderFacade:** Drives snap-detection and anchor connection logic. Snap radius: 50 canvas units. `_currentSnapCandidate` holds the nearest snap target each frame.
- **IValidationService:** Validates the current assembly. Results reflected in `_statusLabel`.
- **IPartFabricationService:** Creates `PartInstance` objects from `PartAuthoringDefinition`.
- **IAssemblyAnalysisService:** Provides structural analysis (gravity stress, design load stress, headroom, reinforcement cost, instability rating).
- **CanvasElement:** Custom Nez UI element that hosts the canvas view. Handles panning, zoom (0.25–4.0×, step 0.1), drag-and-drop of parts, anchor snap visualization.
- **DerivedStatsService + MaterialAggregationService:** Instantiated locally to compute live derived stats (no DI required).
- **Summary Panel:** Large right-side panel with collapsible sections: General Info, Magic, Attributes, Quality, Weight, Encumbrance, Lifecycle, Analysis, Event Log.
- **Item Name:** `TextField` for naming the item; `_itemNameErrorLabel` surfaces validation errors.
- **Finalize:** `_finalizeBtn` calls the assembly service to produce the `ItemInstance` and invokes `_onItemComplete(item)`.

## Behaviour
1. Construction receives: `StubPartDefinitionService`, `IDefinitionStore`, `IItemAssemblyService`, `IAssemblyQueryService`, `SnapBuilderFacade`, `IValidationService`, `IPartFabricationService`, `IAssemblyAnalysisService`, `Character`, `Action<ItemInstance> onItemComplete`, `Action onBack`, `PartAuthoringDefinition initialPart`.
2. `Initialize()` builds UI (sets `_uiInitialized = true`). Creates `CanvasElement`, adds to canvas. Creates `BuilderContext` and `ValidationContext`.
3. Left panel: Category selectbox → inline part picker area (`_partPickerInlineArea`) → material inventory (`InventoryTableComponent<MaterialStack>`) with `_materialTableComponent`. Selecting a material or part configures the next placement action.
4. Right panel: summary panel with grouped collapsible sections. Section toggle via header buttons updating `_sectionCollapsed` dict.
5. Mouse interaction in canvas:
   - Left-click on empty: place selected part (calls `IPartFabricationService`, then `IItemAssemblyService.Add`).
   - Left-drag on placed part: move part (stores `_dragStartTransforms`).
   - Snap detection: nearest anchor within 50 canvas units highlighted as `_currentSnapCandidate`.
   - Right-click: context menu or deselect.
   - Middle-click + drag: pan canvas (`_isPanning`, `_panStartScreenPos`, `_panStartCanvasCenter`).
6. Scroll wheel: zoom in/out within [0.25, 4.0] at step 0.1.
7. Per-frame: updates snap candidate, refreshes summary panel labels if assembly changed, updates validation status label.
8. "Show Anchors" checkbox: toggles anchor visualization on `CanvasElement`.
9. Finalize: validates name non-empty, calls assembly service, invokes `_onItemComplete` callback with new `ItemInstance`.
10. Back: invokes `_onBack()`.

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_item` | `ItemInstance` | The item being built |
| `_builderContext` | `BuilderContext` | Assembly operation context |
| `_validationContext` | `ValidationContext` | Validation context |
| `_zoomLevel` | `float` | Canvas zoom [0.25, 4.0] |
| `_selectedPartId` | `EntityId` | Currently selected placed part |
| `_selectedMaterialStack` | `MaterialStack` | Staged material for assignment |
| `_currentSnapCandidate` | `SnapCandidate` | Nearest valid snap anchor |
| `_sectionCollapsed` | `Dictionary<string, bool>` | Collapse state of summary sections |
| `_eventLogEntries` | `List<string>` | Assembly event log (last N entries) |
| Summary labels | many `Label` | Live stat readouts per summary section |

## Rules & Constraints
- R1: Zoom clamped to [MinZoom=0.25, MaxZoom=4.0] in 0.1 steps.
- R2: Snap distance threshold is 50 canvas units. Only the nearest candidate is accepted.
- R3: `_uiInitialized` guard prevents UI operations before `Initialize()` completes.
- R4: Inherits from `Scene` (not `BaseScene`) — does not use `InitializeMenuScene()` or `CreateMenuUi()`.
- R5: Derived stats services are instantiated locally (not injected) — `DerivedStatsService` and `MaterialAggregationService`.

## Open Questions
- OQ1: Summary panel has 9 collapsible sections with ~40 label fields — update frequency (every frame vs. on-change) was not fully reviewed.
- OQ2: `SnapBuilderFacade` ownership — the scene receives it injected, implying the caller manages snap builder lifecycle.
- OQ3: `_eventLogEntries` is maintained but the maximum size / eviction policy was not reviewed.

## Cross-References
- [CraftingHub](../CraftingHub/CraftingHub.md) — parent navigation hub (Create New Item button)
- [PartLibrary](../PartLibrary/PartLibrary.md) — provides the `initialPart`
- [Crafting](../../Process/Crafting/Crafting.md) — assembly mechanics
- [ItemStructure](../../WorldObject/Item/ItemStructure/ItemStructure.md) — `ItemInstance` graph being built
- [MaterialProperties](../../WorldObject/Material/MaterialProperties/MaterialProperties.md) — materials assigned to parts
- [GameFlow overview](../README.md) — navigation map
