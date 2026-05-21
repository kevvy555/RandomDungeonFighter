# G6 - Make Character And Item Writes Atomic At Service Level

## Goal

Character and item persistence must serialize read-modify-write cycles so older state cannot overwrite newer state.

## Problem Summary

- `CharacterService.SaveCurrentCharacterAsync` uses a load-modify-save sequence across separate calls.
- Multiple GraphicsEngine call sites trigger asynchronous character saves.
- `ItemStorageService` also issues fire-and-forget writes after mutations.
- The DAL serializes file access, but not the full read-modify-write operation as one atomic unit.

## Key Impacted Files

- `../../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/CharacterService.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/ItemStorageService.cs`
- `../../../../RandomDungeonFighter.GraphicsEngine/UI/ResusableControls/InventoryPopupPanel.cs`
- `../../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/CreatureConditionEffectsController.cs`
- `../../../../RandomDungeonFighter.DAL/Storage/DesktopStorageClient.cs`

## Required Behavior Changes

- Serialize mutations at the service boundary, not only inside the file writer.
- Provide a single update primitive that wraps load, mutate, and save under one gate.
- Remove fire-and-forget persistence for player-visible state mutations.

## Implementation Plan

1. Introduce service-level write gates for character and item persistence.
2. Prefer a store `UpdateAsync` API or equivalent repository callback that executes load-mutate-save while holding a single lock.
3. Update GraphicsEngine call sites so save-triggering mutations await the service operation instead of dispatching background writes.
4. Confirm the item and character services use a consistent concurrency strategy rather than two unrelated locks.

## Design Constraints

- The gate should live in Core or DAL service layers, not in UI code.
- The solution must avoid deadlocks between character and item updates.
- This fix complements G5 and G7 but does not replace them.

## Acceptance Criteria

- Concurrent save-triggering mutations do not lose the most recent character or item state.
- Character and item persistence no longer rely on fire-and-forget behavior for state the player expects to survive.
- Repeated rapid UI actions do not produce stale file contents.

## Validation

- Add a concurrency-focused test that performs overlapping mutations and verifies the final persisted state reflects the newest completed update.