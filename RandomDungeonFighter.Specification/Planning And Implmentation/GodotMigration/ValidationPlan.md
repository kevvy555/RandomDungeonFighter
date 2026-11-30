# Validation and cutover plan

Stage 1: no automated tests, test workflows or routine compilation/runtime checks. Write/update unit and integration tests as code changes; document pure layout exceptions. Essential compile-only diagnostics allowed with reason, command and result. Record exact commits and risks at each story. Verify pipeline triggers before implementation; do not inadvertently run tests. No claims of passing tests until actual runs.

Implementation gate: all S01-S60 code, registrations, assets/config, tests, parity mappings and review evidence complete. Only then: restore/build new solution; fix compiler/resource errors; run complete applicable Core unit/integration and backend suites; port legacy rendering tests to meaningful Godot mappings; launch Godot runtime; exercise menu/character, seeded world, space/surface/entrance/dungeon, movement/collision/stairs, monsters and combat, wounds/death, inventory/equipment, mining/doors, objectives/arena, crafting/3D previews, settings/audio, save/reload and supported multiplayer. Verify old save reads or approved migration rejection safely, compare seeded fixtures and domain outcomes. Check memory, segment unloading, responsiveness and frame behaviour; export Windows and run exported build. Record exact commands/counts/SHA, runtime evidence and unresolved defects. Fix on same branch; rerun affected tests and complete final regression on exact final SHA. User accepts gameplay parity and any retirement before merge to Development and legacy cutover. No critical outstanding defects; no silently skipped/weakened tests.

## Production solution and exact post-gate commands (prepared, not executed)

Use Windows x64 with the .NET 8 SDK, Godot 4.5.1 .NET editor/console executable and matching Windows export templates. The new root RandomDungeonFighter.Godot.sln is the SDK-8-compatible production/dependent-test solution (five production projects and three test projects); the existing all-repository .slnx and legacy engine references remain intact. Do not use the legacy solution to establish Godot independence. Confirm no project reference to Nez/Stride/MonoGame in the production graph. The DAL definitions and retained WAV assets are packaged from existing repository directories; asset file location does not create an engine assembly dependency.

Run the following from repository root ONLY after parent and all implementation stories are marked implementation complete pending validation, on a clean checkout of the approved gate SHA. Set the Godot executable to the installed console binary. Record each command, exit code, SDK and engine version, output and exact SHA. Stop and log a stabilisation defect on failure; do not bypass a gate.

```powershell
$ErrorActionPreference = 'Stop'
$Sha = (git rev-parse HEAD).Trim()
if (git status --porcelain) { throw 'Use a clean gate checkout' }
$Evidence = Join-Path $env:TEMP "RDF-Godot-$Sha"
New-Item -ItemType Directory -Force $Evidence | Out-Null
$Godot = 'C:\Tools\Godot\Godot_v4.5.1-stable_mono_win64_console.exe' # Set actual installed path
dotnet --info | Tee-Object (Join-Path $Evidence 'dotnet-info.txt')
& $Godot --version | Tee-Object (Join-Path $Evidence 'godot-version.txt')
if ($LASTEXITCODE -ne 0) { throw 'Godot version check failed' }
dotnet restore RandomDungeonFighter.Godot.sln
if ($LASTEXITCODE -ne 0) { throw 'Restore failed' }
dotnet build RandomDungeonFighter.Godot.sln -c Debug --no-restore
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
$Suites = @(
    'RandomDungeonFighter.CoreGameEngine.IntegrationTests',
    'RandomDungeonFighter.DAL.Tests',
    'RandomDungeonFighter.Godot.Tests'
)
foreach ($Suite in $Suites) {
    dotnet test "$Suite/$Suite.csproj" -c Debug --no-build --no-restore --list-tests |
        Tee-Object (Join-Path $Evidence "$Suite-discovery.txt")
    if ($LASTEXITCODE -ne 0) { throw "Discovery failed: $Suite" }
    dotnet test "$Suite/$Suite.csproj" -c Debug --no-build --no-restore --results-directory $Evidence --logger "trx;LogFileName=$Suite.trx"
    if ($LASTEXITCODE -ne 0) { throw "Regression failed: $Suite" }
}
# Retained backend/reference projects are independent from the production solution.
$Reference = @(
    'RandomDungeonFighter.Common.Tests',
    'RandomDungeonFighter.ServiceLayer.Tests',
    'RandomDungeonFighter.Automation.Tests',
    'RandomDungeonFighter.API.Tests',
    'RandomDungeonFighter.GraphicsEngine.Tests'
)
foreach ($Suite in $Reference) {
    dotnet test "$Suite/$Suite.csproj" -c Debug --results-directory $Evidence --logger "trx;LogFileName=$Suite.trx"
    if ($LASTEXITCODE -ne 0) { throw "Reference suite failed: $Suite" }
}
& $Godot --headless --path RandomDungeonFighter.Godot.Game --editor --import
if ($LASTEXITCODE -ne 0) { throw 'Godot import failed' }
& $Godot --headless --path RandomDungeonFighter.Godot.Game --quit-after 120
if ($LASTEXITCODE -ne 0) { throw 'Headless startup failed' }
# Native runtime/manual scenarios below: record screenshots/logs and outcome.
& $Godot --path RandomDungeonFighter.Godot.Game
# After native regression, export to a new empty destination.
$Export = Join-Path $Evidence 'windows-export'
& ./RandomDungeonFighter.Godot.Game/Export-Windows.ps1 -Godot $Godot -Destination $Export
Get-ChildItem $Export -Recurse -File | Get-FileHash -Algorithm SHA256 |
    Export-Csv (Join-Path $Evidence 'windows-sha256.csv') -NoTypeInformation
Start-Process (Join-Path $Export 'RandomDungeonFighter.exe') -WorkingDirectory $Export -Wait
```

Confirm Godot headless import/startup logs contain no script or resource loading errors even if process exits zero. Godot headless smoke is not a substitute for native interactive tests. Preserve the evidence folder outside the checkout and record test discovery versus executed totals, failures, skipped cases and their reasons, and placeholder-only outcomes separately. See ValidationSourceInventory.md for the source inventory, not a count of discovered tests. The export script checks the Godot version, Windows preset, externally staged managed assembly, five definition files and ten WAV groups; validate actual runtime loading in an isolated exported folder without source-tree access.

## Native manual scenario matrix

| ID | Scenario | Observable acceptance |
|---|---|---|
| V01 | Cold start and offline assets | Main menu, character list and settings load without engine/reference/runtime errors; missing or corrupt required data reports failure. |
| V02 | Character create/select/edit/delete | Native anatomy preview, human/orc definitions, starter resources/weapon, selected identity; failed writes preserve previous selection/profile. |
| V03 | Generation/presets/preview | Same seed/config matches actual geometry; generation fields/defaults/constraints and presets round-trip. Sparse allocation produces accessible entries or clear shortfall. |
| V04 | Universal travel and origin | Space flight, reentry, radial surface travel, actual entrance/exit at positive and negative segment boundaries, same entity/position across contexts. |
| V05 | Stairs, shafts and physical clearance | Walk and climb generated multiple levels both directions; corner turns, supports, caps, doors, actors and gravity prevent clipping; no projection teleport. |
| V06 | Streaming and deterministic residency | Repeated unload/reload and long journeys preserve edits; no dense cube allocation; record residency, peak process memory, frame time and origin shift behavior. |
| V07 | Population/AI and combat | Monsters spawn once per body/level, restrictions and paths, player/monster attack/impact/cooldown, grip, kick, knockback, injuries, blood and death match authoritative state. |
| V08 | Corpses and loot | Death metadata, severed limbs, corpse stacks and decay, loot/material identity and disposal, no duplicate rewards. |
| V09 | Equipment and inventory | Equip/unequip/hold/transfer/drop, body condition/status, carry limits and injury modifiers; paused UI commands do not trigger world input. |
| V10 | Mining, doors and world objects | Actual ray/contact target, keys/locks, push/collision, partial excavation persistence and exact yield; objects dropped and recovered without loss. |
| V11 | Dungeon objectives and arena | Browser/entrance, boss/objective/completion state, actual arena configuration and terminal repeat/return with no campaign mutations. |
| V12 | Native UI and input | All menu and HUD routes, shortcuts, pause, save failure, game over, held key/mouse isolation, focus and resolution/layout; return preserves session. |
| V13 | Crafting and 3D previews | Resource processing, assembly anchors, constraints, template persistence and actual item output; preview never mutates live gameplay. |
| V14 | Debug/animation/audio | Actual coordinates, regions, pose/axes, filters, toggles, camera and live tuning; isolated limb preview; sound and settings correctly affect runtime. |
| V15 | New Godot save/reload | Save in surface/space/underground during partial mining, combat, jump, AI and pending actions. Restore canonical world/player/clock/items and reject corrupt/incomplete save safely. D17 waives old-save conversion; original legacy data must not be silently overwritten. |
| V16 | LAN | Two clients with matching seed/config/version, identity, canonical movement/pose and interactions, disconnect/rejoin, mismatch rejection and documented authority limits. |
| V17 | Windows export | Launch actual x64 export in isolated folder; offline definitions/sounds and new save/reload; repeat V01, V04, V05, V07, V12, V13, V15 at minimum. |

Every scenario requires actual evidence and a pass/fail/blocker result on the candidate SHA. Failed scenarios route to the owning migration story or a linked stabilisation issue. Rebuild/retest affected paths after fixes, then repeat full regression on the final clean SHA. No merge before user acceptance. This preparation does not close S60 or authorise validation.


## Final audit additions (not executed)
- V03/V16: Start Game starts inside a supported primary-body room; Explore Planet starts at surface; compare same-seed geometry and LAN config entry choice. Do not assert old AABB layout equivalence without decision.
- V07/V08/V14: wound impacts and .25s bleeding trail create body-local floor marks; unsupported cells do not float, floor excavation and blood/floor visibility hide marks, origin/segment movement does not create duplicates, renderer residency bounded.
- V12/V15: death ends clock/input, terminal profile/items save succeeds before menu/normal exit; inject save failure and retry. Earlier world bytes stay intact, stale resume for dead/deleted profile rejected without changing character/items/clock. Verify different living profile still resumes. Forced termination during write remains a risk.


## S60 implementation hand-off
FinalParityMatrix.md supersedes historical open checkpoint text for implementation status. V03/V16: D18 explicitly replaces standalone AABB distribution with shared generator; verify both entry choices and actual canonical geometry, not the obsolete topology. V13/V14: verify Delete removes selected non-root part, R/T rotates the connected group about selected pivot using native key repeat; no mutation during text editing. Processing F1–F7 toggles each diagnostic label mode, F8 all, F9 refresh; baseline drawing was disabled. Verify all 21 screen routes mount and fail recoverably. Test source inventory reconciled; verify actual discovery and TRX counts. Implementation sign-off is distinct from final acceptance, and no commands have yet been run at this checkpoint.
