# Multiplayer Lobby

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Multiplayer lobby scene for hosting and joining games. Players select a character, browse discovered LAN games, host a new game, or join an existing one. Game list auto-refreshes every 2 seconds via UDP broadcast discovery.

## Core Concepts
- **MultiplayerManager:** Core networking manager. Handles UDP LAN discovery (port 54545), TCP host/client connections (port 54546 default). Maintains `_players`, `_playerStates`, `_discoveredGames` as concurrent dictionaries.
- **MultiplayerLobbyController:** View-model controller. Wraps `MultiplayerManager` + `ICharacterStore`. Manages character list loading, selection, game list browsing, host/join actions.
- **LAN Discovery:** `StartDiscovery()` opens a UDP listener. `HostBroadcastLoop` broadcasts game availability. `DiscoveryTtlSeconds = 5` — games expire after 5s without a broadcast.
- **DiscoveredGame:** Record: `GameId`, `HostName`, `HostAddress`, `PlayerCount`, `MaxPlayers`, `Port`, `LastSeen`.
- **Auto-Refresh:** `Update()` increments `_refreshTimer`. Every 2 seconds: `UpdateDiscoveredGames()`, `RefreshGameList()`, `RefreshPlayerList()`, `UpdateStatus()`, `UpdateActionButtons()`.
- **Message Protocol:** JSON envelope pattern: `MultiplayerEnvelope<T>(Type, Payload)`. Message types: `JoinRequest`, `JoinAccepted`, `LobbyUpdate`, `StartGame`, `PlayerState`, `Leave`.
- **PlayerState Sync:** `PlayerState` record carries `PlayerId`, `X`, `Y`, `SegX/Y/Z`. `ToSpatialCoordinate()` converts to `SpatialCoordinate` for world placement.

## Behaviour
1. `OnStart()` calls `InitializeMenuScene()`, creates `MultiplayerLobbyController`, loads ForgeAtlas, loads fonts (22/28/48pt Cormorant), builds list item styles, calls `SetupUI()`.
2. UI layout: title "MULTIPLAYER LOBBY" → status label → help text → two-column content ([Characters] | [Games & Players]) → button bar.
3. Left column ("Characters"): scrollable character list. Selecting calls `_controller.SelectCharacterAt(index)`.
4. Right column ("Games & Players"): sub-panel with discovered games list + connected player list.
5. Button bar: Back button (invokes `_onCancel`) + "Configure & Start" button (invokes `_startDungeonGeneration(_controller.SelectedCharacterId)`).
6. `Update()` tick at `RefreshInterval = 2f`: calls controller refresh methods, rebuilds game/player list UI tables, updates action button enabled states.
7. Host flow: player selects character → clicks "Host" (action button) → `_controller.StartHosting(maxPlayers)` → `MultiplayerManager.StartHosting(...)` → TCP listener + UDP broadcaster start.
8. Join flow: player selects game from list → clicks "Join" → `_controller.JoinSelectedGameAsync()` → `MultiplayerManager.JoinGameAsync(game, playerName)` → TCP connection to host.
9. "Configure & Start": passes `_controller.SelectedCharacterId` to `_startDungeonGeneration` callback. Transitions to dungeon generation.
10. Status label displays `_controller.Status` (e.g., "Loading characters...", "Retrying...", connection status).

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_characterStore` | `ICharacterStore` | Character persistence |
| `_multiplayer` | `MultiplayerManager` | Core networking manager |
| `_startDungeonGeneration` | `Action<EntityId>` | Start game with selected character |
| `_onCancel` | `Action` | Return to Main Menu |
| `_controller` | `MultiplayerLobbyController` | View-model for lobby state |
| `_statusLabel` | `Label` | Displays `_controller.Status` |
| `_refreshTimer` | `float` | Accumulates delta time for 2s refresh |
| `MultiplayerManager.DiscoveryPort` | `int` | 54545 — UDP broadcast |
| `MultiplayerManager.DefaultHostPort` | `int` | 54546 — TCP game server |
| `MultiplayerManager.DiscoveryTtlSeconds` | `int` | 5 — game broadcast expiry |
| `MultiplayerManager.MaxPlayers` | `int` | Default 4 |

## Rules & Constraints
- R1: Character list loaded asynchronously in controller constructor via `LoadCharactersAsync()`. `LoadTask` is publicly accessible for awaiting.
- R2: Game list refreshes every 2 seconds regardless of connection state.
- R3: "Configure & Start" passes `EntityId` (selected character) — calling code manages dungeon generation configuration.
- R4: Host and Join are mutually exclusive — `StartHosting` and `JoinGameAsync` both call `StopNetworking()` first.
- R5: `LobbyUpdated` event on `MultiplayerManager` triggers when lobby state changes (player joins/leaves).

## Open Questions
- OQ1: "Configure & Start" button name implies a configuration step, but the button directly calls `_startDungeonGeneration` without showing a configuration screen. Is a configuration dialog planned?
- OQ2: `MultiplayerLobbyController.StartHosting` passes `null!` as the `SessionConfig` parameter — this is a known null-safety violation that will require a real `SessionConfig` in future.
- OQ3: `UpdateDiscoveredGames()` calls `_multiplayer.UpdateDiscoveredGames()` but the implementation of that method was not reviewed — TTL eviction logic may be inside.

## Cross-References
- [MainMenu](../MainMenu/MainMenu.md) — parent (New Multiplayer Game button)
- [DungeonGame](../DungeonGame/DungeonGame.md) — destination after lobby (dungeon generation → dungeon game)
- [CharacterSelection](../CharacterSelection/CharacterSelection.md) — characters available to select in lobby
- [GameFlow overview](../README.md) — navigation map
