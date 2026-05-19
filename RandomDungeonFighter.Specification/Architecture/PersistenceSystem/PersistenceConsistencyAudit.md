# Persistence Consistency Audit

## Scope

This audit checks the end-to-end save/continue contract for the current persistence system:

1. Create a world.
2. Change any currently mutable world or player state.
3. Save.
4. Quit.
5. Click Continue.
6. Resume in the same state.

The key finding is that the DAL file layer is not the main blocker. The highest-risk gaps are at the DAL/Core/Graphics boundaries where live runtime state is owned, transformed, and restored.

## Current End-to-End Path

The verified current path is:

1. [DungeonInputController](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInputController.cs) opens crafting or the save menu and copies live monster state back into the current dig state with [MonsterService.PersistToDigState](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Monsters/MonsterService.cs).
2. [Game1.OnSaveGame](../../../RandomDungeonFighter.GraphicsEngine/Game1.cs) calls [GameSaveService.SaveAllAsync](../../../RandomDungeonFighter.CoreGameEngine/Services/Persistence/GameSaveService.cs).
3. Character state is written through [CharacterService](../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/CharacterService.cs) and [LocalCharacterStore](../../../RandomDungeonFighter.DAL/Storage/LocalCharacterStore.cs).
4. Item state is written through [ItemStorageService](../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/ItemStorageService.cs) and [LocalItemStore](../../../RandomDungeonFighter.DAL/Storage/LocalItemStore.cs).
5. Session and world state are written through [SaveGameSerializer](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs) into [DesktopStorageClient](../../../RandomDungeonFighter.DAL/Storage/DesktopStorageClient.cs) as either a legacy single file or the split session/world pair.
6. [Game1.OnContinueGame](../../../RandomDungeonFighter.GraphicsEngine/Game1.cs) loads the persisted documents, reconstructs a [GameSession](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSession.cs), restores game time, reloads character and item state, and boots [DungeonGameScene](../../../RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.cs).

## What Already Persists Correctly

- World dig geometry, dungeon structures, doors, monsters, corpses, dropped items, resource chunks, and placed objects are serialized in [SaveGameSerializer](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs) via [CelestialBodyStateDto](../../../RandomDungeonFighter.CoreGameEngine/Models/SaveGameDocument.cs).
- Character identity, body parts, wounds, worn items, held items, inventory ownership, resource chunks, and completed dungeon records are mapped in [DtoMapping_Character](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Mapping/DtoMapping_Character.cs).
- Continue already supports both split saves and the legacy single save path in [Game1](../../../RandomDungeonFighter.GraphicsEngine/Game1.cs).
- Underground terrain is rebuilt from saved dig state at runtime through [GameSessionController.ApplyZSliceToMapAtZ](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs), so fully mined tiles and saved door states can be rehydrated into the live density maps.

## Gaps Blocking a Feature-Complete Save/Continue Flow

### G1. Traversal mode and controller snapshot are not persisted

Severity: High

Why this breaks the contract:

- The player position is saved, but the active traversal mode is not.
- [ControllerSnapshot](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/ControllerSnapshot.cs) only survives in-memory scene transitions.
- On a loaded celestial-body session, [GameSessionController.Update](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs) performs a one-time initialization that calls `InitializeSurfaceMode()` when `_surfaceModeChecked` is false.
- That means an underground or space save can come back at the same coordinates but with the wrong controller mode and wrong movement/view state.

Files linked to this gap:

- [SaveGameDocument](../../../RandomDungeonFighter.CoreGameEngine/Models/SaveGameDocument.cs)
- [SessionSaveDocument](../../../RandomDungeonFighter.CoreGameEngine/Models/SessionSaveDocument.cs)
- [ControllerSnapshot](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/ControllerSnapshot.cs)
- [SaveGameSerializer](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs)
- [GameSessionController](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs)
- [DungeonInputController](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInputController.cs)

Potential fix:

- Add a persisted controller-state DTO to the session save document.
- Serialize and restore the fields that define traversal context: surface/underground/space mode, Z slice, spherical coordinates, dig-entry state, player local X/Y, and space velocity.
- Only fall back to `InitializeSurfaceMode()` when the save predates the new controller-state payload.

### G2. Dungeon scenario and objective state are lost on Continue

Severity: High

Why this breaks the contract:

- [GameStartPipeline](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Flow/GameStartPipeline.cs) builds [GameSession.DungeonScenarios](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSession.cs) only when a new world starts.
- [SaveGameSerializer](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs) does not serialize those scenarios.
- [DungeonGameScene](../../../RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.cs) and [DungeonMonsterController](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonMonsterController.cs) depend on those scenarios for boss spawning, objective activation, objective completion, and HUD presentation.
- After Continue, the raw world geometry may exist, but the objective layer is missing.

Files linked to this gap:

- [GameSession](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSession.cs)
- [GameStartPipeline](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Flow/GameStartPipeline.cs)
- [DungeonScenario](../../../RandomDungeonFighter.CoreGameEngine/DungeonGen/Layout/DungeonScenario.cs)
- [DungeonScenarioBuilder](../../../RandomDungeonFighter.CoreGameEngine/DungeonGen/Layout/DungeonScenarioBuilder.cs)
- [SaveGameSerializer](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs)
- [SaveGameDocument](../../../RandomDungeonFighter.CoreGameEngine/Models/SaveGameDocument.cs)
- [SessionSaveDocument](../../../RandomDungeonFighter.CoreGameEngine/Models/SessionSaveDocument.cs)
- [DungeonGameScene](../../../RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.cs)
- [DungeonMonsterController](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonMonsterController.cs)

Potential fix:

- Add a persisted scenario/objective DTO.
- Persist objective state, target monster id, boss spawn state, completion state, boss name, and boss strength.
- Restore `session.DungeonScenarios` before [DungeonGameScene](../../../RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.cs) registers scenarios with [MonsterService](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Monsters/MonsterService.cs).
- Key the saved scenario state by celestial body region id plus dungeon index, not by dungeon index alone.

### G3. Player stamina and exhaustion state are not mapped even though the DTO exists

Severity: High

Why this breaks the contract:

- [CharacterDto](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Dto/CharacterDto.cs) contains a [StaminaDto](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Dto/StaminaDto.cs).
- [DtoMapping_Character](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Mapping/DtoMapping_Character.cs) never populates or restores it.
- The live player model inherits `StaminaCurrent`, `StaminaMax`, `StaminaRegenPerSecond`, and `ExhaustionDebt` from [CreatureEntity](../../../RandomDungeonFighter.CoreGameEngine/Physical/CreatureEntity.cs).
- Continue can therefore restore health, wounds, equipment, and items but still reset the player's fatigue state.

Files linked to this gap:

- [CharacterDto](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Dto/CharacterDto.cs)
- [StaminaDto](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Dto/StaminaDto.cs)
- [DtoMapping_Character](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Mapping/DtoMapping_Character.cs)
- [CreatureEntity](../../../RandomDungeonFighter.CoreGameEngine/Physical/CreatureEntity.cs)

Potential fix:

- Write and read stamina state in [DtoMapping_Character](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Mapping/DtoMapping_Character.cs).
- Extend [StaminaDto](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Dto/StaminaDto.cs) to include regen and exhaustion debt, not just current/max.
- Add a focused round-trip test that drains stamina, builds exhaustion debt, saves, reloads, and verifies the same values.

### G4. Partial voxel mining progress is not persisted

Severity: Medium

Why this breaks the contract:

- Fully dug voxels are persisted in the dig state.
- Partial mining damage is stored only in the runtime dictionaries `_voxelHp` and `_voxelPendingRemovedVolume` inside [GameSessionController](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs).
- If the player saves before a voxel fully breaks, that in-progress damage is lost on Continue.

Files linked to this gap:

- [GameSessionController](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs)
- [CelestialBodyState](../../../RandomDungeonFighter.CoreGameEngine/World/Regions/CelestialBodyState.cs)
- [SaveGameSerializer](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs)
- [WorldSaveDocument](../../../RandomDungeonFighter.CoreGameEngine/Models/WorldSaveDocument.cs)

Potential fix:

- Move partial voxel damage state out of the controller and into [CelestialBodyState](../../../RandomDungeonFighter.CoreGameEngine/World/Regions/CelestialBodyState.cs).
- Serialize that state alongside dig geometry in the world save document.
- Restore it before [GameSessionController](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs) resumes mining logic.

### G5. Save success is reported before item persistence is durable

Severity: High

Why this breaks the contract:

- [GameSaveService.SaveAllAsync](../../../RandomDungeonFighter.CoreGameEngine/Services/Persistence/GameSaveService.cs) calls `ItemStorage.FlushToDisk()`.
- [ItemStorageService.FlushToDisk](../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/ItemStorageService.cs) just triggers a fire-and-forget save.
- The save result can therefore report success while item writes are still in flight or have already failed silently.

Files linked to this gap:

- [GameSaveService](../../../RandomDungeonFighter.CoreGameEngine/Services/Persistence/GameSaveService.cs)
- [ItemStorageService](../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/ItemStorageService.cs)
- [LocalItemStore](../../../RandomDungeonFighter.DAL/Storage/LocalItemStore.cs)
- [DesktopStorageClient](../../../RandomDungeonFighter.DAL/Storage/DesktopStorageClient.cs)

Potential fix:

- Replace `FlushToDisk()` with an awaitable `FlushToDiskAsync()`.
- Bubble item-store failures back into [GameSaveService](../../../RandomDungeonFighter.CoreGameEngine/Services/Persistence/GameSaveService.cs) so Save cannot report success until item writes complete.
- Add logging and error propagation for item-store write failures.

### G6. Character and item writes can overwrite newer state because the service-level update is not atomic

Severity: High

Why this breaks the contract:

- [CharacterService.SaveCurrentCharacterAsync](../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/CharacterService.cs) performs a load-modify-save cycle across separate store calls.
- Several GraphicsEngine call sites trigger character saves asynchronously.
- [ItemStorageService](../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/ItemStorageService.cs) also issues fire-and-forget writes after each mutation.
- The DAL storage client serializes file access, but it does not make the full read-modify-write operation transactional.

Files linked to this gap:

- [CharacterService](../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/CharacterService.cs)
- [ItemStorageService](../../../RandomDungeonFighter.CoreGameEngine/Services/Characters/ItemStorageService.cs)
- [InventoryPopupPanel](../../../RandomDungeonFighter.GraphicsEngine/UI/ResusableControls/InventoryPopupPanel.cs)
- [CreatureConditionEffectsController](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/CreatureConditionEffectsController.cs)
- [DesktopStorageClient](../../../RandomDungeonFighter.DAL/Storage/DesktopStorageClient.cs)

Potential fix:

- Add service-level write gates so character and item mutations are serialized before they hit the store.
- Prefer an `UpdateAsync` store API or a repository-level transaction callback that wraps load-mutate-save under one lock.
- Stop using fire-and-forget persistence for state that the player expects to survive Save/Continue.

### G7. The split session/world save pair is not committed transactionally

Severity: High

Why this breaks the contract:

- [GameSaveService](../../../RandomDungeonFighter.CoreGameEngine/Services/Persistence/GameSaveService.cs) writes the session document and world document separately.
- [DesktopStorageClient](../../../RandomDungeonFighter.DAL/Storage/DesktopStorageClient.cs) performs atomic writes per file, but not across the pair.
- A crash or disk failure between the two writes can leave a mixed-generation save.
- [Game1.OnContinueGame](../../../RandomDungeonFighter.GraphicsEngine/Game1.cs) prefers the split pair when both files exist, but it has no manifest, generation id, checksum validation, or fallback to the legacy single file if one split file is corrupt.

Files linked to this gap:

- [GameSaveService](../../../RandomDungeonFighter.CoreGameEngine/Services/Persistence/GameSaveService.cs)
- [DesktopStorageClient](../../../RandomDungeonFighter.DAL/Storage/DesktopStorageClient.cs)
- [Game1](../../../RandomDungeonFighter.GraphicsEngine/Game1.cs)

Potential fix:

- Introduce a save-bundle manifest with a generation id and checksums.
- Write both split files to temp files, validate them, then atomically publish the manifest.
- On load, reject incomplete generations and fall back to the last valid generation or the legacy single file.

### G8. There is no end-to-end save/quit/continue test coverage for the actual contract

Severity: High

Why this breaks the contract:

- [SaveGameSerializerTest](../../../RandomDungeonFighter.CoreGameEngine.IntegrationTests/Gameplay/Persistence/SaveGameSerializerTest.cs) currently covers only a narrow erosion-mask round trip.
- [RandomDungeonFighter.DAL.Tests](../../../RandomDungeonFighter.DAL.Tests) does not cover split save session/world storage.
- [RandomDungeonFighter.GraphicsEngine.Tests](../../../RandomDungeonFighter.GraphicsEngine.Tests) does not exercise Continue.
- Without an end-to-end harness, regressions in mapper coverage, async persistence ordering, or continue bootstrapping will keep slipping through.

Files linked to this gap:

- [SaveGameSerializerTest](../../../RandomDungeonFighter.CoreGameEngine.IntegrationTests/Gameplay/Persistence/SaveGameSerializerTest.cs)
- [RandomDungeonFighter.DAL.Tests](../../../RandomDungeonFighter.DAL.Tests)
- [RandomDungeonFighter.GraphicsEngine.Tests](../../../RandomDungeonFighter.GraphicsEngine.Tests)

Potential fix:

- Add an integration test that:
  - creates a world,
  - mutates player state and world state,
  - saves,
  - reconstructs from disk,
  - and asserts that player, terrain, monsters, doors, drops, and objectives match.
- Add separate tests for split-save corruption handling and for legacy single-file fallback.

## Additional Architectural Consistency Risk

### R1. Scenario identity is body-local in generation but stored session-wide by dungeon index

Why it matters:

- [SphereDungeonGenerator](../../../RandomDungeonFighter.CoreGameEngine/DungeonGen/Generation/SphereDungeonGenerator.cs) starts dungeon indices at zero per celestial body.
- [DungeonScenario](../../../RandomDungeonFighter.CoreGameEngine/DungeonGen/Layout/DungeonScenario.cs) documents the index as being within a celestial body.
- [GameStartPipeline](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Flow/GameStartPipeline.cs) merges all scenario dictionaries into one `Dictionary<int, DungeonScenario>` keyed only by dungeon index.
- If multi-body travel is reachable, scenario state is not uniquely addressable across the whole world.

Potential fix:

- Promote scenario identity to `(bodyRegionId, dungeonIndex)` everywhere that scenario state is stored, looked up, serialized, or restored.

## Recommended Fix Order

1. G1 and G2, because Continue currently cannot guarantee the same gameplay context even when the raw save files load.
2. G5, G6, and G7, because Save cannot be trusted until writes are awaited, ordered, and committed as one generation.
3. G3 and G4, because they close real user-visible state loss during combat and mining.
4. G8, because the contract needs an executable guardrail once the data model is corrected.