# Issue 20 — Graphics Boundary Architecture Tests

**Severity:** Medium  
**Refactor stage:** 1  
**Depends on:** None (enable before Issue 05–06)  
**Related:** Issue 13, Issue 05, Issue 08

---

## 1. Deep dive — current architecture

### What Graphics tests do well

- `PickupClickResolver`, foreshortening, `DungeonInteractionControllerTest` (static routing)
- `MiningSwingWallStopTest` — presentation behavior
- `DungeonKeyMapTest` — Core type tested via Graphics project

### What they do not guard

- New call sites to `GameSessionController.TryDigVoxelAt` from Graphics
- Direct `CombatService.ResolveCombat` from HUD
- Duplicate drop spawn lists vs Core authority

### Violations today (baseline for test)

| API | Example file |
|-----|----------------|
| `TryDigVoxelAt` | `MiningSwingHandler.cs` |
| `ResolveCombat` | `DungeonHudController.cs` |

Tests should fail when count increases, pass when Issues 5–6 complete.

---

## 2. Problem analysis

**Why it matters**

- Architectural refactors regress silently — unit geometry tests still pass.
- Code review alone misses new coupling.

**Future failure modes**

- Developer adds “quick fix” dig in renderer
- Issue 05 half-done with dual paths

---

## 3. Target design

### Option A — Reflection scan test (fast to adopt)

`GraphicsEngine.Tests/Architecture/GraphicsCoreBoundaryTest.cs`:

- Load `RandomDungeonFighter.GraphicsEngine` assembly
- Find methods calling forbidden member names on `GameSessionController` / `CombatService`
- Allowlist file list until Issues 5–6 done

### Option B — Roslyn analyzer (stronger)

Analyzer `RDF001`: Graphics cannot invoke `TryDig*` on session controller.

Ship in `RandomDungeonFighter.Analyzers` project referenced by Graphics csproj.

### Allowlist format

```csharp
// Allowed until Issue 05 Phase 2 complete:
"MiningSwingHandler.cs"
```

Shrink allowlist each sprint.

---

## 4. Implementation plan

1. Add baseline test documenting current violations count (expected fail or allowlist).
2. Implement scan for `TryDig`, `TryDigSurface`, `ApplyVoxelErosion`, `ResolveCombat`.
3. Wire into CI.
4. After Issue 05 Phase 1, remove `MiningSwingHandler` from allowlist.
5. After Issue 13, remove HUD debug from allowlist or ban entirely.

### Optional

- NetArchTest package dependency if approved for repo

---

## 5. Acceptance criteria

- [ ] CI fails when new forbidden call added outside allowlist.
- [ ] Allowlist empty after Issues 5, 6, 13 complete.
- [ ] README in test folder documents forbidden APIs.

---

## 6. Risks

**Change size:** Small–Medium | **Risk:** Low — may need allowlist maintenance during transition
