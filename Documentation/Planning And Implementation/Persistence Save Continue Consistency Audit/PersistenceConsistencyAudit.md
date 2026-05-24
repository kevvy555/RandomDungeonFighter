# Persistence Consistency Audit

Last updated: 2026-05-22 (post save/continue fix pass)

## Scope

This audit checks the end-to-end save/continue contract:

1. Create a world.
2. Change any currently mutable world or player state.
3. Save.
4. Quit.
5. Click Continue.
6. Resume in the same state (surface **or** underground dungeon).

## Current End-to-End Path

1. [DungeonInputController](../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInputController.cs) may open crafting or the save menu and call `SaveSnapshot()` + [MonsterService.PersistToDigState](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Monsters/MonsterService.cs).
2. [Game1.OnSaveGame](../../../RandomDungeonFighter.GraphicsEngine/Game1.cs) calls [GameSaveService.SaveAllAsync](../../../RandomDungeonFighter.CoreGameEngine/Services/Persistence/GameSaveService.cs), which invokes [GameSessionStore.PreSaveCapture](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionStore.cs) registered by [DungeonGameScene](../../../RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.cs) to refresh snapshot and dig-state monsters immediately before serialization.
3. Character, items, and split session/world documents are written via DAL stores; [SaveBundleManifest](../../../RandomDungeonFighter.CoreGameEngine/Models/SaveBundleManifest.cs) is published last; legacy `savegame.json` is archived when present.
4. [Game1.OnContinueGame](../../../RandomDungeonFighter.GraphicsEngine/Game1.cs) loads a validated split bundle (or split pair without manifest, or legacy only when no split files exist), rebuilds [GameSession](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSession.cs) with `ControllerState` and `DungeonScenarios`, sets `ResumedFromSave`, and boots `DungeonGameScene`.
5. Scene restores snapshot, calls [GameSessionController.ResumeFromPersistedState](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs) (`ApplyZSlice` / surface / space maps), and clears `ResumedFromSave`. First `Update` skips `InitializeSurfaceMode()` for underground, space, or resumed saves.

## What Persists Correctly Today

| Domain | Mechanism |
|--------|-----------|
| World geometry, monsters, corpses, drops, doors, placed objects, partial voxel HP | [SaveGameSerializer](../../../RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs) → `WorldSaveDocument` |
| Traversal mode, Z slice, dig-entry metadata, player local X/Y | `ControllerStateDto` on session save |
| Dungeon objectives / boss progress | `DungeonScenarioStateDto` keyed by `(CelestialBodyRegionId, DungeonIndex)` |
| Character health, wounds, body parts, equipment, inventory, stamina, exhaustion | [DtoMapping_Character](../../../RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Mapping/DtoMapping_Character.cs) |
| Item instances | `items.json` with awaited flush |
| Save bundle atomicity | Temp write + manifest; legacy file archived |

## Resolved Gaps (this pass)

### G1. Traversal mode lost on Continue — **Fixed**

- `ControllerStateDto` serialized from `LastControllerSnapshot`.
- `GameSessionStore.PreSaveCapture` ensures live snapshot at save click.
- `ResumeFromPersistedState()` + hardened `Update()` init guard prevent `InitializeSurfaceMode()` from overwriting underground saves.
- Legacy migration: `UndergroundMode` with `SurfaceModeChecked == false` is promoted in `RestoreSnapshot`.

### G2. Dungeon scenarios lost on Continue — **Fixed**

- `DungeonScenarios` round-trip in `SaveGameSerializer`; scene registers with `MonsterService` on load.

### G3. Stamina / exhaustion — **Fixed**

- `StaminaDto` mapped in `DtoMapping_Character` (current, max, regen, exhaustion debt).

### G4. Partial voxel mining — **Fixed**

- `PartialVoxelDamage` on `CelestialBodyStateDto`.

### G5. Item flush not awaited — **Fixed**

- `ItemStorageService.FlushToDiskAsync` awaited in `GameSaveService`.

### G6. Character/item write races — **Mitigated**

- [PersistenceWriteGate](../../../RandomDungeonFighter.CoreGameEngine/Services/Persistence/PersistenceWriteGate.cs) on character and item services.

### G7. Split save not transactional — **Mitigated**

- `SaveSessionBundleAsync` writes temps, validates, publishes manifest; archives legacy single file.

### G8. Test coverage — **Partially addressed**

- [SaveGameSerializerPersistenceContractTest](../../../RandomDungeonFighter.CoreGameEngine.IntegrationTests/Gameplay/Persistence/SaveGameSerializerPersistenceContractTest.cs): controller/scenario round-trip, pre-save capture, legacy `SurfaceModeChecked` guard, dungeon layout + floor entity round-trip, legacy layout rebuild, `RestoreFromDigState` corpse count.
- [DesktopStorageClientSaveBundleTest](../../../RandomDungeonFighter.DAL.Tests/Storage/DesktopStorageClientSaveBundleTest.cs): manifest, pair load without manifest, legacy archive.
- Full GraphicsEngine Continue UI harness still not present.

## Floor entities fix (2026-05-22 follow-up)

Continue restored underground position but corpses, dropped items, and mined floor chunks could disappear because:

1. **`CelestialBodyState.DungeonLayout` was never saved or restored** — the primary blocker. `FloorDropRenderer`, `DungeonTileRenderer`, and `DungeonMonsterController` all skip work when `layout is null`, even though `ResourceChunks`, `DeadMonsters`, and `PlacedObjects` were already on the world document.
2. **Stale dig state at save click** — opening the save menu unloads `DungeonGameScene`, which cleared `PreSaveCapture` before `GameSaveService` ran, so only the snapshot from menu-open was serialized.
3. `RestoreFromDigState` cleared dig-state monster lists; a later spawn tick saw empty lists and called `SpawnForLevel` (fresh alive monsters; corpses only in service if first restore succeeded).
4. `MonsterInstanceDto` did not persist `DungeonIndex`, so corpse rendering filtered everything out when `dungeonIndex != 0`.
5. Monster deserialize preferred `Position` segment-local coords instead of world-absolute `X`/`Y` used by renderers.
6. `ResourceChunkEntityDto` did not persist `IsActive`.
7. Corpse-attached resource chunks were not copied into `digState.ResourceChunks` at save time.

Fixes (this pass): persist and restore `SphereDungeonLayout` via `SphereDungeonLayoutDto` in `SaveGameSerializer`; `DungeonLayoutRebuilder.BuildMinimal` for legacy saves without layout; `FlushWorldRuntimeToDigState` on scene unload (shared with `PreSaveCapture`); prior monster/chunk serialization and bootstrap fixes retained.

**Note:** Saves created before layout persistence need one re-save underground to embed `dungeonLayout` in `savegame-world.json`.

## Remaining Risks / Follow-Ups

| ID | Topic | Severity | Notes |
|----|--------|----------|-------|
| R1 | Scenario identity in live pipeline | Low | Saves use `(bodyId, dungeonIndex)`; verify all runtime lookups use `TryGetDungeonScenario`. |
| R2 | End-to-end menu → save → quit → Continue UI test | Medium | Serializer/controller tests cover core contract; no automated GraphicsEngine Continue click-through. |
| R3 | Auto-save on quit without save menu | Low | Not implemented; player must save via menu. |
| R4 | `RestoreFromDigState` clears dig-state monster lists | Low | Correct after first restore; depends on correct Z slice / depth on first monster tick. |

## Recommended Manual Verification

1. Enter dungeon underground, mine tiles, kill a monster, take damage, change inventory.
2. Menu → Save → Quit to main menu → Continue.
3. Confirm underground view, position, mined geometry, corpse, objectives, character state.
4. Repeat from surface mode.
5. With split files present but corrupt manifest, confirm Continue still loads pair (not stale legacy).

## Related Tests

Run: `dotnet test RandomDungeonFighter.slnx`

Key fixtures: `SaveGameSerializerPersistenceContractTest`, `DesktopStorageClientSaveBundleTest`, `GameSaveServiceItemFlushTest`.
