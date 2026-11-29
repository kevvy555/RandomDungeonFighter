# Mid-migration source audit and implementation readiness review

Baseline: Development 50d47ee2d93feabbe8762086f14ed31adb40a0bb. Reviewed migration checkpoint: 0c947a7661a13e637cb9eb8d5d971032a201a80a. Parent #1, draft PR #62, feature/godot-3d-migration. User authorized review and ticket expansion on 2026-11-29; no gameplay code changed or tests executed.

## Controlling intent

Migrate the existing game, not redesign it. Convert the old split projected/sliced 2D world into ONE authoritative continuous sparse 3D world. Preserve gameplay logic, tuning, IDs, deterministic seeds and persistence wherever practical. Engine-independent changes are justified only by physical-coordinate compatibility, preserving existing behavior or an identified integration defect. Core owns gameplay state, simulation, collision, navigation, combat, interaction, clock and commands. Godot reads state, renders primitives, presents native UI and dispatches intent; DAL owns persistence. Body/dungeon/level identifiers are metadata, never separate authoritative coordinate systems. A 2D UI, diagnostic slice or compatibility reader is allowed; a second live planar world, projected movement, level-switch simulation or render-driven damage is not. An intentional baseline navigation/fast-travel action is distinct from a layer-switch workaround: preserve its function via canonical coordinates if compatible, otherwise surface the exact behavior for a decision. No new gameplay, GLBs, speculative frameworks or unapproved feature retirement/save break.

## Evidence and review limits

Inspected baseline repository tree and source/method inventories for DungeonGameScene (3,828 lines), its Arena partial, GameSessionController (3,720 lines), MonsterAI (995), MonsterService (1,331), CollisionService, CombatSwingOrchestrator, SaveGameSerializer, MultiplayerManager, MiningSwingHandler, DoorInteractionHandler, ItemPickupHandler, InventoryPopupPanel, character/settings/lobby screens and all major crafting screens. Reviewed selected current-system specs (AgentAI, Monsters, AssemblyCanvas, Forge, ProcessingStation, Persistence, Networking) and the migration strategy, spatial, reuse, UI and gameplay registers, validation plan and all 60 issue scopes/checkpoints. Inspected current GameRoot, GameServices/GameDataCatalog, GameSessionController.UpdatePhysical, PhysicalPlayerMotion, PhysicalPathfinder, PhysicalWorldPresentation, CreatureWorldRenderer and DungeonHud against baseline behavior. Review was targeted static source inspection and ticket-level evidence review, not a full per-method differential of every file, compiled call graph, or runtime test. Each owning story must complete its detailed source/caller/test audit before implementation; S59 requires complete behavior-level traceability. Existing checkpoints are not validated functionality.

## Concrete findings and corrections

| Finding | Evidence | Owner / decision |
|---|---|---|
| Physical gameplay loop not complete | Current UpdatePhysical advances movement/stamina/door animation/network position; legacy Update/UpdateMonsters/ApplyMonsterAttacksToPlayer and Arena partial coordinate additional gameplay. GameServices creates clock, but this is not sufficient to run old gameplay. | Reopen S08/#9; compose existing extracted Core services, feature-specific work S30/S34-S40. |
| Ground path clearance is not ground support | PhysicalPathfinder.Walkable checks Open, blocker, clearance, not support; vertical neighbors require both connector tags. | Reopen S29/#30; coordinate actual landing links with S23/S27. |
| Weapon and attributes HUD parity missing | Legacy UpdateWeaponConditionHud uses DerivedStatsService.ComputeItem.OverallCondition01/ConditionLabel, RebuildWeaponPartBars uses actual parts; UpdateCharacterAttributesHud includes CraftingSkill, speed, toughness. Current DungeonHud shows weakest part and omits these attributes. | Reopen S47/#48. Restore canonical values, not new rules. |
| Forge scope incorrectly implies a new feature | Baseline ForgeScene.CreateColumn only inserts placeholder Label; Forge.md explicitly says fabrication unimplemented. | Correct S53/#54 to migrate real responsive route and Back with truthful unimplemented state. No invented forging. |
| Transform3D not fully spatial orientation | Items/Common/Primitives.cs stores X,Y,Z, RotationDeg, ScaleX,Y,Z; To2D drops Z/ScaleZ. Assembly and authoring are planar; real 3D editing needs explicit canonical orientation/anchor mapping. | S54/#55, S55/#56, S56/#57 additive adaptation; preserve old planar values and constraints. |
| Network local depth omitted | Baseline PlayerState and UpdateLocalPlayer omit local Z. | S57/#58 encode/decode all six components, preserve existing LAN scope. |
| Non-spherical legacy provider unsupported; saved identity ambiguous | SpatialMigration and S12/S56 checkpoints document explicit unsupported access and safe refusal. | S12/#13 and S56/#57 resolve using real metadata; no guessed conversion or overwrite. |
| Remaining runtime routes not implemented | Current GameRoot registration list lacks lobby/arena and crafting nested screens; ShowUnavailableScreen recovery. | S43-S46, S51-S55 own completion; unavailable is not parity. |
| Actor/visual integration incomplete | CreatureWorldRenderer filters UsesPhysicalPosition; live AI spawn/convert and corpse lifecycle not yet connected. | S30, S34-S38; retain rig foundation. |
| Plan status drift | FeatureImplementationPlan still listed 24 complete at 30-checkpoint manifest. | Synchronize parent, manifest and plan after reclassification. |

## Retrospective review of original 30 implementation-complete checkpoints

Status below is implementation evidence only. "Retain" does not mean tested or every dependent caller complete. Source references include prior recorded commits/registers plus targeted current-file inspections. Later owning stories must close named gaps; S59 must audit every actual call path before final gate.

| Story / issue | Evidence or contract reviewed | Disposition / required follow-through |
|---|---|---|
| S01 / #2 | Root AGENTS.md read in full | Retain; enforce ownership and rapid-migration exception. |
| S02 / #3 | MigrationStrategy, TargetArchitecture, registers and parent/manifest | Retain planning foundation; synchronize status and this audit. |
| S03 / #4 | Host config checkpoint, single Godot resource root | Retain; actual startup/render compatibility S60 validation. |
| S04 / #5 | Project boundary checkpoint and dependency inventory | Retain; managed assembly discovery and export S58/S60. |
| S05 / #6 | GameRoot, GameServices, lifecycle checkpoint | Retain foundation; complete route/feature lifecycles S08/S42-S57. |
| S06 / #7 | BackendDependencyAudit project/module-level source inventory | Retain audit foundation; not exhaustive behavior proof; per-owner audit and S59 required. |
| S07 / #8 | Canonical flow/session routes and GameRoot registrations | Retain route contracts; actual screens S42-S56. |
| S08 / #9 | UpdatePhysical and legacy scene/arena update responsibilities | REOPEN: complete single production tick/event composition. |
| S09 / #10 | GameServices/GameDataCatalog and strict store integration | Retain composition; complete resource inventory S58 and save parity S56. |
| S10 / #11 | Input adapter checkpoint; actual GameRoot movement/menu/inventory/crafting routes | Retain adapter; bind remaining action intents S34/S38/S45/S50, test focus. |
| S11 / #12 | SpatialMigration axis mapping, SpatialCoordinateMath/RenderCoordinateMapper evidence | Retain; ensure every actor, saved and network position uses mapping S12/S56/S57. |
| S13 / #14 | WorldVolumeQueries contract, support/clearance and provider ownership | Retain query foundation; non-spherical S12, entity/door support S27. |
| S14 / #15 | SpatialVolumeStream/origin lifecycle and bounded physical residency | Retain physical view foundation; verify no production legacy dense allocations S12/S59, memory S60. |
| S15 / #16 | PhysicalPlayerMotion position/context, UpdatePhysical bypass of legacy movement | Retain motion authority; integrated simulation S08, full traversal S23, save S56. |
| S16 / #17 | PhysicalWorldPresentation, region sphere/seed/identity render checkpoint | Retain; verify actual regions, labels, visibility, resource/runtime. |
| S17 / #18 | Combined patch renderer and shell window checkpoint | Retain; native seams/winding and patch invalidation validation; non-spherical S12. |
| S18 / #19 | Material palette, terrain mutation subscription, entrance markers | Retain rendering; mining lifecycle S25/S38. |
| S19 / #20 | PhysicalPlayerMotion.StepFlight and landing/takeoff checkpoint | Retain; compare baseline flight rules and transition fixtures in S59/S60. |
| S20 / #21 | PhysicalWorldPresentation camera/light and debug checkpoint | Retain camera foundation; full debug controls S50, light behavior S25/S60. |
| S21 / #22 | Shared seeded generation blueprint, existing SphereDungeonGenerator | Retain generator integration; actual entrance S23, body-scoped scenario S39, non-spherical S12. |
| S22 / #23 | Combined exposed-face terrain geometry checkpoint | Retain geometry; native seams/ceiling/collision validation S27/S60. |
| S26 / #27 | PhysicalPlayerMotion ground/tangent and position commit | Retain motion; dynamic collision/support S27 and action integration S08. |
| S28 / #29 | UpdatePhysical run/jump and stamina plus physical arc | Retain checkpoint; actual landing/contact and baseline stamina/exhaustion parity S27/S59/S60. |
| S29 / #30 | PhysicalPathfinder.FindPath, Walkable, Neighbors | REOPEN: unsupported ground nodes and connector handoff. |
| S31 / #32 | CreatureRigLayout, primitive rig and physical actor renderer checkpoint | Retain geometry; actor conversion S30, actual collision S27, visual species parity S60. |
| S32 / #33 | Shared hierarchy/constraints/pose and equipment mesh checkpoint | Retain; physical grip/contact and attack phase integration S34/S36, visual parity S60. |
| S33 / #34 | Shared clip factories, movement-driven pose, foot correction checkpoint | Retain; real monster locomotion S30, precise contact and native visual review S60. |
| S41 / #42 | Native shared theme/control checkpoint | Retain; real screens and focus/accessibility S42-S55/S60. |
| S47 / #48 | Baseline overall/per-part condition and attribute methods vs DungeonHud | REOPEN: actual canonical condition and missing attributes. |
| S48 / #49 | POC-derived actual anatomy, organ/wound and laterality metadata checkpoint | Retain; verify visual design/selection, updates from real combat S37, older metadata S56. |

## Expanded remaining story contracts

All 30 previously outstanding issues were expanded with source references, actual dependencies, implementation checklists, concrete observable acceptance and authored regression scenarios. Reopened #9, #30 and #48 were likewise enhanced. No new issue needed: every finding fits an existing owner. Preserve prior implementation history on issues. Earlier scope is overridden only by the explicit Forge baseline correction and the approved unified 3D interpretation.

| Work area | Issues | Key source-based coverage |
|---|---|---|
| Unified volume and traversal | #13 #24 #25 #26 #28 #30 | Provider conversion, real entrances/links, placed objects, door/key/lock, mining yield and dynamic occupancy/support. |
| Single session and AI | #9 #31 | Existing extracted services, clock, population, AI states/tiers, movement, LOS, exact-once event order. |
| Combat/action and lifecycle | #35 #36 #37 #38 #39 #40 #41 | Shared action phases, real 3D hit geometry, damage pipeline, interaction categories, corpse/drop/reward and arena/sound. |
| Main game UI | #43 #44 #45 #46 #47 #48 #50 #51 | Character/menus/lobby, generation, native HUD and inventory, objectives and diagnostics. |
| Workshop | #52 #53 #54 #55 #56 | Part selection and actual processing, baseline Forge shell, 3D authoring, anchor/transform/assembly/templates. |
| Persistence/network/resources/gate | #57 #58 #59 #60 #61 | Legacy and new field/transaction parity, local Z and LAN lifecycle, resource manifest, behavior-level parity and export prep. |

## Dependency-driven next implementation sequence

Use coherent batches on the same branch. Dependencies listed in tickets are integration dependencies; mutually dependent feature adapters may be authored together. They are not a cyclic strict start gate. S08 owns shared integration and is only complete when its dependent feature paths are connected. S59/S60 remain final gates.

1. **World foundation**: S12/#13 provider mapping; S23/#24 connected traversal; S27/#28 dynamic collision and S29/#30 support/path links. S24/#25 door/object and S25/#26 excavation geometry/contracts in parallel where possible.
2. **One physical simulation**: S08/#9 establish/update shared session coordinator, S30/#31 population/AI and actual physical positions; S34-S37/#35-38 action/target/damage/injury lifecycle; S38-S40/#39-41 world interaction, objectives/rewards, arena and sound. Close S08 integration after all handlers wired. Preserve exact-once semantics. Avoid rendering-driven simulation.
3. **Player-facing routes**: S42-S46/#43-47 complete menu/character, lobby, generation/arena config, HUD/inventory; S47/#48 restore missing attributes/condition; S49-S50/#50-51 objectives and diagnostics. Integrate completed rig and body screen, validate input ownership later.
4. **Workshop**: S51-S55/#52-56, with canonical transform/anchor and persistence contract coordinated from the outset. S53 is only existing Forge route, not new forge mechanics.
5. **Persistence and multiplayer**: S56/#57 and S57/#58 are cross-cutting; implement additive mappings alongside entity/object/transform work, finish full compatibility/transaction and network lifecycle after upstream contracts. S58/#59 resource manifest and packaging.
6. **Completion**: S59/#60 exhaustive behavior-to-production-caller audit; S60/#61 solution/test/export preparation. Only then execute approved validation/stabilization and request user acceptance.

## Approval and remaining risks

No new design approval required to proceed with ordinary source-preserving 3D adaptation. Ask only where actual behavior cannot be retained without a material semantic change, genuine feature retirement, or incompatible save conversion (provide exact affected behavior/fixture and alternatives). Forge is unimplemented at baseline, not a retired feature. Do not decide to drop intentional fast travel merely because old physical layer switching is obsolete. Do not assume old saves or multiplayer interop are compatible; prove mappings or raise concrete exceptions. This audit has not compiled or exercised code, nor read every source method in full. Existing completed checkpoints remain pending validation, and source review may uncover more gaps; reopen owning stories as necessary.

## Updated count

27/60 implementation complete pending validation; 19 in progress; 14 not started. Three prior completions reclassified; no code regression or new scope implied. All 33 outstanding stories now contain expanded contracts. Zero tests/build/CI/runtime executed. No merge.
