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


## Cut 3 local-trial stabilisation (#337-#341)

User evidence: seed 1729, Verdant World; fully wet surface refused character spawn. Later mining showed a modal at 25% after 5.3 s for four sparse chunks, a dark rectangular patch, and dense wireframe/possibly buried rocks. User successfully flew to and landed on Toxic Hellworld. These are local observations, not automated acceptance evidence.

Code checkpoint: `96d5d8b62cf6d98a0f7fea8cc2c29eafba073537`. Branch: `feature/procedural-volumetric-world`. No compilation, tests, CI or runtime commands executed by this pass.

| Story | Delivered | Remaining |
|---|---|---|
| #337 C3.18 | Bounded 8-320 m candidate rings near focus and anchor, categorized collider/slope/water/clearance rejection, Find safe spawn with fresh deterministic dry-site search excluding current 2 km area, intentional relocation rather than rebase, stale stream intent cleared | Native dry-site and clearance verification; remote dry site may still fail coarse collider checks; legacy edited region recovery disabled |
| #338 C3.19 | Shared bounded canonical baseline sample cache, 4 m trilinear original-density sampling with 1 m CSG/mesh lattice, existing halo cache, non-modal character excavation/cancel, stage and CPU timing, revision/overlap recheck, dirty native mesh replacement when surface reference and resident keys unchanged | First/new ownership/rebase builds still replace scene; CPU seam joining still traverses surface, no measured real-time latency or exact 4 m approximation error |
| #339 C3.20 | Source biome attributes and UV approximation on sparse volume and seams, far-shell backface culling and local angular exclusion, underground visibility sampled at bounded interval, rendered-triangle XZ projection for decorations | Approximate material template and UVs, mixed LOD and near/far footprint still approximate, shader/collider/prop visuals unverified, original texture assets missing |
| #340 C3.21 | Right drag ship orbit, wheel zoom, chase view initially points toward destination, ship-relative far proxy, range diagnostic, 45 s nominal cruise plus final slowdown and radius-relative closure cap, slower descent | Actual visual continuity, camera basis transition, flight duration and destination staging unverified; representation switch remains possible |
| #341 C3.22 | Managed baseline interpolation/cache regression authored; existing native journey extended with no-modal mining assertion, first-click elapsed evidence and cruise/approach screenshots; manual checklist below | All tests unexecuted; no closure or merge |

Engineering choices: 4 m original density interpolation (not exact original procedural field), bounded 65,536 cached sample entries, 1 m edit samples and 16 m chunk identity unchanged. Cache is derived, not authority. Existing edit ledger and cancellation guards retained. Surface material mapping uses the nearest source vertex attributes per chunk and approximate UV continuity; cave interiors also use this material in the lab. Original textures still need supplying. Globe cutoff is an approximate 2 km local angular exclusion, not exact resident footprint. Final guided approach uses time acceleration changes only; no change to canonical orbital trajectory. Nominal cruise 45 s before final slowdown; descent 30 s before terrain holds. None are performance guarantees.

Actual diff review: checked repository compare and implementation commit diffs. WorldEngine owns original density cache and dry-site selection; graphics owns native meshes, camera, collider publication and visual projection; Game composition exposes existing commands. No production changes or new engine dependencies. Native dirty replacement stages before removing old nodes, restores prior nodes on failure, checks revision and overlap before publication. No oversized new methods. Existing concurrent branch changes to CompactLabPage and ExcavationExtent were not made by this pass and are preserved. Local working trees not accessible or modified. Risks: coarse baseline can shift original surface, root replacement remains for ownership changes, native triangle material inputs and shader require local compilation/runtime check, background mining may still take too long, destination approach and angular mask need visual verification.

Local acceptance:
1. Pull branch and compile locally. Generate seed 1729. Pick a wet site, try Spawn, verify reason counts. Click Find safe spawn, wait, then Spawn. Verify dry level terrain and movement.
2. Click mine at ordinary terrain, with radius 1.5 and 2.5 m. No modal; character can move on previous colliders. Record first click and repeated click wall-clock time, CPU time, cache reuse, revision and memory. Verify cancellation leaves edit revision unchanged. Confirm no duplicate surfaces or fall-through on publication.
3. Inspect the mined area normal graphics and wireframe; compare before/after surface and check dark rectangle, seam/lighting, rock ground placement and underground shell. Verify missing textures remain explicit.
4. Deploy/board ship; right drag and wheel to orbit/zoom while stationary and during autopilot. Cruise to Toxic Hellworld, inspect visible destination growth and approach, capture screenshots; check descent and landing. Return to original planet and verify retained edits.
5. Optionally run native scenario after local build using existing -Cut3 runner. Preserve all prior checks; new no-modal mining and timings are authored only. No timing pass claimed. Keep all stories open pending acceptance.
