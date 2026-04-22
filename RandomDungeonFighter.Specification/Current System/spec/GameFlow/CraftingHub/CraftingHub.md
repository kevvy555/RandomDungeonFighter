# Crafting Hub

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Navigation hub for the crafting workshop. A single menu screen with large buttons routing to five sub-systems: assembly canvas, template browser, processing station, part library/authoring, and forge.

## Core Concepts
- **Hub-and-Spoke Layout:** `CraftingHubScene` is purely navigational — no crafting logic lives here. All five buttons delegate to injected `Action` callbacks.
- **Instruction Text:** An inline label explains each destination: Create New Item, Browse Templates, Manage Materials, Build Parts, Forge.
- **ForgeAtlas Styling:** All buttons use `AtlasTextButton` cloned from a base style; minimum size 600×100px per button.

## Behaviour
1. `OnStart()` calls `InitializeMenuScene()`, loads `ForgeAtlas`, calls `SetupUI()`.
2. UI layout: full-screen table, 50px top padding → "CRAFTING WORKSHOP" title (FontScale 3.0) → five navigation buttons → instruction label → "Back" button.
3. Button routing:
   - **Create New Item** → `_onCreateNewItem()` (Assembly Canvas)
   - **Browse Templates** → `_onBrowseTemplates()` (Template Browser)
   - **Manage Materials** → `_onManageMaterials()` (Processing Station)
   - **Build Parts** → `_onBuildParts()` (Part Library → Part Authoring)
   - **Forge** → `_onForge()` (Forge Scene)
4. Instruction label (FontScale 1.5) describes each option inline below the buttons.
5. "Back" button (min 200×80) invokes `_onBack()`.
6. "Create New Item" button click logs `"Create New Item button clicked"` via `Debug.Log`.

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_onCreateNewItem` | `Action` | Navigate to Assembly Canvas |
| `_onBrowseTemplates` | `Action` | Navigate to Template Browser |
| `_onManageMaterials` | `Action` | Navigate to Processing Station |
| `_onBuildParts` | `Action` | Navigate to Part Library |
| `_onForge` | `Action` | Navigate to Forge |
| `_onBack` | `Action` | Return to Main Menu |
| `_forgeAtlas` | `SpriteAtlas` | ForgeAtlas for button styling |

## Rules & Constraints
- R1: All five sub-system buttons have minimum width 600px and height 100px.
- R2: Back button is 200×80px minimum.
- R3: Hub scene contains no crafting state; all navigation is pure callback delegation.

## Open Questions
- OQ1: "Manage Materials" routes to the Processing Station, but the label says "Process raw materials, refine, and extract essence" — the broader label suggests more material management features beyond what `ProcessingScene` currently provides.

## Cross-References
- [AssemblyCanvas](../AssemblyCanvas/AssemblyCanvas.md) — Create New Item destination
- [TemplateBrowser](../TemplateBrowser/TemplateBrowser.md) — Browse Templates destination
- [ProcessingStation](../ProcessingStation/ProcessingStation.md) — Manage Materials destination
- [PartLibrary](../PartLibrary/PartLibrary.md) — Build Parts destination
- [Forge](../Forge/Forge.md) — Forge destination
- [Crafting](../../Process/Crafting/Crafting.md) — crafting mechanics
- [GameFlow overview](../README.md) — navigation map
