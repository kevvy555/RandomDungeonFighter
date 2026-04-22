# Item Structure

**Status:** Draft
**Last Updated:** —

## Overview
Items are constructed objects composed of parts connected via anchors. The item graph defines structure, and validation enforces rules.

## Core Concepts
- **Parts:** Individual components (`PartInstance`) with a definition (`PartDef`)
- **Connections:** Links between parts via anchors (`ConnectionInstance`)
- **Item Graph:** Tree of parts and connections defining the item's structure
- **Validation:** Graph validation ensures structural integrity

## Behaviour
_To be populated via code analysis of `ItemInstance.cs`, `PartInstance.cs`, `ConnectionInstance.cs`, `PartDef.cs`, `ItemAssemblyService.cs`, `AssemblyGraphUtils.cs`, `ValidationService.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Weapon Mechanics](../../Actor/Combat/WeaponMechanics/WeaponMechanics.md) — durability and detachment on item parts
- [Effects](../../Actor/Combat/Effects/Effects.md) — effects sourced from parts
- [Crafting](../../Process/Crafting/Crafting.md) — item assembly process
