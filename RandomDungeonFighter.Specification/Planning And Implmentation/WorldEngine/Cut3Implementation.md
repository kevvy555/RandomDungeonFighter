# Cut 3 implementation checkpoint

Feature #269. Stories #320–#335. Code checkpoint: `023fa18ff91f01b7677e8668ea089e732bca4c91`. Base: `acf77bbb28862dbb47ebc487b679f1be2029a5d5`. MineIT source: `698b09264a7eb4c35a7d53a091bbbb48756cd97d` (read only). No compile, test, CI or runtime command executed for this cut. Issues stay open pending acceptance.

## Delivery

| Story | Delivered code | Remaining / verification |
|---|---|---|
| #320 C3.01 | Source review and detailed plan | Local validation |
| #321 C3.02 | Signed body-fixed 16 m chunks, 1 m sample lattice, ordered edit index, multi-site ledger | Verify canonical mapping and ordering |
| #322 C3.03 | Sparse CPU mesh cache, active neighbourhood, revision-checked staged native uploads | Native scene replacement still swaps whole local root; independently persistent native chunk nodes and incremental edit indexing |
| #323 C3.04 | Halo polygonisation, source height-triangle clipping against resident cube union, exterior solid-difference face transitions | Native degeneracies, face boundaries and mixed-LOD seams; exact far skirts replacement |
| #324 C3.05 | First raycast applies sparse edit directly, background residency and motion guards | Long tunnel, arbitrary depth, collision correctness and smooth movement |
| #325 C3.06 | MineIT-style desired/retained/pending/retiring surface scheduler | Local performance and streaming failures |
| #326 C3.07 | Predicted surface windows and angular far-tile priority | Complete altitude-aware near streaming and flight speed feedback |
| #327 C3.08 | Canonical local surface and sparse rebase with actor preservation | Full camera/flight basis continuity |
| #328 C3.09 | Curved source-sampled six-face hierarchy; parents retained until four child tiles available | Near/far transitions still approximate; far visual skirts, not exact watertight LOD joins |
| #329 C3.10 | Source sky colour and density-dependent altitude blend; airless handling | Visual shader/runtime verification, not physical atmospheric simulation |
| #330 C3.11 | Destination CPU work and staging during cruise; no intended modal overlay; safe approach hold | Hard representation switch still possible; flight guidance and no-loading claim must be tested |
| #331 C3.12 | Bounded scheduler, mesh cache, resident chunk budget, per-frame part attachment and diagnostics | Native resource/time caps and end-to-end memory/flight speed feedback |
| #332 C3.13 | Source generators, terrain/water shaders, texture diagnostics, dynamic source-colour fog | Binary assets still user-supplied; full visual parity incomplete |
| #333 C3.14 | Stream toggle, prediction/worker/upload controls, resident radius/budget, far tile diagnostics | Verify compact layout and controls |
| #334 C3.15 | Authored canonical chunk, residency, seams, site, prediction, LOD and atmosphere regressions; optional native Cut 3 route | No execution; more independent distant-site, rebase and cancellation stress cases |
| #335 C3.16 | Checkpoint and acceptance audit | User validates locally |

## Provisional engineering choices

- 16 m body-fixed cubes, one-metre lattice and a two-metre narrow band for indexed brush influence.
- 64 m sparse neighbourhood (32–128 m control), 256 chunk default budget, 64 MiB derived mesh cache. The ledger has no 128-cell total extent cap. When residency cannot safely advance, motion is constrained instead of dropping collision.
- Two near surface workers by default, one upload part per frame; separate one-worker far tile queue, 60 leaf budget, max level 9, 8 subdivisions per far tile. Count limits are not measured memory or frame-time guarantees.
- Local origin rebase threshold 500 m. Far shell is a visual-only camera-relative proxy, with skirts. Local terrain owns collisions. The local/space view threshold is provisional 12 km.
- Approximate atmospheric colour blend; guided cruise can slow or hold safely while destination terrain is prepared. This is not yet proven uninterrupted planet-to-planet travel.
- Legacy patch retained as diagnostic compatibility mode; the normal first-click path on an unedited surface is sparse. Legacy regions still have their previous extent/site restrictions. Sparse ledger is session memory only; no new persistence format.

## Local test sequence

1. Pull this branch and build locally in your usual environment. Start World Generation Lab.
2. Generate, spawn, aim at original terrain and left-click. Do not load Legacy patch. Confirm committed revision, sparse resident and indexed counts.
3. Walk/mine across the old 128-cell extent. Confirm old edit IDs retained, chunks unload/reload, and collision remains joined. Test adding material and cancellation.
4. Revisit old and new excavation sites, test origin crossing and cube-face boundaries. Compare Wireframe and source textures. Missing texture assets remain explicitly reported.
5. Board/launch; check sky, globe, terrain transition, motion and diagnostics. Cruise to B, disembark and mine; return to A and check original edits. Observe any stalls, seams or loading overlays. An approach hold is expected if terrain preparation is late.
6. Export journey evidence. Existing native journey script has optional `-Cut3` switch. Run only after compiling locally if desired: `./scripts/Run-WorldEngineNativeJourney.ps1 -GodotExecutable <path-to-Godot> -Cut3`. Use `-Headless` only if desired. Existing Cut 2 scenario remains default. The new scenario attempts first-click sparse mining, long tunnel and A/B/A with a no-modal-flight assertion. It is authored, not verified, and may fail on terrain/spawn/seam assumptions.

Do not close stories or merge until acceptance. No MineIT source changes or development branch merge. CI remains dispatch-only.


## C3.17 - Laboratory tab layout regression (#336)

Branch: `feature/procedural-volumetric-world`. Code checkpoints: `8580422d5eedce046dc780995a6e10dc3a69011d`, `d41a20811b23db66797034cfe49dfddb14b71513`, `ae2de2a69a951ceafa25cdff5698187964a35c78`.

The expanded Cut 3 controls exceeded the unscrollable right column. The UI now owns a native TabContainer with six persistent, independently scrollable category pages: World, Graphics, Terrain, Character, Ship, Benchmarks. Game composition assigns the six existing sections explicitly; no action, enablement predicate, tooltip, value, callback or gameplay logic was removed or modified. The left diagnostics also scroll to prevent their minimum height forcing the entire layout beyond the window. The viewport, overlay, font selection and status polling remain unchanged. Tab clipping uses native navigation; both axes can scroll when necessary. World is the initial tab.

Actual diff reviewed: only CompactLabPage and WorldGenerationLabRoute source changes; UI owns presentation, host owns composition, no engine/domain dependency changes, no duplicated controls or state, no oversized methods. Native layout change does not warrant a domain unit test. Existing regression coverage retained. No compilation, runtime, test execution or CI performed. The existing three-column minimum width and native tab/scroll behavior remain local visual acceptance risks. Direct GitHub commits preserve remote history; local worktrees were not accessible or modified.

Manual acceptance: at 1920x1080 and 1280x720 with font 11, 13 and 16, verify all six tabs (use native tab overflow arrows if shown), scroll as needed, generate under World, spawn under Character, focus viewport, move and mine without loading a legacy patch; check Character Remove and Ship Deploy/Board/Launch/Exit/Remove and cruise controls when eligible. Verify input values survive tab changes, help, diagnostics and modal progress remain usable. Keep #336 open pending local acceptance.
