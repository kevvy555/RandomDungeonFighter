# Intentional divergences

Approved 2026-11-29: D04 unified physical 3D world instead of separate planar views; D06 functional primitive geometry/colours instead of legacy sprites/art; D08 clean native Godot UI instead of exact nine-slice recreation; D09 physical crafting previews in 3D; D10/D16 deferred validation and essential compile-only exception. These authorise presentation and necessary dimensional changes, not arbitrary gameplay changes. Normal 2D UI remains. No save break or feature retirement approved. Record each further divergence with source, target, impact, decision date, approval and story before implementation if material.

## Current implementation choices (pending feature review and validation)

| Story | Source → target | Impact / approval basis |
|---|---|---|
| S16-S18/S22 | Legacy projected sprite and Z-slice views → primitive spheres, seeded point stars and bounded combined voxel patches | D04/D06; 8-cube patches, radius-two patch window, four builds per frame; tunable engineering defaults, not measured performance claims. |
| S21 | Preview previously omitted galaxy/system seed derivation → shared production blueprint | Existing production generation seed preserved; preview corrected; no persisted identities changed. |
| S15/S19/S26 | Projected surface spawn, position snaps and level views → continuous Core position, context and tangent motion | D04; retain approach position except clearance corrections; validate landing behavior and old-save mapping before cutover. |
| S23 | Diagonal stair treads → explicit opt-in face-connected stair cells in new Godot sessions | Necessary dimensional adaptation under D04. Existing save topology not rewritten; old-world stair conversion and surface entrance connectivity unresolved. |
| S27/S28 | Planar body collision and visual jump → swept physical clearance and half-tile jump arc | D04 physical representation; provisional .35 tile fallback, .49 cap and half-tile height are engineering choices, not separately approved gameplay balance changes; require parity review and full collision/landing work before acceptance. |

- S20: F12 spatial diagnostics and existing debug look controls; legacy debug Z slice keys Y/G become camera FOV zoom within diagnostic mode only. No simulation position changes. Native layout/input validation deferred.
- S23: new physical sessions try a face-connected entry tunnel within allocated sphere segments; allocation failure logged rather than bypassing allocation. Old generated topology remains unchanged. Full stair traversal/entrance repair pending.
- S27/S28: contact refinement, support probe .025 tile, six-tile/s fall cap with quarter-second acceleration ramp, radial surface gravity and world-Z underground gravity. These are provisional physical tuning choices under D04; validate feel, jumping, hovering and support before cutover. Dynamic creature collision and pushing remain open.
- S30/S56: physical monster position is explicit and independent of logical level. Additive DTO flags distinguish legacy projected fields; old saves are not silently converted. Full save compatibility and actual spawn/AI integration pending.

- S41/S42/S44/S45: POC-derived native controls and route composition under D08, not a pixel-identical legacy reconstruction. UI routes implemented ahead of unfinished world interactions as an implementation-order choice; no retirement approved.
- S56: legacy positional saves and incomplete split pairs explicitly refuse Godot resume/overwrite pending migration; no intentional save break or silent conversion approved. New optional movement metadata shares the persisted canonical player coordinate. A physical space resume beyond registered regions uses legacy backing content only; actual movement remains at the saved coordinate. Paired-file consistency and legacy conversion require further work before cutover.

- S47: HUD reports weakest actual equipped-item part durability, explicitly labelled, rather than adding a new aggregate game statistic. Blood volume displayed in litres per canonical BloodState.
- S48/S56: POC visual language retained but static SVG and sample injuries replaced with an interactive native schematic and actual components. Organs grouped by recorded container; ambiguous legacy side metadata is not guessed. New additive fields retain actual sides and tissue composition; per-tissue injury is not represented by Core and is labelled as not tracked. Old numeric side fallback preserved for legacy consumers. Visual parity requires manual review.
- S43: fullscreen uses monitor resolution; selected resolution applies to windowed mode; optional width/height/VSync persisted without changing legacy defaults. Music/effects buses configured; actual playback and legacy unbound controls remain open. No new difficulty rules.
- S46: no destructive inventory deletion or fake drop/pickup. Existing equipment command now refuses unowned IDs and unusable severed hands; repeat holding the same item is idempotent. These are constraint enforcement fixes consistent with canonical inventory ownership and anatomy, subject to regression validation.

## Creature rendering implementation decisions (2026-11-29)

- Primitive geometry rather than imported models, per D06. Material tint and wound/decay colors are presentation-only.
- Preserve relative anatomical dimensions but fit the visual rig to the current collision envelope; anatomy-driven collision remains outstanding. Planted-foot alignment offsets the visual rig only; exact multi-foot IK and secondary hand contact remain unvalidated.
- Use the original walk clip at physical movement speed for running, preserving the legacy shared timing rather than inventing a separate authored run cycle.
- Unknown legacy side information uses a visual fallback only; the domain record is not rewritten.
- Underground view remains first person, without a full player body or finished weapon viewmodel. Monster visuals are restricted to the active body and existing physical positions.
- Shared swing playback is derived from authoritative monster swing phase and never independently applies gameplay damage. Other physical action routes and detached-limb/corpse cleanup remain incomplete.

## Mid-migration review checkpoint
Mid-migration review: weakest-part weapon summary is not an approved replacement for baseline overall/per-part condition; S47 reopened. Forge is baseline-unimplemented, not a new feature or retirement. Existing intentional fast travel must be distinguished from obsolete projected/slice mode switching; retain compatible action through canonical world coordinates, seek approval only for genuine unavoidable behavior removal. See MidMigrationAudit.md.

## Post-audit implementation choices
Marked climbable connectors hold idle position rather than dropping the actor each frame; ordinary unsupported rooms continue to fall. Current ground route radius must fit the existing single-cell collision envelope. Weapon and resource low/broken warnings use native text and colours rather than legacy flashing; all actual values retained. Forge baseline has no fabrication; shell route only. Preserve existing two-stage idle/between-swing regeneration rather than rebalance it. Full native and functional validation remains deferred.

## LAN and collision implementation choices
Physical LAN v2 is explicitly incompatible with old planar peers; v1 retained for legacy hosts, since old wire payload cannot represent local Z. Existing LAN sync scope remains positions/lobby/config only. Remote generic blue actor in 3D replaces original blue sprite because remote anatomy/equipment are not transmitted. Difficulty and tooltips shown as baseline-unimplemented instead of functional controls. Ground pushing uses existing strength rule on horizontal interior axes with actual 3D separation, no mutation on blocked staged push; single corpse slows, stack blocks. Surface/underground handoff occurs at actual voxel boundary. No old-save geometry automatically changed.

## Population and persistence choices
Physical population reserves boss before ordinary spawn and searches actual clear supported cells rather than accepting legacy random positions in rock. Blocked boss defers; blocked keys retry without duplicating actors. Scenario identity scoped by body instead of legacy flat index. Old saves lacking layout/physical actor metadata retained without guessing geometry or coordinates. Reward RNG re-seeds on session attach; validate uninterrupted/reload consistency. No new gameplay mechanics.

## Physical combat and interaction choices
D17: old-save conversion waived by user. Use shared primitive geometry fitted to collision envelope for directional melee contact; one midpoint impact per accepted swing, preserving existing derived reach/stamina and damage rules. Full weapon swept contact, hold-to-repeat, kicks/block, first-person presentation and effect parity remain open. For documented corpse destruction threshold retain independent 50 HP integrity (legacy dead actor ApplyDamage rejects dead target). Right click interaction has 1.5 tile physical reach and terrain/panel occlusion; reuses existing container/hand and resource pickup rules. Ground drops use simple bounded material-coloured primitives, not new art. Legacy AI state concepts adapted to supported voxel paths, no stairs for monsters as baseline. Exact behavior needs validation. No retirement of other legacy gameplay approved.

## Dungeon browser navigation (2026-11-30)
The existing explicit same-body surface fast-travel feature is retained as a canonical physical position change subject to exterior clearance. The legacy direct surface-to-underground screen/level teleport becomes tracking or fast travel to the exterior followed by traversal of actual entrance geometry. Cross-body travel remains physical; no duplicate world state. HUD lists entered objectives on the current body; full browser lists all bodies. Preview anchors use existing planar XY at zero depth, not fabricated 3D authoring metadata. No new user approval needed for the existing surface action; physical entry adaptation follows D04 and S49. Runtime verification deferred.

## Native part authoring (2026-11-30)
Existing legacy sprite reference is preserved on edits but not required or selected for the new functional primitive preview (D06/D09). New custom definition IDs use unique GUID-based IDs; existing IDs and surviving anchor slots remain unchanged instead of normalizing/renumbering on every save. Old normalized XY anchors default to Z=.5 (centre plane), explicit Z editable and persisted. Legacy Z rotation remains RotationDeg; X and Y are additive and default zero. Physical snap preview currently preserves chosen orientation rather than reproducing legacy automatic snap rotation; S55 must finish connection/rotation parity. Godot library seeds only absent files, existing authored/empty files preserved; legacy reference host retains default seeding mode.

## Physical assembly workflow (2026-11-30)
Replace planar mouse placement with explicit XYZ transform controls and native viewport selection/orbit/pan/zoom. Preserve canonical graph and existing relative snap rotation in full 3D. Draft materials are reserved, not consumed until finalized; cancelled/removed drafts release reservations, detach leaves real loose parts in the draft. Existing legacy cost max(1,width*height/100) retained because physical and legacy dimension/mass conventions conflict; no economy rebalancing. Actual design templates persist full XYZ and rotations with template-local IDs; reopening re-fabricates using current stock and new runtime IDs. Legacy template store was in-memory only. Existing pickup inventory acceptance retained; cross-file save atomicity S56 remains outstanding.
