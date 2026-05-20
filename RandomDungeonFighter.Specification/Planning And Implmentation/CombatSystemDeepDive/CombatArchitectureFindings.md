# Combat System Deep Dive Findings

## Scope

This document captures the architecture findings from a code-backed review of the
implemented melee combat system. The review covered graphics-side orchestration,
core combat resolution, weapon impact and durability wear, scrap finalization,
and save/load paths that affect combat state.

## Validated Sources

- `RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonMeleeCombatController.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonCombatPresentationController.cs`
- `RandomDungeonFighter.GraphicsEngine/Services/DungeonCombatPipeline.cs`
- `RandomDungeonFighter.CoreGameEngine/Combat/CreatureMeleeCombatService.cs`
- `RandomDungeonFighter.CoreGameEngine/Combat/CombatService.cs`
- `RandomDungeonFighter.CoreGameEngine/Combat/Pipeline/DamagePipelineService.cs`
- `RandomDungeonFighter.CoreGameEngine/Combat/CombatOutcomeProcessor.cs`
- `RandomDungeonFighter.CoreGameEngine/Items/Combat/WeaponImpactPipeline.cs`
- `RandomDungeonFighter.CoreGameEngine/Items/Combat/DurabilityService.cs`
- `RandomDungeonFighter.CoreGameEngine/Creatures/CreatureFactory.cs`
- `RandomDungeonFighter.CoreGameEngine/Creatures/Persistence/Mapping/DtoMapping_Character.cs`
- `RandomDungeonFighter.CoreGameEngine/Gameplay/Persistence/SaveGameSerializer.cs`
- `RandomDungeonFighter.Specification/Planning And Implmentation/MeleeCombatPipelineTrace/MeleeCombatPipelineTrace.md`

## Findings

| Severity | Finding | Why It Matters | Status |
| --- | --- | --- | --- |
| High | Creature surface hardness had a live wiring bug: `CreatureEntity.ResolveSurfaceHardness()` existed, but normal creature creation and restore paths did not call it. | `DurabilityService` expects normalized material hardness values from `GameDataSeeder` (for example `mat_flesh = 0.1`, `mat_iron = 0.7`). Falling back to raw creature `Strength` fed values like `20` to `60` into weapon wear, which made weapons break after only a few hits on creatures. | Fixed. |
| High | Monster save deserialization restored body parts without restoring `part.MaterialId`. | Even after surface-hardness resolution was wired, loaded monsters could not resolve the correct body material because the material value itself was missing from restored body parts. | Fixed. |
| Medium | The architecture docs in `Specification/Architecture/CombatSystem` had drifted far behind the implementation. | The previous DFD, sequence, and class diagrams omitted the graphics orchestration layer, the 9-step damage pipeline, `CombatOutcomeProcessor`, `WeaponImpactPipeline`, scrap drops, and the event-driven HUD path. | Fixed by updating the docs in this pass. |
| Medium | The deeper melee trace already existed in `Planning And Implmentation/MeleeCombatPipelineTrace`, creating two sources of truth with different levels of accuracy. | Engineers reviewing `Architecture/CombatSystem` would get a materially incomplete picture, while the more accurate implementation trace lived elsewhere. | Mitigated by updating the architecture docs; the duplicate documentation structure still exists. |
| Medium | `CombatService.ResolveCombatBatch()` is present but currently unused and does not run `ApplyWeaponImpact()`. | If batch combat is wired into live play later, the batch path will skip weapon wear, instability, structural stress, and breakage handling unless it is corrected. | Not fixed in this pass. |
| Low | `WeaponMeleeUsability.IsWeaponUsableForMelee()` is checked in the graphics controller, the core melee service, and the scrap finalizer path. | This is layered defensive validation, but it is duplicated logic that should remain intentionally documented so a future behavior change is not applied in only one place. | Documented here; not changed. |
| Low | The repository contains both `Planning And Implmentation` and `Planning And Implementation` folders. | The typo split fragments documentation and makes discovery inconsistent. Existing combat-related analysis already lives in both trees. | Not fixed in this pass. |

## Weapon Breakage Root Cause

### Before the Fix

The weapon wear formula in `DurabilityService` is:

```text
wear = BaseWearPerSwing * impactSeverity * targetHardness / (materialDurability * mqMultiplier)
```

That formula is calibrated around normalized material stats seeded in `GameDataSeeder`.
Representative values in the current seed data include:

- `mat_flesh.StructuralStrength = 0.1`
- `mat_flesh.Durability = 0.3`
- `mat_iron.StructuralStrength = 0.7`
- `mat_iron.Durability = 0.8`

Creature targets were not using those material values. Because `ResolveSurfaceHardness()` was
never wired during runtime creation or restore, `CreatureEntity.SurfaceHardness` fell back to
`Strength`.

That meant a normal monster with `Strength = 40` could be treated as roughly `400x` harder than
`mat_flesh = 0.1` for the purpose of weapon wear.

### Secondary Load Bug

While validating the fix, a second defect surfaced: `SaveGameSerializer.DeserializeMonster()`
recreated body parts from DTOs but never restored `part.MaterialId`. That meant loaded monsters
could not reliably resolve body-material hardness even after the creation-path fix.

### Fix Applied

The following changes were made:

- `CreatureFactory.GenerateBody()` now sets `BodyMaterialId` from the species definition and resolves `SurfaceHardness` from the definition store.
- `DtoMapping_Character.ToDomain()` now resolves `SurfaceHardness` after restore when a definition store is available.
- `SaveGameSerializer.DeserializeMonster()` now restores `part.MaterialId`, derives the monster `BodyMaterialId` from the restored body parts, and resolves `SurfaceHardness`.
- `CreatureEntity.BodyMaterialId` now clears the cached resolved hardness when the material changes.

### Validation

Focused validation was run with:

```text
dotnet test .\RandomDungeonFighter.CoreGameEngine.IntegrationTests\RandomDungeonFighter.CoreGameEngine.IntegrationTests.csproj --no-restore --filter "FullyQualifiedName~CreatureFactoryTest|FullyQualifiedName~DtoMapping_CharacterTest|FullyQualifiedName~SaveGameSerializerTest" -v minimal
```

Result:

- 4 targeted tests passed.
- Existing build warnings outside this slice remain, but no new failures were introduced by the combat fix.

## Recommended Follow-Up Work

1. Either remove `ResolveCombatBatch()` / `ProcessBatch()` or wire the batch path through the same weapon-impact behavior as the single-hit path.
2. Consolidate `Planning And Implmentation` and `Planning And Implementation` into a single directory tree.
3. Decide whether the deeper melee trace should remain a companion reference or be merged into a single authoritative combat architecture package.