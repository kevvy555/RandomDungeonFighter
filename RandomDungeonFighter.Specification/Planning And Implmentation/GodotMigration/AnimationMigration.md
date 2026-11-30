# Animation migration

Retain Core anatomy/species definitions, stable body-part identifiers, AnimationPose pitch/yaw/roll, AnimationResolver, clips/tracks/events, joint constraints, grip and ground contact. Audit graphics clip factories, LimbHierarchyRules and CreatureBodyLayout; extract portable semantics, not sprite geometry. Build primitive articulated Node3D hierarchy (boxes, spheres, cylinders/capsules) from actual body dimensions. No hardcoded humanoid-only hierarchy; support existing species, extra legs, tails/wings where defined. Apply canonical poses to joints and attachments; retain locomotion, idle, turn, run, jump, swing, kick, block, mining and species gait. Retire obsolete foreshortening if true 3D replaces it; preserve rules. Reflect injury, limb loss, detached parts, corpse lifecycle and death. Animation events must not apply gameplay damage twice. Author mapping/pose/attachment/constraint regression tests and later validate runtime. GLB/skeleton art pipeline deferred.

## Implementation checkpoint — articulated rigs (2026-11-29)

Core now owns the shared anatomical hierarchy and original idle, walk, swing, leg-kick and dungeon-nod clip factories. Legacy renderer wrappers forward to the shared definitions. Godot constructs Node3D joints and primitive component meshes from canonical anatomy IDs/dimensions, maps the existing pose channels and constraints, and attaches actual assembled equipment to recorded hand/worn components. Grip assessment uses canonical GripCalculator rules with the real held-item/hand association; a supporting hand cannot be recruited if occupied by unrelated equipment.

Native playback samples shared idle/walk clips via AnimationResolver from physical displacement speed (running uses faster playback), canonical facing and jump/ground state. Foot alignment is visual-only, preserving physics position. Monster swing playback samples authoritative swing phase rather than starting a second gameplay clock. It does not invoke damage. Wounds, severance and dead-creature presentation are mapped from authoritative state.

Remaining: live physical monster spawn/AI integration, actual physical attack commands/timing, first-person weapon viewmodel, kick/block/mining action routes, detached limb entities and corpse cleanup. Fit anatomy to the existing collision envelope until collision work is complete. Exact per-foot IK, secondary-hand contact, and native visual parity remain unvalidated. No GLBs added.

## Live walk tuning checkpoint (2026-11-30)

S50: native sliders and reset feed instance-owned Core WalkTuning (reference speed 1–20, stride/bob 0–1). Actual phase and stride influence Core movement; physical rig snapshot supplies bob to both contact geometry and rendering. Extreme bob cannot collapse the physical scale to zero. Per-session ownership replaces global legacy tuning. Campaign and arena controls wired; native/runtime and multiplayer tuning behaviour unvalidated. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/42a2b51d702e453e3f52dc5e4fd887ad183924c7...40375e7fac30879bd808604c21e677fe064656d8).

## Nod action and inspection checkpoint (2026-11-30)
Shared original double nod clip now sampled by accepted Core nod phase, layered with locomotion/swing; persisted elapsed phase validated, invalid actor/body/context cancels. Z action and isolated nod/both kick previews wired. Pose/save regressions authored, not executed. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/27ab82453e763924dd88e7b58bba78270fac57b7...6ddf97e36308beb3864b0093a58bcdff01b2cb82).
