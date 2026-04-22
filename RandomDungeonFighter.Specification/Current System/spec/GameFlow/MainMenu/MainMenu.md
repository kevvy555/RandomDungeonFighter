# Main Menu

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Top-level navigation hub. The first screen shown on application launch. Routes the player to all other game flows. Conditionally shows a "Continue" button when a save game exists.

## Core Concepts
- **Conditional Continue:** The scene receives a `hasSaveGame` boolean at construction time. If `true`, a "Continue" button is shown above "New Single Player Game".
- **Action Injection:** All navigation is provided as `Action` delegates (continue, startSinglePlayer, startMultiplayer, createSelectCharacter, openSettings, openControlTesting, quit). The scene itself contains no routing logic.
- **ForgeAtlas UI:** Buttons use `AtlasTextButton` drawn from `Content/Images/UI/ForgeAtlas.atlas`. Errors loading the atlas are caught and logged; the menu still renders with fallback styles.
- **Uniform Button Width:** All buttons have a minimum width of 600px enforced by iterating `backgroundContainer.GetCells()`.

## Behaviour
1. `OnStart()` calls `InitializeMenuScene()`, attempts to load `ForgeAtlas`, then calls `SetupUI()`.
2. `SetupUI()` creates a full-screen `Table`, pads top 150px, adds a background container with 40px padding.
3. Button render order (when save exists): Continue → New Single Player Game → New Multiplayer Game → Create/Select Character → Settings → Control Testing → Quit.
4. Button render order (no save): New Single Player Game → New Multiplayer Game → Create/Select Character → Settings → Control Testing → Quit.
5. Button clicks invoke the corresponding injected `Action`. No scene transition logic lives inside `MainMenuScene`.
6. Font index 2 is passed to `CreateMenuUi()`; render layer is 999.

## Data Model
| Field | Type | Source | Notes |
|---|---|---|---|
| `_hasSaveGame` | `bool` | Constructor | Controls Continue button visibility |
| `_continue` | `Action` | Constructor | Navigate to in-progress game |
| `_startSinglePlayer` | `Action` | Constructor | Start new single-player run |
| `_startMultiplayer` | `Action` | Constructor | Open multiplayer lobby |
| `_createSelectCharacter` | `Action` | Constructor | Open character creation/selection |
| `_openSettings` | `Action` | Constructor | Open settings scene |
| `_openControlTesting` | `Action` | Constructor | Open control testing screen |
| `_quit` | `Action` | Constructor | Quit application |
| `_forgeAtlas` | `SpriteAtlas` | Runtime | ForgeAtlas texture atlas for button styling |

## Rules & Constraints
- R1: Continue button only renders when `hasSaveGame` is `true`.
- R2: All buttons have minimum width of 600px.
- R3: Button padding is `7.5f`; row gap is `15f` between buttons.
- R4: Atlas load failure is non-fatal — menu renders without atlas textures.

## Open Questions
- OQ1: `_openControlTesting` appears to be a debug/developer feature. Is it intended for production builds?

## Cross-References
- [GameFlow overview](../README.md) — navigation map
- [CharacterSelection](../CharacterSelection/CharacterSelection.md) — destination of Create/Select Character button
- [MultiplayerLobby](../MultiplayerLobby/MultiplayerLobby.md) — destination of New Multiplayer Game button
- [Settings](../Settings/Settings.md) — destination of Settings button
- [SaveGame](../SaveGame/SaveGame.md) — Continue button requires a persisted save game
