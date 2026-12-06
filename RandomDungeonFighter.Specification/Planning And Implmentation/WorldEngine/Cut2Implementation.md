# Cut 2 implementation checkpoint

Implementation head: `220302f2349a1c1c25f2448d153161033a1fb94b`. Previous accepted automated baseline is Cut 1 only: 25 managed tests passed at `b98d99be39d054591fdc1dc4f949a1f9aa9c7a35`, run 47602590264. **Cut 2 has not been compiled, tested or run.** Manual-only workflow retained by request. No merge to Development.

## Story evidence and limits

| Story | Implementation evidence | Remaining acceptance or scope |
|---|---|---|
| #306 C2.01 | Recorded green Cut 1 baseline and manual-only CI | Cut 2 validation pending |
| #307 C2.02 | CompactLabPage, three-column UI, per-section help, tooltips and diagnostics | Local layout and input validation |
| #308 C2.03 | Centred progress overlay, polling and cancellation, staged surface upload | Hybrid upload has a synchronous stage; local responsiveness validation |
| #309 C2.04 | LabTerrainWireframe generates triangle edges; independent trees/rocks/water controls | Full source visual parity, original binary assets and extra diagnostic overlays |
| #310 C2.05 | ExcavationExtent, integer lattice, DensityTileCache, DensityChunkMeshCache with exact halo and mask comparison | Region remains bounded contiguous cube, maximum 128 cells; not independently sparse multi-region residency |
| #311 C2.06 | Revision-tagged chunk meshes, native hybrid seam, staged terrain replacement before ledger publication | Equal-resolution transition only; full seam/LOD and physics validation |
| #312 C2.07 | LabCharacter, character camera, radial gravity, terrain collision, local frame position/velocity preservation | Full actor rebase/orientation across all states and native movement validation |
| #313 C2.08 | LabCavePlan ramp, two chambers, tunnel and shaft; ray mining and protected overlap checks | Native traversal and mining validation |
| #314 C2.09 | LabPlanetLedger and WorldLaboratorySession.Visit preserve source planet identities, edits, site and epoch | One retained site per planet; source sampler retained until next planet installed |
| #315 C2.10 | Primitive ship deploy, checked landing pad, board within 5m, disembark and remove landed ship | Primitive visual ship, not a dynamic rigid-body hull |
| #316 C2.11 | LabFlight uses physical frames, epoch, thrust and guided trajectory; accelerated time | Lab-scale ascent and guided flight, not full atmospheric/orbital dynamics or continuous LOD |
| #317 C2.12 | Destination prep, staged upload, dry/clear landing checks, same-ledger return | No orbital collision avoidance; production streaming not delivered |
| #318 C2.13 | WorldLabNativeScenario scene and Run-WorldEngineNativeJourney.ps1; checks native cave movement, mining, flight, retained edits, overlay cancellation | Authored only; scenario and evidence not executed |
| #319 C2.14 | LabJourneyCapture, checkpoint residency, frame intervals, percentiles, managed/process memory, JSON export | GPU metrics not measured; repeated runtime memory behaviour unverified |

## Local trial

Build the Godot solution locally using the usual development environment. Open World Generation Lab and generate a showcase planet. Load editable terrain, carve a cave, spawn the character, walk down the ramp, mine, then return to the surface. Deploy and board the ship, launch, select a different destination and cruise, land, disembark, excavate and return to the original planet. Verify the edit revision and cave. Use the wireframe and diagnostics to inspect geometry.

The optional native scenario can be started after a local build with:

```powershell
.\scripts\Run-WorldEngineNativeJourney.ps1 -GodotExecutable "C:\path\to\Godot_mono_console.exe"
```

Use `-Headless` to omit screenshots and `-EvidenceDirectory` to specify output. The runner is authored to use already compiled assemblies, not build or restore. It produces result.json and journey.json; a nonzero exit is a failed scenario, not an accepted result.

## Decisions and limitations

Bounded lab scope is intentional for this checkpoint: 16-cell mesh chunks, maximum 128-cell region, 32 MiB mesh cache, one retained site per planet, primitive character/ship/decorations, 100 km ascent threshold, accelerated guided transfer and descent. These are provisional lab implementation choices, not a claim of production completeness. All issues remain open until validation and remaining scope are addressed. MineIT source repository and Development are unchanged.
