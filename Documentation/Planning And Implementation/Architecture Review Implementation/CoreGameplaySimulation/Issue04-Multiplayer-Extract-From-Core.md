# Issue 04 — Multiplayer Extract From Core

**Severity:** Medium  
**Refactor stage:** 3  
**Depends on:** Issue 01 (stable session tick API) recommended  
**Related:** Issue 04 in networking tests gap (none today)

---

## 1. Deep dive — current architecture

### Location

`RandomDungeonFighter.CoreGameEngine/Networking/MultiplayerManager.cs` — UDP/TCP sockets, host/client roles, player position sync.

### Coupling to session

`GameSessionController.Update` calls `_multiplayer.UpdateLocalPlayer(...)` in active traversal modes — network I/O on the hot simulation path.

### Host wiring

`Game1` constructs `MultiplayerManager` and passes into session/scene bootstrap alongside Core gameplay services.

### Why it was placed in Core

Likely convenience: multiplayer state mirrors `GameSession` player position. Core has no MonoGame dependency, so sockets were considered “portable.”

---

## 2. Problem analysis

**Why it matters**

- **Transport concerns** (timeouts, packet loss, socket lifecycle) are not gameplay rules.
- Engine-agnostic Core should expose **sync contracts**, not `UdpClient`.
- Headless unit tests load networking types unnecessarily.

**Future failure modes**

- Cannot swap to Steam/EOS without editing Core
- Server-authoritative sim blocked by client-side socket code in rule layer

---

## 3. Target design

### New assembly (recommended)

`RandomDungeonFighter.Networking` (net8.0):

- References Core **only** for DTOs (positions, player ids) — or define DTOs in Core `Networking/Models` and implementations in Networking project
- Contains `MultiplayerManager` moved verbatim initially

### Core contract

```csharp
public interface IMultiplayerSessionSync
{
    void PublishLocalPlayer(PlayerSyncState state);
    IReadOnlyList<RemotePlayerSyncState> GetRemotePlayers();
    bool IsHost { get; }
}
```

`NoOpMultiplayerSessionSync` for single-player.

`GameSessionController` depends on `IMultiplayerSessionSync`, not concrete manager.

### Graphics / Host

`Game1` wires real implementation from Networking assembly.

---

## 4. Implementation plan

### Phase 1 — Interface extraction (behavior preserved)

1. Add `IMultiplayerSessionSync` + DTOs in Core `Networking/`.
2. Make `MultiplayerManager` implement interface (stay in Core temporarily).
3. Inject interface into `GameSessionController`.

### Phase 2 — Move implementation

1. Create `RandomDungeonFighter.Networking.csproj`.
2. Move `MultiplayerManager.cs`, models, socket helpers to new project.
3. Graphics `Game1` adds project reference to Networking.
4. Core retains only interface + DTOs.

### Phase 3 — Authority model (optional future)

1. Document whether sync is client-authoritative or host-authoritative.
2. If server sim: `PublishLocalPlayer` becomes command submission only.

### Tests

- `NoOpMultiplayerSessionSync` test: session update without network
- Integration test moved to Networking test project (loopback host/client)

---

## 5. Acceptance criteria

- [ ] Core `.csproj` has no socket types (`System.Net.Sockets` usages only in Networking project).
- [ ] Single-player path uses `NoOpMultiplayerSessionSync`.
- [ ] Existing multiplayer lobby + dungeon sync manual test still works.

---

## 6. Risks

| Risk | Mitigation |
|------|------------|
| Circular refs | DTOs in Core, impl in Networking |
| Lobby scene breakage | Move incrementally; Phase 1 is interface only |

**Change size:** Large  
**Risk:** Medium
