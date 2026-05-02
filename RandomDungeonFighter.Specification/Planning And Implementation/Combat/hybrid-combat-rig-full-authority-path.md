# Hybrid Combat Rig And Path To Full Authority

## Purpose

Document the migration gates and thresholds for moving from hybrid combat channels (weapon + hands first) to optional full Core body authority over animation.

## Hybrid Model (Current)

- Core owns deterministic combat channel sampling (`CombatPoseSampler`, `CombatMotionTimeline`) and hitbox placement that follows sampled weapon rotation around the grip. Per-part weapon OBB rotation aligns with the vector from grip to each part so multi-part weapons stay coherent for forward and side swings.
- Graphics owns layered animation; side swings use the horizontal sweep clip from `SwingClipFactory`, whirl swings use the whirl clip (extend, full torso spin, recover) with a single impact during mid-spin.
- Player and monster melee resolve at impact phase (fraction of swing duration), not at click/AI trigger frame.

## Migration Gate Checklist (Run After Each Phase)

1. Recorded inputs reproduce combat transforms in Core without Graphics (where applicable).
2. Attack outcomes match between impact-time resolve and debug overlay sampling at the same phase.
3. Hitbox OBB rotation deltas stay within `CombatFullAuthorityMigrationCriteria.MaxAcceptableHitboxVisualRotationDriftRadians` of intended channel samples during active frames.

## Full Authority Thresholds

See `CombatFullAuthorityMigrationCriteria` in Core:

- At least `MinimumAttackFamiliesOnChannels` attack families must run on channel sampling before expanding scope.
- `ReplayDeterminismGatePassed` and `AuthoringWorkflowStable` must be true before enabling full-body authority (future flag `CombatMotionSettings.UseCombatPoseForFullBody`).

## Telemetry

`CombatMotionTelemetry` tracks weapon channel sample applications for drift analysis during development.

## Feature Flags

- `CombatMotionSettings.UseCombatChannelForWeapon`

Toggle in diagnostics when isolating regressions.
