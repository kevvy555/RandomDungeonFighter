# Cut 1 implementation checkpoint — 2026-12-05

Feature #269, branch feature/procedural-volumetric-world. RDF baseline c659d7fe849fd45eddf5125839a936dcc4330d6d. MineIT-Desktop main source 698b09264a7eb4c35a7d53a091bbbb48756cd97d, read-only. User explicitly approved copying the agreed source into public RDF; user requested no compilation or testing. No restore, compile, test, runtime or CI execution; no merge.

## Imported and implemented

- W01: Baseline and distribution approval recorded; original source hashes checked.
- W02: First-party project target declarations aligned to .NET 10 / Godot 4.7.2, global.json and solution references. Compatibility unvalidated.
- W03: 368 WorldGeneration C# and project files match source blob hashes. Two archival ZIPs excluded. Original namespace and deterministic algorithms retained.
- W04: Complete GenerationContent tree, relevant tuning JSON and extracted original content loaders. Lab currently uses default PlanetCreateTuning rather than full game tuning overlay.
- W05: Complete 11-file SubstanceSystem tree and substance catalogue JSON/loader; geology and RDF material consumers not integrated.
- W06/W13–W18: AGENTS updated for isolated lab; 1024 m segmented positions, frame registry, cube-sphere and tangent conversions, basic radial gravity and local render anchor. Frame hierarchy population, orientation transitions, full spatial indexing and physics bridge outstanding.
- W07: Original solar orbit math and actual generated headers, simple scaled overview; no full galaxy map or source visual parity.
- W08: Source height sampler, surface chunks, shader, water topology and decoration placement reused. 3x3 bounded lab window, primitive decoration rendering. Binary textures not transferred due to connector size/transport failure; diagnostic colours and optional local-copy script.
- W09/W10: Main menu World Generation Lab; actual procedural world generation, surface/solar/excavation views, test rooms and shaft. Isolated sessions, not game-state authority.
- W22–W25: Radial height density, ordered in-memory sphere/box/capsule edits, bounded cached lattice, initial cube-edge Marching Cubes variant; no production scheduler, smooth blends, robust topology or parity validation yet.
- W26: **Outstanding**. Surface and volumetric views separate. Seamless replacement, shared boundary stitching and LOD transition not implemented.
- W35: CPU timings, mesh counts, density memory, FPS readouts and interactive rebuild; repeatable performance acceptance suite not yet implemented.
- Six NUnit test methods authored, not executed. No issue marked accepted.

W11/W12, W19–W21, W27–W34, W36 and D34–D40 deferred as agreed. No production migration or independent shared repository. Source import exactness is not proof of runtime equivalence.

## Local trial (unvalidated)

Use .NET 10 SDK and Godot 4.7.2 .NET. Open RandomDungeonFighter.Godot.Game/project.godot, build locally and select World Generation Lab. Alternatively use RandomDungeonFighter.Godot.sln for build diagnostics. To copy approved original ground textures from a local MineIT checkout, run scripts/Copy-WorldEngineAssets.ps1 -MineITRoot <local checkout path> before opening Godot. Script has not been executed. Source tree paths and assets should be checked locally; no MineIT writes. Lab uses original generation JSON, diagnostic colours if textures absent. Test seed/showcase, inspect surface and solar overview, then load density patch, apply remove/add operations or test dungeon. Existing gameplay remains separate.

The branch is a partial implementation checkpoint, not the completed Cut 1. No PR opened to avoid triggering validation ahead of the user's local trial.

## Cut 1 continuation — implementation checkpoints (2026-12-05)

All changes are on the existing feature branch; no compilation, tests, runtime, CI or merge. MineIT is read-only. The earlier checkpoint above is historical, not the current status.

| Commit | Story scope and evidence |
| --- | --- |
| b0ef1bfd62dfe8f1faacd52f62f5c24e30c490a4 | W18/W23: preserve planet-fixed camera and focus across automatic surface reload; freeze brush orientation in the planet tangent basis, validate orthonormal axes; regression authored. |
| f500d73d12de2a69c02fc6a2efe83f3d96760f06 | W09/W35: five sequential CPU rebuild samples, bounded history, median/p95/min/max; seed, settings, revision recorded in status. No GPU/frame-latency claims. Regression authored. |
| 495589139c8c2fbd37a2564498f5c3b4202fcadb | W04/W09: generation settings mapped directly from the imported JSON into engine-neutral MineIT contracts; dependency flags enforced; selectable radius override. No MineIT game-rule dependency. Regression authored. |
| 185d4befc53e133060411af46af3c16932921c71 | W26/W11/W35: equal-resolution two-cell collar and conservative sampled-column promotion; shared density lattice and face contours, separate display nodes, optional highlight, original surface province and source shallow-body diagnostics. Partition equivalence regression authored. |
| 02fd28d442c6094566783b26c9ae5878c83fcf5c | W07/W09: six-face sampled globe with click-to-land using cube-sphere projection. Source biome palette copied from pinned MineIT commit; low-resolution diagnostic representation. |
| 4f92192056f2529e4d2ae819f34186c46926ef9b | W14/W17: generated solar-system subtree, physical AU-to-metre orbital pose, epoch-based Kepler orbit, velocity and spin, active planet frame registered; globe sampling cancellation. Circular orbit regression authored. |

Architecture review: engine-neutral metric coordinates, tuning, brush and orbital contracts remain in WorldEngine; Godot GraphicsEngine owns mesh upload, camera and display; host route owns UI. The lab remains isolated from production. The hybrid collar deliberately uses the same density polygonizer and samples as the volume; it is a geometry/ownership demonstration, NOT native height-renderer replacement, a memory optimization or mixed-LOD stitching. Two cells, five benchmark iterations and 24 globe samples per face axis are provisional lab defaults rather than production constraints. New tests are authored only. The imported geology helper's process-dependent string hashing remains an existing determinism risk; do not assert cross-process parity.

### Remaining first-cut implementation
- Native height-renderer to volumetric patch transition with geometry ownership and seam closure; current collar is equal resolution and isolated.
- Production-equivalent surface streaming/horizon and source texture/decoration visual parity; approved local asset copy still required. Full galaxy overview and physical universe/galaxy translations not present; solar-system frame subtree is implemented.
- Frame-aware sparse density residency and scheduling beyond one bounded lab lattice; gradient/ambiguity robustness and safe terrain ray/collision queries; radial gravity helper exists but physical rebase, collision and gravity demonstrations not integrated.
- Basic depth-resolved bedrock material query/display beyond original surface material and shallow body diagnostics; advanced geology, procedural caves and production migration remain deferred.
- Repeatable travel/flight routes, GPU/physics/frame metrics and exportable benchmark capture beyond repeated CPU rebuild timings.

No story closed or marked accepted. The current branch is suitable for an initial local trial but the full approved Cut 1 is not complete. Local validation instructions above remain applicable; use the new Planet globe, radius override, Highlight height shell and five-rebuild benchmark controls. No testing or compilation was performed.

## Bounded Cut 1 completion checkpoint — 2026-12-05

The preceding partial checkpoint is superseded by this record. The reduced Cut 1 agreement is an isolated laboratory, not full feature #269 production acceptance. This checkpoint delivers a complete set of lab controls for the original generation pipeline, planet exploration, a bounded edited surface/underground region, radial gravity and measurable rebuild/travel scenarios. No restore, compilation, runtime, automated tests, CI or production merge was performed. All new tests are authored only.

| Commit | Implemented scope and architecture evidence |
| --- | --- |
| f0fa4f64b962650fba9a9aa5115605911dde422c | W26/W35: native terrain triangles clipped to a rectangular ownership footprint, imported shader vertex attributes interpolated, original terrain retained outside, shared-lattice volume and height shell inside, boundary zipper strip connecting sampled native and volume contours; decorations excluded within footprint. Single-valued contour validation and explicit isolated-patch fallback. SurfaceSeam regression authored. |
| 101f4f12a331142d5c442723b60cfd9795199fd4 | W16/W24: session-owned LRU base-density tiles, metric anchor/basis and integer lattice keys, identical shared sample coordinates, bounded bytes, edits evaluated separately from immutable base tiles, serial cancellable work. Tile reuse/eviction regression authored. |
| ab2bc5949823542a7c9d0028efb19e783fc0ba44 | W18/W11/W31/W35: exact finite ray/triangle query on sampled revision; original radial depth, province and source shallow ellipsoid category/occurrence query; Godot static triangle colliders and radial-gravity drop probe. Mesh ray regression authored. No invented deep composition. |
| 6b242bc806a2f7fc9e502fb74fff5a1a4e755a4b | W25: interpolated gradients from the same assembled lattice and bilinear saddle decision for ambiguous faces; sphere gradient regression authored. Full interior ambiguity cases and mixed-resolution transition cells remain later work. |
| 41e5a24e9bdab7597bb90ed53d6542a839c07265 | W08/W24/W09: configurable 3x3 through 7x7 native surface window; overlapping CPU chunk records reused on movement, old display retained until staged replacement, nonintersecting native mesh geometry fast path. Manual visual and movement validation required. |
| 7340879f95d5811ae9c4449da9cc601bf95f1df3 | W09/W35: deterministic relative 2 km five-station surface route; five-rebuild scenario; bounded CPU/frame interval capture, p99, peak observed managed memory, chunk reuse and density bytes, JSON export to Godot user directory. Capture regression authored. Frame intervals are not GPU timings. |
| 023373de1077606d0a1523c32a8620b01c96ebd2 | W05/W07/W09: load original substance catalogue and thresholds into isolated original SubstanceSystem; report catalogue category for known shallow body; actual star-sector counts from source scanner rendered as discrete galaxy catalogue overview. Missing content regression authored. No fictional absolute galaxy coordinates. |
| 2012397295572775c5a91fa24a3f1ac77caad42a | W23/W26/W35: constrain edits to active patch plus transition collar; reject out-of-bounds dungeon batches before committing; preserve one active region across overview switching; require reset before relocation/resizing; reject stale mesh revisions and disable probe on stale geometry; explicit resume control. Bounds regression authored. |

Architecture review: engine-neutral terrain, metrics, catalogue and coordinate rules remain in WorldEngine; Godot graphics owns native vertex clipping/upload, visualization, physics objects and input; host route owns controls. Original MineIT project remains read-only, source imports retain their namespace and source contracts, no new gameplay authority or RDF production state. The lab uses one active edited region and one serial worker. The one-cell edit collar, 16-cell base tiles with 16 MiB cache, 1-3 chunk window radius, and five benchmark stations spaced 500 m apart are provisional lab engineering defaults, not production constraints. The native zipper strip handles bounded single-valued side contours; unsupported/missing contours report a fallback to isolated volume. Geometry/visual/physics correctness must be tested locally, and mixed LOD, exact vertex welding, interior ambiguous cases, material/normal parity and cut-throughs crossing patch edges are not guaranteed. Original water is still the native unedited water surface; no underground water simulation.

### Local validation sequence
1. Pull the existing feature branch. Install the targeted .NET 10 SDK and compatible Godot .NET editor. If available, run scripts/Copy-WorldEngineAssets.ps1 -MineITRoot <local MineIT checkout> to copy the approved binary ground textures. Build the Godot solution locally and launch World Generation Lab from the main menu.
2. Generate a showcase world (default seed 1729), verify the substance content count, inspect galaxy catalogue, solar system and globe; click a land location and compare original surface appearance with MineIT. Test surface travel, window radius and automatic origin changes.
3. On a relatively flat dry location, load the density patch (24 cells, 1 m spacing). Inspect whether status reports native terrain joined or isolated fallback. Toggle shell highlighting, carve test rooms/shaft, add/remove a small brush, drop gravity probe and inspect collisions. Check that reset/overview/resume preserve the intended region/revision and that out-of-patch operations are refused.
4. Reset edits to test travel at other locations. Run current-view rebuild benchmark and 2 km route, export JSON, inspect reported counts/intervals, and compare repeated runs. No result or target performance is claimed until this is executed.

### Explicitly outstanding after bounded Cut 1
- Actual local compile and runtime validation, seam/collision/visual defects discovered during trial, full binary texture and original decoration asset parity (source binary connector transfer remains unavailable; script provided), full production streaming/horizon/LOD.
- Physical universe/galaxy absolute translation requires a metric placement model beyond the original integer sector catalogue; current physical orbital subtree and generic frame contracts are available. Multi-region editable terrain and physics-origin rebasing of live gameplay actors remain production work.
- Imported geology helper process-dependent string hashing remains a source determinism risk; advanced host-rock composition, natural caves, yields, persistence, full collision/navigation, mixed LOD and production migration remain deferred. Generic bedrock is explicitly unclassified except imported shallow occurrences. No claim of complete original visual equivalence.
- GPU-specific timing, full acceptance benchmarks and production performance limits need local measurement; current capture reports observed managed memory and frame intervals, not total VRAM or GPU latency.

The reduced bounded laboratory implementation is ready for an initial local trial, pending validation and binary asset transfer. Full feature stories and acceptance remain open; no issue closed or merge initiated.


## Stabilisation following local trial, 2026-12-05

User observed flat or low-relief green terrain, water-like separate plane, visible chunk lines, working galaxy/system overviews, stalled globe, unavailable/unresponsive excavation, and managed memory growth. User approved automatic tests and progress indication; this supersedes the earlier Cut 1 no-execution exception for validation of this checkpoint. Source MineIT Desktop pinned 698b09264a7eb4c35a7d53a091bbbb48756cd97d remains read-only.

- 223843f8ef6014bf569a6ae3b0fe6e0ec25338bb: persistent worker progress snapshots, chunk/tile/row counts, indeterminate stages, cancel and availability gating. Source ProceduralSurfaceProvider warms the bounding rectangle of all grid samples by default; whole-face requests at planetary radius were inappropriate. MineIT source GlobeOverviewWarmFeatureRegions=false; RDF now skips this warm-up and uses row-sized requests with bounded parallelism. Initial overview resolution reduced from 24 to 12. Density now calls the original pipeline height stage directly rather than recomputing hydrology/climate/classification for every sample. Formula unchanged.
- 6f666bb76bda34cd0f6aaee322ce5df41b552d3d: non-scrolling loading/status header, margins, shorter action labels, actual elevation/water/decoration diagnostics, water visibility toggle, session replacement staged until upload success, globe result reused for current session. Source chunk size 1 km, UV tiling 48, canonical resolution 24 verified and lab default aligned. No claim of complete source streaming/rendering parity.
- edf2c7b8ce408a2e7db5ecbb9e4e5ae5801faa0e: correct numbered source feature flag JSON binding and source defaults; regression on disabled flags. Real content pipeline regression (source height vs full surface, chunk mesh, volume, edit/rebuild revision), six-face row sampling/winding/cancellation regression, progress contract regression. Real content test uses a 500 km radius to bound automated cost; full-scale and native display/physics remain necessary.
- Dedicated branch-only workflow runs .NET 10 domain and managed Godot WorldEngine tests on push, retains TRX. Existing unrelated migration workflows preserved. No merge or test suppression. Test results must be read from actual Actions runs, not inferred from authoring.

Remaining: original binary ground textures still require the local copy script (source files approximately 2-4 MB each), native Godot visual/collision/UI execution and full source renderer/decoration parity not established. Memory observed in user screenshot is managed heap, not proof of a leak. New staged session handover prevents mismatched retained scene on cancellation; heap profile and full-sized globe timing remain open. Progress percentages are stage-local; long operations without measurable totals use indeterminate progress. No fake percentages.
