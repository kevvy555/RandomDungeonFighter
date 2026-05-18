# Combat System Class Relationships

```mermaid
classDiagram
    class CreatureMeleeCombatService {
        -CombatService _combatService
        -MonsterService _monsterService
        -SpeciesDefinitionStore _speciesStore
        -Random _rng
        +ClearMeleeHitboxDebugSnapshot()
        +RefreshPlayerMeleeHitboxDebugPreview(request)
    }
    class CombatService
    class CombatLogger {
        -CombatService _combatService
        -List~CombatLogEntry~ _entries
        -Stopwatch _stopwatch
        +Start()
        +Stop()
        +EntryCount
        +ElapsedSeconds
    }
    class CombatLogEntry {
        +double TimestampSeconds
        +string AttackerId
        +string DefenderId
        +string HitBodyPartName
        +double DamageAfterArmour
        +List~CombatLogInjuryEffect~ InjuryEffects
        +bool IsLethal
        +List~CombatLogDeathTimer~ DeathTimersStarted
        +double BleedRateChange
    }
    class CombatLogInjuryEffect
    class CombatLogDeathTimer
    class CombatAttackBuilder {
        -CombatContactPartSelector _contactSelector
        -IDerivedStatsService _derivedStats
        +Build(weapon, attacker, defs, contactRoll)
        +BuildForContactPart(weapon, attacker, defs, contactPartId)
    }
    class CombatContactPartSelector
    class CombatHitOutcome {
        +bool StrikeLanded
        +double RawDamage
        +WeaponType WeaponType
        +List~HitBodyPartSnapshot~ HitParts
        +List~OrganHitSnapshot~ OrgansHit
        +List~ArmourBreakSnapshot~ ArmourBreaks
        +List~InjuryEffectSnapshot~ InjuryEffects
        +List~DeathTimerSnapshot~ DeathTimers
    }
    class HitBodyPartSnapshot
    class OrganHitSnapshot
    class ArmourBreakSnapshot
    class InjuryEffectSnapshot
    class DeathTimerSnapshot

    CreatureMeleeCombatService --> CombatService
    CombatLogger --> CombatService
    CombatLogger --> CombatLogEntry
    CombatLogEntry --> CombatLogInjuryEffect
    CombatLogEntry --> CombatLogDeathTimer
    CombatAttackBuilder --> CombatContactPartSelector
    CombatAttackBuilder --> IDerivedStatsService
    CombatHitOutcome --> HitBodyPartSnapshot
    CombatHitOutcome --> OrganHitSnapshot
    CombatHitOutcome --> ArmourBreakSnapshot
    CombatHitOutcome --> InjuryEffectSnapshot
    CombatHitOutcome --> DeathTimerSnapshot
```
