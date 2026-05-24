# Save Game

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Pause/save scene accessible from gameplay via the Esc key. Shows "GAME PAUSED" heading with Save Game and Back to Game buttons. Displays an inline success/failure notification after a save attempt.

## Core Concepts
- **Pause Overlay:** `SaveGameScene` is a separate Nez scene (not a UI overlay) that replaces the dungeon scene temporarily. "Back to Game" restores the dungeon via the `_onBack` action.
- **Async Save:** Save is triggered via `Func<Task<bool>> _onSave` injected at construction. Returns `true` on success, `false` on failure.
- **GameSaveService:** Coordinates saving all subsystems: character progress (`CharacterService.SaveCurrentCharacterAsync`), items (`ItemStorage.FlushToDisk`), definitions (optional), parts (auto-saved on edit), and session spatial state (`SaveGameSerializer.ToDocument`).
- **Notification Label:** A `Label` ("Game Saved!" / "Save Failed!") is hidden by default (`SetVisible(false)`) and shown after save completes with appropriate color (lime green success / red failure).
- **SaveResult:** Struct returned by `GameSaveService.SaveAllAsync` with individual boolean flags: `CharacterSaved`, `ItemsSaved`, `DefinitionsSaved`, `PartsSaved`, `SessionSaved`, and `Errors` list.

## Behaviour
1. `Initialize()` calls `InitializeMenuScene()`, loads `ForgeAtlas`, calls `SetupUI()`.
2. UI layout: full-screen centered table → "GAME PAUSED" title (gold Color(255,215,0)) → "Save Game" button → "Back to Game" button → notification label (hidden initially).
3. Save Game button click → `OnSaveClicked()` → awaits `_onSave()` → shows notification.
4. Back to Game button click → invokes `_onBack()` immediately (no save required).
5. Notification: "Game Saved!" in lime green on success; "Save Failed!" in red on failure or exception.
6. Exception during save is caught; notification shows "Save Failed!"; error logged via `System.Diagnostics.Debug.WriteLine`.

### GameSaveService Save Order
1. `CharacterService.SaveCurrentCharacterAsync()` — persists current character
2. `ItemStorage.FlushToDisk()` — flushes item cache (auto-persisted but explicit flush for safety)
3. `GameDefinitionsStorage.Save()` — only if definitions document provided
4. Parts save: **no-op** here (parts auto-saved on each edit via `StubPartDefinitionService`)
5. `SaveGameSerializer.ToDocument(session)` → `_saveSaveGame(doc, ct)` — session spatial state (only if session provided)

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_onSave` | `Func<Task<bool>>` | Injected save delegate |
| `_onBack` | `Action` | Return to dungeon callback |
| `_notificationLabel` | `Label` | Success/failure message display |
| `SaveResult.CharacterSaved` | `bool` | Whether character was persisted |
| `SaveResult.ItemsSaved` | `bool` | Whether items were flushed |
| `SaveResult.DefinitionsSaved` | `bool` | Whether definitions were saved |
| `SaveResult.PartsSaved` | `bool` | Always `true` (auto-save) |
| `SaveResult.SessionSaved` | `bool` | Whether spatial session was saved |
| `SaveResult.Errors` | `List<string>` | Per-subsystem error messages |

## Rules & Constraints
- R1: Session save (spatial state) only occurs when both `session.Spatial != null` and `_saveSaveGame != null` are true.
- R2: Save errors in individual subsystems do not abort the overall save — each step is tried independently.
- R3: Part saves are always reported as `PartsSaved = true` regardless of actual disk state, because parts are auto-saved per-edit.
- R4: `OnSaveClicked` is `async void` — fire-and-forget within the UI event handler; exceptions are caught internally.

## Open Questions
- OQ1: `SaveGameScene` receives a `Func<Task<bool>>` returning a simple bool, not `SaveResult`. The richer `SaveResult` detail (which subsystems failed) is lost at the UI layer.
- OQ2: No confirmation dialog before overwriting an existing save — save is immediate on button click.

## Cross-References
- [DungeonGame](../DungeonGame/DungeonGame.md) — hosts the Esc key handler that opens this scene
- [Character](../../Actor/Character/Character.md) — character state being persisted
- [ItemStructure](../../WorldObject/Item/ItemStructure/ItemStructure.md) — items serialized by `ItemSerializer`
- [GameFlow overview](../README.md) — navigation map
