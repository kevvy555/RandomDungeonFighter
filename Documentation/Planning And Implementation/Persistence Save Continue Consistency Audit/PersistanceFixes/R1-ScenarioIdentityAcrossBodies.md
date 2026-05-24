# R1 - Fix Scenario Identity Keying Across Celestial Bodies

## Goal

Dungeon scenario state must be uniquely addressable across the whole world, not only within one celestial body.

## Problem Summary

- `SphereDungeonGenerator` starts dungeon indices at zero per celestial body.
- `DungeonScenario` treats the index as body-local.
- `GameStartPipeline` merges scenario dictionaries into one session-wide dictionary keyed only by dungeon index.
- If the player can reach more than one body, scenario lookup and persistence can collide.

## Key Impacted Files

- `../../../../RandomDungeonFighter.CoreGameEngine/DungeonGen/Generation/SphereDungeonGenerator.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/DungeonGen/Layout/DungeonScenario.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Flow/GameStartPipeline.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSession.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs`
- `../../../../RandomDungeonFighter.CoreGameEngine/Models/SessionSaveDocument.cs`

## Required Identity Change

- Replace single-int scenario keys with a composite identity built from:
  - celestial body region id,
  - dungeon index within that body.

## Implementation Plan

1. Introduce a scenario key value object or equivalent DTO-safe identity shape in Core.
2. Update scenario creation, lookup, save, and restore paths to use the composite key.
3. Update any dictionaries, indexes, or registrations currently keyed only by dungeon index.
4. Apply this change while implementing G2 so persisted scenario state does not bake in the wrong key shape.

## Design Constraints

- The key must be stable across save and load.
- The key type should be safe for dictionary use and easy to serialize.
- Do not keep a parallel legacy keying path longer than needed.

## Acceptance Criteria

- Two different celestial bodies can both contain dungeon index zero without lookup collisions.
- Scenario persistence and restoration use the same composite identity.
- Consumers that need scenario lookup no longer assume dungeon index is globally unique.

## Validation

- Add a test that registers or restores scenarios from two different celestial bodies with the same dungeon index and verifies both remain accessible.