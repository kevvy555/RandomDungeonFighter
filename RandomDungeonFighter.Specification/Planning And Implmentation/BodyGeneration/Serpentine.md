# Serpentine POC (approved 2026-12-03)

Parent #100; draft PR #112; existing feature/body-generation-poc.
R01–R36 correspond to proposed S01–S36, ordered issues #230–#265.
Baseline 58ed9c9ff6fd1edbdd37ec635d599e77ab23b857. Previous monster/noise validation was requested at this SHA; results not verified in this checkpoint.
No gameplay, DAL, persistence, or prior body renderer changes.

## Review and scope
Core owns pure reference geometry, validated parameters, seed identities, spline frames and CPU skin reference; GraphicsEngine owns Godot mesh/animation binding and UI owns controls. Reuse existing BodySectionLoft, MorphMesh, CreatureAssembly, IndexedBodySkeleton, BodySkinWeight, CreatureSurfaceBaker, CreatureGenerationCache and NativeCreatureBinding. Existing topology enum ordinals remain intact. Snake presets are not registered in the current shared selector until native routing can distinguish them, to prevent fallback to humanoid/spider.

## Initial implementation checkpoint
- #230 R01: added append-only topology identity; no native selection yet.
- #231 R02: validated lengths/proportions and resolution, versioned identity retained; seed-driven variation remains to implement.
- #232–#234 R03–R05: reusable sampled path loft with transported frames, existing indexed winding/caps and exact duplicate UV seam coordinates. Authored curved-path and invalid-input tests.
- #235–#237 R06–R08: variable width/height, neck and tail profile, girth and height compression; normals through existing mesh; tangent generation and true underside-specific flattening remain pending.
- #245–#246 R16–R17: indexed straight rest spine with 8–64 bones, blend weights and seam-equivalent assignments; head/jaw and native deformation validation pending.
- #263 R34: resolution presets implemented, caching not yet wired.
- All other stories remain unimplemented; no compile/test/CI execution requested. Authored tests not executed. No claim of visual acceptance or performance.
- Existing loft supports 512 rings and 256 sectors; chosen bounds retain this contract. No new oversized methods or Godot dependencies in Core. Explicit reversal rejection is not a general self-intersection solver.
