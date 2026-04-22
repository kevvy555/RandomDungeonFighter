# Service Integration Map

Generated from codebase audit after Phase A/B/C/D/E integration work + dungeon scenario / boss / key / blood-splatter sprint.
Shows how all services relate to each other, who owns them, and how data flows at runtime.

## Legend
- **GREEN** = Fully wired and ticked at runtime
- **BLUE** = Instantiated but not all consumers connected yet
- **WHITE** = Existing services active before this sprint
- Solid arrow `-->` = direct dependency (constructor injection or method call)
- Dashed arrow `-.->` = event / callback / indirect coupling
- `[DGS]` = owned/called by DungeonGameScene (GraphicsEngine)
- `[MS]` = owned/called by MonsterService (Core)

---

## Diagram 1: Combat Pipeline (who calls whom)

```mermaid
flowchart LR
    subgraph DGS ["DungeonGameScene (GraphicsEngine)"]
        direction TB
        CS["CombatService\n[_combatService]"]:::integrated
        DPS["DamagePipelineService\n[local, injected into CS]"]:::integrated
        COP["CombatOutcomeProcessor\n[local, injected into CS]"]:::integrated
    end

    subgraph Pipeline ["9-Step Pipeline (inside DamagePipelineService)"]
        direction LR
        S1["HitLocationStep\n(HitLocationService)"]:::integrated
        S2["ArmourResolutionStep\n(ArmourResolutionService)"]:::integrated
        S3["WoundStep\n(WoundService)"]:::integrated
        S4["TissueDepthStep"]:::integrated
        S5["WoundDepthStep"]:::integrated
        S6["OrganDamageStep"]:::integrated
        S7["InjuryEffectStep\n(InjuryEffectService +\nNullInjuryEffectDefinitionService)"]:::integrated
        S8["CriticalInjuryStep\n(CriticalInjuryService)"]:::integrated
        S9["BleedStep"]:::integrated
        S1-->S2-->S3-->S4-->S5-->S6-->S7-->S8-->S9
    end

    subgraph SideEffects ["Outcome Side Effects (CombatOutcomeProcessor)"]
        SEV["SeveranceService"]:::integrated
        EQP["EquipService"]:::integrated
        SEV-->EQP
    end

    DPS-->Pipeline
    CS-->DPS
    CS-->COP
    COP-->SideEffects

    subgraph Callers ["Who calls CombatService.ResolveCombat"]
        MS_call["MonsterService.TryAttackNearest\n(player attacks monster)"]:::integrated
        DGS_call["DungeonGameScene\n(monster attacks player)"]:::integrated
    end

    Callers-->CS

    subgraph Targets ["Targets (CreatureEntity)"]
        CE["CreatureEntity\n(static pipeline injection\nvia SetPipelineService)"]:::integrated
    end

    DPS-.->|"ResolveDamage(target)"| CE

    classDef integrated fill:#d4edda,stroke:#28a745,stroke-width:2px,color:#155724
    classDef partial fill:#cce5ff,stroke:#004085,stroke-width:2px,color:#004085
    classDef existing fill:#fff,stroke:#333,stroke-width:1px,color:#333
```

---

## Diagram 2: Monster Lifecycle (birth → alive → dead → destroyed)

```mermaid
flowchart TD
    subgraph Spawn
        MS_spawn["MonsterService.SpawnForLevel\nMonsterService.SpawnBossForScenario"]:::integrated
        SPWN["MonsterSpawner\n(seeds body parts, equips armour)"]:::integrated
        MAG["MonsterArmourGenerator"]:::existing
        MS_spawn-->SPWN-->MAG
    end

    subgraph AliveList ["_monsters  (alive)"]
        direction LR
        M["MonsterInstance\nState=Alive"]:::integrated
    end

    subgraph AI ["Per-frame AI (MonsterService.Update)"]
        direction LR
        P1["Phase 1: SimTier assignment"]:::integrated
        P2["Phase 2: Movement + attack"]:::integrated
        P3["Phase 3 throttled: Decisions + Pathfinding\n(10 Hz via MonsterAI)"]:::integrated
        P3b["Phase 3b: BleedService tick\n(wounds drain blood)"]:::integrated
        P3c["Phase 3c: Bleed trail\n(blood splatters from wounded movers)"]:::integrated
        P1-->P2-->P3-->P3b-->P3c
    end

    subgraph CollisionFrame ["Collision resolution (per-frame)"]
        COL1["CollisionService.ResolveMonsterPlayerOverlap"]:::integrated
        COL2["CollisionService.ResolveMonsterDoorPanelCollisions"]:::integrated
        COL3["CollisionService.ResolveMonsterMonsterCollisions\n(10 Hz)"]:::integrated
        COL4["CollisionService.ResolveMonsterCorpseCollisions\n(10 Hz, vs _deadMonsters)"]:::integrated
    end

    subgraph Death ["Phase 4: Death transition"]
        P4["State==Dead detected\nFindCorpsePlacement (stack grid)\nSet DeathState (IsDead, FacingAngle,\nBloodColorPacked, StackHeight)\nDrop weapon as DroppedItemEntity\nBoss rewards -> ResourceChunks\nMove to _deadMonsters"]:::integrated
    end

    subgraph DeadList ["_deadMonsters  (corpses)"]
        direction LR
        DM["MonsterInstance\nDeathState.IsDead=true\nIsCorpseAttackable=true"]:::integrated
    end

    subgraph Decay ["Per-frame decay (DungeonGameScene.Update)"]
        DTK["DeathTimerService.Tick\n(vital organ countdown — alive only)"]:::integrated
        CDK["CorpseDecayService.Update\n(Fresh->Rotten->Skeleton via GameTimeService)"]:::integrated
    end

    subgraph Destroyed ["Phase 5: Corpse destroyed by player"]
        P5["IsActive=false detected\nDrop CarriedKeyId as DroppedItemEntity\nSpill ResourceChunks to digState\nDecrement _corpseStackGrid\nRemove from _deadMonsters"]:::integrated
    end

    subgraph BloodSys ["Phase 6: Blood splatters (per-frame, in MonsterService.Update)"]
        BS_add["AddBloodSplatter(x,y,depth,dungeonIndex,intensity,color)\n— called on any combat hit (monster hit, player hit, bleed trail)"]:::integrated
        BS_update["UpdateBloodSplatters(deltaTime)\n— splatters are PERMANENT while in dungeon (no-op)"]:::integrated
        BS_list["MonsterService.BloodSplatters: IReadOnlyList&lt;BloodSplatter&gt;\n— rendered by DungeonTileRenderer each frame"]:::integrated
        BS_add-->BS_list
        BS_update-->BS_list
    end

    Spawn-->AliveList
    AliveList-->AI
    AI-->CollisionFrame
    AI-->Death
    AI-->BloodSys
    Death-->DeadList
    DeadList-->Decay
    DeadList-->Destroyed
    DeadList-->BloodSys

    classDef integrated fill:#d4edda,stroke:#28a745,stroke-width:2px,color:#155724
    classDef existing fill:#fff,stroke:#333,stroke-width:1px,color:#333
```

---

## Diagram 3: Time Services

```mermaid
flowchart LR
    subgraph DGS ["DungeonGameScene.Update()"]
        GTS["GameTimeService\n[_gameTimeService]\n.Update(Time.DeltaTime)\nProduces: TotalGameSeconds,\nDeltaGameTime"]:::integrated

        DTK["DeathTimerService\n[_deathTimerService]\n.Tick(creature, DeltaGameTime)\nper alive monster with ActiveTimers"]:::integrated

        CDK["CorpseDecayService\n[_corpseDec]\n.Update(_monsterService.DeadMonsters)\nadvances Fresh->Rotten->Skeleton"]:::integrated

        GTS-->|DeltaGameTime|DTK
        GTS-->|TotalGameSeconds|CDK
    end

    subgraph CelestialBodyState
        DS["DeathState\n.Stage (DecayStage)\n.ActiveTimers (List&lt;DeathTimer&gt;)\n.DeathGameTime"]:::integrated
    end

    DTK-->|"kills creature\n(IsDead=true)"| DS
    CDK-->|"advances Stage"| DS

    classDef integrated fill:#d4edda,stroke:#28a745,stroke-width:2px,color:#155724
    classDef partial fill:#cce5ff,stroke:#004085,stroke-width:2px,color:#004085
```

---

## Diagram 4: Collision Resolution (full map)

```mermaid
flowchart TD
    subgraph MonsterService ["MonsterService (per-frame + 10Hz)"]
        direction LR
        CPR["CreatePlayerCollisionResolver\n(callback wired to SegmentWorld)"]:::integrated
    end

    subgraph CollisionService ["CollisionService (static)"]
        direction TB
        PMC["ResolvePlayerMonsterCollisions\n(strength-based push, per-frame)"]:::integrated
        MMC["ResolveMonsterMonsterCollisions\n(equal push, 10Hz)"]:::integrated
        MCC["ResolveMonsterCorpseCollisions\n(block if stack>=2, 10Hz)"]:::integrated
        PCC["ResolvePlayerCorpseCollisions\n(speed bump / block by stack)"]:::integrated
        PDC["ResolvePlayerDoorPanelCollisions\n(circle vs line-segment)"]:::integrated
        MDC["ResolveMonsterDoorPanelCollisions\n(circle vs line-segment)"]:::integrated
        MPO["ResolveMonsterPlayerOverlap\n(monster-side push, per-frame)"]:::integrated
    end

    subgraph Inputs
        ALIVE["_monsters\n(alive MonsterInstances)"]:::integrated
        DEAD["_deadMonsters\n(dead MonsterInstances\nCorpseCollisionRadius=0.35f)"]:::integrated
        DOORS["DoorInstance list\n(line-segment geometry)"]:::existing
        PLAYER["Player position\n(absolute tile coords)"]:::existing
        STACK["_corpseStackGrid\n(tile->stack height)"]:::integrated
    end

    CPR-->PMC
    CPR-->PCC
    CPR-->PDC

    ALIVE-->PMC
    ALIVE-->MMC
    ALIVE-->MCC
    ALIVE-->MPO
    ALIVE-->MDC
    DEAD-->PCC
    DEAD-->MCC
    DOORS-->PDC
    DOORS-->MDC
    PLAYER-->PMC
    PLAYER-->MPO
    STACK-->PCC
    STACK-->MCC

    classDef integrated fill:#d4edda,stroke:#28a745,stroke-width:2px,color:#155724
    classDef existing fill:#fff,stroke:#333,stroke-width:1px,color:#333
```

---

## Diagram 5: Save / Load Flow

```mermaid
flowchart LR
    subgraph Runtime ["Runtime (MonsterService)"]
        ALIVE_RT["_monsters\n(alive MonsterInstances)"]:::integrated
        DEAD_RT["_deadMonsters\n(dead MonsterInstances\nwith DeathState)"]:::integrated
        ITEMS_RT["_droppedItems\n(DroppedItemEntity list)"]:::integrated
    end

    subgraph Bridge ["CelestialBodyState (transient bridge)"]
        CBS_M["Monsters: List&lt;MonsterInstance&gt;"]:::integrated
        CBS_D["DeadMonsters: List&lt;MonsterInstance&gt;"]:::integrated
        CBS_I["DroppedItems: List&lt;DroppedItemEntity&gt;"]:::integrated
    end

    subgraph DTOs ["SaveGameDocument DTOs"]
        CBO["CelestialBodyStateDto\n.Monsters: List&lt;MonsterInstanceDto&gt;\n.DeadMonsters: List&lt;MonsterInstanceDto&gt;\n.DroppedItems, .Doors, .ResourceChunks"]:::integrated
        MDTO["MonsterInstanceDto\n(alive or dead)\nisDead, DeathGameTime,\nFacingAngleAtDeath, BloodColorPacked,\nStackHeight, HitCount, Stage"]:::integrated
    end

    subgraph Serializer ["SaveGameSerializer"]
        SER["SerializeMonster()\nSerializeCelestialBodyState()"]:::integrated
        DES["DeserializeMonster()\nDeserializeCelestialBodyState()"]:::integrated
    end

    subgraph File ["JSON Save File"]
        JSON["save.json"]:::existing
    end

    ALIVE_RT-->|PersistToDigState|CBS_M
    DEAD_RT-->|PersistToDigState|CBS_D
    ITEMS_RT-->|PersistToDigState|CBS_I

    CBS_M-->|SerializeMonster|MDTO
    CBS_D-->|SerializeMonster\nisDead=true|MDTO
    CBS_I-->|SerializeDroppedItem|CBO
    MDTO-->CBO
    CBO-->SER-->JSON

    JSON-->DES-->CBO
    CBO-->|DeserializeMonster\n(if isDead=true,\nrestores DeathState)|CBS_D
    CBO-->|DeserializeMonster\n(if !isDead)|CBS_M
    CBS_M-->|RestoreFromDigState\nLoadMonsters|ALIVE_RT
    CBS_D-->|RestoreFromDigState\nLoadDeadMonsters|DEAD_RT

    classDef integrated fill:#d4edda,stroke:#28a745,stroke-width:2px,color:#155724
    classDef existing fill:#fff,stroke:#333,stroke-width:1px,color:#333
```

---

## Diagram 6: DungeonGameScene — Full Service Ownership

```mermaid
flowchart TD
    subgraph DGS ["DungeonGameScene fields"]
        direction TB
        subgraph CombatChain ["Combat Pipeline Chain"]
            CS2["_combatService\n(CombatService)"]:::integrated
            DPS2["DamagePipelineService\n(local — injected into CS)"]:::integrated
            COP2["CombatOutcomeProcessor\n(local — injected into CS)"]:::integrated
            SEV2["SeveranceService\n(local — injected into COP)"]:::integrated
            EQP2["EquipService\n(local, shared with COP + spawner)"]:::integrated
            DPS2-->CS2
            COP2-->CS2
            SEV2-->COP2
            EQP2-->COP2
        end

        subgraph TimeChain ["Time + Decay Chain"]
            GTS2["_gameTimeService\n(GameTimeService)"]:::integrated
            DTK2["_deathTimerService\n(DeathTimerService)"]:::integrated
            CDK2["_corpseDec\n(CorpseDecayService)"]:::integrated
            GTS2-->DTK2
            GTS2-->CDK2
        end

        subgraph MonsterChain ["Monster System"]
            MS2["_monsterService\n(MonsterService)\nreceives _combatService"]:::integrated
        end

        subgraph Rendering ["Rendering"]
            MR["_monsterRenderer\n(MonsterRenderer)\nDrawCorpse uses DeathState"]:::integrated
            DTR["DungeonTileRenderer\niterates DeadMonsters"]:::integrated
            DOR["DebugOverlayRenderer\niterates DeadMonsters"]:::integrated
        end

        subgraph Interaction ["Interaction Handlers"]
            PIK["_pickupHandler\n(ItemPickupHandler)\niterates DeadMonsters\nuses CarriedKeyId, ResourceChunks"]:::integrated
        end

        subgraph PlayerCombat ["Player-Side Combat"]
            TPA["TryPlayerAttackMonster()\n\u2014 routes damage through MonsterService\n+ spawns severed limb projectiles"]:::integrated
            TPC["TryPlayerAttackCorpse()\n\u2014 routes damage + scatter ResourceChunks"]:::integrated
            PBS["_playerBleedService (BleedService)\n\u2014 drains player blood, triggers GameOver"]:::integrated
            SLM["_severedLimbMgr (SeveredLimbManager)\n\u2014 projectile limbs + _droppedLimbs list"]:::integrated
        end

        subgraph DungeonObjectives ["Dungeon Scenario System"]
            DSC["DungeonScenarios (registered in MonsterService)\nMonsterService.DungeonObjectiveCompleted event"]:::integrated
            KEY["MonsterService.SpawnKeysForLevel()\n\u2014 creates key items, assigns to monsters or floor"]:::integrated
            OBJ["DungeonObjectiveCompleted -> OnDungeonObjectiveCompleted()\n\u2014 completion overlay + character record"]:::integrated
        end

        subgraph PipelineWire ["Static wire"]
            CW["CreatureEntity.SetPipelineService\n(called once at startup)"]:::integrated
        end
    end

    DPS2-->CW
    CS2-->MS2
    GTS2-->CDK2
    MS2-->MR
    MS2-->DTR
    MS2-->DOR
    MS2-->PIK
    MS2-->TPA
    MS2-->TPC
    MS2-->KEY
    CS2-->TPA
    CS2-->TPC
    MS2-->DSC
    DSC-->OBJ

    classDef integrated fill:#d4edda,stroke:#28a745,stroke-width:2px,color:#155724
    classDef partial fill:#cce5ff,stroke:#004085,stroke-width:2px,color:#004085
    classDef existing fill:#fff,stroke:#333,stroke-width:1px,color:#333
```

---

## What Is Not Yet Wired

| Service | Status | Gap |
|---|---|---|
| `ScrapCleanupService` | Code exists, not instantiated in DGS | No `List<PlacedObject>` in `CelestialBodyState` to operate on |
| `PlacedPickupService` | Code exists, not integrated | Player interaction handler not wired |
| `PlacedExamineService` | Code exists, not integrated | UI/examine flow not wired |
| `PlacedObject` (runtime) | Created by `SeveranceService` | Not stored/rendered — no collection in session state |
| `InjuryEffectDefinitionService` (real) | `NullInjuryEffectDefinitionService` used | Data definitions not loaded from store yet |

### Now Wired (previously gaps)

| Service | Wired in sprint |
|---|---|
| `MonsterService.SpawnKeysForLevel` | Creates key items for locked doors; distributes to monsters or floor drops |
| `MonsterService.BloodSplatters` | Fully rendered by `DungeonTileRenderer`; permanent per-dungeon-session |
| `MonsterService.TryPlayerAttackMonster` | Full combat pipeline + severed limb projectiles via `SeveredLimbManager` |
| `MonsterService.TryPlayerAttackCorpse` | Full corpse damage + ResourceChunk scatter on destroy |
| `DungeonScenario` system | Boss spawning, objective tracking, completion overlay, character record |
| `_playerBleedService` | Player wound bleed drain; triggers `GameOverScene` on fatal bleed |
