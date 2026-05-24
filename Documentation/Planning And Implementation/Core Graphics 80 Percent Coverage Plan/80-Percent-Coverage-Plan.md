# Core and Graphics — 80% line coverage plan

Date: 2026-05-22 (review pass)

## Goal

Raise **assembly-filtered line coverage** (coverlet / OpenCover sequence points on the production DLL only) to **80%** for:

| Assembly | Test project | Metric |
| --- | --- | --- |
| `RandomDungeonFighter.CoreGameEngine.dll` | `RandomDungeonFighter.CoreGameEngine.Tests` | Line %, `CoverletInclude=[RandomDungeonFighter.CoreGameEngine]*` |
| `RandomDungeonFighter.GraphicsEngine.dll` | `RandomDungeonFighter.GraphicsEngine.Tests` | Line %, `CoverletInclude=[RandomDungeonFighter.GraphicsEngine]*` |

**Out of scope for this plan:** DAL (separate gate), `CoreGameEngine.IntegrationTests` (workflows only; does not count toward unit thresholds).

## Current baseline (measured 2026-05-22)

Command:

```powershell
dotnet test RandomDungeonFighter.CoreGameEngine.Tests --configuration Release /p:CollectCoverage=true
dotnet test RandomDungeonFighter.GraphicsEngine.Tests --configuration Release /p:CollectCoverage=true
```

| Assembly | Tests | Line % | Branch % | Method % | coverlet floor (`Threshold`) |
| --- | ---: | ---: | ---: | ---: | ---: |
| CoreGameEngine | 798 pass, 1 skip | **64.08%** | 44.35% | 65.45% | 63 |
| GraphicsEngine | 703 pass | **22.14%** | 17.53% | 35.29% | 12 |

Gap to 80%:

| Assembly | Points needed (approx.) | Relative effort |
| --- | ---: | --- |
| Core | **+16.0%** (~4,600 sequence points on ~28.9k total) | Medium — mostly orchestration and large services |
| Graphics | **+57.9%** | High — requires sustained refactor + policy tests; Nez/scene glue dominates uncovered code |

Prior audit and conventions: [Unit Test Gap Analysis](../Core%20Graphics%20DAL%20Unit%20Test%20Gap%20Analysis/Unit%20Test%20Gap%20Analysis.md), [CoverageBaselines.md](../Core%20Graphics%20DAL%20Unit%20Test%20Gap%20Analysis/CoverageBaselines.md), [TestLayerConventions.md](../Core%20Graphics%20DAL%20Unit%20Test%20Gap%20Analysis/TestLayerConventions.md).

## Principles (do not regress quality)

1. **Behavioral tests** — assert outcomes (state, DTOs, coordinates, flags), not layout constants alone.
2. **Policy extraction over MonoGame boot** — move pure logic out of `Scene` / `Renderer` / `Controller` into `*Policy`, `*Math`, `*Layout` types in GraphicsEngine; test policies in unit project (pattern already used in both projects).
3. **Core stays engine-agnostic** — no MonoGame/Nez in Core tests; use fakes from `CoreGameEngine.Tests/Support`.
4. **Integration vs unit** — save/dungeon presets/full combat E2E stay in `CoreGameEngine.IntegrationTests`; unit tests use minimal fixtures.
5. **Ratchet floors** — after each phase, bump `Threshold` in the test `.csproj` by ~5 points (never above measured baseline until two green full-suite runs).
6. **CI** — add failing coverlet thresholds only after a phase lands; extend [.github/workflows/dotnet-tests.yml](../../../.github/workflows/dotnet-tests.yml) to fail PRs below floor.

## Coverage accounting

- Report **module row** for each assembly (not session total — Gfx session includes Nez and reads ~13%).
- Optional: publish HTML via ReportGenerator from uploaded OpenCover artifacts for per-file drill-down.
- **Do not** treat integration test runs as substitutes for unit assembly %.

### Graphics-only: code we should not chase with full scene boot

| Category | Examples | Plan |
| --- | --- | --- |
| Entry / host | `Game1.cs`, `Program.cs` | Test `GameBootstrapPolicy` / `SceneBootstrapPolicy` (started); keep `Game1` as thin wiring |
| Dev / graphics lab scenes | `ParticleGraphicsTestScene`, `ButtonTestingScene`, `SelectBoxTestingScene` | Mark `[ExcludeFromCodeCoverage]` **only if** product owner agrees they are non-shipping; otherwise extract any reusable math |
| Nez draw calls | `SpriteBatch`, texture load in `*Renderer` | Extract `*DrawPolicy` / geometry already started; test policy inputs/outputs |

Literal 80% on Gfx **without** extraction is not realistic; the plan assumes continued policy splits on the largest files below.

---

## RandomDungeonFighter.CoreGameEngine — path to 80%

### What already works

- Dedicated unit project (798 tests) mirrors source tree.
- **Session policies** — broad `GameSession*Policy` coverage; `GameSessionControllerTest` exercises snapshot/restore and selected orchestration paths.
- Strong pockets: combat pipeline steps, spatial/collision, doors/input/networking/storage, many Items subdomains.

### Primary line sinks (uncovered or under-covered)

| Lines (approx.) | File / area | Strategy |
| ---: | --- | --- |
| 2469 | `Gameplay/Session/GameSessionController.cs` | More policy extraction for remaining branches; controller tests via `GameSessionTestFactory` for command paths not yet hit |
| 1854 | `Items/Definitions/GameDataSeeder.cs` | Seeder slice tests (per category), idempotent seed, error paths; avoid loading full JSON tree per test |
| 1258 | `Gameplay/Persistence/SaveGameSerializer.cs` | Expand round-trip tests (partial documents, version edges); keep full save contracts in integration |
| 1149 | `Creatures/Monsters/MonsterService.cs` | Unit tests for spawn/update policy slices (`MonsterServiceUpdateTest` pattern) |
| 994 | `DungeonGen/Generation/DungeonLevelGenerator.cs` | Parameterized small-grid generation + validator assertions (extend `DungeonLevelGeneratorParameterizedTest`) |
| 905 | `Physical/Species/InitialSpeciesData.cs` | Data integrity tests (required ids, coherence) — low logic but many lines |
| 834 / 619 | Stub definition services | Mock catalog tests, missing-id failures |
| 777 | `Creatures/Monsters/MonsterAI.cs` | Decision policy tests (`MonsterAIDecisionPolicyTest` pattern), state transitions |
| 713 | `Combat/CreatureMeleeCombatService.cs` | Split pure hit-resolution; integration for full swing |
| 642 | `Gameplay/Session/GenerationController.cs` | Session factory + generation stage transitions |

### Phased work (Core)

| Phase | Target line % | Floor (`Threshold`) | Focus | Est. new tests |
| --- | ---: | ---: | --- | ---: |
| C1 | 69 | 66 | `SaveGameSerializer`, `GameDataSeeder` slices, stub definition services, `GenerationController` | 40–60 |
| C2 | 74 | 71 | `MonsterService` + `MonsterAI`, `DungeonLevelGenerator` validators, `CreatureMeleeCombatService` pure paths | 50–70 |
| C3 | 78 | 76 | `GameSessionController` remaining branches (mining, stairs, surface/underground, door push), `DoorManager` integration with session | 40–50 |
| C4 | **80** | **78** | Mop-up: `InitialSpeciesData`, `CreatureEntity` edge helpers, any file still &lt;50% in report | 20–30 |

**Exit criteria (Core):** Two consecutive Release runs ≥80% on `RandomDungeonFighter.CoreGameEngine`; set `Threshold` to 78 then 80; enable CI coverlet gate.

### Core — folder priorities (if report shows regressions)

| Folder | Note |
| --- | --- |
| `Items/` | Crafting, simulation, magic, persistence DTOs — fill gaps after C1 seeder/serializer |
| `Combat/` | Pipeline already strong; focus `CreatureMeleeCombatService`, motion catalog |
| `Gameplay/` | Session + persistence drive the last +16% |
| `DungeonGen/` | Keep integration for presets; unit tests for validators and small seeds |
| `Physical/` | `CreatureEntity`, species generators — medium ROI |

### Core — leave in integration

- Full save/load contract across DAL + session
- `WhirlEndToEnd`, dungeon generation presets, `WorldDropService` salvage batches
- Procedural equip / large catalog scenarios

---

## RandomDungeonFighter.GraphicsEngine — path to 80%

### Situation

- **22.14%** line coverage despite **703** tests — tests concentrate on rendering math, policies, and controllers; **Scenes** and **draw-heavy services** dominate uncovered sequence points.
- **26** `*Policy.cs` files exist; **49** policy tests — good pattern, incomplete coverage of monoliths.

### Primary line sinks

| Lines (approx.) | File | Strategy |
| ---: | --- | --- |
| 1504 | `Services/Handlers/MiningSwingHandler.cs` | Extend `MiningSwingPhasePolicy`, `MiningSwingRayPolicy` tests; handler = thin delegate |
| 1462 | `DungeonGenerationScene.cs` | New `DungeonGenerationScenePolicy` (validation, layout, state transitions) |
| 1454 / 1415 | `AssemblyCanvasScene` / `ProcessingScene` | Expand existing `*ScenePolicy` tests (layout + command routing) |
| 1316 | `SwingClipFactory.cs` | `SwingClipFactoryPolicy` (exists) — cover remaining clip branches |
| 1295 | `DungeonHudController.cs` | `DungeonHudLayoutPolicy` (exists) — extract update/input routing |
| 1164 | `DungeonTileRenderer.cs` | `DungeonTileDrawPolicy` (exists) — tile culling, layer selection |
| 1149 | `InventoryPopupPanel.cs` | Extract hit-test / slot layout helper; test without UI host |
| 889 | `DebugOverlayRenderer.cs` | `DebugOverlayDrawPolicy` (exists) — complete branch coverage |
| 809 | `Game1.cs` | No boot tests; shrink to policy calls |
| 770 | `DungeonRenderCoordinator.cs` | `DungeonRenderCoordinatorPolicy` (exists) — orchestration order, flags |

**Scenes folder alone:** ~15k+ lines across MainMenu — largest Gfx lever.

### Phased work (Graphics)

| Phase | Target line % | Floor (`Threshold`) | Focus | Est. new tests |
| --- | ---: | ---: | --- | ---: |
| G1 | 32 | 28 | Handlers (`MiningSwingHandler`), `DungeonRenderCoordinator`, foreshortening strategies, `Services/World/*`, `CompactCombatConditionPanel` policy | 60–80 |
| G2 | 45 | 40 | Scene policy wave 1: `DungeonGenerationScene`, `SaveGameScene`, `DungeonGameSceneBootstrap`, `ArenaSetup` (expand tests) | 50–70 |
| G3 | 58 | 52 | Renderers: `DungeonTileRenderer`, `FloorDropRenderer`, `CreatureLimbRenderer`, `MonsterRenderer`, `ItemRenderer` via draw policies | 70–90 |
| G4 | 68 | 62 | UI: `InventoryPopupPanel`, `StatusBar`, `UiAtlasManager` helpers; `DungeonHudController` routing | 40–60 |
| G5 | 75 | 70 | Crafting scenes: `PartAuthoringScene`, `AssemblyCanvas`/`Processing` remaining branches | 50–70 |
| G6 | **80** | **78** | Mop-up + optional dev-scene exclusion policy; `Game1` wiring-only | 30–50 |

**Exit criteria (Graphics):** Two consecutive Release runs ≥80% on `RandomDungeonFighter.GraphicsEngine`; floors ratcheted; CI gate enabled.

### Graphics — refactor checklist (before writing scene tests)

For each scene &gt;400 lines:

1. Identify pure methods (layout rects, validation, navigation, enabled flags).
2. Move to `{Scene}Policy.cs` (static or instance with injected Core services).
3. Scene class calls policy only; unit test policy with NUnit.
4. Avoid `new Game()`, `Core.Start()`, or content pipeline in unit tests.

### Graphics — test infrastructure (one-time, G2–G3)

| Item | Purpose |
| --- | --- |
| `GraphicsTestContext` / fake `Texture2D` stubs | Allow renderer policy tests without MGCB content |
| Consistent `InternalsVisibleTo` | Already on GraphicsEngine — use for coordinator seams |
| Fix test tree typo | Merge `Services/Contollers` → `Services/Controllers` in test project |

---

## Execution order (recommended)

```mermaid
flowchart LR
  subgraph core [Core 64% to 80%]
    C1[C1 Serializer + Seeder]
    C2[C2 Monsters + DungeonGen]
    C3[C3 Session controller]
    C4[C4 Mop-up 80%]
    C1 --> C2 --> C3 --> C4
  end
  subgraph gfx [Graphics 22% to 80%]
    G1[G1 Services + handlers]
    G2[G2 Scene policies]
    G3[G3 Renderer policies]
    G4[G4 UI + HUD]
    G5[G5 Crafting scenes]
    G6[G6 Mop-up 80%]
    G1 --> G2 --> G3 --> G4 --> G5 --> G6
  end
```

**Parallelization:** Core C1–C2 can run in parallel with Gfx G1–G2 (different assemblies). Gfx G3+ should follow G1 policy extraction.

**Suggested calendar (rough):**

| Weeks | Core | Graphics |
| --- | --- | --- |
| 1–2 | C1 | G1 |
| 3–4 | C2 | G2 (+ policy extraction PRs) |
| 5–6 | C3 | G3 |
| 7–8 | C4 | G4–G5 |
| 9–10 | Stabilize, CI gates | G6 + stabilize |

Adjust if phases miss targets; do not raise `Threshold` until measured.

---

## Enforcement and reporting

1. After each phase: run full solution unit tests (`Core.Tests`, `Graphics.Tests`, `DAL.Tests`).
2. Record assembly % in [CoverageBaselines.md](../Core%20Graphics%20DAL%20Unit%20Test%20Gap%20Analysis/CoverageBaselines.md).
3. CI enhancement (when floor ≥70 Core / ≥60 Gfx):
   - Add step: `dotnet test` with `/p:CollectCoverage=true` and fail if below `Threshold`.
   - Or parse OpenCover with `scripts/Measure-Coverage.ps1` (fix module `Summary` parsing for collector XML).
4. Final state: both projects `Threshold=80`, `ThresholdType=line`, `ThresholdStat=total`.

---

## Success metrics (definition of done)

| Criterion | Core | Graphics |
| --- | --- | --- |
| Line coverage ≥80% (2 runs) | Required | Required |
| No new constant-only scene tests | N/A | Required |
| All new/changed production code has matching `*Test.cs` per repo rules | Required | Required |
| Integration suite still green | Required | N/A |
| Shallow placeholder tests removed | Maintain | Maintain |

---

## Risks and mitigations

| Risk | Mitigation |
| --- | --- |
| Gfx 80% blocked by Nez draw code | Mandatory policy extraction; do not rely on headless game boot |
| Core `GameSessionController` too large to test | Continue policy split; cap controller growth |
| Flaky tests from temp paths | Keep `rdf-*` temp dirs per integration conventions |
| Long test runtime | Prefer small fixtures; category `[Explicit]` only for heavy gen tests |
| Coverage gaming (asserting constants) | Code review checklist: each test must fail if behavior breaks |

---

## Immediate next actions (first PRs)

1. **Core C1:** Add `SaveGameSerializer` edge-case tests + `GameDataSeeder` category tests; bump Core `Threshold` 63 → 66 after green.
2. **Gfx G1:** Finish `MiningSwingHandler` delegation to policies; add tests for uncovered branches in `DungeonRenderCoordinatorPolicy`.
3. **Gfx G2 prep:** Scaffold `DungeonGenerationScenePolicy` with layout/validation extracted from `DungeonGenerationScene.cs`.
4. Update `CoverageBaselines.md` after each merged phase.
5. Fix `Measure-Coverage.ps1` module summary (collector XML uses session summary when single module).

---

## Appendix — test inventory snapshot

| Project | Test files (`*Test.cs`) | Source `.cs` files (approx.) |
| --- | ---: | ---: |
| CoreGameEngine.Tests | 194 | 591 |
| GraphicsEngine.Tests | 114 | 205 |

File ratio alone is misleading; **line coverage %** is the gate. Graphics needs disproportionately more **extracted** testable surface area, not just more test files.
