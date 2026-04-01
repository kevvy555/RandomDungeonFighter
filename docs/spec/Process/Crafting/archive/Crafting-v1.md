# Crafting

**Status:** Draft
**Last Updated:** —

## Overview
Building items from parts. Covers part fabrication, item assembly on the canvas, snap building, and templates.

## Core Concepts
- **Part Fabrication:** Creating individual parts from materials (`PartFabricationService`)
- **Item Assembly:** Connecting parts into complete items (`ItemAssemblyService`)
- **Snap Builder:** Visual/assisted part placement (`SnapBuilderFacade`)
- **Templates:** Saved assembly blueprints for reuse

## Behaviour
_To be populated via code analysis of `PartFabricationService.cs`, `ItemAssemblyService.cs`, `SnapBuilderFacade.cs`, `BuilderContext.cs`, `AssemblyGraphUtils.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Item Structure](../../WorldObject/Item/ItemStructure/ItemStructure.md) — the items being assembled
- [Material Properties](../../WorldObject/Material/MaterialProperties/MaterialProperties.md) — materials used in fabrication
- [GameFlow/AssemblyCanvas](../../GameFlow/AssemblyCanvas/AssemblyCanvas.md) — UI for assembly
- [GameFlow/PartAuthoring](../../GameFlow/PartAuthoring/PartAuthoring.md) — UI for part creation
