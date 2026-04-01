# Core Combat

**Status:** Draft
**Last Updated:** —

## Overview
The combat system applies to all actors. Built around an 11-step per-swing pipeline orchestrated by `CombatSwingOrchestrator`.

## Core Concepts
- **Swing Pipeline:** Preconditions → Stamina drain → Damage computation → Weapon effects → Target resistance → Weapon stress → Durability wear → Instability → Cascade check → Magic tick → Result
- **Collision System:** Player↔monster, player↔corpse, monster↔monster resolution
- **Blood Splatters:** Visual feedback on hits (procedural, timed fade-out)

## Behaviour
_To be populated via code analysis of `CombatSwingOrchestrator.cs`, `CombatDamageService.cs`, `CombatTuning.cs`, `CollisionService.cs`._

## Data Model
_To be populated._

## Rules & Constraints
_To be populated._

## Cross-References
- [Weapon Mechanics](../WeaponMechanics/WeaponMechanics.md) — durability, stress, detachment
- [Effects](../Effects/Effects.md) — status effects system
- [Combat Magic](../Magic/CombatMagic.md) — magic in combat
- [Stamina / Character stats](../../Character/Character.md) — stamina resource
