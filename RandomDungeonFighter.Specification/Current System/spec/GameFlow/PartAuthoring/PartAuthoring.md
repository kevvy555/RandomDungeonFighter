# Part Authoring

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Part authoring scene for building and editing custom parts in the global part library. Supports defining shape (width/height), category, sprite, anchor points (Major and Augment), and saving/deleting parts. Uses a dual-renderer approach: `DefaultRenderer` for UI canvas, `PartAuthoringRenderer` for the interactive part preview.

## Core Concepts
- **StubPartDefinitionService:** Manages the on-disk part library. Parts are loaded, edited in-memory as `PartAuthoringDefinition`, and saved back.
- **Working Part:** `_workingPart` holds the in-progress state while editing. Initialized to a default "New Part" at scene start. New/Edit/Delete operate on this working copy.
- **Anchor Placement:** Two modes via `_placementKind`: `AnchorKind.Major` or `AnchorKind.Augment`. Toggle buttons switch mode. Anchors are placed by clicking in the preview region. `_selectedAnchorIndex` tracks the active anchor.
- **Sprite Options:** Sprite paths are scanned from `Content/Images/Parts/` (or similar). `_spriteTextures` caches loaded `Texture2D` per path. `_currentSpriteTexture` is the actively rendered sprite in the preview.
- **PartAuthoringRenderer:** Custom renderer that draws the part preview (sprite + anchor points) using raw `_pixelTexture` and `Texture2D`. Runs after `DefaultRenderer`.
- **List + Detail Layout:** `ListBox<PartAuthoringDefinition>` shows all parts. Selecting a part loads it into the form fields. `ListBox<string>` for sprite selection.

## Behaviour
1. `Initialize()`: sets `ClearColor = new Color(22, 25, 30)`, creates pixel texture, calls `SetupUI()`, adds `DefaultRenderer` then `PartAuthoringRenderer`, calls `LoadSpriteOptions()`, falls back to new service if null.
2. Form fields: Name (`TextField`), Width (`TextField`), Height (`TextField`), Category (`SelectBox<string>`), Sprite (`SelectBox<string>`).
3. Anchor editing: `_anchorXField`, `_anchorYField` text fields. `_applyAnchorButton` adds/updates an anchor. `_removeAnchorButton` removes the selected anchor.
4. Mode buttons: `_majorModeButton` sets `_placementKind = Major`; `_augmentModeButton` sets `_placementKind = Augment`.
5. Save button: serializes `_workingPart` and calls `_partService.Save()` (or equivalent), then refreshes part list.
6. New button: resets `_workingPart` to defaults, sets `_isNewPart = true`.
7. Delete button: removes `_selectedPart` from service, clears selection, refreshes list.
8. Back button: invokes `_onBack()`.
9. Mouse input: `_prevMouse` tracks previous state for click detection in the preview region. Click in preview places an anchor at normalized coordinates.

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_partService` | `StubPartDefinitionService` | Part library storage |
| `_onBack` | `Action` | Return to Part Library or Crafting Hub |
| `_workingPart` | `PartAuthoringDefinition` | In-progress part being edited |
| `_selectedPart` | `PartAuthoringDefinition?` | Currently selected part from list |
| `_selectedAnchorIndex` | `int` | -1 = none selected |
| `_placementKind` | `AnchorKind` | `Major` or `Augment` |
| `_isNewPart` | `bool` | Whether working part is unsaved |
| `_spriteOptions` | `List<string>` | Available sprite paths |
| `_spriteTextures` | `Dictionary<string, Texture2D>` | Cached sprite textures |
| `_previewRect` | `Rectangle` | Screen-space bounds for preview rendering |
| `PartAuthoringDefinition` | record | Id, DisplayName, Category, DefaultWidth, DefaultHeight, Anchors, DefaultSprite, AllowedMaterialCategories |

## Rules & Constraints
- R1: `static using` of `System.Windows.Forms.VisualStyles.VisualStyleElement` is present — this is a Windows Forms dependency in the GraphicsEngine project.
- R2: Anchor position is stored as normalized (0–1) X/Y within the part bounds. `PartAuthoringRenderer` translates to screen space for display.
- R3: `_partService` null check occurs in `Initialize()` after `SetupUI()` — if null, a fresh empty service is created.
- R4: Inherits from `Scene` (not `BaseScene`) — does not use `InitializeMenuScene()` or `CreateMenuUi()`.

## Open Questions
- OQ1: `using static System.Windows.Forms.VisualStyles.VisualStyleElement` is imported but appears unused — likely a copy-paste artefact. Should be removed.
- OQ2: `LoadSpriteOptions()` implementation was not reviewed — the exact directory and pattern for sprite discovery are unknown.
- OQ3: There is no undo/redo for anchor placement.

## Cross-References
- [PartLibrary](../PartLibrary/PartLibrary.md) — library that hosts authored parts
- [AssemblyCanvas](../AssemblyCanvas/AssemblyCanvas.md) — consumes authored parts
- [Crafting](../../Process/Crafting/Crafting.md) — authored parts used in crafting
- [GameFlow overview](../README.md) — navigation map
