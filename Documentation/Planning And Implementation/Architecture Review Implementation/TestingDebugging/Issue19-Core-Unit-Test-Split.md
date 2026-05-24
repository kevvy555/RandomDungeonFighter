# Issue 19 — Core Unit Test Split

**Severity:** Medium  
**Refactor stage:** 1–2 (ongoing)  
**Depends on:** None  
**Related:** [Unit Test Gap Analysis](../../Core%20Graphics%20DAL%20Unit%20Test%20Gap%20Analysis/Unit%20Test%20Gap%20Analysis.md), [TestLayerConventions](../../Core%20Graphics%20DAL%20Unit%20Test%20Gap%20Analysis/TestLayerConventions.md), Issue 01

---

## 1. Deep dive — current architecture

### Test projects (as of review)

| Project | Role |
|---------|------|
| `CoreGameEngine.IntegrationTests` | Broad behavioral coverage, slower, multi-subsystem |
| `CoreGameEngine.Tests` | Emerging fast unit tests (git status: new) |
| `GraphicsEngine.Tests` | Rendering math, routing, some Core types |
| `DAL.Tests` | Growing storage coverage |

### Gaps (from gap analysis)

Zero direct tests for: `Input`, `Doors`, `Networking`, `Sound`, `Storage` ports, much of `Items/Crafting`, `Services/Persistence`.

`GameSessionController` — no isolated tests.

### Risk for refactors

Issues 1, 5, 6, 17 are high-churn without characterization tests.

---

## 2. Problem analysis

**Why it matters**

- Integration-only feedback loop slows CI and blames wrong layer on failure.
- Developers skip tests for “small” Core changes.

**Future failure modes**

- Refactor paralysis on GSC
- 10+ minute CI

---

## 3. Target design

### Layer conventions (enforce)

| Layer | Project | Max duration | Scope |
|-------|---------|--------------|-------|
| Unit | `CoreGameEngine.Tests` | &lt; 5 s total goal | Pure functions, pipeline steps, key maps, serializers (in-memory) |
| Integration | `CoreGameEngine.IntegrationTests` | CI parallel | Save round-trip, dungeon gen, combat scenarios |
| Graphics unit | `GraphicsEngine.Tests` | fast | Layout, routing, no GPU |
| DAL unit | `DAL.Tests` | fast | File stores, JSON |

Mirror folder structure: `{FileUnderTest}Test.cs` per project rule 11.

### Priority queue (first 30 tests)

1. `DungeonKeyMapTest` → Core (exists in Graphics today — duplicate or move)
2. `DamagePipelineService` step tests (partial exists)
3. `DoorSwingCalculatorTest`, `DoorManagerTest`
4. `DeterministicOrderingTest`, `MaterialResolverTest`
5. `SessionStateSerializer` round-trip (after Issue 17 Phase 1)
6. `GameSessionController` mode characterization (Issue 01 Phase 0)

---

## 4. Implementation plan

1. Finalize `CoreGameEngine.Tests.csproj` references (Core only, no Graphics).
2. Document conventions in [TestLayerConventions.md](../../Core%20Graphics%20DAL%20Unit%20Test%20Gap%20Analysis/TestLayerConventions.md) — add link to this issue.
3. Move tests that do not need filesystem/GPU from Integration → Unit (incremental).
4. Add CI job or filter: `Category=Unit` vs `Category=Integration`.
5. Block Issue 01 Phase 2 on GSC characterization tests.

### Metrics targets

- Core unit tests: 80+ files within 2 milestones (align with gap analysis roadmap)
- Integration count stable or shrinking as unit coverage grows

---

## 5. Acceptance criteria

- [ ] `CoreGameEngine.Tests` runs in &lt; 5 s on dev machine (document baseline).
- [ ] Every new Core service ships with `{Name}Test.cs` in matching folder.
- [ ] Gap analysis table updated with coverage counts post-milestone.

---

## 6. Risks

**Change size:** Medium (ongoing) | **Risk:** Low
