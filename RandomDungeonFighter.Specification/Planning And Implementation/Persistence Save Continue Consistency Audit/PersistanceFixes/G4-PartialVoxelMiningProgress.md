# G4 - Persist Partial Voxel Mining Progress

## Goal

Continue must preserve in-progress mining damage for voxels that have been partially mined but not yet fully broken.

## Problem Summary

- Fully removed dig geometry is persisted.
- Partial mining progress lives only in `_voxelHp` and `_voxelPendingRemovedVolume` inside `GameSessionController`.
- Saving before a voxel breaks loses all in-progress mining work.

## Key Impacted Files

- `../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/World/Regions/CelestialBodyState.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Models/WorldSaveDocument.cs`

## Required Data Model Changes

- Move partial voxel state into a persistent Core world model instead of controller-owned dictionaries.
- Persist enough per-voxel information to resume mining accurately, likely including:
  - voxel coordinate,
  - remaining hp or accumulated damage,
  - pending removed volume if that value affects the break threshold or material yield.

## Implementation Plan

1. Introduce a world-state container for partial voxel damage on `CelestialBodyState` or an adjacent world persistence model.
2. Refactor `GameSessionController` so runtime mining updates mutate that world-owned state rather than controller-private dictionaries.
3. Extend `SaveGameSerializer` and `WorldSaveDocument` to serialize and restore the new collection.
4. Rehydrate the partial mining state before mining resumes after Continue.

## Design Constraints

- Mining progress should remain world state, not scene state.
- The chosen data structure must avoid excessive save bloat for untouched worlds.
- Restoration must not re-break voxels or double-apply removed volume during load.

## Acceptance Criteria

- A partially mined voxel retains its progress after Save and Continue.
- A fully broken voxel still uses the existing dig-geometry path.
- Mining resumed after Continue continues from the saved progress rather than from full health.

## Validation

- Add an integration test that partially mines a voxel, saves, reloads, resumes mining, and verifies the break occurs at the expected remaining threshold.