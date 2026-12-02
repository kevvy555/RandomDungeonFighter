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
