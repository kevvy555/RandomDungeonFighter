# Attack Motion Scripts – Specification

## Architecture choice (Option B)

Gameplay-authoritative motion lives in Core as `AttackMotionScript` + `AttackMotionRunner`. Graphics `AnimationClip` is visuals-only. Legacy `CombatPoseSampler`, `MeleeSwingModel.GetSpec`, `CombatMotionTimeline.GetImpactPhase01`, and `CombatMotionSettings.UseCombatChannelForWeapon` are removed (replace, do not coexist).

## Height model

Part-derived vertical extents in metres (no abstract bands). Jump/duck use `PostureModifier` on the active phase. Vertical overlap gates hits between attack vertical interval and defender part extents.

## Migrated attacks

Forward, Side, Whirl only in this change set. Future: Lunge, SidestepLunge, StepBackForwardLunge, JumpAttack, LowSweep (data sketches only).

## Migration mapping

| Legacy | Replacement |
|--------|----------------|
| `MeleeSwingType` | `AttackId` / `MeleeSwingShape` |
| `MeleeSwingModel.GetSpec` | Per-phase shape geometry on `AttackMotionPhase` |
| `MonsterSwingWeights` | `MonsterAttackPicker` |
| Scene `_pendingPlayerMelee*` | `AttackMotionRunner` tick each frame |

## Legacy removals

See plan todo `core-delete-legacy`.
