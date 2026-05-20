# Combat System Class Relationships

This class view is organized around the live melee pipeline rather than only the
small logging slice that existed when the first draft was written.

```mermaid
classDiagram
    %% Graphics orchestration
    class DungeonMeleeCombatController {
        -CreatureMeleeCombatService _creatureMeleeCombat
        -DungeonCombatPresentationController _combatPresentation
        -DungeonCombatPipeline _combatPipeline
        +TryBeginPlayerCombatSwing()
        +ProcessPlayerAttackMotion()
        +TickCombatServices()
        +OnCombatResolved()
    }
    class AttackMotionRunner {
        +Tick(deltaSeconds)
        +GetCompletionFacingPosition()
        +AlreadyHitDefenderIds
    }
    class DungeonCombatPresentationController {
        +ApplyPlayerMeleeResolveFeedback(result, ctx)
        +ApplyMonsterMeleeStrikeFeedback(result, attacker, ctx)
        +OnCombatResolved(outcome, target, source)
    }
    class DungeonCombatPipeline {
        +CombatService CombatService
        +CombatOutcomeProcessor CombatOutcomeProcessor
        +DeathTimerService DeathTimerService
        +CorpseDecayService CorpseDecayService
        +ScrapCleanupService ScrapCleanupService
    }

    %% Core melee orchestration
    class CreatureMeleeCombatService {
        -CombatService _combatService
        -MonsterService _monsterService
        -SpeciesDefinitionStore _speciesStore
        +ResolvePlayerVsNearestMonster(request)
        +ResolveMonsterVsPlayer(request)
        +RefreshPlayerMeleeHitboxDebugPreview(request)
    }
    class MonsterService {
        +BuildCreatureAttackForContactPart(creature, contactPartId)
        +GetEquippedWeapon(creature)
        +TryFinalizeHeldWeaponAsScrapDrop(wielder, dropContext)
    }
    class CombatAttackBuilder {
        -CombatContactPartSelector _contactSelector
        -IDerivedStatsService _derivedStats
        +Build(weapon, attacker, defs, contactRoll)
        +BuildForContactPart(weapon, attacker, defs, contactPartId)
        +ComputeDerivedOnly(weapon, attacker, defs)
    }
    class CombatContactPartSelector
    class WeaponMeleeUsability {
        +IsWeaponUsableForMelee(weapon)$
    }

    %% Combat core services
    class CombatService {
        -DamagePipelineService _pipeline
        -CombatOutcomeProcessor _outcomeProcessor
        -WeaponImpactPipeline _weaponImpactPipeline
        -ItemStorageService _itemStorage
        +ResolveCombat(target, source, speciesDefinition, attackerWeaponId, contactPartId, weaponWielder)
        +ResolveCombatBatch(targets, source, speciesDefinition)
    }
    class DamagePipelineService {
        -IReadOnlyList~IPipelineStep~ _steps
        -DamageReportPool _pool
        +ResolveDamage(target, damage, config, rng)
        +ReturnReport(report)
    }
    class CombatOutcomeProcessor {
        -SeveranceService _severanceService
        -EquipService _equipService
        -CriticalInjuryService _criticalInjuryService
        -ItemStorageService _itemStorage
        +ProcessOutcome(target, report, source, speciesDefinition)
        +ProcessBatch(target, reports, source, speciesDefinition)
    }
    class CombatHitOutcome {
        +bool AttackerWeaponWearApplied
        +bool AttackerWeaponRootSpentAfterWear
        +double DamageAfterArmour
        +IReadOnlyList~HitBodyPartSnapshot~ HitBodyParts
        +IReadOnlyList~OrganHitSnapshot~ OrgansHit
        +IReadOnlyList~ArmourBreakSnapshot~ ArmourBreakEntries
        +IReadOnlyList~InjuryEffectSnapshot~ InjuryEffectsTriggered
        +IReadOnlyList~DeathTimerSnapshot~ DeathTimersStarted
    }
    class PlayerMeleeAttackResult {
        +MeleeStrikeOutcomeKind Kind
        +CombatHitOutcome HitOutcome
        +bool AttackerWeaponDroppedAsScrap
        +IReadOnlyList~PlayerMeleeTargetOutcome~ TargetOutcomes
    }
    class MonsterMeleeAttackResult {
        +MeleeStrikeOutcomeKind Kind
        +CombatHitOutcome HitOutcome
        +float KnockbackDeltaX
        +float KnockbackDeltaY
    }

    %% Pipeline steps
    class HitLocationStep
    class ArmourResolutionStep
    class WoundStep
    class TissueDepthStep
    class WoundDepthStep
    class OrganDamageStep
    class InjuryEffectStep
    class CriticalInjuryStep
    class BleedStep

    %% Weapon impact and persistence
    class WeaponImpactPipeline {
        -IStructuralStressService _stress
        -IDurabilityService _durability
        -IInstabilityEngine _instability
        -IDetachCascadeService _cascade
        +Apply(request, defs, validationCtx)
    }
    class IDurabilityService {
        +ApplyWear(item, request, defs)
    }
    class DurabilityService {
        -IMaterialAggregationService _materials
        -CombatTuning _tuning
        +ApplyWear(item, request, defs)
    }
    class ItemStorageService
    class WorldDropService
    class SeveranceService
    class EquipService
    class CriticalInjuryService
    class DeathTimerService
    class CorpseDecayService
    class ScrapCleanupService

    DungeonMeleeCombatController --> AttackMotionRunner
    DungeonMeleeCombatController --> CreatureMeleeCombatService
    DungeonMeleeCombatController --> DungeonCombatPresentationController
    DungeonMeleeCombatController --> DungeonCombatPipeline

    DungeonCombatPipeline --> CombatService
    DungeonCombatPipeline --> CombatOutcomeProcessor
    DungeonCombatPipeline --> DeathTimerService
    DungeonCombatPipeline --> CorpseDecayService
    DungeonCombatPipeline --> ScrapCleanupService

    CreatureMeleeCombatService --> MonsterService
    CreatureMeleeCombatService --> CombatService
    CreatureMeleeCombatService --> PlayerMeleeAttackResult
    CreatureMeleeCombatService --> MonsterMeleeAttackResult
    CreatureMeleeCombatService ..> WeaponMeleeUsability

    MonsterService --> CombatAttackBuilder
    MonsterService --> ItemStorageService
    MonsterService --> WorldDropService
    MonsterService ..> WeaponMeleeUsability

    CombatAttackBuilder --> CombatContactPartSelector
    CombatAttackBuilder --> IDerivedStatsService

    CombatService --> DamagePipelineService
    CombatService --> CombatOutcomeProcessor
    CombatService --> WeaponImpactPipeline
    CombatService --> ItemStorageService
    CombatService --> CombatHitOutcome
    CombatService --> DungeonMeleeCombatController : CombatResolved event

    DamagePipelineService --> HitLocationStep
    DamagePipelineService --> ArmourResolutionStep
    DamagePipelineService --> WoundStep
    DamagePipelineService --> TissueDepthStep
    DamagePipelineService --> WoundDepthStep
    DamagePipelineService --> OrganDamageStep
    DamagePipelineService --> InjuryEffectStep
    DamagePipelineService --> CriticalInjuryStep
    DamagePipelineService --> BleedStep

    CombatOutcomeProcessor --> SeveranceService
    CombatOutcomeProcessor --> EquipService
    CombatOutcomeProcessor --> CriticalInjuryService
    CombatOutcomeProcessor --> ItemStorageService
    CombatOutcomeProcessor --> WorldDropService

    WeaponImpactPipeline --> IDurabilityService
    WeaponImpactPipeline --> ItemStorageService
    DurabilityService ..|> IDurabilityService

    PlayerMeleeAttackResult --> CombatHitOutcome
    MonsterMeleeAttackResult --> CombatHitOutcome
    DungeonCombatPresentationController --> CombatHitOutcome
```

## Notes

- `DamagePipelineService` is intentionally calculation only; all mutable side effects sit in `CombatOutcomeProcessor` and `WeaponImpactPipeline`.
- `WeaponMeleeUsability` is used in more than one layer as a defensive guard, which is why it appears as a shared utility rather than a single owner relationship.
