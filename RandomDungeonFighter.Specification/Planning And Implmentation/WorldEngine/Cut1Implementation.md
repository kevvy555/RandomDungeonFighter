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
