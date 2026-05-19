# Item Drop System Deep Dive

Created: 2026-05-19

Scope:
- RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.cs
- RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Bootstrap.cs
- RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInventoryController.cs
- RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInputController.cs
- RandomDungeonFighter.GraphicsEngine/Services/Contollers/CreatureConditionEffectsController.cs
- RandomDungeonFighter.GraphicsEngine/Services/Handlers/MiningSwingHandler.cs
- RandomDungeonFighter.GraphicsEngine/Services/DungeonDropRuntime.cs
- RandomDungeonFighter.GraphicsEngine/Services/World/Pickup/SceneDroppedLimbPickupTarget.cs
- RandomDungeonFighter.GraphicsEngine/Services/Models/DroppedLimb.cs
- RandomDungeonFighter.GraphicsEngine/Services/Rendering/SeveredLimbManager.cs
- RandomDungeonFighter.CoreGameEngine/World/PlacedObjects/WorldDropService.cs
- RandomDungeonFighter.CoreGameEngine/Combat/CombatOutcomeProcessor.cs
- RandomDungeonFighter.CoreGameEngine/Creatures/Monsters/MonsterService.cs
- RandomDungeonFighter.CoreGameEngine/Services/Characters/CharacterService.cs
- RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs
- RandomDungeonFighter.CoreGameEngine/World/Regions/CelestialBodyState.cs

## Purpose

This document set explains how world drops are created, where they are stored, and where the current implementation is split across Core and GraphicsEngine.

The main intended authority is `WorldDropService`, but the live runtime still includes several additional drop paths:

- inventory item and material drops from `DungeonInventoryController`
- armour scrap drops from `CombatOutcomeProcessor`
- unusable held-weapon drops from `MonsterService`
- severed limb landing from `DungeonGameScene.Bootstrap`
- detached salvage-part drops from `MiningSwingHandler`

## Actual Drop Stores

The runtime does not use one drop store.

It currently spreads dropped objects across these owners:

1. `MonsterService.DroppedItems`
2. `CelestialBodyState.ResourceChunks`
3. `CelestialBodyState.PlacedObjects`
4. `DungeonDropRuntime.DroppedParts`
5. `DungeonDropRuntime.DroppedLimbs`
6. `DungeonDropRuntime.FallbackDroppedResourceChunks`
7. `DungeonDropRuntime.FallbackPlacedObjects`

That means the drop system is only partially centralized.

## Deliverables

- `ClassRelationships.md`
- `DataFlowDiagrams.md`
- `SequenceDiagrams.md`
- `ArchitectureFindings.md`

## Top-Level Takeaways

- `WorldDropService` is the shared registration API for dropped items, resource chunks, and placed body parts, but it is not the only live drop path.
- Detached salvage parts and fallback severed limbs still bypass `WorldDropService` and live in GraphicsEngine-owned scene lists.
- The live drop-service wiring is duplicated in `DungeonGameScene` and `DungeonInventoryController`.
- The severed-limb landing pipeline currently corrupts source identity data in fallback and placed-object paths.
- The ballistic placement hook exists in Core, but the live scene wiring does not use it.