# Item Pickup System Deep Dive

Created: 2026-05-19

Scope:
- RandomDungeonFighter.GraphicsEngine/Services/Handlers/ItemPickupHandler.cs
- RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs
- RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.cs
- RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Bootstrap.cs
- RandomDungeonFighter.GraphicsEngine/Services/DungeonDropRuntime.cs
- RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInventoryController.cs
- RandomDungeonFighter.CoreGameEngine/Services/Characters/CharacterService.cs
- RandomDungeonFighter.CoreGameEngine/Commands/Handlers/InventoryCommandHandler.cs
- RandomDungeonFighter.CoreGameEngine/Creatures/Monsters/MonsterService.cs
- RandomDungeonFighter.CoreGameEngine/World/Regions/CelestialBodyState.cs
- RandomDungeonFighter.CoreGameEngine/World/PlacedObjects/WorldDropService.cs
- RandomDungeonFighter.CoreGameEngine/Services/World/PlacedPickupService.cs
- RandomDungeonFighter.CoreGameEngine/World/PlacedObjects/PickupResult.cs

## Purpose

This document set explains how the current player pickup system actually works at runtime.

The main entry point is `ItemPickupHandler`, but the full pickup path also depends on:

- `DungeonGameScene.Update`, which captures mouse input each frame.
- `DungeonInteractionController`, which gates right-click pickup and enforces pickup priority.
- `CharacterService` and `InventoryCommandHandler`, which implement container storage.
- `MonsterService`, `CelestialBodyState`, and `DungeonDropRuntime`, which collectively own the pickup targets.

## Actual Pickup Order

For a valid right-click, `DungeonInteractionController.TryPickupAtPosition` tries pickup handlers in this order and stops at the first success:

1. `TryLootCorpse`
2. `TryPickupDroppedPart`
3. `TryPickupDroppedLimb`
4. `TryPickupDroppedWeapon`
5. `TryPickupFloorChunk`
6. `TryPickupPlacedObject`

That order means the same click can resolve to a corpse before a placed item, or to a GraphicsEngine-only dropped limb before a world `PlacedObject` item.

## Pickup Families

The system currently handles six different target families:

1. Corpse loot from `MonsterService.DeadMonsters`
2. Dropped salvage parts from `DungeonDropRuntime.DroppedParts`
3. Severed limbs from either `CelestialBodyState.PlacedObjects` or `DungeonDropRuntime.DroppedLimbs`
4. Dropped weapons and keys from `MonsterService.DroppedItems`
5. Floor resource chunks from `CelestialBodyState.ResourceChunks`
6. Placed items from `CelestialBodyState.PlacedObjects`

Each family has its own pickup method, radius test, message handling, and state mutation path.

## Deliverables

- `ClassRelationships.md`
- `DataFlowDiagrams.md`
- `SequenceDiagrams.md`
- `ArchitectureFindings.md`

## Top-Level Takeaways

- The real pickup policy is scene-driven and handler-owned.
- `ItemPickupHandler` is responsible for both rendering and gameplay mutation.
- The intended Core abstraction, `PlacedPickupService`, is not the actual owner of pickup policy.
- Item-like pickup behavior is duplicated in multiple handler methods.
- Severed limbs use a handler-private pseudo-inventory instead of the normal character and item storage path.