# Item Drop System Deep Dive

Created: 2026-05-19
Reviewed: 2026-05-20

Scope:
- RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.cs
- RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Bootstrap.cs
- RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInventoryController.cs
- RandomDungeonFighter.GraphicsEngine/Services/Contollers/CreatureConditionEffectsController.cs
- RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonCombatPresentationController.cs
- RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs
- RandomDungeonFighter.GraphicsEngine/Services/Handlers/MiningSwingHandler.cs
- RandomDungeonFighter.GraphicsEngine/Services/Rendering/FloorDropRenderer.cs
- RandomDungeonFighter.GraphicsEngine/Services/Rendering/PickupClickResolver.cs
- RandomDungeonFighter.GraphicsEngine/Services/Rendering/SeveredLimbManager.cs
- RandomDungeonFighter.GraphicsEngine/Services/World/BallisticDropLandingResolver.cs
- RandomDungeonFighter.GraphicsEngine/Services/World/DungeonWorldDropProvider.cs
- RandomDungeonFighter.GraphicsEngine/Services/DungeonDropRuntime.cs
- RandomDungeonFighter.CoreGameEngine/World/PlacedObjects/WorldDropService.cs
- RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/PlacedItemPickupTarget.cs
- RandomDungeonFighter.CoreGameEngine/Services/World/Pickup/PickupTileContext.cs
- RandomDungeonFighter.CoreGameEngine/Combat/CombatOutcomeProcessor.cs
- RandomDungeonFighter.CoreGameEngine/Combat/CreatureMeleeCombatService.cs
- RandomDungeonFighter.CoreGameEngine/Combat/Injuries/InjuryReactiveEffects.cs
- RandomDungeonFighter.CoreGameEngine/Creatures/Monsters/MonsterService.cs
- RandomDungeonFighter.CoreGameEngine/Services/Characters/CharacterService.cs
- RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs
- RandomDungeonFighter.CoreGameEngine/World/Regions/CelestialBodyState.cs

## Purpose

This document set explains the current item drop architecture after the world-drop unification work.

The main live authority is now `WorldDropService`, created by `DungeonWorldDropProvider`, with persistent floor content represented as:

- `PlacedObject` for items, salvage debris, and body parts
- `ResourceChunkEntity` for loose material chunks

## Actual Drop Stores

Normal dungeon gameplay now uses these stores:

1. `CelestialBodyState.PlacedObjects`
2. `CelestialBodyState.ResourceChunks`
3. `DungeonDropRuntime.FallbackPlacedObjects` when there is no active dig state
4. `DungeonDropRuntime.FallbackDroppedResourceChunks` when there is no active dig state

`DungeonDropRuntime.DroppedParts` and `DungeonDropRuntime.DroppedLimbs` still exist, but the normal dungeon drop flow no longer depends on them.

## Deliverables

- `ClassRelationships.md`
- `DataFlowDiagrams.md`
- `SequenceDiagrams.md`
- `ArchitectureFindings.md`

## Top-Level Takeaways

- Persistent floor items are now unified under `PlacedObject` plus `LinkedItemId`.
- `DungeonWorldDropProvider` is the single GraphicsEngine owner for `WorldDropService` construction and wiring.
- Severed limbs now carry species and primary material through projectile spawn to landing.
- Pickup and rendering now read `PlacedObjects` rather than the old dropped-weapon and scene-limb lists.
- The remaining review risks are local defects inside specific producers, not a broad ownership split across the whole drop system.