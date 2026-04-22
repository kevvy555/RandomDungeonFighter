# Forge

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Forge scene with a three-column panel layout over a full-screen background image. Currently renders the structural chrome (three bordered columns, back button) but contains placeholder content — the forge fabrication functionality is not yet implemented.

## Core Concepts
- **Three-Column Layout:** Three equal-height panels side by side, each backed by a 9-slice `ColumnBorder` sprite from `ForgeAtlas` (108/108 insets horizontal, 92/92 insets vertical). Falls back to `Color(0,0,0,180)` if atlas unavailable.
- **Background Image:** `Content/Images/UI/Forge` texture fills the entire screen using `Scaling.Fill`, `Align.Center`. Drawn in a separate background layer before the column table.
- **Responsive Layout:** `Update()` detects screen size changes and calls `ApplyDesignResolution()` + `ApplyResponsiveLayout()` to refit columns.
- **Back Button:** `AtlasTextButton` with text "Back to Workshop" using `CormorantBold_36.fnt`. Fixed at bottom center with 20px padding. Calls `_onBack()`.
- **Font:** `CormorantBold_36.fnt` loaded for back button; fallback graceful if load fails.

## Behaviour
1. `Initialize()`: calls `InitializeMenuScene()`, loads background texture (`Images/UI/Forge`), loads `ForgeAtlas`, loads `CormorantBold_36.fnt`, calls `SetupUI()`.
2. `SetupUI()`: creates `UICanvas`, adds background image layer, creates main table with `Pad(80)` on all sides.
3. Content table with three columns, each wrapped in `CreateColumn(skin, border)`.
4. Main table row break → back button added centered with 20px pad.
5. `ApplyResponsiveLayout()` adjusts column cell sizes relative to screen dimensions.
6. Each column currently contains a single empty `Label(" ")` as placeholder.
7. `Update()`: compares `Screen.Width/Height` to `_lastScreenSize`; if changed, re-applies design resolution and responsive layout.

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_onBack` | `Action` | Return to Crafting Hub |
| `_backgroundTexture` | `Texture2D` | Background image |
| `_forgeAtlas` | `SpriteAtlas` | Atlas for column border 9-slice |
| `_buttonFont` | `BitmapFont` | CormorantBold_36 for back button |
| `_leftColumnCell`, `_centerColumnCell`, `_rightColumnCell` | `Cell` | Column layout cells |
| `_backButtonCell` | `Cell` | Back button cell |
| `_lastScreenSize` | `Point` | Tracks last screen size for responsive layout |

## Rules & Constraints
- R1: All asset loads (background, atlas, font) are individually try/caught — failures are non-fatal.
- R2: Column border 9-slice uses insets: 108, 108 (top/bottom), 92, 92 (left/right).
- R3: `NinePatchDrawable` construction failure falls back to semi-transparent black background per column.
- R4: Main table padding is 80px on all sides.

## Open Questions
- OQ1: All three columns contain only placeholder content (`Label(" ")`). Forge fabrication functionality (material selection, recipe display, fabrication button) is **not yet implemented**.
- OQ2: The `ColumnBorder` 9-slice has inconsistent inset values (108 vs 92) — this may cause visual asymmetry depending on the atlas design.

## Cross-References
- [CraftingHub](../CraftingHub/CraftingHub.md) — parent navigation hub
- [Crafting](../../Process/Crafting/Crafting.md) — fabrication mechanics (to be implemented)
- [MaterialProperties](../../WorldObject/Material/MaterialProperties/MaterialProperties.md) — materials used in fabrication
- [GameFlow overview](../README.md) — navigation map
