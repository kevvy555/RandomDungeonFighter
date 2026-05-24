# Issue 07 — Unify Drop Landing Models

**Severity:** Medium  
**Refactor stage:** 2  
**Depends on:** [World Drop System Unification](../../Planning%20And%20Implementation/World%20Drop%20System%20Unification/Implementation%20Plan.md)  
**Related:** Issue 05, Issue 17 (save drops)

---

## 1. Deep dive — current architecture

### Graphics-only landing

`BallisticDropLandingResolver` (Graphics `Services/World/`) — searches walkable tiles on `session.World` for ballistic landing. **No Core counterpart.**

### Parallel models

| Representation | Project | Purpose |
|----------------|---------|---------|
| `PlacedObject` / floor drops | Core `World/PlacedObjects` | Authoritative world state |
| `WorldItemPickupService`, pickup targets | Core `Services/World` | Pickup rules |
| `DroppedPart`, `DroppedLimb` | Graphics `Services/Models` | Visual + pickup focus helpers |
| `DungeonDropRuntime` | Graphics | Runtime glue lists |

`MiningSwingHandler` spawns into local `_droppedParts` while Core may also register placed objects — dual bookkeeping.

### Tests

Graphics: `PickupClickResolver`, `FloorDropPickupBounds` — geometry only, not Core save round-trip.

---

## 2. Problem analysis

**Why it matters**

- Continue may restore Core drops while Graphics lists are empty → invisible or wrong pickups.
- Pickup authority unclear for multiplayer.

**Future failure modes**

- Duplicate drops on swing
- Orphan graphics entities after load

---

## 3. Target design

### Core authority

- All drops created through `WorldDropService` (or existing pickup pipeline) with `PlacedObject` entries.
- `BallisticDropLandingResolver` moved to `CoreGameEngine/World/PlacedObjects/BallisticDropLandingResolver.cs` — pure tile walkability, no MonoGame.

### Graphics snapshot

```csharp
public readonly record struct FloorDropRenderSnapshot(
    EntityId Id,
    float WorldX, float WorldY,
    string SpriteKey,
    float PickupRadius);
```

`FloorDropRenderer` reads `IReadOnlyList<FloorDropRenderSnapshot>` built from Core state each frame — no parallel `DroppedPart` list for authority.

### Migration

1. Deprecate `DroppedPart` mutable spawn from handler; map from Core ids.
2. `DungeonDropRuntime.SyncFromWorld(World)` each frame after `SyncWorld`.

---

## 4. Implementation plan

1. Read existing [World Drop System Unification Implementation Plan](../../Planning%20And%20Implementation/World%20Drop%20System%20Unification/Implementation%20Plan.md); align steps with this issue.
2. Port `BallisticDropLandingResolver` to Core; unit test with grid fixture.
3. Change `MiningSwingHandler` / mining service to call Core spawn API only.
4. Refactor `FloorDropRenderer` to snapshot model.
5. Remove unused fields from `DungeonDropRuntime` after parity verified.
6. Integration test: dig → drop → save → continue → pickup still works.

---

## 5. Acceptance criteria

- [ ] Landing resolver exists only in Core.
- [ ] Graphics does not own authoritative drop coordinates.
- [ ] Save document round-trip includes all dropped items (see G8 / Issue 17).

---

## 6. Risks

**Change size:** Medium | **Risk:** Medium — pickup UX regressions
