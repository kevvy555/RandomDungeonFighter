# Persistance Fixes

This folder breaks the persistence consistency audit into individual implementation documents.

## Documents

1. [G1 - Persist Traversal Mode And Controller Snapshot](./G1-TraversalModeAndControllerSnapshot.md)
2. [G2 - Persist Dungeon Scenario And Objective State](./G2-DungeonScenarioAndObjectiveState.md)
3. [G3 - Persist Player Stamina And Exhaustion State](./G3-PlayerStaminaAndExhaustionState.md)
4. [G4 - Persist Partial Voxel Mining Progress](./G4-PartialVoxelMiningProgress.md)
5. [G5 - Make Item Saves Durable Before Reporting Success](./G5-DurableItemSaveCompletion.md)
6. [G6 - Make Character And Item Writes Atomic At Service Level](./G6-AtomicCharacterAndItemWrites.md)
7. [G7 - Commit Split Session And World Saves Transactionally](./G7-TransactionalSplitSaveCommit.md)
8. [G8 - Add End-To-End Save Quit Continue Coverage](./G8-EndToEndSaveQuitContinueCoverage.md)
9. [R1 - Fix Scenario Identity Keying Across Celestial Bodies](./R1-ScenarioIdentityAcrossBodies.md)

## Suggested Execution Order

1. G1
2. G2
3. G5
4. G6
5. G7
6. G3
7. G4
8. R1
9. G8

R1 is cross-cutting because it should be applied while implementing G2 so scenario state is keyed correctly on day one.