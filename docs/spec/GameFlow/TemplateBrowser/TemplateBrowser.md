# Template Browser

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Scene for browsing and loading saved item assembly templates (blueprints). Two-column layout: scrollable template list on the left, detail preview panel on the right. Selecting a template previews its metadata and allows loading it into the Assembly Canvas.

## Core Concepts
- **TemplateStorageService:** In-memory storage for `ItemTemplate` objects. Templates are added/retrieved/deleted by name. Currently **not persisted to disk** — templates exist only for the process lifetime.
- **ItemTemplate:** Stores `Name`, `CreatedDate`, `ManufacturingQuality`, `AssemblyQuality`, and a list of `TemplatePart` (each with `PartDefinitionId`, position, rotation, scale, `MaterialId`, and `TemplateAnchorConnection` list).
- **TemplateBrowserScene:** Class name in code is `TemplateBrowserScene` (despite the file being named `TemplateBrowserScreen.cs`). Extends `BaseScene`.
- **Preview Panel:** Shows Name, Created date, Part count, Manufacturing Quality, Assembly Quality, and a table of parts. A "Load" button (`_loadButton`) confirms template selection.
- **Background:** `Images/UI/Backgrounds/TemplateBrowser` texture path.

## Behaviour
1. `OnStart()` calls `InitializeMenuScene()`, loads `ForgeAtlas`, calls `LoadFontStyles()`, calls `SetupUI()`.
2. Fonts loaded: `CormorantRegular_22.fnt`, `CormorantRegular_28.fnt`, `CormorantBold_48.fnt`. Failures non-fatal.
3. UI layout: title "Browse Item Templates" → 50/50 split content → Back button.
4. Left column ("Templates"): scrollable `_templateListContainer`. Each template renders as a selectable button. Clicking sets `_selectedTemplateIndex` and updates the preview panel.
5. Right column (preview): shows template metadata when selected. `_previewHintLabel` ("Select a template to preview") shown when none selected; `_previewContentTable` shown when one is selected.
6. Preview fields: Name, Created date, Parts count, Manufacturing Quality, Assembly Quality, parts list table.
7. Load button: calls `_onTemplateSelected(selectedTemplate)` callback.
8. Back button: calls `_onBack()`.
9. `_templateListContainer` initially populated with `_templateStorage.GetAllTemplates()`. Re-populated on scene load.

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_templateStorage` | `TemplateStorageService` | In-memory template store |
| `_onTemplateSelected` | `Action<ItemTemplate>` | Callback on load confirmation |
| `_onBack` | `Action` | Return to Crafting Hub |
| `_selectedTemplateIndex` | `int` | -1 = no selection |
| `ItemTemplate.Name` | `string` | Unique template identifier |
| `ItemTemplate.CreatedDate` | `DateTime` | Set by `TemplateStorageService.SaveTemplate` |
| `ItemTemplate.ManufacturingQuality` | `float` | MQ score |
| `ItemTemplate.AssemblyQuality` | `float` | AQ score |
| `ItemTemplate.Parts` | `List<TemplatePart>` | Part layout data |
| `TemplatePart.MaterialId` | `string?` | Nullable — part may have no assigned material |
| `TemplatePart.Connections` | `List<TemplateAnchorConnection>` | Anchor connectivity |

## Rules & Constraints
- R1: `TemplateStorageService` is in-memory only — no disk persistence. Templates are lost on application restart.
- R2: Template name uniqueness is enforced by `SaveTemplate` (removes any existing with the same name before adding).
- R3: All three constructor args are validated as non-null (throw `ArgumentNullException`).
- R4: Template list is populated from `GetAllTemplates()` at scene load — there is no live/reactive update.

## Open Questions
- OQ1: `TemplateStorageService` is explicitly in-memory with a comment "In a real implementation, this would persist to disk." Disk persistence is deferred.
- OQ2: The class is named `TemplateBrowserScene` but the file is `TemplateBrowserScreen.cs` — naming inconsistency.
- OQ3: There is no delete-template capability in `TemplateBrowserScene` (only `TemplateStorageService.DeleteTemplate` exists as a service method).

## Cross-References
- [CraftingHub](../CraftingHub/CraftingHub.md) — parent navigation hub (Browse Templates button)
- [AssemblyCanvas](../AssemblyCanvas/AssemblyCanvas.md) — template loaded into canvas
- [Crafting](../../Process/Crafting/Crafting.md) — templates for crafting
- [GameFlow overview](../README.md) — navigation map
