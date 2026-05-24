# Player Melee Combat Pipeline Trace

This document traces the full lifecycle of a player melee combat attack, from button press to visual and audio feedback. It covers every subsystem involved, with a diagram and per-step explanation.

---

## Mermaid Data Flow Diagram

```mermaid
flowchart TD
    INPUT([Mouse Input\nLeft click / hold]) --> DIC

    subgraph GraphicsEngine["GraphicsEngine Layer"]
        DIC["DungeonInteractionController\nDispatchMiningOrCombat /\nProcessFreeRoamMode"]
        DIC -->|attackWallTile, underground| TBPS

        TBPS["DungeonMeleeCombatController\nTryBeginPlayerCombatSwing"]
        TBPS --> TBCS

        subgraph SwingInit["Swing Initialisation (once per swing)"]
            TBCS["TryBeginCombatSwingCore"]
            TBCS --> G1{Combat\nswing kind?}
            G1 -->|No| SILENT1([Return false\nsilent])
            G1 -->|Yes| G2{Runner\nalready active?}
            G2 -->|Yes| SILENT2([Return false\nsilent])
            G2 -->|No| G3{Recovery\nremaining?}
            G3 -->|Yes| SILENT3([Return false\nsilent])
            G3 -->|No| G4{Character\nalive?}
            G4 -->|No| SILENT4([Return false\nsilent])
            G4 -->|Yes| G5{Weapon\nusable?}
            G5 -->|No| BROKEN["Spawn 'Weapon broken!'\nfloating text\nReturn false"]
            G5 -->|Yes| STAMINA

            STAMINA["ConsumeStaminaForPlayerMelee()"]
            STAMINA -->|StaminaZone.Spent| WEAK["Spawn 'Attacks weakened!'\nfloating text"]
            STAMINA --> CALC
            WEAK --> CALC

            CALC["Compute damage, clampedAtkSpd,\nswingDuration, attackId"]
            CALC --> RUNNER

            RUNNER["Create AttackMotionRunner\n+ seed Tick(0f)"]
            RUNNER --> ANIM

            ANIM["Activate SwingAnim\nPlaySwing on LimbRenderer\nPlay PlayerSwing sound"]
            ANIM --> INSTANT

            INSTANT["Immediate swing-start hits"]
            INSTANT -->|attackWallTile=true| WALL["AttackWallTile(damage)\nTryAttackAt / TryAttack\non hovered or facing tile"]
            INSTANT --> CORPSE["TryPlayerAttackCorpseCore\n(always, if corpse nearby)"]
            INSTANT -->|underground=true| DOOR["tryAttackHoveredDoor\n(door damage)"]
        end

        subgraph PerFrame["Per-Frame Tick (while runner active)"]
            PPAM["ProcessPlayerAttackMotion(dt)"]
            TICK["AttackMotionRunner.Tick(dt)\nAdvance time, lerp position/\nfacing/posture within script phase"]
            PPAM --> TICK
            TICK --> SHOULD{ShouldResolveHits?\nper HitPolicy}
            SHOULD -->|No| DONE{tick.Completed?}
            SHOULD -->|Yes| BUILD

            BUILD["BuildPlayerMeleeCombatRequest\nWeapon grip origin, motion sample,\nshape/posture/height aim,\nexclusion list"]
            BUILD --> RESOLVE

            TICK -->|Update| FACING["Update FacingAngle\n+ player world position"]
        end
    end

    subgraph Core["Core Layer"]
        subgraph HitRes["Hit Resolution — CreatureMeleeCombatService"]
            RESOLVE["ResolvePlayerVsNearestMonster\n(request)"]
            RESOLVE --> CANDS["CollectPlayerCandidates\nFilter by depth, dungeon,\nexclusion list"]
            CANDS --> GEOM

            subgraph GeomPipeline["Per-candidate geometry pipeline"]
                GEOM["Build weapon OBBs\nWeaponMeleeHitboxBuilder"]
                GEOM --> BODYOBB["Build body OBB\nTorsoCollisionBounds"]
                BODYOBB --> OBB{ObbCollision2D\nIntersects?}
                OBB -->|No| NEXTM([Next monster])
                OBB -->|Yes| VERT{Vertical\noverlap?}
                VERT -->|No| NEXTM
                VERT -->|Yes| LOS{LOS\nblocked?}
                LOS -->|Yes| NEXTM
                LOS -->|No| ROLL{Hit roll\nHitChanceCalculator}
                ROLL -->|Miss| PREMISS["MeleeStrikeOutcomeKind\n= PreRollMiss"]
                ROLL -->|Hit| DMGPIPE
            end

            subgraph DamagePipeline["Damage Pipeline — CombatService.ResolveCombat"]
                DMGPIPE["Select body part\n(weighted hit profile)"]
                DMGPIPE --> ARMOUR["Evaluate armour layers\n(penetration, partial coverage)"]
                ARMOUR --> WOUND["Compute WoundSeverity\n+ DamageAfterArmour"]
                WOUND --> ORGANS["Evaluate organ hits"]
                ORGANS --> INJFX["Apply InjuryEffects\n(stat penalties, bleed)"]
                INJFX --> WEAR["Apply weapon wear\n(DurabilityWearResult)"]
                WEAR --> SEV{Severance\nconditions met?}
                SEV -->|Yes| SEVREPORT["SeveranceReport\n(detach body part)"]
                SEV -->|No| DTIMER
                SEVREPORT --> DTIMER
                DTIMER["Start death timers\nif lethal"]
                DTIMER --> OUTCOME["CombatHitOutcome\n(immutable snapshot)"]
            end

            OUTCOME --> POST["ApplyPostPipelineEffects\n(knockback, bleed rate,\ninjury state)"]
            POST --> SCRAP{Weapon root\ndurability spent?}
            SCRAP -->|Yes| SCRAPDROP["TryFinalizeHeldWeaponAsScrapDrop\nRemove from hand, place scrap"]
            SCRAP -->|No| RESULT
            SCRAPDROP --> RESULT
            RESULT["PlayerMeleeAttackResult\nKind, TargetOutcomes,\nNewlyHitDefenderIds,\nSeveredParts, HitOutcome,\nAttackerWeaponDroppedAsScrap"]
        end
    end

    RESULT --> EXCL["Add NewlyHitDefenderIds\nto runner exclusion list"]
    EXCL --> FEEDBACK

    subgraph Presentation["Presentation — DungeonCombatPresentationController"]
        FEEDBACK["ApplyPlayerMeleeResolveFeedback\n(result, ctx)"]
        FEEDBACK -->|WeaponBroken| TXT1["'Weapon broken!' text"]
        FEEDBACK -->|DroppedAsScrap| TXT2["'Weapon shattered!' text\n+ InvalidateWeaponPresentation"]
        FEEDBACK -->|PreRollMiss| TXT3["WeaponMiss sound\n'Miss!' text"]
        FEEDBACK -->|LandedNoDamage| TXT4["WeaponHit sound\n'Blocked!' text"]
        FEEDBACK -->|Damaged| TXT5["WeaponHit + MonsterDamage sounds\n'Hit! -N' text"]
        FEEDBACK -->|Killed| TXT6["WeaponHit + MonsterDamage sounds\n'Killed!' text"]
        FEEDBACK -->|Severed| TXT7["WeaponHit + MonsterDamage sounds\n'X severed!' text\nSeveredLimbManager.Spawn()"]
    end

    DONE -->|Yes| COMPLETE["Snap to completion position\nAttackRunner = null\nRecovery countdown continues"]
    DONE -->|No| PPAM

    subgraph BackgroundTick["Per-Frame Background Services — TickCombatServices"]
        BG1["DeathTimerService.Tick\n(player + all monsters)"]
        BG2["CorpseDecayService.Update\n(remove old corpses)"]
        BG3["ScrapCleanupService.Cleanup\n(once per game day)"]
        BG1 -->|Timer expires| KILL["TryCommitDeath\n(creature transitions to dead)"]
    end
```

---

## Diagram

```
INPUT
  Mouse held (left button) / new left click
       |
       v
[DungeonInteractionController]
  DispatchMiningOrCombat() / ProcessFreeRoamMode()
       | IsCombatKind check + held-button guard
       v
[DungeonMeleeCombatController]
  TryBeginPlayerCombatSwing(attackWallTile, underground)
       |
       v
  TryBeginCombatSwingCore()
  ├── GATE: swing mode is combat kind?
  ├── GATE: no runner currently active?
  ├── GATE: recovery cooldown elapsed?
  ├── GATE: character alive and active?
  ├── GATE: held weapon usable? (WeaponMeleeUsability)
  |         └── NO -> Spawn "Weapon broken!" floating text, return false
  |
  ├── ConsumeStaminaForPlayerMelee()
  |         └── if StaminaZone.Spent -> Spawn "Attacks weakened!" floating text
  |
  ├── Compute: damage = BaseDamage * GetMeleeDamageMultiplier()  [double]
  ├── Compute: clampedAtkSpd = Max(GetPlayerInjuryAttackSpeedMultiplier(), 0.1)
  ├── Set: RecoveryRemaining = BaseRecovery / clampedAtkSpd
  |
  ├── Resolve: attackId <- PlayerSwingCatalog  (Forward / Side / Whirl)
  ├── Compute: swingDuration <- SwingMotionDuration.ComputeTotalSeconds / clampedAtkSpd
  |
  ├── Create: AttackMotionRunner(script, swingDuration, facing, absX, absY)
  ├── Tick(0f) -> seed MotionSample
  |
  ├── ANIMATION: SwingAnim.Activate(swingDuration, attackId)
  ├── ANIMATION: PlayerLimbRenderer.PlaySwing(attackId)
  ├── SOUND:     SoundService.Play(PlayerSwing)
  |
  ├── [if attackWallTile]
  |       AttackWallTile(damage)
  |         ├── TryAttackAt(hoverTile) if hovered
  |         └── TryAttack(facingTile) as fallback
  |
  ├── TryPlayerAttackCorpseCore(damage, ctx)   <- instant at swing start
  └── [if underground] _tryAttackHoveredDoor(damage)
       |
       | Runner is now live. Returns true.
       |
EVERY FRAME (while AttackRunner != null)
       |
       v
  ProcessPlayerAttackMotion(dt)
  ├── AttackMotionRunner.Tick(dt)
  |     ├── Advance elapsed time
  |     ├── Locate current phase in AttackMotionScript
  |     ├── Lerp motion offsets (forward/side, facing delta)
  |     ├── Lerp posture (height lift, height scale)
  |     ├── Compute world position (startX + rotated offsets)
  |     └── ShouldResolveHits? <- depends on HitPolicy of current phase
  |           ├── HitPolicy.None              -> false always
  |           ├── HitPolicy.ContinuousOncePerTarget -> true while in phase
  |           ├── HitPolicy.ContinuousMultiHit      -> true while in phase
  |           └── HitPolicy.SingleAtPhaseStart      -> true once at phase entry
  |
  ├── Update FacingAngle + player world position from tick result
  |
  ├── [if ShouldResolveHits]
  |       BuildPlayerMeleeCombatRequest(character, ctx)
  |         ├── TileRenderer.TryGetPlayerWeaponGripWorldTiles() -> weapon origin
  |         ├── Reads current MotionSample for phase/facing/position
  |         └── Fills: attacker, facing, absPos, depthLevel, geometry, doors,
  |                    weaponOrigin, reach, swingShape, shapeGeometry, heightAim,
  |                    posture, excludedDefenderIds
  |         |
  |         v
  |   CreatureMeleeCombatService.ResolvePlayerVsNearestMonster(request)
  |     |
  |     ├── CollectPlayerCandidates()
  |     |     Filters monsters by: depth level, dungeon index, exclusion list (already hit this swing)
  |     |
  |     ├── For each candidate monster:
  |     |     ├── WeaponMeleeUsability.IsWeaponUsableForMelee(weapon)  [guard]
  |     |     ├── BuildWeaponHitboxes()
  |     |     |     WeaponMeleeHitboxBuilder.BuildFromWeaponParts()
  |     |     |     -> OBB shapes per weapon part, oriented to swing facing
  |     |     |
  |     |     ├── BuildCreatureBodyHitbox()
  |     |     |     -> OBB from monster's TorsoCollisionBounds
  |     |     |
  |     |     ├── TrySelectContactedWeaponPart()
  |     |     |     ObbCollision2D.Intersects() -> is weapon OBB touching body OBB?
  |     |     |
  |     |     ├── VerticalContactPlayerAttack()
  |     |     |     CreatureHeightProfile.FromParts() + AttackVerticalRangeCalculator
  |     |     |     -> do player swing height and monster height overlap?
  |     |     |
  |     |     ├── IsMeleeLineOfSightBlocked()
  |     |     |     MonsterAI.IsLosBlocked(geometry, doors)
  |     |     |     -> is there a wall or closed door between attacker and target?
  |     |     |
  |     |     ├── RollMeleeHitSucceeded()
  |     |     |     HitChanceCalculator.Compute() -> accuracy roll (chance to hit)
  |     |     |
  |     |     ├── [HIT CONFIRMED]
  |     |     |     BuildAndScaleAttack()
  |     |     |       MonsterService.BuildCreatureAttackForContactPart()
  |     |     |       ScaleWeaponAttackForInjury() -> apply injury penalty to damage
  |     |     |
  |     |     |     ExecuteMeleeCombatPipeline()
  |     |     |       CombatService.ResolveCombat(attackPacket, defender)
  |     |     |         ├── Select hit body part (weighted random from profile)
  |     |     |         ├── Evaluate armour layers (penetration, partial coverage)
  |     |     |         ├── Compute DamageAfterArmour
  |     |     |         ├── Evaluate wound severity (WoundSeverity enum)
  |     |     |         ├── Evaluate organ hits (OrgansHit list)
  |     |     |         ├── Apply injury effects (InjuryEffectService)
  |     |     |         ├── Apply weapon wear (DurabilityWearResult)
  |     |     |         ├── Check severance (SeveranceReport)
  |     |     |         ├── Start death timers if lethal (DeathTimerService)
  |     |     |         └── Return CombatHitOutcome (immutable result snapshot)
  |     |     |
  |     |     └── ApplyPostPipelineEffects()
  |     |           ├── Knockback
  |     |           ├── Bleed rate change
  |     |           └── Injury state update on monster
  |     |
  |     ├── TryFinalizeHeldWeaponAsScrapDrop()
  |     |     -> if weapon root durability now 0, remove from hand, place scrap
  |     |
  |     └── Return PlayerMeleeAttackResult
  |           ├── Kind (Damaged / Killed / Severed / PreRollMiss / LandedNoDamage / ...)
  |           ├── TargetOutcomes (one per hit monster)
  |           ├── NewlyHitDefenderIds (added to runner exclusion list)
  |           ├── SeveredParts (limbs to spawn in world)
  |           ├── HitOutcome (full CombatHitOutcome)
  |           └── AttackerWeaponDroppedAsScrap
  |
  ├── Add NewlyHitDefenderIds to runner.AlreadyHitDefenderIds
  |
  ├── ApplyPlayerMeleeResolveFeedback(result, ctx)    [PRESENTATION]
  |     DungeonCombatPresentationController
  |       ├── WeaponBroken -> "Weapon broken!" text
  |       ├── WeaponDroppedAsScrap -> "Weapon shattered!" text
  |       ├── NoTargetInRange / LoSBlocked -> (silent, return)
  |       ├── Per target outcome:
  |       |     ├── Miss        -> SoundService.PlayAt(WeaponMiss)  + "Miss!" text
  |       |     ├── LandedNoDamage -> PlayAt(WeaponHit) + "Blocked!" text
  |       |     ├── Damaged     -> PlayAt(WeaponHit, MonsterDamage) + "Hit! -N" text
  |       |     ├── Killed      -> PlayAt(WeaponHit, MonsterDamage) + "Killed!" text
  |       |     └── Severed     -> PlayAt(WeaponHit, MonsterDamage) + "X severed!" text
  |       |           └── SeveredLimbManager.Spawn() -> flying limb in world
  |       └── OnCombatResolved(outcome, target, source)
  |
  └── [if AttackerWeaponDroppedAsScrap]
        InvalidatePlayerHeldWeaponPresentation()
          ├── TileRenderer.InvalidateWeaponCache()
          └── RecalculatePlayerGrip()
       |
       | Continue ticking runner each frame until Completed...
       |
  [if tick.Completed]
    GetCompletionFacingPosition() -> snap facing + position to end of script
    AttackRunner = null           -> swing is over, recovery countdown continues
```

---

## Subsystem Reference

### Input Layer — `DungeonInteractionController`

Receives raw mouse state each frame and routes to the correct action. Two entry points reach combat:

| Entry Point | Trigger | Parameters |
|---|---|---|
| `ProcessFreeRoamMode` | New left-click, no dungeon | `attackWallTile: true, underground: false` |
| `DispatchMiningOrCombat` | Left button held, dungeon/surface | `attackWallTile: false, underground: true/false` |

Both call `TryBeginPlayerCombatSwing` on `DungeonMeleeCombatController`.

---

### Gate Phase — `TryBeginCombatSwingCore`

Five guards prevent a swing from starting. If any fails, the method returns `false` immediately:

| Guard | Condition | Feedback |
|---|---|---|
| Swing kind | `IsCombatKind(selectedSwing)` must be true | Silent — mining mode takes over |
| Runner busy | `AttackRunner` must be `null` | Silent — previous swing still playing |
| Recovery | `RecoveryRemaining` must be `<= 0` | Silent — cooldown not expired |
| Character | Must be non-null and `IsActive` | Silent |
| Weapon | `WeaponMeleeUsability.IsWeaponUsableForMelee` | "Weapon broken!" floating text |

After gates pass, stamina is consumed unconditionally. If the result drops the player to `StaminaZone.Spent`, the "Attacks weakened!" notice is shown — the swing still fires.

---

### Motion System — `AttackMotionRunner` + `AttackMotionScript`

The runner is the heart of timing. It holds a script (a sequence of `AttackMotionPhase` entries) and advances through them over `swingDuration` seconds.

- **Script** (`AttackMotionScripts.Get(attackId)`) — defines the arc: forward offset, side offset, facing delta, posture lift/scale, swing shape (cone/point/sweep), height aim, and hit policy per phase.
- **`Tick(dt)`** — advances elapsed time, interpolates position/facing/posture within the current phase, evaluates `ShouldResolveHits` based on the phase's `HitPolicy`.

**Hit Policies:**

| Policy | When hits resolve |
|---|---|
| `None` | Never — windup/recovery phases |
| `SingleAtPhaseStart` | Exactly once when the phase begins |
| `ContinuousOncePerTarget` | Every frame of the phase, but each target can only be hit once (exclusion list) |
| `ContinuousMultiHit` | Every frame, same target can be hit repeatedly |

The exclusion list (`AlreadyHitDefenderIds` on the runner) ensures multi-phase or continuous swings do not double-count a target within a single attack window.

---

### Hit Resolution — `CreatureMeleeCombatService`

Runs when `ShouldResolveHits` is `true`. Processes all nearby monsters in one call per frame.

**Candidate filtering:** Monsters must match the player's current depth level and dungeon index, and must not appear in the exclusion list.

**Geometry pipeline per candidate:**

1. **Weapon OBBs** — each weapon part becomes an oriented bounding box rotated to match the current swing facing and offset.
2. **Body OBB** — the monster's torso collision bounds become an OBB at the monster's position.
3. **2D OBB intersection** — `ObbCollision2D.Intersects()` tests if any weapon part OBB overlaps the body OBB.
4. **Vertical overlap** — `AttackVerticalRangeCalculator` confirms the player's swing height (from `HeightAim` + posture) overlaps the monster's height profile.
5. **Line-of-sight** — `IsMeleeLineOfSightBlocked()` tests the geometry grid and door state between the two positions.
6. **Hit roll** — `HitChanceCalculator.Compute()` rolls a probability check. A failed roll produces `PreRollMiss`.

---

### Damage Pipeline — `CombatService.ResolveCombat`

Invoked per confirmed hit. Produces a `CombatHitOutcome`:

1. Select a target body part (weighted by the monster's hit profile).
2. Evaluate armour layers — determine penetration depth, partial coverage, and final `DamageAfterArmour`.
3. Compute `WoundSeverity` — scratch, light, significant, severe, lethal.
4. Evaluate organ damage based on the hit part and wound severity.
5. Apply injury effects via `InjuryEffectService` (stat penalties, bleed rate changes).
6. Apply weapon wear (`DurabilityWearResult`) — reduce weapon part durability.
7. Check severance (`SeveranceReport`) — if conditions are met, detach the body part.
8. Start death timers if the hit is lethal (`DeathTimerService`).

---

### Death Timer — `DeathTimerService`

Death is not always immediate. A lethal blow starts one or more countdown timers on the creature's `DeathState`. `TickCombatServices` advances these every frame (in game-time seconds, not wall-clock seconds). When the first timer expires, `TryCommitDeath` is called and the creature transitions to a dead state.

---

### Presentation Layer — `DungeonCombatPresentationController`

Translates the `PlayerMeleeAttackResult` into screen feedback, run immediately after hit resolution each frame:

| Outcome kind | Audio | Floating text | Other |
|---|---|---|---|
| `WeaponBroken` | — | "Weapon broken!" | — |
| `AttackerWeaponDroppedAsScrap` | — | "Weapon shattered!" | Grip/cache invalidated |
| `PreRollMiss` | `WeaponMiss` | "Miss!" | — |
| `LandedNoDamage` | `WeaponHit` | "Blocked!" | — |
| `Damaged` | `WeaponHit`, `MonsterDamage` | "Hit! -N" | — |
| `Killed` | `WeaponHit`, `MonsterDamage` | "Killed!" | — |
| `Severed` | `WeaponHit`, `MonsterDamage` | "X severed!" | Spawn flying limb |

---

### Immediate Hits at Swing Start

Three targets are resolved at the moment `TryBeginCombatSwingCore` fires, before the runner begins ticking:

| Target | Method | Notes |
|---|---|---|
| Wall tile | `AttackWallTile(damage)` | Free-roam only (`attackWallTile: true`) |
| Corpse | `TryPlayerAttackCorpseCore(damage, ctx)` | Always, if corpse is nearby |
| Door | `_tryAttackHoveredDoor(damage)` | Underground only (`strikeHoveredDoorUnderground: true`) |

These use the scalar `float` damage value computed at swing start, not the motion-phase-resolved damage used for live monsters.

---

### Per-Frame Services — `TickCombatServices`

Runs every frame independently of whether the player is attacking:

| Service | What it does |
|---|---|
| `DeathTimerService.Tick(player)` | Counts down player death timers |
| `DeathTimerService.Tick(monster)` | Counts down each living monster's death timers |
| `CorpseDecayService.Update(deadMonsters)` | Removes old corpses from the world |
| `ScrapCleanupService.Cleanup(placedObjects)` | Once per game day: removes abandoned scrap items |
