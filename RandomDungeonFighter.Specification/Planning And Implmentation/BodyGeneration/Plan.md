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

## S13-S22 Hair and fur POC (#114-#123)
Deterministic triangle-area sampling, eleven independent growth masks, per-region density and length, common tint, curl, direction, thickness, stiffness, clumping and colour variation. Barycentric attachment recalculated from morphed mesh. Shared generated strand alpha-scissor texture, per-card vertex tint, one tapered ribbon per guide, one batched mesh per head, no shadows. Hard card/triangle limits 500/8000, 200/2400, 60/480, 15/60; sparse regions may produce fewer. Hairless has no geometry. Hair is a prototype with stylized thin ribbons, not a production groom; masks are approximate, no true eye openings or face/torso mesh collision. Guide position constraints and approximate ellipsoid exclusion; only first 20 guides of at most 5 closest crowd heads animate; mesh rebuilt/uploaded for moving heads, no production physics or distance auto-LOD. Crowd tool generates 1/10/50/100/200 unique lower-resolution heads (2,480 triangles each), fixed camera and same heads with hair toggled; records frame wall time, visible draws/primitives and CPU motion+upload, not isolated GPU timing. Local hardware measurement and visual acceptance required. Previous managed/native CI passed at 87f69ba. Native validation scene exercises actual generated hair mesh and 50-head baseline, retains all prior tests. No gameplay integration. All implementation staged before CI.

## Upper-body POC phase (approved 2026-12-02)
Existing feature #100, branch feature/body-generation-poc, draft PR #112, baseline 5f835ab82ffda181c6cb8e73ef2e3df3c6e730aa. Extend the stacked POC in place rather than branch from Development, which lacks the prerequisite head/hair work. User approved all proposed upper-body decisions except digit articulation: fingers and thumbs as visible anatomical geometry, adjustable proportions, rigidly follow the hand; no nails, no separately modelled knuckles, no finger-joint rigging or finger pose controls. Wrist motion remains. No legs, equipment, combat, saves or gameplay changes.

- #135 B01 Code/anatomy review
- #136 B02 Modular mesh definitions
- #137 B03 Tabbed controls
- #138 B04 Torso base mesh
- #139 B05 Torso morph targets
- #140 B06 Neck/head attachment
- #141 B07 Upper arm/shoulder
- #142 B08 Forearm/elbow/wrist
- #143 B09 Hand/finger/thumb
- #144 B10 Arm/hand morphs
- #145 B11 Skeleton
- #146 B12 Weights/deformation
- #147 B13 Seams
- #148 B14 Morph-adjusted skeleton
- #149 B15 Body hair regions
- #150 B16 Posed hair attachment
- #151 B17 Pose controls
- #152 B18 Independent limbs
- #153 B19 Presets/seed
- #154 B20 Diagnostics/overlays
- #155 B21 Crowd benchmark
- #156 B22 Validation

Design: individual torso, neck, arms and hands with shared boundary positions, normals and weights; native skeleton and deterministic morph parameters; existing mesh/delta and hair systems remain canonical. Match game anatomical roles without adding a Thumb type or changing gameplay. BodyPartType.Finger represents digits; existing CreatureRigLayout uses parent attachments and side indices, anatomical profiles provide useful baseline contours but are shared with collision and must not be modified for this visual experiment. Native rendering remains in GraphicsEngine, pure data/algorithms in existing Core BodyGeneration namespace, transient controls in UI, composition in Game. Keep independently generated sections aligned in rest and posed states. No duplicated domain state.

B03 partial checkpoint: reorganize working controls into General, Head, Hair and Diagnostics tabs without rebuilding the preview or changing callbacks; Torso, Arms, Hands and Pose tabs will be added with real controls, not placeholders. Existing head benchmark remains in Diagnostics and crowd controls remain in Hair. Native lifecycle validation extended to check working tabs and switch between them. No test execution yet; use [skip ci] on intermediate commits to honor the approved implementation-first gate. Final batch must restore normal validation on the exact final SHA. Existing parent PR and prior test gates unchanged.

B02 partial: deterministic indexed BodySectionLoft reuses MorphMesh, gives sections exact shared boundary positions when given the same oriented ring and sector count. Optional caps, explicit invalid input/triangle checks, three authored regressions for seam positions, topology/normals and deterministic input. Native weights, seam normal reconciliation, branching shoulder/palm topology and real preview integration remain outstanding. No compile/test execution; no gameplay profile or collision changes. Source and methods within architecture limits.

B04 partial: initial metre-scale contoured torso mesh with lower cap and actual open neck/left/right shoulder boundaries (64/32/32 vertices). Indexed topology, bilateral geometry, deterministic mesh and precise declared-boundary topology regressions authored. Shoulder socket loops are nonplanar cutouts; future neck/arm generation must consume exact boundary samples and reconcile skin weights/normals instead of overlapping caps. Neutral POC only; morphs, preview connection and actual validation outstanding. No gameplay anatomy or collision edits.

B05 partial: 26 normalized torso morph parameters implemented with existing sparse MorphTarget engine, exact neutral reference and stable socket indices. Muscle mass, definition and fat are independent. Two authored managed regression methods exercise all individual extreme targets, deterministic dictionary ordering, invalid values and moved attachment positions. Morphs are approximate anatomical influences, not detailed muscle simulation; combined extreme shape quality, actual UI/native deformation and adjoining sections remain to be verified. No tests executed.

B06–B08/B10 checkpoint: exact nonplanar boundary loft, independent neck, upper-arm and forearm sections generated from actual morphed torso sockets; shared elbow sample loop, wrist loop and metre-scale pivots, independent length/thickness, deltoid/bicep/tricep and forearm morphology. Human species definition inspected: 10 Finger records, two Hand records; thumb is visual fifth digit, no new domain type. Existing game upper/lower arm dimensions are unusually short; POC uses human-proportioned .29/.255 m neutral lengths rather than modifying gameplay definitions. Head-top seam, hands, shared normals/weights, native preview and extreme pose validation remain pending. Three authored regression methods; no execution. Core remains engine-independent; no gameplay or collision changes.

B09/B10 checkpoint: one indexed branching palm mesh with four individually tapered fingers and a side-opening opposed thumb, wrist samples reused exactly. No fingernail/knuckle geometry or digit joints; six hand proportion controls in pure geometry. Distal finger loops share web base edges and thumb consumes an actual palm cutout instead of overlapping a closed palm. Two managed regression methods for five digits, declared wrist-only boundary, index use, finite normals, deterministic proportions and invalid inputs authored. Hand visual shape, extreme morphs and actual native binding remain unvalidated. No gameplay changes; no tests run.

B11–B14/B18 partial: engine-independent assembled 8-section torso/neck/arm/hand geometry; 16 parent-ordered bones (root, lumbar, thoracic, chest, neck/head, bilateral clavicle/upper arm/forearm/twist/hand). Rest pivots regenerate from morph dimensions. Normalized up-to-four influences and identical skin assignments at all seven exact seams; shared normals; CPU reference pose matrices for verification and later hair attachment. Two managed regression methods authored for posed seam equality, normalized weights, rest identity and asymmetric arm independence. No individual digit bones. Native Skeleton3D/ArrayMesh bindings, head seam, pose constraints, corrective morphs, UI and visual joint evaluation still pending. No automated tests run.

B11/B12/B14/B17/B20 partial: native Skeleton3D binds all 16 rest bones, explicit skin inverse binds and four padded influence slots on each independent ArrayMesh. Native rig rebuilds from current geometry and retains pose; bounded degrees, neutral/T/flex/reach, individual shoulder/clavicle/elbow/twist/wrist/spine/neck controls in Core, CPU reference overlay lines. Exact elbow/wrist endpoint weights explicitly assigned. Godot 4.5 docs reviewed for Skin and bake APIs (https://docs.godotengine.org/en/4.5/classes/class_skeleton3d.html and class_meshinstance3d.html). Native validation extended to bake real skinned meshes after process frames and compare against CPU reference at three poses; two new managed pose methods. No native or managed execution yet; UI composition, full head attachment, corrective deformation, hair and crowd remain outstanding. Native rig uses approximate anatomical limits, not full biomechanical collision constraints.

B03/B05/B10/B17/B18/B19/B20 checkpoint: existing single 3D viewport now hosts eight skinned body sections, head, eyes and existing head hair. All eight approved tabs contain real controls; 26 torso, 3 neck, bilateral 10 arm and 6 hand sliders, independent/symmetric editing, bounded spine/neck/arm pose sliders, neutral/T/flex/reach presets, reset and seeded body randomisation, skeleton and posed wire inspection, body/head close-up switch and geometry submission metrics. UI stays transient and delegates rendering via Game composition; no gameplay or save changes. Head uses a temporary closed-head overlap fit rather than a true neck seam; exact procedural head stitching and imported head calibration remain outstanding. Existing head crowd benchmark unchanged, body hair and upper-body crowd performance still outstanding. Body presets other than neutral/seed not yet implemented. Native tab regression updated to eight tabs. No automated validation executed; all stories remain open.

B19 checkpoint: five actual neutral/slim/muscular/heavy/monster morphology presets and deterministic seed generation moved into reusable pure Core model (using existing head seed mixer), paired slider presentation only. One managed regression method authored for seeded determinism and actual generated shape changes, plus native UI validation requires real 16-bone/8-mesh preview rather than only tab names. Fixed escaped metric line breaks. No gameplay changes or test execution. Shape realism and exact procedural head seam, body hair and benchmark remain outstanding.

B15/B16 core checkpoint: reused existing area-CDF deterministic follicle stream, guide and ribbon implementation for 15 independent body regions with per-region growth and style. Combined reference mesh uses one global detail budget (500/200/60/15 cards); body widths/lengths scaled to metres. Re-evaluate barycentric roots and interpolated skin normals on current morphed/posed triangles, reject topology mismatch; one combined ribbon upload per body planned. Body motion does not use head-specific ellipsoid collision; true surface collision remains outside this approximation. Two managed regressions authored for deterministic bounded fur and regional posed attachment. Native preview/control wiring, moving-body measurement and visual validation pending; no tests executed.

B15/B16 native/UI checkpoint: 15 selectable body growth regions each retain their own density, length, thickness, curl, stiffness, direction, clumping, colour variation and colour. Hairless/full-fur presets, copy style, seed, detail and optional motion; existing head hair controls unchanged. One shared-material body ribbon mesh, rebuild roots on setting change, re-evaluate positions/normals on each morph/pose; capped 20 moving guides total. Fixed hand perimeter phase to a neutral reference per side so morphs retain triangle identity. Pose changes reset guide dynamics (no full body collision or continuous groom simulation). Body hair settings independent of head; benchmark integration and native posed visual validation pending. No test execution.

B06/B13 checkpoint: canonical procedural head lower cap removed below fixed latitude; stitch retained 80-sample head ring to exact 64-sample neck loop using deterministic indexed unequal-ring bridge. Existing facial vertices preserved; identical neck boundary rest positions (within float transform tolerance) and normals; head follows the same rigid Head bone used by neck top. Head hair filters discarded triangles; eyes and retained head hair follow original local coordinates. Body view uses CPU head morph for exact seam; existing native blend-shape comparison retained for head-only or imported preview, clearly labelled. Arbitrary imported GLB remains approximate overlap fit; no automatic destructive topology cut or real imported mesh supplied. Two managed regressions authored for boundary topology/positions/normal match, preserved facial vertices and imported rejection. Native visual/pose checks pending. No tests run.

B12 corrective checkpoint: bounded elbow radial volume support and biceps flex in rest space from bend angle, matching both elbow seam samples, keeping shoulder/wrist boundaries fixed. Reuse shared normals/weight checks, retain exact native skin bindings, use corrected rest geometry for wireframe, body hair and native bake reference. CPU corrective mesh reupload occurs only when elbow angles change; not a production GPU corrective implementation, cost must be measured. No full biomechanical collision or soft tissue simulation. One managed regression authored for bounded independent correction, topology and posed seam invariants. No execution.

B21 checkpoint: actual upper-body crowd harness 1/10/50/100/200 seeded upper bodies including attached procedural head, native skinned torso/neck/arms/hands and full head/body fur. Shared material, shared body reference sampling, fixed grid/camera, same actors and four actual rendered phases (static/posed x hairless/fur). 4 warm-up + 12 measured frames each, visible draws/primitives, frame wall/fps and CPU pose/corrective/hair submission. Full-fur fixed benchmark settings and selected detail, current full-resolution body topology, no per-guide wind motion or isolated GPU timing. Existing head-only benchmark retained. Diagnostics controls added; one-character native smoke measurement authored with nonzero visible-geometry checks; local 50/100/200 hardware runs and visual acceptance still pending. No tests executed yet.

## Upper-body validation gate
Implementation checkpoint fe92f3c57bb70a1c41b7e06662f81635194a94b6; all B01–B21 implementation paths staged, B22 automated verification requested. Manifest lists all 22 stories. Added independent native software-rendered 50-actor upper-body run, retaining prior managed/native/head-hair/startup/export gates, logs uploaded; one-actor smoke remains in body generation parity scene. This commit intentionally triggers CI after the code batch. No reported pass until actual results. Manual visual quality, realistic imported head fit (requires supplied asset), full surface collision, GPU hardware performance remain limitations; CPU correction/motion costs are measured rather than hidden. No gameplay or persistence edits, no merge or issue closures.


## Lower-body POC approved 2026-12-02

D01–D13 approved 2026-12-02: same branch and parent; independent connected meshes; game anatomy mapping; five toes each, rigid with no nails; articulated hips, knees and ankles; existing skeleton and morph engine; Pelvis/Legs/Feet tabs; regional hair; symmetrical/asymmetrical controls; isolated POC only; implementation before validation; measure before optimisation.

- [ ] #157 L01 Inspect lower-body integration contracts
- [ ] #158 L02 Extend modular body geometry contracts
- [ ] #159 L03 Generate pelvis and waist connection
- [ ] #160 L04 Generate hip and buttock profiles
- [ ] #161 L05 Generate upper-leg meshes
- [ ] #162 L06 Generate knee geometry and deformation
- [ ] #163 L07 Generate lower-leg meshes
- [ ] #164 L08 Generate ankle geometry and deformation
- [ ] #165 L09 Generate feet, heels and arches
- [ ] #166 L10 Generate individual toes
- [ ] #167 L11 Extend shared skeleton
- [ ] #168 L12 Implement lower-body skin weights and correctives
- [ ] #169 L13 Implement pelvis and hip morphs
- [ ] #170 L14 Implement leg morphs
- [ ] #171 L15 Implement foot and toe morphs
- [ ] #172 L16 Implement symmetrical and independent lower-body editing
- [ ] #173 L17 Extend regional body hair
- [ ] #174 L18 Implement Pelvis UI tab
- [ ] #175 L19 Implement Legs UI tab
- [ ] #176 L20 Implement Feet UI tab
- [ ] #177 L21 Extend poses and animation demonstrations
- [ ] #178 L22 Extend diagnostics and crowd benchmarks
- [ ] #179 L23 Author complete lower-body regression coverage
- [ ] #180 L24 Validate complete lower-body POC

Inspection at upper-body baseline 74787515ccf215ee81739ecf55e3f8f6528def0e. The current human species definition has two UpperLeg (0.38–0.48 m length, ball socket -1.57 to 2 rad), two LowerLeg (0.36–0.44 m length, hinge -2.4 to 0.1 rad), two Foot (0.22–0.28 m depth, ball socket -0.7 to 0.7 rad) and ten Toe slots. Pelvis and buttocks are visual subdivisions of Torso, not new gameplay parts. Toe articulation exists in the domain definition but the approved POC deliberately uses rigid toes, as with fingers. Map thigh/shin/foot/toe to existing roles; keep all definitions, combat, collision, saves and game runtime unchanged. Use human-scale dimensions as initial reference, not hard gameplay restrictions.

The existing engine-independent Core BodyGeneration namespace owns pure MorphMesh, BodyBoundaryLoft, TorsoMorphModel, SkinnedBodySection, BodySeam, BodySkinWeight and rest/pose matrices; Godot GraphicsEngine owns native Skeleton3D and upload/preview, UI owns transient controls, Game owns route composition. Preserve existing enum ordinals and extend parent-before-child rig. Reuse exact shared boundary positions, skin weights and normals, not overlapping primitives. Torso currently has a closed lower cap; expose an opt-in 64-sample waist loop, preserve default capped topology and original neck/shoulder indices. Pelvis should consume the morphed waist samples, then expose two actual hip sockets. Reconcile existing TorsoMorph.PelvisWidth with new pelvis controls; do not duplicate seam authority. Hair reference topology must stay stable across all morphs; extend BodyHairRegion and map reference triangle sections, reuse global follicle budget, pose attachment and one batched body ribbon upload. Existing UpperBodyNativeRig loops dynamically through sections/bones but correctives and poses currently handle arms only. Extend native pose/corrective invalidation, camera framing (currently targets y=.35), crowd bounds/grid, and review hard-coded 16-bone/8-section and tab/region assertions. Retain head-only and upper-body regression coverage. Benchmark 1/10/25/50/100/200, separate hairless/static/posed/motion and record unavailable GPU metrics explicitly. No architectural blocker identified for starting the approved phase; further topology, skinning and visual checks remain required.

L02 initial checkpoint: 50040998984439ddfdd67b82b56277de0a02c95d added TorsoMesh.Waist and opt-in open-waist generation. b9f1fd83a7cb6ce75203f69d4ed63e001771f92a and a13323660377784912d3070e5b4ca15daeee1e31 authored regression cases for boundary manifold, unchanged capped surface and indices, and morph-aware waist samples. Existing default creation and model contracts remain unchanged. No production caller opts into the open waist yet; section/bone additions and actual pelvis stitching are outstanding. Reviewed changed code for ownership, reuse, scope, size, topology and failure paths; no new dependencies or oversized methods. Compilation and test execution intentionally deferred until all approved implementation stories are staged, as with prior phase. No CI pass or visual acceptance claimed.


## Lower-body implementation gate
Implementation checkpoint 788403e7627405cd11920658f82799ca448792cd. L01–L23 implementation staged; L24 requests automated validation on final gate commit. Scope: existing feature #100, draft PR #112, same branch. No gameplay/save changes. All acceptance checkboxes remain open.

- L01–L04 (#157–160): inspection, optional open 64-sample waist (50040998/a1332366), branching pelvis with shared crotch topology and distinct 48-sample hip loops (8b7be8d4/ac074e56/f7a3f5f6). Pelvic width, depth, hip width, gluteal volume, definition, taper and leg spacing; lateral radius bounded by spacing. Torso pelvis-width control remains canonical waist attachment authority.
- L05–L10 (#161–166): independent thigh/shin lofts from hip socket through exact shared knee and ankle rings (f5483fa7/6709fdf2); contoured patella on shared knee surface, heel/arch and actual five connected rigid tapered toes per foot (30085f00/1bccb2a8). No toenails, toe joints or separate knuckles. Knee/ankle contours are part of adjoining meshes rather than redundant separate geometry.
- L11–L12 (#167–168): opt-in full body preserves existing upper-body-only tests/ordinals; 15 sections, 14 shared seams, 25 parent-ordered bones. Pelvis, femur, tibia/fibula and foot, with fibula following tibia (0f85115a/5ce6dfbe/d61401a0). Shared four-influence weights, equal seam normals, joint rotations and bounded knee/ankle rest correctives (bc95bd20/54c0e828/02f6a7b9/e49d3448). Approximate skinning and joint limits, not biomechanical physics.
- L13–L16 (#169–172): seven pelvis, eleven leg and ten foot parameters per applicable side, shared paired-slider behavior, deterministic five presets and seeds (06aa594a/149d628a/9d33d00b); all individual slider extremes have authored shape/topology tests (a0d43508/15e2b926/788403e7). Opposite limb independence and seed topology regressions authored.
- L17 (#173): 20 new bilateral regional hair masks using the existing stable reference triangle surface, one global budget, existing per-region properties and ribbon renderer (b084afef/8f138a47). Approximate reference-space foot/toe masks; no new hair collision system.
- L18–L21 (#174–177): native Pelvis/Legs/Feet tabs, reset/presets/seed, full-body camera, six paired leg joint controls, standing/walking/running/crouching in-place POC motion (149d628a/ce02c005/9d33d00b/6ca43e4a/c57c59dd). No gameplay locomotion or foot IK changes. Native screen validates tab layout, 25-bone/15-mesh rig and actual leg-slider pivot change.
- L22 (#178): existing crowd harness extended to actual full-body 1/10/25/50/100/200; static and posed hairless/fur plus static-pose flowing body fur, with head hair static in flowing phase. Real visible draws/primitives, wall frame time, CPU submission, managed allocation/heap, vertex/triangle/bone counts and supported viewport CPU/GPU rendering time; unsupported counters labelled unavailable (71aec515/343145a1/6f185010). Godot 4.5 RenderingServer timing contract reviewed: https://docs.godotengine.org/en/4.5/classes/class_renderingserver.html. Representative hardware runs remain manual.
- L23 (#179): authored managed topology/morph/seam/pose/hair tests and native UI, CPU/native skin-bake, existing upper-body smoke and full-body visible crowd regression (33df042d and test commits above). Existing 50-actor renderer validation now covers full body. No tests run until final gate.

Architecture review of diff from 4849974: canonical ownership preserved (pure Core BodyGeneration math/geometry; GraphicsEngine Godot bindings; UI transient controls; Game diagnostics). Existing boundary loft, morph, normalized weight, pose, hair and UI helpers reused. No new engine dependency in Core, no DAL/gameplay changes, no oversized source files/methods or >15-parameter methods introduced. Review includes invalid ranges, shared indices, reference topology, unchanged upper-body path, lifecycle and acceptance risks. No visual quality or performance pass asserted. Remaining risks: realistic head asset still absent, approximate heel/knee/pelvic shape and joint limits, possible extreme-morph intersections, true foot IK and hair collision outside POC, native render and managed test results pending, representative GPU hardware and visual acceptance outstanding.


## Arachnid-only species phase (approved 2026-12-03)
D01 narrowed to Arachnid only; quadruped, myriapod, serpentine and other forms deferred. D02–D15 retained from approved proposal: separate body plan from species preset; reuse shared generation, indexed hierarchy and attachments; adaptive existing screen with Arachnid tab; bounded counts; reusable appendages; independent/symmetric morphology; regional hair; basic locomotion; deterministic presets; preserve humanoid; isolated POC; implementation-first, then validation; measure before optimisation.

- [ ] #181 A01 Inspect existing body plans and generation contracts
- [ ] #182 A02 Introduce reusable body-plan and species preset contracts
- [ ] #183 A03 Generalise indexed skeleton and skinning contracts
- [ ] #184 A04 Share creature mesh assembly and native rig binding
- [ ] #185 A05 Generate arachnid body and attachment sockets
- [ ] #186 A06 Generate reusable articulated arachnid legs
- [ ] #187 A07 Generate eyes, fangs and pedipalps
- [ ] #188 A08 Implement arachnid morphology and independent sides
- [ ] #189 A09 Extend deterministic species presets and seed generation
- [ ] #190 A10 Generalise regional hair to creature surfaces
- [ ] #191 A11 Add adaptive body-plan selection and Arachnid tab
- [ ] #192 A12 Add arachnid poses and locomotion preview
- [ ] #193 A13 Extend shared diagnostics and mixed crowd benchmark
- [ ] #194 A14 Author complete arachnid and humanoid regression coverage
- [ ] #195 A15 Validate and record acceptance evidence

A01 inspection baseline 8cdfad1b93858d021fd5392a11b8bafd81ffd5ac. Existing Physical.BodyPlan defines Humanoid, Quadruped, Spider; reuse Spider, no new duplicate domain enum. Existing InitialSpeciesData.OrcSpider is a two-orc-head, four-arm/four-leg hybrid, not a conventional spider; leave all authoritative species definitions unchanged. POC neutral species is a giant spider with cephalothorax, pedicel, abdomen, eight walking legs, eyes, chelicerae/fangs and optional pedipalps. Configurable even leg counts and bounded eye counts are fantasy topology experiments, not changes to game anatomy. Existing humanoid has fixed BodySectionId/BodyBoneId and UpperBodyGeometry.Neck; native rig enumerates meshes/bones dynamically but currently calls humanoid pose/corrective methods and fixed AABB. Extract common indexed bone graph/matrices and common mesh/skin/native binding with adapters, preserving humanoid identifiers and behavior. Hair has common area-CDF sampler/cards/guide/budget but BodyHairSurface classification is humanoid-specific: extend through region mapping, not another ribbon renderer. Existing UI has fixed anatomy tabs, shared BodySliderGroup and PairedBodySliders; adapt selected body plan and preserve transient state. BodySectionLoft/BodyBoundaryLoft/MorphMesh and skin weight blend reusable; do not rotate/reuse human leg meshes as spider legs. Stable topology within each structural configuration, regenerate rest/reference on count changes. Native camera/benchmark bounds must adapt to radial spread. Baseline managed-validation run 46930634915 and native renderer/runtime run 46930635188 completed successfully (all three jobs confirmed); no new tests during implementation batch. Visual/hardware acceptance of previous humanoid remains outstanding.


### Arachnid foundation and body checkpoint
- #181: A01 inspection recorded in Plan.md at f405dc52. Reuse Physical.BodyPlan.Spider; existing OrcSpider is a two-headed humanoid hybrid (4 arms + 4 legs), not the new conventional arachnid. Previous humanoid exact SHA 8cdfad1 managed and native jobs confirmed successful. Scope/owner dependencies audited; no domain species edits.
- #182: 21f00f2 + 42ce41b1: CreatureTopology reuses existing BodyPlan, validates structural counts separately from shape parameters, and provides POC preset identity descriptors. Humanoid fixed; arachnid defaults to 8 walking legs, 8 eyes and pedipalps; configurable 4–16 walking legs and 0–8 eyes in pairs. Appearance/seed values will be implemented in A09. Tests authored, not executed.
- #183: 5a1533fa + 34c52bcd + 94b76445 + 217463a9: IndexedBodySkeleton owns parent-ordered named ordinal graph, validation and reference matrices, existing UpperBodySkeleton delegates through typed adapter. Shared four-influence weights now accept integer indices while retaining BodyBoneId compatibility API. Test covers 41-bone rig, invalid parent/duplicate/root, skin movement and typed adapter parity; no execution yet.
- #184: 2c4b98ad + 8b3c0773 + 8092ee83 + 091a31b5 + 182e6557: CreatureGeometry owns shared indexed section/seam validation and normal reconciliation; old UpperBodyModel delegates. NativeCreatureBinding owns the former humanoid-specific native skin creation/upload/pose submission, now reused by UpperBodyNativeRig; dynamic conservative bounds. Managed tests for seam invariants and invalid references authored. Native dynamic arachnid pose bake deferred to A14; no test execution.
- #185: ec1a4fe1 + 370268f7: ArachnidBodyMeshGenerator creates cephalothorax, pedicel and abdomen using existing indexed lofts with actual bilateral cutouts (12 samples per leg socket), compacted deterministic indices, eight body morphs and exact connector seams. Authored tests for 4/8/16 legs, declared-only boundaries, symmetric pivots, finite/nondegenerate geometry and per-control extreme topology. Not yet connected to legs or visible preview; actual test and visual verification outstanding.

Review of 8cdfad1..370268f7: 15 changed files at checkpoint; no new engine-specific dependencies in Core, no modifications to gameplay or DAL, no new large methods/files. Existing humanoid adapters are preserved; native binding reuses one path. Remaining: A06–A14 (legs, face, combined morphology, seed appearance, hair, adaptive UI, poses and benchmarks, regression completion), then A15 actual CI. Existing humanoid baseline was green before this batch; no compile or test pass claimed for this checkpoint. Structural range and cave spider eye count are POC defaults, not game definitions. Shared index skin weights retain typed compatibility accessor; native arachnid renderer not yet instantiated. No merge.


### Arachnid A06–A14 implementation gate
Checkpoint 978634077b4484e895a03730422ea2872d38e141. A01–A14 staged; all acceptance checkboxes remain open. Architecture review of e071949..9786340: 23 changed files, no gameplay or DAL edits, no new Core engine dependencies or oversized methods >300 lines/>15 parameters. Existing humanoid path retains typed identifiers, now shares indexed skin/mesh, native binding, inspection overlays, hair layer and actual crowd measurements. Actual story comments #186–194 include implementation evidence and review. 

- A06–A08: seven walking leg segments and corresponding named bones using reusable ArticulatedAppendageGenerator and CreatureAssembly, exact shared leg socket/segment seams and four-influence weights; 8 body, 11 leg and 8 face morph types; bilateral independent editing. Default 8 walking legs, 8 eyes, 2 fangs, 2 optional pedipalps; 70 bones. Eye material separate, eye placements use morphed carapace sampling; face bases are embedded rather than welded sockets. No individual leg morph editing beyond bilateral groups in this POC.
- A09–A10: four visual presets and deterministic seed, 20 arachnid hair regions (4 central/face, 16 possible walking legs), dynamic topology filtering, eyes excluded, original shared global follicle/ribbon budget and posed hair. Reference rebuild on topology changes only; no fur collision.
- A11–A12: existing viewport, orbit, camera, screen, seed, hair, pose and diagnostics reused; Arachnid tab and body-plan selector, hidden incompatible controls, persistent transient morphology/camera settings; standing, alternating gait, attack and bilateral bounded joint pose controls. Movement is in-place demonstration, not game locomotion or IK.
- A13–A14: same renderer and measurement loop supports 1/10/25/50/100/200 humanoid/arachnid/mixed actors, hairless/fur, static/posed/flowing body fur. Authored managed geometry/skin/pose/hair tests and native switching/skin bake plus renderer smoke of 50 humanoids, 50 spiders and 10 mixed actors. CI requires new ARACHNID_RIG_PASS, ARACHNID_CROWD_PASS and MIXED_CROWD_PASS markers in addition to existing markers. Representative GPU measurements and visual acceptance are manual.

No compile/test execution occurred during the implementation batch. Request existing managed and native workflows via final non-skip commit on PR #112. Do not claim validation success until exact SHA results confirmed. Remaining risks: extreme proportions and appendage intersections, embedded face joints, visually approximate gait, no skin texture or gameplay integration (outside scope), hardware performance and visual acceptance.


## Humanoid monster and seeded surface phase (approved 2026-12-03)
D01-D15 approved: extend Humanoid, keep human defaults, opt-in fantasy ranges and interchangeable anatomy, shared morph-aware attachment contract, horns/tail/claws/fangs/tusks, spikes/plates, plantigrade/digitigrade/hoof configurations, regional materials, symmetric or independent editing, Anatomy/Attachments/Surface tabs, deterministic species presets, shared skeleton/hair/pose, no wings/flight, isolated POC only, implementation before automated validation. Optional N01-N11 approved: seeded 3D surface displacement baked into rest geometry, region/layer controls, seam/normal and joint protection, coherent noise-driven material and final surface anchors, bounded cache and diagnostics. Retain original smooth body when disabled. The reference molten horned daemon is an artistic target, not a guarantee of reference fidelity.

Refined into 23 monster stories and 11 noise stories (34 total), consolidating earlier provisional 59 monster estimates where one coherent owner can implement/review related changes. Ordered dependencies: M01-M08; N01-N06 (before final surface anchors); M09-M14; N07-N08 with M13-M15; M15-M20 and N09; M21 with N10; M22 and N11; M23 final gate. Independent contracts may be staged earlier; no tests run until implementation batch staged. All acceptance checkboxes open.

- [ ] #196 M01 Inspect and design humanoid monster extension
- [ ] #197 M02 Define fantasy anatomy and versioned species configuration
- [ ] #198 M03 Extend humanoid torso and spine proportions
- [ ] #199 M04 Extend neck skull and facial morphology
- [ ] #200 M05 Extend arm hand and lower-body fantasy proportions
- [ ] #201 M06 Interchangeable hands and digit topology
- [ ] #202 M07 Interchangeable plantigrade digitigrade and hoofed anatomy
- [ ] #203 M08 Shared morphed anatomical attachment contract
- [ ] #204 M09 Generate reusable horns
- [ ] #205 M10 Generate articulated tails
- [ ] #206 M11 Generate claws fangs and tusks
- [ ] #207 M12 Generate seeded surface spikes and plates
- [ ] #208 M13 Integrate extended humanoid geometry into shared skin and pose
- [ ] #209 M14 Define regional procedural surface materials
- [ ] #210 M15 Implement native procedural surface shaders
- [ ] #211 M16 Add Anatomy tab and expanded morphology controls
- [ ] #212 M17 Add Attachments tab
- [ ] #213 M18 Add Surface tab and integrate material controls
- [ ] #214 M19 Add deterministic humanoid monster presets
- [ ] #215 M20 Integrate animation and deformation demonstrations
- [ ] #216 M21 Extend existing crowd performance benchmark
- [ ] #217 M22 Author integrated monster regression and native UI validation
- [ ] #218 M23 Execute final validation and record acceptance
- [ ] #219 N01 Shared deterministic noise generation service
- [ ] #220 N02 Regional surface noise configuration
- [ ] #221 N03 Compose multiple noise layers
- [ ] #222 N04 Bake noise into generated rest vertices
- [ ] #223 N05 Preserve surface seams and normals
- [ ] #224 N06 Protect joints and constrain displacement
- [ ] #225 N07 Share seeded field between displacement and material
- [ ] #226 N08 Anchor hair and attachments to displaced surfaces
- [ ] #227 N09 Expose regional noise layers in Surface tab
- [ ] #228 N10 Cache generated rest meshes and track performance
- [ ] #229 N11 Author noise determinism geometry and pose regressions

### M01 inspection baseline
PR #112 head b26bafec49c423f38c0a491191dc5aac8ac0fe05. Native run 47051433354 (body-generation-renderer, skeleton-runtime) and managed run 47051433373 all successful. Previous arachnid implementation validated automatically; visual/hardware acceptance remains pending. Root AGENTS.md read in full; no scoped Core/BodyGeneration AGENTS files found. Existing indexed CreatureGeometry, IndexedBodySkeleton, BodySkinWeight, NativeCreatureBinding, CreatureInspectionMeshes and shared BodyHairSurface are the canonical reuse points. No new daemon body plan. Existing CreatureTopology.Humanoid is fixed and typed UpperBodyGeometry assumes enum sections; preserve those public contracts for existing human preview, adapt extended anatomy through indexed assembly rather than renumber legacy bones. Head is separately fitted by ProceduralHeadAttachment (local normalized head geometry, scale, rest center, exact neck ring; imported GLBs use separate path); add a shared rest-space head section/adapter before surface displacement and horn/face anchors, rather than treating head local coordinates as metres. Human torso morph offsets and arms/hands/feet/leg dimensions use bounded [0,1] controls; default profile unchanged, extend via opt-in generation parameters and actual socket-aware geometry, not naive per-section scaling which tears seams. Hand/foot generators currently assume fixed perimeter/digit counts; alternative topology needs explicit stable structural configuration and reference rebuild. Separate stance (plantigrade/digitigrade) from terminal foot module (hoof/paw/toes). Human fingers/toes currently rigid relative to hand/foot bone, no independent finger joints; attachment weights should reflect this. Existing ArticulatedAppendageGenerator and CreatureAssembly reused for tails/curved features where appropriate. Hair uses stable reference triangle indices and pose matrices: keep sampling identity; evaluate roots on displaced positions. Surface displacement operates on CreatureGeometry in common metre coordinates; all seam-connected vertices must receive one shared displacement and recomputed normals, preserve skin weights/indices/UVs; apply joint protection and bounds, no promise of global self-intersection elimination. Material coordinate must be explicit pre-displacement rest position or baked attributes, not world coordinates; avoid frame-time geometric noise. Code search on default branch found no FastNoiseLite/Perlin/Simplex/Voronoi/NoiseGenerator implementation; N01 must verify suitable engine-independent dependency/license or justify local implementation, no Godot types in Core. Existing seed mixing in HeadParameters.FromSeed is deterministic integer hashing; define stable independent versioned subsystem seed derivation for new configuration, preserve existing seed behavior. Cache keyed on complete canonical configuration and algorithm version; bounded ownership and separate native resource lifecycle. No gameplay/domain species/DAL/save changes. All remaining implementation and validation risks recorded on individual stories.


### Monster/Noise initial implementation checkpoint
- #197: c9f506d9/b64e17b8/23689e47/d81a7b5b: introduced CreatureGenerationIdentity (explicit algorithm version, stable independent seed streams, independent overrides), and HumanoidAnatomy (human default, fantasy profile, left/right structural choices; stance separate from terminal foot, 3–5 hand digits including thumb). Authored tests for deterministic streams, isolation, invalid version, unchanged default selection and structural range validation. Partial: not yet wired into actual morphology, species presets or cache; keep M02 in progress. No existing seed or geometry caller changed. Architecture review: small cohesive engine-independent contracts, no new dependency, no gameplay/saves; full integration/geometry parity and test execution outstanding.
- #219: 3aedff10/c6e9c2ea/8cb688d3/e4100f61: pinned official FastNoiseLite C# v1.1.1 (upstream release 7ccfbc1, source blob 9b52a2e1633678b031587ffe1474a093f2c6aff1; MIT header retained). Verified vendor copy exactly equals upstream except namespace and internal visibility. Upstream 2506-line file is a third-party ownership exception; documented isolation and replacement strategy in ThirdParty/README.md. Shared SurfaceNoiseSampler is the only public adapter, engine-independent, versioned OpenSimplex2/Perlin/cellular, FBm/ridged, optional independent seeded domain warp, validated finite rest-space sampling and bounded outputs. Cellular output is not physical signed distance. Authored same/different seed, negative coordinate, known Perlin origin, octave/ridge/warp and invalid settings tests. N01 implementation staged, not compiled or tested. N02–N08 still needed for region/layers, actual displacement, seam/normal reconciliation, materials and anchors. No active preview uses it yet.

Independent N01 advanced alongside M02 because it does not depend on body topology changes. M02 still requires generation integration; next M02/M03 then continue dependent work. Provisional structural bounds 3–5 digits per hand including thumb and 0.01–100 noise cycles/metre, 1–8 octaves, warp 0–1 cell size are POC implementation choices, subject to visual validation. Vendor license and review documented. No compilation/tests executed for new phase; previous arachnid CI was green, not evidence for new code.


### Monster and optional noise implementation checkpoint (2026-12-03)

Implementation checkpoint `2b73ece869e14004f41d4de366c00c817196671c`: 75 commits, 56 changed files since `aefe9a6`. M01-M22 and N01-N11 implementation staged, including authored regression coverage. M23 execution explicitly deferred by user. All acceptance checkboxes remain open; no build, test, benchmark or CI execution during this batch.

- **M02-M08:** versioned anatomy/seed configuration wired through real generation; continuous common rest-space fantasy proportions and fitted procedural head; 3-5 hand digits including thumb; alternate stance and foot terminals; added toe support joints; stable named vertex anchors with inherited weights. Original typed human IDs and default path retained.
- **M09-M13:** shared tapered horns, claws, fangs/tusks, articulated tails, seeded regional spikes/plates, and integrated indexed geometry. Existing native skin, inspection and hair ownership reused by the extended humanoid and arachnid; no daemon-specific body plan or renderer.
- **M14-M20:** regional clay/organic/reptilian/stone/molten/ice/metal/chitin material styles and shared rest-space shader; Anatomy, Attachments and Surface tabs; human/orc/troll/lava-daemon/ice-daemon/gargoyle presets; independent seed overrides; indexed tail/toe and original joint pose controls. Human legacy preview preserved when extension disabled.
- **N01-N08:** pinned MIT FastNoiseLite adapter; additive regional layer stack (max 16), optional displacement baked once into rest vertices; unified seam displacement, aligned normals, local displacement and joint/face/digit safety masks; baked crack field shared with material; humanoid anchors resolved on final skin; arachnid eyes/fangs/pedipalps and chain pivots explicitly moved by their carapace anchor's displacement; hair roots resolved against final geometry and pose. No frame-time geometric noise.
- **N09-N10 / M21:** shared surface UI, owner-bounded CPU mesh cache (8 entries/600k vertices), canonical versioned settings keys, cache and generation diagnostics; actual existing crowd-render harness extended with extreme humanoid, attachments/material/full daemon, noise-off and mixed-monster modes. No hardware measurements collected.
- **M22/N11:** managed deterministic, topology, seam/pose, attachment, hair, joint protection, material and cache checks authored; native UI/skin/rest-attribute and actual 50-daemon/10-mixed-render checks added to workflow while retaining old checks. No execution. Story comments #197-218 and #220-229 record specific commits, ownership, tests and limitations; previous M01/N01 comments retained.

**Static review and known limitations:** changes confined to Body Generation POC Core, GraphicsEngine, UI, host route, diagnostics and tests/workflow. Existing Core has no Godot dependency, old humanoid renderer retained for legacy defaults/import; shared native indexed binding reused for extended creatures. No gameplay, save or DAL edits. BodyGenerationScreen constructor is a UI composition method (roughly 140 lines, 12 parameters); smaller controls own individual panels. No new >300-line method or >15-parameter method. The pinned upstream noise file is the previously documented third-party size exception. Procedural heads only on extended path; imported GLBs remain available in legacy preview. Attachments have embedded rather than welded roots, no global intersection or contact/IK guarantees; normal-human corrective deformation remains in its legacy path, extended indexed pose does not reproduce pose-dependent volume correctives. Left-to-right attachment copying is explicit, not continuously coupled editing. Surface detail is limited by existing mesh resolution and local safety caps; material cracks are vertex-interpolated, not texture-resolution maps. Extended head/tail hair uses body regions rather than every legacy head hair mask. These POC choices require visual/pose and hardware review; image likeness and speed are not yet validated. 

**Validation gate M23:** when user instructs, compile and execute the managed, native runtime and actual-render checks at exact branch SHA, fix failures, then manual visual/hardware acceptance. No merge until acceptance.
