# Combat File Glossary

This glossary is a curated list of the primary files that make up the implemented
melee combat system. It is intentionally selective: it focuses on the runtime files
that own combat behavior, not every helper or renderer in the codebase.

## Graphics And Scene Orchestration

| File | Purpose | Notes |
| --- | --- | --- |
| `RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInputController.cs` | Collects player input and routes combat-related commands into scene controllers. | Entry point for combat input cadence. |
| `RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs` | Decides whether a click becomes combat, mining, UI, or free-roam interaction. | First combat-vs-mining branch. |
| `RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonMeleeCombatController.cs` | Owns swing startup, `AttackMotionRunner` ticking, hit dispatch, monster melee calls, and combat background ticks. | Main graphics-side melee orchestrator. |
| `RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonCombatPresentationController.cs` | Turns combat results into floating text, sounds, severed-limb visuals, and HUD updates. | Presentation sink for combat outcomes. |
| `RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonMonsterController.cs` | Drives monster attack timing and calls into melee resolution for monster strikes. | Monster-side entry into the shared combat core. |
| `RandomDungeonFighter.GraphicsEngine/Services/DungeonCombatPipeline.cs` | Composes the combat runtime services used by the scene. | Wires `CombatService`, `CombatOutcomeProcessor`, `DeathTimerService`, cleanup services, and species services. |
| `RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Bootstrap.cs` | Wires scene events such as `CombatService.CombatResolved` into the combat controller. | Important for event ownership and teardown. |

## Core Melee Entry Points

| File | Purpose | Notes |
| --- | --- | --- |
| `RandomDungeonFighter.CoreGameEngine/Combat/CreatureMeleeCombatService.cs` | Resolves player-vs-monster and monster-vs-player melee from request objects. | Handles candidate filtering, geometry overlap, LOS, hit rolls, and post-hit scrap finalization. |
| `RandomDungeonFighter.CoreGameEngine/Combat/CreatureMeleeCombatTypes.cs` | Defines request and result models for player and monster melee, plus `WeaponMeleeUsability`. | Shared contract between graphics and core layers. |
| `RandomDungeonFighter.CoreGameEngine/Creatures/Monsters/MonsterService.cs` | Supplies equipped weapons, builds creature attacks, and finalizes broken held weapons into scrap drops. | Owns the final broken-weapon handoff to `WorldDropService`. |
| `RandomDungeonFighter.CoreGameEngine/Combat/CombatAttackBuilder.cs` | Builds weapon-based `AttackDefinition` values from the contacting part, derived stats, and attacker stats. | Converts item state into combat-ready attack packets. |
| `RandomDungeonFighter.CoreGameEngine/Combat/CombatContactPartSelector.cs` | Chooses the contacting weapon part for a strike. | Used when the contacting part is not provided by collision. |
| `RandomDungeonFighter.CoreGameEngine/Combat/HitChanceCalculator.cs` | Computes hit probability for pre-roll hit checks. | Shared by player and monster melee. |

## Combat Resolution Core

| File | Purpose | Notes |
| --- | --- | --- |
| `RandomDungeonFighter.CoreGameEngine/Combat/CombatService.cs` | Central combat orchestrator for pipeline resolution, mutable target-side outcome processing, and attacker-weapon impact. | Single entry point for live combat resolution. |
| `RandomDungeonFighter.CoreGameEngine/Combat/CombatHitOutcome.cs` | Immutable snapshot of a resolved hit. | Carries wear flags, injury snapshots, armour break snapshots, death timers, and feedback values. |
| `RandomDungeonFighter.CoreGameEngine/Combat/Pipeline/DamagePipelineService.cs` | Runs the 9-step pure damage pipeline. | Returns `DamageReport`; performs no side effects itself. |
| `RandomDungeonFighter.CoreGameEngine/Combat/Pipeline/ArmourResolutionService.cs` | Resolves coverage, penetration, armour durability deltas, and armour break entries. | Important for armour wear and zero-damage hits. |
| `RandomDungeonFighter.CoreGameEngine/Combat/CombatOutcomeProcessor.cs` | Applies mutable target-side combat effects such as armour durability loss, severance, and death handling. | Boundary between pure calculation and mutation. |
| `RandomDungeonFighter.CoreGameEngine/Combat/SeveranceService.cs` | Applies body-part severance and severance-specific state changes. | Called by `CombatOutcomeProcessor`. |
| `RandomDungeonFighter.CoreGameEngine/Combat/Injuries/InjuryEffectService.cs` | Computes and applies injury-effect consequences from wounds. | Pipeline support service. |
| `RandomDungeonFighter.CoreGameEngine/Combat/Motion/AttackMotionRunner.cs` | Advances swing phases and decides when hit resolution should occur. | Graphics uses it; core combat does not own time sampling. |
| `RandomDungeonFighter.CoreGameEngine/Combat/Swing/PlayerSwingCatalog.cs` | Maps player swing mode to attack IDs, labels, and scripts. | Defines available combat swing shapes. |

## Weapon Impact, Wear, And Item Persistence

| File | Purpose | Notes |
| --- | --- | --- |
| `RandomDungeonFighter.CoreGameEngine/Items/Combat/WeaponImpactPipeline.cs` | Applies structural stress, durability wear, instability, and detach-cascade logic to the attacking weapon. | Attacker-weapon mutation path after a resolved hit. |
| `RandomDungeonFighter.CoreGameEngine/Items/Combat/DurabilityService.cs` | Computes per-hit weapon wear on the contact part and propagates reduced wear across connected parts. | Root part reaching zero marks the weapon broken. |
| `RandomDungeonFighter.CoreGameEngine/Items/Combat/IDurabilityService.cs` | Contract and helper methods for durability wear behavior. | Shared entry point for wear-related logic. |
| `RandomDungeonFighter.CoreGameEngine/Services/Characters/ItemStorageService.cs` | Stores and returns live item instances used during combat. | Combat and item-impact services both mutate through it. |
| `RandomDungeonFighter.CoreGameEngine/World/PlacedObjects/WorldDropService.cs` | Drops broken weapons or destroyed armour into the world. | Used by `MonsterService` and `CombatOutcomeProcessor`. |
| `RandomDungeonFighter.CoreGameEngine/Items/Facade/ItemSystemFacadeFactory.cs` | Builds the assembled item-combat service stack, including `WeaponImpactPipeline`. | Important composition point. |
| `RandomDungeonFighter.CoreGameEngine/Items/Definitions/GameDataSeeder.cs` | Seeds material definitions used by combat, including structural strength and durability values. | Critical for understanding wear scale. |

## Creature Construction And Restore Paths

| File | Purpose | Notes |
| --- | --- | --- |
| `RandomDungeonFighter.CoreGameEngine/Creatures/CreatureFactory.cs` | Builds runtime player and monster creatures with generated bodies and optional equipment. | Now resolves `SurfaceHardness` from species body material during creation. |
| `RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Mapping/DtoMapping_Character.cs` | Rehydrates player characters from DTO form. | Now resolves `SurfaceHardness` from restored body material after mapping. |
| `RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs` | Rehydrates monsters and world combat state from save data. | Now restores monster body-part material IDs and resolves `SurfaceHardness` during load. |

## Reference Specifications

| File | Purpose | Notes |
| --- | --- | --- |
| `RandomDungeonFighter.Specification/Architecture/CombatSystem/DFD.md` | Runtime data-flow view of the combat system. | Updated to match implementation. |
| `RandomDungeonFighter.Specification/Architecture/CombatSystem/SequenceDiagram.md` | Sequence view of player and monster melee flow. | Updated to show wear and scrap finalization. |
| `RandomDungeonFighter.Specification/Architecture/CombatSystem/ClassRelationships.md` | Structural class view of the combat runtime. | Updated to show graphics, core, and weapon-impact boundaries. |
| `RandomDungeonFighter.Specification/Planning And Implmentation/MeleeCombatPipelineTrace/MeleeCombatPipelineTrace.md` | Earlier deep trace of the player melee runtime. | Still valuable as a detailed companion reference. |

## Regression Tests Added During This Deep Dive

| File | Purpose |
| --- | --- |
| `RandomDungeonFighter.CoreGameEngine.IntegrationTests/Creatures/CreatureFactoryTest.cs` | Guards creature creation against falling back to raw Strength for `SurfaceHardness`. |
| `RandomDungeonFighter.CoreGameEngine.IntegrationTests/Creatures/Persistence/Mapping/DtoMapping_CharacterTest.cs` | Guards player DTO restore against falling back to raw Strength for `SurfaceHardness`. |
| `RandomDungeonFighter.CoreGameEngine.IntegrationTests/Gameplay/Persistence/SaveGameSerializerTest.cs` | Guards monster save-load restore of body material and `SurfaceHardness`. |