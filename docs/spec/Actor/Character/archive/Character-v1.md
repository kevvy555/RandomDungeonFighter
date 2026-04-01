# Character

**Status:** Draft
**Last Updated:** —

## Overview
Characters are non-AI player-controlled actors. They represent the player's avatar in the game world.

## Core Concepts
- **Races:** Elf, Human, Dwarf
- **Classes:** Wizard, Warrior
- **Kind:** Player (distinguishes from Monster/Agent kind)

## Behaviour
_To be populated via code analysis of `Character.cs`, `CharacterService.cs`, `CharacterMovement.cs`, `CharacterSelectionController.cs`._

## Data Model
- Health / MaxHealth / HealthRegenPerSecond
- Lifeforce (Current, Max, RegenPerSecond) — magical energy
- Stamina (Current, Max, RegenPerSecond)
- Essence — extracted from materials, fuels lifeforce regen
- Stats: Strength, Dexterity, Intelligence, CraftingSkill
- Encumbrance: CurrentCarryMass / MaxCarryMass
- Vision: VisionRange, VisionArcDegrees, FacingAngle
- Body material: BodyMaterialId (surface hardness for combat)
- IsDead flag (permadeath — dead characters cannot be set active)

## Rules & Constraints
_To be populated._

## Cross-References
- [Inventory](../Inventory/Inventory.md) — character inventory and equipment
- [Combat](../Combat/CoreCombat/CoreCombat.md) — combat mechanics
- [Magic / Lifeforce](../../Magic/Lifeforce/Lifeforce.md) — lifeforce resource system
