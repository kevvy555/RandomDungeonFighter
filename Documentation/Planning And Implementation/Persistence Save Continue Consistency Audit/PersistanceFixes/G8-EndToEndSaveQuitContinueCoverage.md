# G8 - Add End-To-End Save Quit Continue Coverage

## Goal

The repository needs executable coverage for the actual save, quit, continue contract so persistence regressions are caught before release.

## Problem Summary

- `SaveGameSerializerTest` only covers a narrow erosion-mask round trip.
- DAL tests do not cover split session and world save storage behavior.
- GraphicsEngine tests do not exercise Continue.
- Without an end-to-end harness, mapper gaps, async ordering bugs, and continue bootstrap regressions can reappear unnoticed.

## Key Impacted Files

- `../../../../RandomDungeonFighter.CoreGameEngine.IntegrationTests/Gameplay/Persistence/SaveGameSerializerTest.cs`
- `../../../../RandomDungeonFighter.DAL.Tests`
- `../../../../RandomDungeonFighter.GraphicsEngine.Tests`

## Coverage To Add

- One integration test for the full happy path:
  - create a world,
  - mutate player and world state,
  - save,
  - reconstruct from disk,
  - verify the restored state.
- One corruption-handling test for split save generation failure.
- One legacy single-file fallback test.
- Focused regression tests for individual gaps as they are implemented.

## Implementation Plan

1. Build a reusable save-test harness that can create a test world and write to isolated temporary storage.
2. Extend Core integration tests for serializer-level round trips involving more than one subsystem.
3. Add DAL tests for split save publication and recovery behavior.
4. Add GraphicsEngine-level Continue boot tests if scene wiring must be validated there.
5. Keep the tests deterministic by controlling random generation and file locations.

## Design Constraints

- Tests must isolate storage paths so multiple runs do not interfere with each other.
- Prefer end-to-end assertions over deep mocks for the contract-level tests.
- Full-suite execution is required after implementation because the repository instructions mandate it.

## Acceptance Criteria

- The test suite contains at least one real save, quit, continue round trip.
- Split-save corruption handling is covered.
- Legacy fallback behavior is covered.
- New persistence fixes include focused tests in addition to the end-to-end harness.

## Validation

- Run the full unit and integration test suite after the implementation work lands.