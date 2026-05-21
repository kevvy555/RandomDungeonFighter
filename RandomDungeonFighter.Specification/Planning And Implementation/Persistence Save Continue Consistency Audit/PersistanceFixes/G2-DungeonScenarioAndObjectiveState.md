# G2 - Persist Dungeon Scenario And Objective State

## Goal

Continue must restore dungeon scenario state, active objectives, boss spawn state, and objective completion state for every dungeon.

## Problem Summary

- `GameStartPipeline` creates `GameSession.DungeonScenarios` only during new-world startup.
- `SaveGameSerializer` does not persist scenario state.
- `DungeonGameScene` and `DungeonMonsterController` depend on those scenarios for boss spawning, objective activation, completion handling, and HUD output.
- Continue restores terrain and raw world data, but the objective layer is missing.

## Key Impacted Files

- `../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSession.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Flow/GameStartPipeline.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/DungeonGen/Layout/DungeonScenario.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/DungeonGen/Layout/DungeonScenarioBuilder.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Models/SaveGameDocument.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Models/SessionSaveDocument.cs`
- `../../../../RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.cs`
- `../../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonMonsterController.cs`

## Required Data Model Changes

- Add a scenario-state DTO to the session save document.
- Persist, at minimum:
  - scenario identity,
  - celestial body region id,
  - dungeon index,
  - objective state,
  - target monster id,
  - boss spawn state,
  - completion state,
  - boss metadata that must survive Continue.

## Implementation Plan

1. Define a scenario persistence shape in Core models.
2. Extend `SaveGameSerializer` to write scenario state from `GameSession.DungeonScenarios`.
3. Restore scenario state before `DungeonGameScene` registers scenarios or monster services consume them.
4. Move scenario identity to a composite key of celestial body region id plus dungeon index.
5. Ensure newly generated scenarios and restored scenarios share the same runtime structure so GraphicsEngine code does not need a parallel compatibility path.

## Design Constraints

- This change is coupled to R1 and should use body-aware keys from the start.
- Scenario state is gameplay state and belongs in Core models, not GraphicsEngine-only helpers.
- The save format must support older saves that do not yet contain scenario data.

## Acceptance Criteria

- A partially completed objective remains partially completed after Continue.
- A boss that already spawned does not respawn incorrectly after Continue.
- A completed dungeon objective remains complete after Continue.
- Multi-body saves do not collide when two bodies use the same dungeon index.

## Validation

- Add an integration test that creates scenario progress, saves, reloads, and verifies objective and boss state.
- Add a regression test for multiple celestial bodies sharing dungeon index zero.