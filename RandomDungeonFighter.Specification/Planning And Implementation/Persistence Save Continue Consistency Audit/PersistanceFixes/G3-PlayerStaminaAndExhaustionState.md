# G3 - Persist Player Stamina And Exhaustion State

## Goal

Continue must restore the player's stamina pool, stamina cap, regen rate, and exhaustion debt exactly as they were at save time.

## Problem Summary

- `CharacterDto` already contains `StaminaDto`.
- `DtoMapping_Character` never writes or restores that DTO.
- The live player state inherits stamina and exhaustion fields from `CreatureEntity`.
- Continue can therefore restore health and inventory but still reset fatigue-related state.

## Key Impacted Files

- `../../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Dto/CharacterDto.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Dto/StaminaDto.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Mapping/DtoMapping_Character.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Physical/CreatureEntity.cs`

## Required Data Model Changes

- Verify `StaminaDto` covers the full live model.
- If missing, extend it to include:
  - current stamina,
  - maximum stamina,
  - stamina regen per second,
  - exhaustion debt.

## Implementation Plan

1. Update `DtoMapping_Character` save mapping to populate `StaminaDto`.
2. Update load mapping to restore the live stamina and exhaustion fields.
3. Confirm all player-creation paths initialize stamina fields consistently so load does not get overwritten by default setup afterward.
4. Add mapping tests for null or absent stamina payloads if backward compatibility is required.

## Design Constraints

- This is a Core-only mapping fix. It should not require GraphicsEngine-specific logic.
- The save format should stay tolerant of older data that lacks newly added stamina fields.

## Acceptance Criteria

- Saving after stamina drain restores the same `StaminaCurrent` value.
- Saving with active exhaustion debt restores the same debt.
- Loading an older save without full stamina data still succeeds with sensible defaults.

## Validation

- Add a round-trip test that drains stamina, builds exhaustion debt, saves, reloads, and compares all persisted stamina fields.