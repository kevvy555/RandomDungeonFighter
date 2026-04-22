# Lifeforce

**Status:** Draft
**Last Updated:** —

## Overview
Lifeforce is the core magical energy resource. Actors possess it, drain it to power magic, and regenerate it by consuming Essence extracted from materials.

## Core Concepts
- **Lifeforce:** Current / Max / RegenPerSecond — magical energy pool
- **Essence:** Extracted from materials, consumed to regenerate lifeforce
- **Drain:** Expended when using magic abilities or effects
- **Depletion:** When lifeforce reaches zero, magic abilities are unavailable

## Behaviour
_To be populated via code analysis of `LifeforceService.cs`, `Character.RegenerateLifeforceFromEssence()`, `LifeforceModels.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Character](../../Actor/Character/Character.md) — lifeforce as a character resource
- [Combat Magic](../../Actor/Combat/Magic/CombatMagic.md) — lifeforce consumed in combat
- [Material Magic](../../WorldObject/Material/Magic/MaterialMagic.md) — essence from materials
