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

## Second implementation checkpoint
- Previous managed run 47071348304 and native run 47071348311 failed before tests at baseline SHA. Corrected CS1673 struct lambda capture in SurfaceAttachmentAnchor and CS1729 target-typed constructor ambiguity in HornSettings; no new execution.
- #238–#244: procedural skull loft, exact neck boundary, independent jaw/tongue bones, eyes/pupils/nostrils, teeth/fangs and fork geometry. Head anatomy is a simplified POC, embedded jaw and facial detail rather than a fully watertight oral cavity. Native material and visual review remain.
- #235: underside-specific compression now fades to zero at head seam. #245–#251: generated pose rotations (idle, slither, sidewind, coil, uncoil, rear, strike), bounded local curvature and approximate nonlocal spine proximity checks; no terrain-aware movement or guarantee of no mesh self-intersections. Jaw and tongue pose controls not yet wired.
- #256–#258: surface-coordinate vertex anchors, horn/spike/crest/fin/rattle and hood geometry. Crest/fins use discrete tapered spines; hood is static expanded geometry, not animated. These remain partial against the full proposal.
- #260–#261: six deterministic preset profiles and seeded variation; UI/profile registration still needed.
- Added seam/pose regression test; authored but not executed. Pure generation remains in existing Core namespace, no native types. No gameplay/save logic changes. Remaining UI, skin layers, native preview, caching/benchmark and full validation outstanding.

## Third implementation checkpoint
- #237: added UV tangent generation and native tangent upload for UV-equipped geometry without baked rest-field override.
- #252–#255: independent skin profile (smooth/oval/diamond/hexagonal scales, size, relief, overlap, belly plates, colours, patterns, roughness, emission), deterministic UV shader with tangent-space normal relief; existing baked noise sampler applied to snake skin sections. Detail root-following uses approximate nearest skin coordinates, not full contact/collision; no separate scale nodes.
- #258: articulated hood surface bones and expansion pose; requires visual/native validation. #260: six species registered in shared preset list; UI routing next.
- #263: owner-bounded rest geometry and uploaded mesh sharing, cached body material; cache key excludes pigment and animation. Native actor poses remain independent. Shared native binding accepts optional mesh resources; existing paths retain defaults. No hair reference constructed for snake preview.
- Added authored cache, deterministic noise, tangent and hood tests. No execution. Shader appearance, joint deformation, resource lifetimes, and approximate attachment follow remain risks.

## Fourth implementation checkpoint
- #259–#262: native body-plan selection and retained snake settings, dedicated Body/Head/Skin/Extras/Pose tabs, shared seed actions, orbit/zoom and wire/skeleton inspection. Unrelated tabs are hidden; existing humanoid and arachnid selection retained. Shared noise editor is reused inside Snake Skin.
- #264: actual snake crowd path in existing viewport harness with 1/10/25/50/100/200 visible actors, shared immutable rest meshes and independent skeletal poses, static/animated frame measurements. No benchmarks executed. Snake crowd uses same seeded profile to measure shared-resource path; distinct-profile workload remains a follow-up benchmark variant.
- No new oversized method or extra engine dependency in Core. UI constructor remains presentation composition; no gameplay/save wiring. Native validation still to author.
