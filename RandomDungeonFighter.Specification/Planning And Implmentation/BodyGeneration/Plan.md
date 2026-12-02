# Body Generation head POC (Feature #100)
Approved 2026-12-02. Stacked on feature #80 acceptance branch to reuse working Godot host; no production anatomy changes. One batch, no compile or tests before code completed.
## Stories
- #101 Menu route and viewport
- #102 Immutable mesh and closed oval (~10k triangles)
- #103 Configurable weighted landmarks
- #104 Sparse additive target model
- #105 Smooth procedural nose
- #106 Socket depression and modular eyeballs
- #107 Sliders, seed, orbit, wireframe, reset
- #108 CPU and actual native corner blend shapes
- #109 Runtime GLB import, yaw and landmark adjustment
- #110 Imported head experiment (synthetic roundtrip now; supplied head required)
- #111 200-head CPU preparation timing and validation
## Design reference
Reviewed MakeHuman core/algos3d.py (https://github.com/makehumancommunity/makehuman/blob/master/makehuman/core/algos3d.py), Target.apply: indexed deltas, weighted addition and normal update. Independent C# implementation; no code/assets copied. Godot 4.5 ArrayMesh and GLTFDocument documented native APIs. Normalized corner targets have convex bilinear weights and identical positions to direct additive deformation, but native interpolated normals may differ.
## Limits
Clay-only preview. Eyes are embedded spheres with procedural depressions, not open eyelid topology. Nose is local smooth geometry displacement, not a realistic nostril model. Imported static largest mesh by vertex count, multi-surface triangles merged, normalized to height 2 and yaw aligned; UVs retained when complete, original materials/skinning/embedded morphs not used. User-adjusted landmarks; no automatic facial recognition. Actual realistic head not yet supplied. No game data, combat, persistence or population changes.
## Validation
New tests for closed indexed oval, normals, direct/sparse parity, deterministic seed, independent sliders, imported neutral, invalid data, native convex weights. Native scene tests actual blend bake parity, synthetic GLB roundtrip and screen creation, records CPU preparation timing and allocations (not retained mesh memory nor GPU throughput). Manual test: enter/exit menu, drag orbit/zoom, min/max sliders, compare direct/native, wireframe, repeat seed, load user GLB and fit landmarks, benchmark. Do not mark accepted before actual asset test and user visual approval.
## Architecture
Core owns immutable data and pure generation; Graphics owns native rendering, import and preview, UI owns controls, Game owns route composition. Existing GameRoot >1000 lines debt: only route registration added; extract route registration separately when host decomposition approved. No dependencies added. Existing managed/native gates retained; narrow trigger extension for new stacked branch. Tests intentionally not executed until complete code batch is published.

## S12 - Mouth, ears and chin (#113)
Six morphology sliders (including head scale). Three additional independently weighted integrated geometry targets: closed-mouth lip ridges and crease, lateral bilateral ear contours with bowl depression, chin projection/length. Imported neutral remains unchanged; manual landmark controls for mouth, ears and chin. Five absolute native targets use additive (target - basis) weights rather than corner combinations. No actual mouth opening, jaw animation, separate ear assets or realistic eyelids. Managed regression on 8a0ac7d passed; native 46844535724 failed reading blend shapes in dummy headless RenderingServer before GLB/screen/export checks. Preserve actual readback and roundtrip assertions on separate Linux Xvfb/Mesa compatibility-renderer job; Windows native startup/export gates remain unchanged. New validation pending.
