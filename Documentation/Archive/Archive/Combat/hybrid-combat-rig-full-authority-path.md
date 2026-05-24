# Hybrid Combat Rig And Path To Full Authority

## Purpose

Document the migration gates and thresholds for moving from hybrid combat channels (weapon + hands first) to optional full Core body authority over animation.

## Authority Model (Current)

- **Core owns combat motion** via `AttackMotionScripts`, `AttackMotionRunner`, and per-phase `MeleeShapeGeometry`. Hit timing follows script hit policies (`HitPolicy`) per phase; resolve runs when the runner reports `ShouldResolveHits` for that frame.
- **Vertical overlap** uses `CreatureHeightProfile` (part-derived body span and optional per-part extents) and `AttackVerticalRangeCalculator` against defender profiles and aim/posture from the active motion sample.
- **Graphics owns presentation-only clips** from `SwingClipFactory` keyed by `AttackId`. Clips emit phase markers for visuals (for example whirl extend end / spin end); weapon pose follows Core-driven facing and posture hints from the active runner rather than a separate `CombatPoseSampler` / `CombatMotionTimeline` path for migrated attacks.
- Player and monster melee resolve during motion windows defined by scripts (single mid-phase for forward/side, continuous during whirl spin), not only at a single legacy impact fraction.

## Migration Gate Checklist (Run After Each Phase)

1. Recorded inputs reproduce combat transforms in Core without Graphics (where applicable).
2. Attack outcomes match between runner-driven resolve ticks and debug overlay sampling at the same phase.
3. Hitbox placement stays consistent with script geometry and facing for active resolve frames.

## Full Authority Thresholds

See `CombatFullAuthorityMigrationCriteria` in Core:

- At least `MinimumAttackFamiliesOnChannels` attack families must run on authoritative motion before expanding scope.
- `ReplayDeterminismGatePassed` and `AuthoringWorkflowStable` must be true before enabling additional full-body authority flags beyond the current motion script contract.

## Telemetry

Development drift analysis should attach to motion runner samples and combat resolve logs; legacy `CombatMotionTelemetry` has been removed with the channel sampler path.

## Feature Flags

Legacy `CombatMotionSettings` channel toggles for migrated melee families are removed; isolate regressions via attack-family diagnostics and motion script edits rather than parallel sampler paths.
