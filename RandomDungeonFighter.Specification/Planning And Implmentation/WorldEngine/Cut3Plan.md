# Cut 3 - Continuous planetary terrain and seamless travel

Approved 2026-12-06. Parent #269. Branch feature/procedural-volumetric-world. RDF baseline acf77bbb28862dbb47ebc487b679f1be2029a5d5; MineIT read-only source 698b09264a7eb4c35a7d53a091bbbb48756cd97d. User reports initial Cut 2 works; no Cut 2 automated validation claimed. No compile/test execution for Cut 3.

## Source reconciliation
MineIT Godot SurfaceChunkStreamingController owns canonical desired/retained windows, separate loaded/pending/retiring collections, worker cap including retired work, per-frame attach limit, cancellation, old-mesh replacement and tangent-frame rebase. It uses source SurfaceChunkDataGenerator, SurfaceChunkMeshFactory, UV tiling, water factory, altitude policy and fog based on window edge. RDF currently builds a complete window in a single job and replaces its entire root; edited terrain is a bounded tangent cube. Reuse source generator/mesh/material/coordinate code already imported; adapt scheduling rather than importing MineIT colony snapshot/discovery, roads or camera/gameplay dependencies. MineIT source tests assert altitude bands and fog/clip math. Keep original tests and write RDF-specific contract tests. Do not claim mixed-resolution seams or flight continuity until implemented and validated.

## #320 C3.01 - Baseline and source reconciliation

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
none

## Implementation and ownership
Pin Cut2 acf77bbb and MineIT 698b0926. Record observed user trial separately from unexecuted tests. Map source controller desired/retained/pending/retiring windows, per-frame attach, camera rebase, altitude policy and fog to RDF; do not import colony discovery, road sampler or snapshot dependencies. Preserve dispatch-only CI and existing regression tests.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Source mapping and divergence recorded; all stories linked to #269; no compile/run.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #321 C3.02 - Canonical sparse volume address and edit index

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
01

## Implementation and ownership
Use signed body-fixed cubic chunk keys with 16 cells at fixed 1 m initial spacing, independent of 1024 m segments and render frames; exact integer sample coordinates with one-cell normal halo; conservative AABBs of oriented CSG operations, ordered immutable per-chunk lookup, revision and duplicate checks. No dense planet allocation. Keep canonical TerrainEdits as sole authority.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Negative coordinates, boundary brushes, multiple distant sites, overlapping ordered add/remove, cross-planet rejection and deterministic rebuild tests authored.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #322 C3.03 - Sparse density chunk mesh generation and lifecycle

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
02

## Implementation and ownership
Generate CPU-only independent chunks, halo gradients on shared lattice; no artificial outer caps. Track desired/retained/pending/dirty revisions, bounded workers and memory; cancellation, stale result rejection and local edit invalidation; native attachment on main thread. Avoid full patch repolygonization. Support multiple disjoint edited regions.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Shared edge/normal agreement, same revision reload, no lost edits, edit beyond old 128 limit, bounded residency; retain old collider until replacement available.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #323 C3.04 - Height-volume ownership and seams

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
03

## Implementation and ownership
Select surface-projection ownership for edited regions; clip original height geometry only under replacement; preserve shader attributes and water/vegetation exclusions; align near volume to existing surface with compatible sample edges; implement mixed-resolution transition or explicit fallback preventing collision gap; retain predecessor on failure.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
No duplicate ground or holes at seams, multi-region and cube-face tests; native seam walking/flight checks.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #324 C3.05 - Automatic mining and underground residency

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
03,04

## Implementation and ownership
Raycast first mining click on original surface, map hit to body-fixed coordinates, generate necessary volume and publish edit transaction only when replacements ready; move through arbitrary chunks, prefetch adjacent solid and edited geometry near actor, unload by retention window; retain manual brush only for lab diagnostics.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
First click changes terrain; walk/mine beyond 128m; leave/revisit both distant sites; actor/ship clearance and no wrong-planet edits.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #325 C3.06 - MineIT-style incremental surface streamer

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
01

## Implementation and ownership
Extract adaptable CPU chunk build from current WorldLabBuilds; preserve source addressing, sampler, UV/mesh/water/decoration rules. Maintain desired, retained, pending and retiring; prioritize near/predicted; bounded jobs and per-frame attachments; re-use resident nodes and never clear scene for routine movement.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Move across chunk boundaries without blocking whole window; cancellation on travel/reset; failures visible; source-equivalent fog and window diagnostics.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #326 C3.07 - Predictive horizon and altitude LOD

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
06

## Implementation and ownership
Derive target from canonical position, tangent velocity, altitude and approach direction; multi-resolution concentric footprint with shared sample coordinates; retain coarse ancestor until children ready; conservative far clip and horizon coverage; source altitude policy adapted to RDF.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Deterministic priority, no uncovered ownership at refine/coarsen; native flight horizon checks; cap work and memory rather than total traversable distance.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #327 C3.08 - Floating-origin continuity

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
03,06

## Implementation and ownership
Rebase loaded mesh transforms from canonical anchors; preserve actor position, velocity, camera aim and movement target, landed ship and edit identity in new basis. Frame transition single authoritative state and continuous motion at common epoch.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Roundtrip world/local tests; near and underground rebases, ship takeoff/landing, camera continuity; no stale uploads.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #328 C3.09 - Planet-scale continuous curved geometry

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
07,08

## Implementation and ownership
Build cube-sphere hierarchical planetary geometry from same height generator, with parent/child ownership and aligned edges; globe and local representation overlap only for transition, not competing colliders. Separate physical positions from render scale; far bodies remain angularly consistent.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Stable visible horizon and planetary silhouette; no hard replacement at altitude; inspect cube-face boundaries and source visual parity.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #329 C3.10 - Atmospheric presentation

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
09

## Implementation and ownership
Gradual altitude-dependent sky/ambient/fog based on planet atmosphere and radius; directional light continuity, airless bodies, no hard-coded Earth atmosphere for all; preserve view during frame change.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Continuous appearance in ascent/descent; atmosphere-free planet test; explicit approximation.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #330 C3.11 - Continuous flight streaming coordinator

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
06,07,08,09,10

## Implementation and ownership
Advance flight motion while CPU destination generation occurs; prefetch destination during cruise, keep source/approach visual fallback, avoid blocking busy overlay for ordinary flight; readiness gating/deceleration before contact; preserve state on failure/cancel, no teleport or fake completion.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
A to B to A with no modal loading overlay, physically continuous position and velocity, landing only when colliders ready; failures remain recoverable.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #331 C3.12 - Work and memory budgets

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
03,06,11

## Implementation and ownership
Bound active+retiring jobs, attach budget and resident caches; memory by subsystem, queue depth, latency, throughput; prioritize collision and near terrain. Adaptive speed ceiling derived from ready corridor and measured generation; no arbitrary global cap on edits.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Eviction retains ledger, bounded queue under rapid movement, safe stopping, benchmark long trip and repeated visits.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #332 C3.13 - Source renderer parity

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
01,06,09

## Implementation and ownership
Audit source material profile, texture paths, terrain attributes, water, vegetation, LOD fog. Reuse imported shader/material factories, record missing original assets, fallback explicit; no new source assets or changes to MineIT.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Texture presence diagnostics, comparable native screenshots, wireframe and LOD overlay; unresolved binary parity explicitly recorded.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #333 C3.14 - Lab controls and diagnostics

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
05,07,11,12

## Implementation and ownership
Keep compact single-screen controls; add streaming settings, prediction and budget knobs, resident/pending/retiring counts, edit chunk/site counts, LOD boundaries, camera/flight and origin state. Avoid fake values. Retain explicit manual diagnostic load actions.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Controls wired and documented, no accidental regeneration/reset, ordinary movement no modal overlay.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #334 C3.15 - Native continuous journey regression

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
05,08,11,14

## Implementation and ownership
Author local runtime scenario: first-click mining, long tunnel across old limit, distant second site, rebases, takeoff, approach, land B, return A. Assert no modal overlay in flight, actual physics/traversal, unchanged edit identities, bounded residency, continuity and cancellation. Preserve Cut2 suite.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Headless/native runner and JSON evidence authored; no execution until user permits.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.

## #335 C3.16 - Acceptance and performance audit

Parent #269 | Cut 3 approved 2026-12-06 | feature/procedural-volumetric-world

## Dependencies
12,13,15

## Implementation and ownership
Document exact commits/source provenance, provisional parameters, limitations, tests written/unexecuted; capture frame P95/P99, actual jobs/attachment timings and memory in runtime harness; identify remaining gaps honestly. No production integration, durable saves, RPG or merge.
WorldEngine domain owns canonical state; GraphicsEngine owns native scene and resources; Game composes; UI presents. Reuse existing code and source MineIT generator. Keep production unchanged.

## Acceptance / regression authoring
Story evidence and local acceptance checklist; no claims of passed tests or seamless experience before actual verification.

## Delivery
Read applicable source/tests, record diff and limitations. Author tests but do not compile or execute. CI dispatch only. Do not close before acceptance or merge to Development.
