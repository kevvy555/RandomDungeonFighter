# Combat System Sequence Diagram

This sequence follows the live player melee flow and then highlights how monster
melee reuses the same core services.

```mermaid
sequenceDiagram
    autonumber

    actor Input as Player Input
    participant Interaction as DungeonInteractionController
    participant MeleeCtrl as DungeonMeleeCombatController
    participant Motion as AttackMotionRunner
    participant CoreMelee as CreatureMeleeCombatService
    participant MonsterSvc as MonsterService
    participant AttackBuilder as CombatAttackBuilder
    participant CombatSvc as CombatService
    participant DamagePipe as DamagePipelineService
    participant OutcomeProc as CombatOutcomeProcessor
    participant Impact as WeaponImpactPipeline
    participant Durability as DurabilityService
    participant Storage as ItemStorageService
    participant Drop as WorldDropService
    participant Present as DungeonCombatPresentationController
    participant Hud as DungeonHudController

    Input->>Interaction: combat click / hold attack
    Interaction->>MeleeCtrl: TryBeginPlayerCombatSwing()
    MeleeCtrl->>MeleeCtrl: CanBeginSwing()

    alt held weapon unusable
        MeleeCtrl->>Present: show "Weapon broken!" feedback
    else swing begins
        MeleeCtrl->>Motion: create runner and Tick(0f)

        loop each frame while swing is active
            MeleeCtrl->>Motion: Tick(dt)
            Motion-->>MeleeCtrl: AttackMotionTickResult

            alt current phase resolves hits
                MeleeCtrl->>CoreMelee: ResolvePlayerVsNearestMonster(request)
                CoreMelee->>MonsterSvc: GetEquippedWeapon()
                CoreMelee->>MonsterSvc: BuildCreatureAttackForContactPart(contactPartId)
                MonsterSvc->>AttackBuilder: BuildForContactPart(...)
                AttackBuilder-->>MonsterSvc: CombatAttackResult
                MonsterSvc-->>CoreMelee: CombatAttackResult

                CoreMelee->>CombatSvc: ResolveCombat(target, source, species, weaponId, contactPartId, attacker)
                CombatSvc->>DamagePipe: ResolveDamage()
                DamagePipe-->>CombatSvc: DamageReport

                CombatSvc->>OutcomeProc: ProcessOutcome()
                OutcomeProc->>Storage: apply armour durability / worn item changes
                OutcomeProc-->>CombatSvc: SeveranceReport?

                CombatSvc->>Impact: Apply()
                Impact->>Durability: ApplyWear()
                Durability-->>Impact: DurabilityWearResult
                Impact->>Storage: store updated weapon
                Impact-->>CombatSvc: WeaponImpactResult

                CombatSvc-->>MeleeCtrl: CombatResolved event
                MeleeCtrl->>Present: OnCombatResolved(outcome, target, source)
                Present->>Hud: update last player outcome when player is target

                CombatSvc-->>CoreMelee: CombatHitOutcome

                alt weapon root spent after wear
                    CoreMelee->>MonsterSvc: TryFinalizeHeldWeaponAsScrapDrop()
                    MonsterSvc->>Drop: DropItem(scrap weapon)
                end

                CoreMelee-->>MeleeCtrl: PlayerMeleeAttackResult
                MeleeCtrl->>Present: ApplyPlayerMeleeResolveFeedback(result)
            end
        end
    end

    opt monster melee path
        Note over MeleeCtrl,CombatSvc: Monster attacks enter through ResolveMonsterVsPlayer(request) but reuse the same CombatService, DamagePipelineService, CombatOutcomeProcessor, and WeaponImpactPipeline.
        MeleeCtrl->>CoreMelee: ResolveMonsterVsPlayer(request)
        CoreMelee->>CombatSvc: ResolveCombat(...)
        CombatSvc-->>MeleeCtrl: CombatResolved event
        MeleeCtrl->>Present: ApplyMonsterMeleeStrikeFeedback(result)
        Present->>Hud: update player combat outcome
    end
```

## Notes

- `CombatResolved` is raised inside `CombatService.ResolveCombat` before control fully returns to `CreatureMeleeCombatService`.
- The final broken-weapon to scrap transition is not handled inside `WeaponImpactPipeline`; it is finalized by `MonsterService.TryFinalizeHeldWeaponAsScrapDrop` after the hit result is known.
