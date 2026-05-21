# G5 - Make Item Saves Durable Before Reporting Success

## Goal

The save flow must not report success until item persistence has actually completed or failed.

## Problem Summary

- `GameSaveService.SaveAllAsync` calls `ItemStorage.FlushToDisk()`.
- `ItemStorageService.FlushToDisk` triggers a fire-and-forget save.
- Save can therefore return success while item writes are still running or have already failed with no propagated error.

## Key Impacted Files

- `../../../../RandomDungeonFighter.CoreGameEngine/Services/Persistence/GameSaveService.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/ItemStorageService.cs`
- `../../../../RandomDungeonFighter.DAL/Storage/LocalItemStore.cs`
- `../../../../RandomDungeonFighter.DAL/Storage/DesktopStorageClient.cs`

## Required Behavior Changes

- Replace fire-and-forget item flushes in the save path with an awaitable operation.
- Propagate item persistence failures back to the save result.
- Ensure logging records durable write failures instead of swallowing them.

## Implementation Plan

1. Replace `FlushToDisk()` with `FlushToDiskAsync()` on `ItemStorageService`.
2. Update `GameSaveService.SaveAllAsync` to await the item flush before returning success.
3. Update store and storage-client code so write failures surface as exceptions or explicit failure results.
4. Verify all save menu and caller paths handle the async failure path correctly.

## Design Constraints

- Do not add a legacy synchronous success path that masks failure.
- Error propagation should be explicit so the caller can inform the player that Save failed.
- This issue is about durable completion, not full transactional grouping. G6 and G7 still need separate fixes.

## Acceptance Criteria

- Item write failure causes Save to fail rather than report success.
- Save does not complete before the final item file write has finished.
- Existing successful save flows still complete normally.

## Validation

- Add a DAL or integration test that injects an item-store write failure and verifies `SaveAllAsync` reports failure.