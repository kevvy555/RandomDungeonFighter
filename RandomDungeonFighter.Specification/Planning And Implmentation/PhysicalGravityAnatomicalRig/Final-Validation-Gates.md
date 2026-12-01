# Feature #80 final validation gates

Candidate calibration is now explicitly composable across Godot application services, the controller, Core collision, population, AI, combat, pose sampling and arena creation. Desktop factory accepts an optional calibration; no default is activated. The proposed 3 m/tile is still an explicit numerical decision (FeaturePlan.md). Managed tests exercise candidate scale in arena, fresh campaign attachment and saved-state admission; populated unmarked physical worlds and scale mismatches are explicitly rejected, not silently moved.

## Evidence
Previous 5cd7a4c: managed and native workflows completed successfully (46695967038 / 46695967206). New composition batch pending CI. Existing 853c1fb: 973/973 managed, native comparison successful.

## Remaining validation matrix
- Approval of the numerical scale and populated-save policy before enabling desktop production composition. Candidate save marker prevents accidental fallback.
- Real Windows Godot 4.5.1 .NET session: surface spawn, pole transition, enter/exit generated shafts, jump/fall, stairs, wall/door contact, movement and monster pursuit, combat/mining with a range of equipped weapon assemblies; C, B, Tab and F12 UI; corpse loot, severance/pickup/redrop; save/reload and arena.
- Inspect all seeded species in front/side/back and animated views. Confirm actual equipment contact and camera clearance. Record screenshots/video, match component IDs across gameplay and inspection.
- Compare fixed-seed legacy and calibrated scenes at representative creature counts: frame time, allocation, solver query cost, mesh reuse and pose CPU. No benchmark result asserted for the new composition.
- Existing limitations: bounded sampled strike geometry holds actor/target anchors at impact, not exact continuous collision; corpse stacks preserve whole-cell blocking, crowded layers may overlap, wall/airborne placement needs validation; foot IK on irregular stairs and manual parity still require evidence. Multiplayer requires matched calibration on all participants; production networking validation remains open.
- Full build, regression and native tests at the final selected SHA, runtime smoke, Windows export launch and user acceptance. Keep draft and all story gates open until evidence exists; no merge.

## Review
Core owns policy, geometry and save admission. Godot owns composition and consumes shared state. Optional marker is additive; no duplicated terrain or combat engine. Controller is an existing >1000-line coordination class; the new scale admission rules extracted to PhysicalCalibrationTransition rather than adding migration logic to it. No unapproved production change or numerical tuning.

Final native validation work: expanded the existing native workflow without weakening the skeleton comparison. Headless actual GameRoot must successfully mount MainMenu and emit RDF_STARTUP_VALIDATION_PASS using an isolated empty storage path. Matching official .NET 4.5.1 templates export the Windows Desktop debug package, and the exported executable must independently start and reach the same menu. Both process status and positive marker required; logs retained. This is a startup/package smoke, not gameplay/render/performance acceptance. First execution pending; no export pass asserted. Production world-scale default remains unchanged.

Numerical decision for user review: proposed 3 m/tile makes each one-voxel corridor 3m wide/high and 64-tile segment 192m. Existing 24 tiles/s^2 gravity, 6 tiles/s terminal speed, 0.5 tile jump and 5 tiles/s example movement translate to 72 m/s^2, 18 m/s, 1.5 m and 15 m/s respectively; these are existing gameplay values, not claimed realistic physics. No change to these tuning values has been approved. Candidate tests establish geometry, not movement realism. Startup smoke frame cap set to 60 fps to allow asynchronous initialization rather than a fast headless frame timeout.

Validation ba74894: both managed (46698896202) and native (46698896345) stopped at compilation with CS0104 in GameRoot.cs, ambiguous Godot.Environment/System.Environment. No tests or export executed. Qualify System.Environment for startup validation store; no changes to validation gates or gameplay. Repeat full CI on corrected SHA.
