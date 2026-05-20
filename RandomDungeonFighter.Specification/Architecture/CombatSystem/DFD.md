# Combat System Data Flow Diagram

This diagram reflects the implemented melee combat system end to end. It includes
graphics-side swing orchestration, the pure 9-step damage pipeline, mutable combat
side effects, weapon wear and scrap handling, event publication, and presentation.

```mermaid
flowchart TD
    subgraph InputAndScene["Input And Scene Orchestration"]
        DInput["DungeonInputController"]
        DInteract["DungeonInteractionController\nroute combat vs mining"]
        DMelee["DungeonMeleeCombatController\nswing gating, motion ticks,\nhit dispatch, background combat ticks"]
        DMon["DungeonMonsterController\nmonster attack timing"]
        Motion["AttackMotionRunner\nphase timing and hit windows"]
        PipelineBundle["DungeonCombatPipeline\nassembled runtime services"]

        DInput --> DInteract
        DInteract -->|combat intent| DMelee
        DMelee -->|start swing| Motion
        Motion -->|hit window tick| DMelee
        DMon -->|monster strike request| DMelee
        PipelineBundle --> DMelee
    end

    subgraph RequestBuild["Combat Request Construction"]
        PlayerReq["PlayerMeleeCombatRequest"]
        MonsterReq["MonsterMeleeAttackRequest"]

        DMelee -->|build from motion sample| PlayerReq
        DMelee -->|build from monster attack timing| MonsterReq
    end

    subgraph CoreMelee["Core Melee Orchestration"]
        CoreMeleeSvc["CreatureMeleeCombatService\ncandidate filtering,\ngeometry overlap, LOS, hit roll"]
        MonsterSvc["MonsterService\nweapon lookup, attack build,\nscrap finalization"]
        AttackBuilder["CombatAttackBuilder"]
        ContactSelector["CombatContactPartSelector"]
        DerivedStats["IDerivedStatsService"]
        CombatSvc["CombatService\npipeline + outcome + weapon impact"]
        HitOutcome["CombatHitOutcome"]
        StrikeResult["PlayerMeleeAttackResult\nMonsterMeleeAttackResult"]

        PlayerReq --> CoreMeleeSvc
        MonsterReq --> CoreMeleeSvc
        CoreMeleeSvc --> MonsterSvc
        MonsterSvc --> AttackBuilder
        AttackBuilder --> ContactSelector
        AttackBuilder --> DerivedStats
        CoreMeleeSvc -->|ResolveCombat| CombatSvc
        CombatSvc --> HitOutcome
        HitOutcome --> StrikeResult
        StrikeResult --> CoreMeleeSvc
    end

    subgraph DamagePipeline["Pure Damage Pipeline"]
        DPS["DamagePipelineService"]
        HitLoc["HitLocationStep"]
        Armour["ArmourResolutionStep"]
        Wound["WoundStep"]
        Tissue["TissueDepthStep"]
        WoundDepth["WoundDepthStep"]
        Organ["OrganDamageStep"]
        Injury["InjuryEffectStep"]
        Critical["CriticalInjuryStep"]
        Bleed["BleedStep"]
        Report["DamageReport"]

        CombatSvc -->|ResolveDamage| DPS
        DPS --> HitLoc --> Armour --> Wound --> Tissue --> WoundDepth --> Organ --> Injury --> Critical --> Bleed --> Report
        Report --> CombatSvc
    end

    subgraph MutableEffects["Mutable Combat Side Effects"]
        OutcomeProc["CombatOutcomeProcessor\narmour durability, severance,\ndeath side effects"]
        Equip["EquipService"]
        Severance["SeveranceService"]
        DeathTimers["DeathTimerService"]
        ItemStore["ItemStorageService"]
        DropSvc["WorldDropService"]

        CombatSvc -->|ProcessOutcome| OutcomeProc
        OutcomeProc -->|armour durability updates| ItemStore
        OutcomeProc --> Equip
        OutcomeProc --> Severance
        OutcomeProc --> DeathTimers
        MonsterSvc -->|drop broken weapon as scrap| DropSvc
    end

    subgraph WeaponImpact["Weapon Impact And Wear"]
        Impact["WeaponImpactPipeline\nstress, wear, instability, cascade"]
        Stress["IStructuralStressService"]
        Durability["DurabilityService"]
        Instability["IInstabilityEngine"]
        Cascade["IDetachCascadeService"]

        CombatSvc -->|ApplyWeaponImpact| Impact
        Impact --> Stress
        Impact --> Durability
        Impact --> Instability
        Impact --> Cascade
        Impact -->|store updated weapon| ItemStore
        CoreMeleeSvc -->|root spent after wear| MonsterSvc
    end

    subgraph PresentationAndCleanup["Presentation, HUD, And Cleanup"]
        CombatEvent["CombatResolved event"]
        Present["DungeonCombatPresentationController\nfloating text, sounds, limbs, HUD"]
        FloatText["FloatingTextManager"]
        Sound["SoundService"]
        LimbFx["SeveredLimbManager"]
        Hud["DungeonHudController"]
        CorpseDecay["CorpseDecayService"]
        ScrapCleanup["ScrapCleanupService"]

        CombatSvc --> CombatEvent
        CombatEvent --> DMelee
        DMelee --> Present
        StrikeResult --> Present
        Present --> FloatText
        Present --> Sound
        Present --> LimbFx
        Present --> Hud
        DMelee -->|background combat tick| DeathTimers
        DMelee -->|background combat tick| CorpseDecay
        DMelee -->|daily cleanup| ScrapCleanup
    end
```

## Notes

- `DamagePipelineService` is calculation only. It does not mutate creatures, items, or UI state.
- `CombatOutcomeProcessor` owns target-side mutations. `WeaponImpactPipeline` owns attacker-weapon mutations.
- The live melee flow uses `ResolveCombat`, not `ResolveCombatBatch`. The batch path is currently unused.
