I reviewed the combat code statically across the main combat, body, armour, monster, and scene integration paths.

Overall verdict: **the architecture is good, but I would not trust it for balance tuning yet**. You have a solid foundation for a serious combat model, but there are a few integration bugs and inconsistencies that will make fights feel wrong even if the formulas themselves are decent.

The good news first: the core shape is strong. You already have:
- a proper combat pipeline
- body-part targeting
- armour coverage and durability
- wound severity
- organ damage
- blood-loss based health
- species data hooks
- player/monster weapon attack building

So this is not a rewrite situation. It is more a case of **fixing a handful of key wiring issues, then tuning**.

One important note: I could only do a **static code review** here. I could not build/run the project in this environment.

## Biggest issues I found

### 1. Severance looks broken in the main flow
This is the biggest logic bug I found.

In `WoundService.ApplyWound(...)`, a severing hit immediately does:

- `part.IsSevered = true`

But then `CombatOutcomeProcessor.ProcessOutcome(...)` only calls the severance cascade if:

- `report.WoundSeverityResult == WoundSeverity.Severed`
- and `!report.HitBodyPart.IsSevered`

That second condition is already false, because the wound step has already set it.

So the intended severance pipeline appears to short-circuit itself. That means things like:
- severed limb object creation
- forced unequip on the severed part
- organ destruction cascade
- severance bleed spike
- severed limb VFX bridge

are likely skipped or unreliable.

That same pattern also appears in `CreatureEntity.ApplyDamage(...)`, where it tries to detect “newly severed” parts only if the part is not already severed.

**Impact:** limb loss will be inconsistent, and this will absolutely cause weird combat behaviour and incorrect wound outcomes.

---

### 2. Actual combat damage is not being surfaced back to gameplay/UI properly
Your pipeline calculates proper results in `DamageReport`, including:
- `DamageAfterArmour`
- wound severity
- bleed delta
- organ hits
- lethality

But `CombatService.ResolveCombat(...)` only returns a `SeveranceReport?`, then immediately returns the pooled `DamageReport`.

Because of that, the gameplay/UI layers often fall back to fake or approximate damage numbers.

Examples:
- Player hitting monster: `MonsterService.TryAttackNearest(...)` returns  
  `attack.RawDamage / (1.0 + best.SurfaceHardness)`  
  instead of the actual pipeline result.
- Monster hitting player: `DungeonGameScene.ApplyMonsterAttacksToPlayer(...)` uses raw attack damage for floating text and splatter intensity, not actual post-armour damage.

So even if combat is internally doing something sensible, the numbers the game uses for feedback and tuning are not the real ones.

**Impact:** you cannot tune combat reliably while the displayed/returned damage is not the true resolved damage.

---

### 3. Monster attack cooldown is not properly enforced
`MonsterAI.UpdateMovement(...)` decrements `AttackCooldownRemaining`, but when monsters decide whether to attack the player, the gate is:

- in range
- `SwingTimer <= 0`
- enough stamina

It does **not** also require `AttackCooldownRemaining <= 0`.

That means monsters can effectively attack on swing cadence instead of their configured attack cooldown.

By contrast, that cooldown **is** used for door attacks.

**Impact:** monsters may attack far more often than intended, which will make combat feel unfair, too lethal, and impossible to tune.

---

### 4. Player melee cadence and stamina are not wired like monster melee
The left-click combat path in `DungeonGameScene` appears to:
- compute damage
- attempt attacks
- play swing animation

But I did not find a real player melee cooldown gate in that path, and I did not find player attack stamina drain there either.

Also, this line is a design bug:

- player damage is multiplied by `GetPlayerInjuryAttackSpeedMultiplier()`

That is an **attack speed** multiplier being used as a **damage** multiplier.

So if the player has an arm/hand injury, the current code seems to reduce damage, not swing rate.

**Impact:** player attack spam can be possible, stamina cost is asymmetric, and injury effects distort the wrong variable.

---

### 5. Species severance bleed data is not actually applied
`SeveranceService.ApplyBleedSpike(...)` reads species-specific severance bleed values, but it only returns the number into `SeveranceReport.BleedRateApplied`.

It does not actually write that bleed rate into the creature/body part state.

Actual runtime bleed is still coming from `BodyPartComponent.ActiveBleedRate`, which uses hardcoded values.

So your species severance bleed config currently looks like dead data.

**Impact:** species tuning for limb loss blood loss is not really working, even though the config suggests it is.

---

### 6. Injury effects are only half-wired
The injury-effect framework is there and looks useful, but it is not fully connected to gameplay.

`InjuryEffectService` can compute:
- speed penalties
- strength penalties
- accuracy penalties
- attack-speed penalties
- special effects like `DropHeldItem` / `CannotWalk`

But in the actual game flow, I only found clear use of:
- player movement speed multiplier
- the misused player “attack speed” multiplier being applied to damage

I did **not** find solid wiring for:
- accuracy penalties into hit chance
- strength penalties into attack damage
- attack-speed penalties into cooldown/swing cadence
- special effect execution like dropping held items or preventing walking
- equivalent wound-effect behaviour for monster combat handling

**Impact:** the wound system exists, but many of the gameplay consequences are not happening yet.

---

### 7. Critical injury logic is inconsistent across systems
You currently have two competing sources of truth.

Your injury JSON suggests things like:
- heart deep wound -> long death timer
- lung deep wound -> even longer death timer
- brain deep wound -> instant death

But runtime `CriticalInjuryService` is using species organ definitions, where I found much shorter timers like:
- heart: 5 seconds
- lungs: 30 seconds

Also, organ damage is currently very coarse:
- scratch = 0.1 organ damage
- cut = 0.3
- deep wound = 0.7
- severed = 1.0

That means two very different deep-wound hits do the same organ damage once they cross the same severity bucket.

**Impact:** the “realistic sustained fight” goal is undermined because vital organ outcomes may be too binary and inconsistent with your data files.

---

### 8. Armour system is present, but ownership and data are inconsistent
The armour layer is promising, but not clean yet.

Issues I found:
- `ArmourResolutionService` says it is pure / no side effects, but it directly mutates `coverage.Durability`
- `CombatOutcomeProcessor.ApplyArmourDurability(...)` is effectively empty
- `ArmourBreakEntry` is populated with placeholder IDs like empty GUIDs
- thickness comments/units appear inconsistent between classes

So armour probably does reduce damage in a basic sense, but some of the “this broke, became scrap, exposed this area” flow is not fully trustworthy yet.

**Impact:** armour protection may work in simple cases, but armour breakage and long-term equipment wear are not fully coherent.

---

### 9. Death state handling is inconsistent
Different death paths set different combinations of:
- `IsDead`
- `IsActive`
- `Health = 0`
- `DeathState`

For example, bleed death handles state differently from critical injury death.

**Impact:** corpses, AI shutdown, state transitions, and UI logic may behave inconsistently depending on how something died.

---

## Lower-priority inconsistencies

These are not the first fires to put out, but they will matter later.

`CreatureEntity.ApplyDamage(double)` and `CombatService.ResolveCombat(...)` do not use exactly the same damage semantics. The direct path reduces by surface hardness up front, while the main combat pipeline path does not do that in the same way. So fallback/direct damage can behave differently from normal weapon combat.

Bleed delta reporting is approximate for random hit locations. For already-wounded parts, the bleed increase can be overstated because the pre-hit rate is only known for forced/aimed hits.

## What this means for your main goal

For **“players and monsters fighting with no bugs, armour and body damage working properly using weapons”**, I would say:

**Not there yet, but close enough that it is fixable without redesigning the whole system.**

For **“tuning the system to make sense”**, I would say:

**Do not start serious tuning until the following are fixed:**
1. severance flow
2. actual resolved damage being returned to gameplay/UI
3. monster attack cooldown gating
4. player melee cooldown/stamina parity
5. injury effects being wired to the real combat variables

Until then, any tuning will be misleading because cadence and damage feedback are not trustworthy.

## My recommended fix order

### Phase 1: fix combat correctness
1. **Return a real combat result object** from `CombatService`, not just `SeveranceReport?`
   - include actual post-armour damage
   - hit part
   - wound result
   - bleed delta
   - lethality
   - severance info

2. **Fix severance flow**
   - either do not set `IsSevered` inside `WoundService`
   - or change the outcome processor to recognise that the wound step already marked it and still process severance
   - best option is probably a distinct “should sever” result in the report, then apply side effects once

3. **Enforce monster attack cooldown**
   - require `AttackCooldownRemaining <= 0` in the player-attack gate
   - set it when the monster swings at the player, not just at doors

4. **Add player melee cooldown + stamina drain**
   - the player attack path should be rate-limited like monster attacks
   - use attack-speed modifiers to alter cooldown, not raw damage

### Phase 2: fix combat realism
5. **Wire injury effects into real gameplay**
   - accuracy -> hit chance
   - strength -> damage/handling
   - attack speed -> swing cooldown
   - `CannotWalk` -> movement lock
   - `DropHeldItem` -> actual forced drop

6. **Make severance bleed actually affect blood loss**
   - species severance bleed data should change real bleed state

7. **Pick one source of truth for vital-organ death timing**
   - either species organ data
   - or injury-effect JSON
   - not both

### Phase 3: clean up long-term consistency
8. **Unify armour side-effect ownership**
   - either the pipeline mutates durability, or the outcome processor does
   - not both / not half-and-half

9. **Unify death handling**
   - one shared kill/fatal-state path for all death types

## Tuning guidance once bugs are fixed

After the above, then tuning makes sense.

For the kind of combat you described, I would aim for this feel:
- ordinary hits should usually produce scratches and cuts, not constant deep wounds
- deep wounds should matter, but not end a fight instantly unless repeated or on a critical area
- severance should be rare and mostly reserved for strong slashing hits, exposed limbs, and high relative damage
- armour should noticeably reduce severity before it reduces lethality
- blood loss should decide longer fights, while organ hits decide short catastrophic fights
- injuries to arms and hands should mostly reduce accuracy/handling/cadence, not just raw damage
- injuries to legs should mostly affect mobility and positioning, not instantly end the fight

Right now the framework can support that, but the current wiring is too inconsistent to tune confidently.

## Bottom line

**Foundation: good**  
**Bug-free combat today: no**  
**Ready for tuning today: not yet**  
**Salvageable with focused fixes: absolutely yes**

The single most important takeaway is this: **your biggest problem is not the combat model itself, it is the integration between the model and the actual gameplay loop**.

The best next step is for me to turn this into a **prioritised implementation checklist by file**, so you can work through the fixes in order.
