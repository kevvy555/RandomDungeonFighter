# Networking

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The `CoreGameEngine.Networking` namespace implements **local-network multiplayer** using a UDP broadcast discovery layer and a TCP game-session layer. It is intentionally lightweight — designed for same-LAN co-op, not internet play. All multiplayer state is managed by `MultiplayerManager`, which handles lobby discovery, host/join lifecycle, and in-session player synchronisation.

## Components

### MultiplayerManager

Central multiplayer orchestrator. Owns all sockets, player state dictionaries, and game lifecycle events.

```csharp
public sealed class MultiplayerManager : IDisposable
{
    public bool IsHosting { get; }
    public bool IsConnected { get; }  // IsHosting || _serverConnection != null

    // Lifecycle
    public Task StartDiscoveryAsync(CancellationToken ct)
    public Task StartHostingAsync(string playerName, CancellationToken ct)
    public Task JoinGameAsync(DiscoveredGame game, string playerName, CancellationToken ct)
    public Task LeaveGameAsync(CancellationToken ct)

    // Events
    public event Action<LobbyUpdate>? LobbyUpdated;
    public event Action<SessionConfig>? GameStarted;
}
```

**Network configuration:**

| Constant | Value | Purpose |
|---|---|---|
| `DiscoveryPort` | 54545 | UDP broadcast port for game announcements |
| `DefaultHostPort` | 54546 | TCP port the host listens on |
| `DiscoveryTtl` | 5 seconds | Time before a discovered game expires from lobby list |
| `MaxPlayers` | 4 | Maximum players per game |

**Thread safety:** All player collections are `ConcurrentDictionary` — safe for concurrent reads/writes from network receive threads.

**In-memory state:**

| Collection | Key | Value | Purpose |
|---|---|---|---|
| `_players` | `Guid` (PlayerId) | `PlayerInfo` | All players in current lobby |
| `_playerStates` | `Guid` (PlayerId) | `PlayerState` | Live spatial positions during session |
| `_discoveredGames` | `Guid` (GameId) | `DiscoveredGame` | Games found via UDP broadcast |

**Discovery flow (client):**
1. `StartDiscoveryAsync` opens a UDP socket and listens on `DiscoveryPort`.
2. Received announcements are deserialised into `DiscoveredGame` records.
3. Games with `LastSeen` older than `DiscoveryTtl` are pruned before each `LobbyUpdated` event.

**Hosting flow:**
1. `StartHostingAsync` starts the UDP broadcaster (announces self periodically) and opens a TCP listener on `DefaultHostPort`.
2. On client `JoinRequest`, host validates capacity, creates a `PlayerInfo`, and broadcasts a `LobbyUpdate` to all connected clients.
3. `GameStarted` fires when the host calls start — carries the `SessionConfig` so all clients can initialise identical sessions.

**Join flow:**
1. `JoinGameAsync` opens a TCP connection to `DiscoveredGame.HostAddress:Port`.
2. Sends a `JoinRequest`; receives `JoinAccepted` with current player list and game id.
3. `IsConnected` becomes `true`.

---

### Message Types

All messages are identified by a string type constant, then deserialised into a strongly-typed record.

**Type constants (from `MultiplayerMessageTypes`):**

| Constant | String Value | Direction |
|---|---|---|
| `JoinRequest` | `"join_request"` | Client → Host |
| `JoinAccepted` | `"join_accepted"` | Host → Client |
| `LobbyUpdate` | `"lobby_update"` | Host → All Clients |
| `StartGame` | `"start_game"` | Host → All Clients |
| `PlayerState` | `"player_state"` | Any → All |
| `Leave` | `"leave"` | Any → Host |

---

### Message DTOs

**Lobby & session messages:**

```csharp
record JoinRequest(Guid PlayerId, string PlayerName);

record JoinAccepted(Guid GameId, List<PlayerInfo> Players, int MaxPlayers);

record LobbyUpdate(List<PlayerInfo> Players, int MaxPlayers);

record StartGameMessage(Guid GameId, SessionConfig Config);

record LeaveMessage(Guid PlayerId);
```

**In-session spatial sync:**

```csharp
record PlayerState(
    Guid PlayerId,
    float X, float Y,
    long SegX, long SegY, long SegZ)
{
    SpatialCoordinate ToSpatialCoordinate()
        => new(X, Y, SegX, SegY, SegZ);
}
```

> `PlayerState` carries both tile-local (X, Y) and segment-address (SegX, SegY, SegZ) coordinates so the receiver can reconstruct a full `SpatialCoordinate` without additional lookups.

**Discovery record:**

```csharp
record DiscoveredGame(
    Guid GameId,
    string HostName,
    string HostAddress,
    int PlayerCount,
    int MaxPlayers,
    int Port,
    DateTime LastSeen);
```

**Player identity:**

```csharp
record PlayerInfo(Guid PlayerId, string Name);
```

---

## Data Flow

```
UDP broadcast receiver
  → MultiplayerManager._discoveredGames (TTL-pruned)
  → LobbyUpdated event → MultiplayerLobbyScene (UI refresh)

Client: JoinGameAsync
  → TCP connect to host
  → Send JoinRequest
  → Receive JoinAccepted (player list, game id)
  → IsConnected = true

Host: StartHostingAsync
  → TCP listener accepts incoming JoinRequest
  → Broadcasts LobbyUpdate to all clients
  → On game start: sends StartGameMessage (with SessionConfig)
  → GameStarted event fires → GameFlowController.GoToDungeon()

In-session:
  Each frame (or on movement): send PlayerState
  → _playerStates[PlayerId] updated
  → Renderer reads remote player positions from _playerStates
```

---

## Rules & Constraints

- R1: `MaxPlayers = 4` — hard-coded; host rejects join requests when at capacity.
- R2: `DiscoveryTtl = 5s` — games not seen for 5 seconds are removed from the lobby list.
- R3: `PlayerState.ToSpatialCoordinate()` must be used to reconstruct full world position — raw X/Y alone is insufficient.
- R4: UDP is used exclusively for discovery (fire-and-forget); all reliable lobby/session communication is TCP.
- R5: `IsConnected` is derived — `true` if hosting OR if a server connection exists; callers should not cache it.

## Known Gaps

| Gap | Detail |
|---|---|
| No NAT traversal | Designed for LAN only — no STUN/TURN or relay |
| No message serialisation format documented | JSON vs binary not specified in read files |
| No reconnection handling | Leave + rejoin not tested; `LeaveGameAsync` cleanup not fully documented |
| `PlayerState` sync frequency | Not throttled in read code — potential bandwidth issue at high frame rates |

## Cross-References

- [GameFlow/MultiplayerLobby](../../GameFlow/MultiplayerLobby/MultiplayerLobby.md) — UI consuming `LobbyUpdated` event
- [CoreGameEngine/Gameplay](../Gameplay/Gameplay.md) — `GameFlowController.GoToDungeon()` triggered by `GameStarted`
- [CoreGameEngine/Spatial](../Spatial/Spatial.md) — `SpatialCoordinate` used in `PlayerState`
- [CoreGameEngine/Gameplay](../Gameplay/Gameplay.md) — `SessionConfig` carried in `StartGameMessage`
