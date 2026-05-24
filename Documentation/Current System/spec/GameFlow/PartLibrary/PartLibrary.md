# Part Library

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Part Library selection scene. Players browse fabricated parts by category (Structural, Finishing, Augment), preview part details, and select a starting part to bring into the Assembly Canvas. Acts as the entry gate to item assembly.

## Core Concepts
- **StubPartDefinitionService:** Manages the in-memory + on-disk part library. Parts are loaded via `PartLibraryStorage` (JSON at `part-library.json`). `StubPartDefinitionService` is nullable — falls back to a fresh instance if null.
- **Category Tabs:** Three category filter tabs: Structural, Finishing, Augment. Clicking a tab calls `SelectCategory(PartCategory)` and refreshes `_filteredParts`.
- **Part List:** Scrollable table of parts in the selected category. Selecting a part calls `_onPartSelected(PartAuthoringDefinition)` callback immediately (or previews first — see OQ1).
- **Preview Panel:** Shows selected part's `DisplayName`, `Category`, size (`DefaultWidth × DefaultHeight`), major anchor count, and augment anchor count. A 400×400px container (`_previewVisualContainer`) reserved for a visual preview.
- **PartLibraryStorage:** JSON serialization with `AtomicFileWriter` for safe writes. Supports `AnchorAuthoringDef` with snap rotation/radius, allowed material categories, multi-child anchors.

## Behaviour
1. `Initialize()`: sets `ClearColor = new Color(30, 30, 40)`, creates pixel texture, calls `SetupUI()`, falls back to new `StubPartDefinitionService` if null, calls `RefreshFilteredParts()`.
2. UI layout: title "Part Library - Select a Starting Part" → category tabs (Structural/Finishing/Augment) → two-column content (part list scroll | preview panel) → Back button.
3. Category tab click → `SelectCategory(category)` → rebuilds `_filteredParts` from service filtered by category → re-renders part list table.
4. Part list items are `TextButton`s with font scale 2.0. Clicking calls `_onPartSelected` with the selected `PartAuthoringDefinition`.
5. Preview panel populates: title = `DisplayName`, category label, size label ("W × H"), major anchors count, augment anchors count.
6. Back button (min 200×60) invokes `_onBack()`.

### PartLibraryStorage Data Flow
- `Load()`: reads `part-library.json`, deserializes `PartLibraryDto`, maps to `PartAuthoringDefinition` records. Returns empty list if file missing.
- `Save(parts)`: serializes to `PartLibraryDto`, writes atomically via `AtomicFileWriter`.
- `GetDefaultPath()`: `AppContext.BaseDirectory/part-library.json`.

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_partService` | `StubPartDefinitionService` | Part definitions source |
| `_onPartSelected` | `Action<PartAuthoringDefinition>` | Callback when part chosen |
| `_onBack` | `Action` | Return to Crafting Hub |
| `_selectedCategory` | `PartCategory` | Default: `Structural` |
| `_selectedPart` | `PartAuthoringDefinition?` | Currently highlighted part |
| `_filteredParts` | `List<PartAuthoringDefinition>` | Category-filtered part list |
| `PartCategory` | enum | `Structural`, `Finishing`, `Augment` |
| `PartAuthoringDefinition` | record | Id, DisplayName, Category, DefaultWidth, DefaultHeight, Anchors, DefaultSprite, AllowedMaterialCategories |
| `AnchorAuthoringDef` | record | AnchorSlotId, Kind (Major/Augment), NormalizedX/Y, AllowsMultipleChildren, MaxChildren, SnapRotationDeg, SnapRadiusLocal, Label, ChildLocalSnapX/Y |

## Rules & Constraints
- R1: Part list is filtered client-side from in-memory `StubPartDefinitionService` — no server/async load.
- R2: `_partService` null check is in `Initialize()` after `SetupUI()`. If null at construction, a new empty service is created.
- R3: Preview visual container (400×400) is currently empty — no sprite render implemented yet.
- R4: Inherits from `Scene` (not `BaseScene`) — does not use `InitializeMenuScene()` or `CreateMenuUi()`.
- R5: JSON uses `AtomicFileWriter` for crash-safe saves; `AllowTrailingCommas` and `ReadCommentHandling.Skip` for lenient parsing.

## Open Questions
- OQ1: Clicking a part list button directly invokes `_onPartSelected` — there is no separate "confirm" step. If the intent is to preview first then confirm, this is a missing UX gate.
- OQ2: Preview `_previewVisualContainer` is reserved but empty — part sprite preview is not implemented.
- OQ3: `AllowedMaterialCategories` is a nullable `IReadOnlySet<MaterialCategory>` on `PartAuthoringDefinition` but is not surfaced in the preview panel.

## Cross-References
- [CraftingHub](../CraftingHub/CraftingHub.md) — parent navigation hub (Build Parts button)
- [PartAuthoring](../PartAuthoring/PartAuthoring.md) — sibling scene for designing new parts
- [AssemblyCanvas](../AssemblyCanvas/AssemblyCanvas.md) — receives selected part as starting point
- [Crafting](../../Process/Crafting/Crafting.md) — parts used in item assembly
- [GameFlow overview](../README.md) — navigation map
