# Cut 2 - continuous playable laboratory

Approved 2026-12-06. Parent #269. Same unmerged branch feature/procedural-volumetric-world. Baseline b98d99be39d054591fdc1dc4f949a1f9aa9c7a35; CI run 47602590264: 21 domain and 4 managed Godot tests passed, no native UI/physics acceptance.

## Approved decisions
D41 isolated lab; D42 compact three-column UI; D43 cross-chunk volume expansion; D44 capsule character with two camera modes; D45 raycast mining; D46 primitive ship/manual flight/autopilot; D47 physical scales/accelerated travel; D48 single authoritative session; D49 per-planet in-memory edits, no durable saves; D50 headlamp; D51 native runtime automation authored; D52 defer RPG, yields, interiors and inventory.

## Ordered stories

### #306 C2.01 - Record green Cut 1 baseline and gate Cut 2 validation

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
none

## Code ownership and impact
AGENTS.md, workstream manifest, world-engine-lab-validation.yml. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Record SHA b98d99be39d054591fdc1dc4f949a1f9aa9c7a35 and CI run 47602590264: 21 domain plus 4 managed Godot tests. Preserve workflow and test selection; disable automatic push trigger for Cut 2 only by making workflow dispatch-only. Record D41-D52 and scope. Keep branch unmerged.

## Acceptance and tests to author
Existing run evidence recorded; new commits do not trigger compilation/tests; manual dispatch remains available.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #307 C2.02 - Compact three-column lab UI, help and live diagnostics

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.01

## Code ownership and impact
WorldGenerationLabRoute, WorldLabView, Godot.UI. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Replace scrolling control column with compact diagnostic/viewport/control columns; 12-13px configurable theme, inline labels, minimal padding, bounded sliders with precise numeric input, section-specific help, tooltip on every action/input. Separate performance, memory, world, coordinates, terrain, volume, physics and streaming. Snapshot real values; unavailable metrics explicitly N/A; error history retained. Keep all existing controls.

## Acceptance and tests to author
At 1920x1080 no scrolling; resize preserves viewport; every control has help; no fabricated CPU/GPU measurements; disabled operations explain prerequisite.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #308 C2.03 - Centered loading overlay and operation lifecycle

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.02

## Code ownership and impact
LabLoadProgress, WorldLabView.Start/Apply/UploadNextChunk, UI. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Poll immutable progress snapshot independently of status events, center overlay over viewport, stage-local counts or indeterminate bar, elapsed time and cancellation, errors retained. Cover generation, globe, mesh upload, excavation and destination loading. UI stays responsive; restore previous valid session on failure/cancel.

## Acceptance and tests to author
Native test drives known progress and indeterminate stage; cancellation releases pending nodes and restores controls; completed operation hides overlay; no false percentages.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #309 C2.04 - Wireframe and source renderer parity diagnostics

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.02

## Code ownership and impact
WorldLabMaterials, WorldLabMesh, source SurfaceChunkStreamingController/GraphicsEngineTuning. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Use viewport debug draw wireframe with fallback disclosure for unsupported renderer; independent water, trees/rocks, shell, chunk bounds/collider/normal diagnostics; maintain across rebuild. Compare native source vertex attributes, fog, material UV, feature flags and texture resolution. Keep verified local texture-copy path; no invented textures.

## Acceptance and tests to author
Toggle normal/wireframe across surface and volume; verify source textures when present, explicitly report missing assets; no change to terrain density; screenshot comparison and seam diagnostics.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #310 C2.05 - Canonical sparse multi-chunk excavation ownership

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.01

## Code ownership and impact
TerrainEdits, DensityGrid, DensityTileCache, LocalPlanetFrame. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Introduce stable per-planet region lattice and signed chunk indices independent of camera and metric segmentation. Shape AABBs conservatively enumerate affected chunks incl halo; ordered immutable edits authoritative; revision-tagged dirty chunks, bounded residency and rebuild on reload; transactional batch validation. Avoid whole-planet conversion.

## Acceptance and tests to author
Cross-boundary sphere/box/capsule edits select all affected tiles; negative coordinates floor correctly; shared sample coordinates agree; reload reconstructs same revision; no lost or duplicate edits.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #311 C2.06 - Multi-chunk polygonisation, height ownership and collision publication

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.05

## Code ownership and impact
MarchingCubes, NativeHybridSurface, SurfaceSeam, WorldLabBuilds/WorldLabMesh. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Assemble dirty chunks using shared lattice and halos for normals; handle seams and exposed vertical underground faces; native height footprint clipped only where volume owns surface. Publish mesh and collider together on engine thread; reject stale revisions; retain previous valid colliders during async work. Bounded queues and unload.

## Acceptance and tests to author
Tunnel crosses multiple horizontal/vertical chunks with no holes, duplicate surfaces or collision steps; edit at old collar expands; stale build cannot replace current; measure residency.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #312 C2.07 - Physical capsule controller and safe spawn

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.06

## Code ownership and impact
WorldLabView, PlanetCoordinates, native Godot physics. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Create lab-owned capsule independent of terrain display lifecycle; radial gravity in local tangent frame, ground/ceiling/wall collision, walk/run/jump, first/third camera, headlamp; safe spawn from terrain query with clearance; preserve canonical position/velocity and orientation through origin change; pause motion during unsafe collider swaps.

## Acceptance and tests to author
Native deterministic walk across height/volume seam; jump/fall/ground/ceiling checks; spawn clear; rebase preserves position and velocity; no character loss on rebuild.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #313 C2.08 - Raycast mining and navigable test cave

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.07

## Code ownership and impact
DensityMeshRaycast, TerrainEdits, WorldLabView. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Viewport ray using character view and bounded reach; terrain collision hit mapped to canonical planet frame; brush removal/addition with actor overlap rejection; async atomic rebuild and feedback; test cave has walkable entrance/ramp, chambers, corridor and shaft; underground light. Retain manual coordinate brush.

## Acceptance and tests to author
Native tests enter cave, mine wall across boundary, step into new space, add safely, collide with floor; no mining other entities or editing wrong planet.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #314 C2.09 - Per-planet state and reproducible destinations

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.01

## Code ownership and impact
WorldLaboratorySession, PlanetCreatePipeline, PlanetaryFrameFactory. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Separate shared universe/system/catalogue/tuning from per-planet transient geometry. Select generated rocky body headers only, create definitions from same universe/system and source tuning. Preserve ledger, anchor and revision keyed by canonical planet ID; unload sampler/cache/mesh on departure; reconstruct from original header and snapshot. Stable shared frame registry, epoch and identity.

## Acceptance and tests to author
Two rocky planets distinct and deterministic; no generated replacement universe; edits isolated by planet; return reconstructs prior samples and edit IDs; cancellation leaves active planet unchanged.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #315 C2.10 - Primitive ship and boarding state

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.07,C2.09

## Code ownership and impact
WorldEngine motion/session domain, Godot lab actor presentation. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
State machine on foot/boarded/flight/landed; ship primitive at safe nearby pad, board within reach, disembark only landed and safe; single canonical actor/ship state; input ownership, chase camera, velocity and position diagnostics. No interiors or economics.

## Acceptance and tests to author
Boarding range and illegal transitions tested; disembark safe; ship/character state survives render replacement; no duplicate actors.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #316 C2.11 - Atmospheric ascent and reference-frame transitions

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.10

## Code ownership and impact
ReferenceFrameRegistry, PlanetaryFrameFactory, MetricPosition, lab flight rendering. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Integrate SI motion under thrust and gravity; explicit planet-to-system frame crossing with velocity conversion at same epoch; render scale relative to ship; floating origin preserves canonical motion. Manual steering and acceleration, atmosphere/space thresholds derived or explicitly POC. No fabricated physical distances.

## Acceptance and tests to author
Takeoff, ascend through atmosphere, transition without position/velocity discontinuity; rebase at large offsets; no scene reset; debug reports physical speed and frame.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #317 C2.12 - Accelerated interplanetary cruise, approach and landing

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.11,C2.09

## Code ownership and impact
FrameMotion, orbital headers, WorldLabSolarSystem, WorldLabBuilds. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Select destination rocky body, optional accelerated autopilot with visible time/position progression using real generated orbital distances and destination pose at epoch; transition into destination frame, hold at safe approach while terrain loads, choose safe dry landing, land and disembark. Failure/cancel retains prior valid flight state.

## Acceptance and tests to author
Ship progresses through space rather than teleport via overview; destination uses original same-system header; landing waits for colliders; no impossible state on cancellation.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #318 C2.13 - Automated return journey and native runtime harness

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.08,C2.12

## Code ownership and impact
Godot host test route, managed WorldEngine tests, workflow/scripts. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Author deterministic native headless scenario exercising actual Godot scene/physics/input commands, bounded operation waits, screenshot/log evidence where renderer available. A spawn, mine/traverse, board, ascend, fly B, land, mine B, return A, compare edits and collision. Add unit/integration tests for transition invariants and UI lifecycle. Do not execute until approved.

## Acceptance and tests to author
Scenario fails explicitly on timeout or missed state; verifies traversal and edit retention, not just mock domain state; local runner commands and evidence paths documented.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

### #319 C2.14 - Performance, memory and acceptance evidence

Parent feature #269 | Cut 2 | D41-D52 approved | feature/procedural-volumetric-world

## Dependencies
C2.13

## Code ownership and impact
LabBenchmarkCapture, diagnostics, workstream. Keep WorldEngine engine-independent, Godot graphics owns native objects, UI owns presentation, host composes. Production unchanged.

## Implementation
Extend benchmark across journey, capture stage timings, frame interval, heap/process memory, resident samples/chunks/mesh counts and available engine monitors. Repeat trips and unload; distinguish retained edit data vs cache vs managed heap. Record known limitations and local acceptance checklist; preserve full feature #269 gates.

## Acceptance and tests to author
No claim of GPU timing without measured source; bounded memory/cache diagnostics; local validation pending; no merge or production integration.

## Delivery constraints
No Cut 2 compilation or test execution until user local trial. Preserve existing green baseline and regression coverage. Record commit SHA, actual diff review, limitations and unexecuted tests. No merge or issue closure before acceptance.

## Validation gate
No Cut 2 compilation or execution. Workflow dispatch preserved, push trigger removed. Full acceptance and merge remain blocked until local trial and final regression. Source MineIT remains read-only.
