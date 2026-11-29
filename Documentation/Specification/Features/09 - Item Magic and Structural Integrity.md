# Item Magic and Structural Integrity

Magic in Random Dungeon Fighter is not a spell list. It is a structural service: when an item is about to shake itself apart, the wielder's lifeforce can be spent to hold a joint together beyond what its materials could bear. That bargain has costs. The item becomes magic-dependent, it drains lifeforce continuously while carried, it accumulates instability that makes it wear faster, and if the wielder's lifeforce ever reaches zero the reinforced joints let go at once. This document defines lifeforce, reinforcement, joint capacity and stress, instability, collapse, and the item effects engine.

Instability is an integer counter from 0 to 1000. Lifeforce is an absolute pool measured in the same units as its regeneration rate. Assembly Quality is abbreviated AQ.

## 1. Lifeforce

Lifeforce is the character resource that powers item magic. It is separate from health and from stamina.

### 1.1 Values

| Value | Default | Notes |
|---|---|---|
| Current lifeforce | 100.0 | Cannot go below 0 or above maximum |
| Maximum lifeforce | 100.0 | |
| Regeneration rate | 1.0 per second | |
| Essence | 0.0 | Consumed to regenerate lifeforce |

### 1.2 Draining

Draining takes the smaller of the requested amount and the current pool. The result reports how much was actually drained, what remains, and whether the pool is now depleted. A negative request is treated as zero. Lifeforce is considered depleted at exactly 0.

### 1.3 Regeneration

There are two regeneration paths with different rules.

| Path | Requires essence | Formula |
|---|---|---|
| Essence-fed regeneration | yes | Restores the lesser of (rate times elapsed seconds), the current deficit, and the remaining essence. The same amount is subtracted from essence. |
| Direct regeneration | no | Restores rate times elapsed seconds, capped at maximum lifeforce. Essence is not touched. |

The essence-fed path is the one used in normal play. At the default 1.0 per second, refilling a full 100-point pool costs 100 essence and takes 100 seconds of uninterrupted regeneration.

Encumbrance multiplies lifeforce regeneration by 1 divided by (1 plus the encumbrance ratio times 0.75), with a floor of 0.25.

### 1.4 Where essence comes from

Essence is extracted from materials. The amount produced is the material's inherent essence times the recipe extraction efficiency times the input mass in kilograms. Crystal at 100 essence per kilogram is the richest source in the game; Dragon Bone at 50 and Orichalcum at 40 are the next best.

## 2. Structural integrity

### 2.1 Joint capacity

Every major joint has a capacity, the total accumulated impact damage it can absorb before the child part detaches.

| Term | Formula |
|---|---|
| Bond strength | average of the parent and child effective structural strength |
| Geometry factor | average of the parent and child absolute horizontal-by-vertical scale product, each floored at 0.05 |
| Assembly quality factor | average of parent and child AQ divided by 1000, clamped to 0.2 to 1.0 |
| Capacity | 320 times the assembly quality factor times bond strength times the geometry factor |
| Lower bound | 0.000001 |
| Upper bound | 1000000 |

Worked capacities at unit geometry:

| Materials | Bond strength | AQ 50 (factor 0.2) | AQ 200 (factor 0.2) | AQ 500 (factor 0.5) | AQ 1000 (factor 1.0) |
|---|---|---|---|---|---|
| Cloth on Cloth | 0.05 | 3.2 | 3.2 | 8.0 | 16.0 |
| Oak on Oak | 0.40 | 25.6 | 25.6 | 64.0 | 128.0 |
| Iron on Iron | 0.70 | 44.8 | 44.8 | 112.0 | 224.0 |
| Steel on Steel | 0.90 | 57.6 | 57.6 | 144.0 | 288.0 |
| Mithril on Mithril | 1.00 | 64.0 | 64.0 | 160.0 | 320.0 |

Because the assembly quality factor has a floor of 0.2 and the divisor is 1000, every item authored in the 0 to 100 AQ range sits at that floor and gains nothing from good assembly.

### 2.2 Stress accumulation

Stress is tracked per joint and never decays. It is added to the joint feeding the contact part.

| Term | Formula |
|---|---|
| Base energy | the per-part damage potential of the contact part, or the whole-item damage potential if that part has no combat profile |
| Mining strike energy | base energy times (wielder strength divided by 50) times 0.00115 |
| Combat strike energy | base energy times 0.05 |
| Heavy strike multiplier | 1.35, applied when strike intensity is 0.8 or greater |
| Applied joint damage | strike energy times strike intensity (clamped to 0 to 1) times target hardness times the heavy multiplier |

If the contact part has no incoming major joint, no joint damage is applied and the hit is recorded as jointless.

### 2.3 Joint failure and detachment

A joint fails the moment accumulated stress reaches or exceeds its effective capacity. Failure removes the child part and everything downstream of it, then clears the stress records for connections that no longer exist.

After a failure, a cascade pass re-checks every remaining joint against its capacity and detaches any that are also over. The cascade runs at most 32 iterations.

Removed parts become salvage items on the floor.

## 3. Magical reinforcement

Reinforcement is checked every time stress is added to a joint. It never reduces stress; it only raises the tolerance the stress is measured against.

### 3.1 Decision sequence

| Step | Condition | Outcome |
|---|---|---|
| 1 | Accumulated stress is at or below physical capacity | No reinforcement, no cost, joint holds normally. |
| 2 | Required tolerance exceeds 5 times physical capacity | Reinforcement fails outright. Nothing is drained. Note: "Reinforcement capped at physical tolerance due to limits." |
| 3 | Wielder lifeforce is already 0 | Reinforcement fails. Nothing is drained. Note: "Lifeforce depleted; reinforcement cannot activate." |
| 4 | Wielder lifeforce is below the computed cost | All remaining lifeforce is drained and reinforcement still fails. There is no partial reinforcement. |
| 5 | Wielder can pay | Cost is drained, effective tolerance becomes physical capacity plus the reinforcement provided, and the joint is marked magic-dependent. |

### 3.2 Cost

| Term | Formula |
|---|---|
| Reinforcement provided | the smaller of accumulated stress and 5 times physical capacity, minus physical capacity |
| Base cost | reinforcement provided times 0.0025 |
| Conductivity | average of parent and child effective magical conductivity, floored at 0.000001 |
| Affinity | average of parent and child effective magical affinity, floored at 0 |
| Efficiency | 1.0 plus conductivity times 0.75 plus affinity times 0.25 |
| Final cost | base cost divided by efficiency |

Efficiency ranges from 1.0 for a completely non-magical joint to 2.0 for a Crystal-on-Crystal joint at perfect conductivity and affinity, so the best possible material choice halves the lifeforce cost.

Cost examples for a joint with physical capacity 100 that has taken 300 stress, so 200 of reinforcement is needed:

| Joint materials | Conductivity | Affinity | Efficiency | Lifeforce cost |
|---|---|---|---|---|
| Cloth on Cloth | 0.05 | 0.05 | 1.050 | 0.476 |
| Iron on Iron | 0.40 | 0.20 | 1.350 | 0.370 |
| Steel on Steel | 0.30 | 0.10 | 1.250 | 0.400 |
| Silver on Silver | 0.80 | 0.60 | 1.750 | 0.286 |
| Mithril on Mithril | 0.90 | 0.80 | 1.875 | 0.267 |
| Crystal on Crystal | 1.00 | 1.00 | 2.000 | 0.250 |

Reinforcement is cheap per hit by design. The real price is the continuing dependency described below.

### 3.3 Reinforcement cap

The maximum tolerance multiplier per joint is 5.0. A joint can therefore never be pushed beyond five times its physical capacity, no matter how much lifeforce the wielder has. Once accumulated stress exceeds that ceiling, the joint fails and the child part detaches.

## 4. Magic dependency and passive drain

### 4.1 Becoming magic-dependent

A joint is marked magic-dependent the moment reinforcement is successfully applied while its accumulated stress exceeds physical capacity. The item as a whole is magic-dependent whenever at least one of its joints is. When a joint's connection disappears, its dependency entry is cleaned up and the item may stop being magic-dependent.

### 4.2 Passive drain

While a magic-dependent item is carried, it drains lifeforce continuously.

| Term | Formula |
|---|---|
| Base per minute | 0.25 times the wielder's maximum lifeforce |
| Scaled per minute | base per minute times the lesser of 1.0 and (0.10 times the number of magic-dependent joints) |
| Resting reduction | multiply by 0.75 |
| Amount drained | scaled per minute times (elapsed seconds divided by 60) |

At the default 100 maximum lifeforce:

| Magic-dependent joints | Drain per minute, active | Drain per minute, resting |
|---|---|---|
| 1 | 2.5 | 1.875 |
| 2 | 5.0 | 3.75 |
| 5 | 12.5 | 9.375 |
| 10 or more | 25.0 (cap) | 18.75 |

With ten or more dependent joints the drain reaches the hard cap of 25 percent of maximum lifeforce per minute, which fully empties a resting character in 5 minutes 20 seconds and an active one in 4 minutes.

## 5. Collapse

### 5.1 Lifeforce collapse

When passive drain empties the pool, collapse is immediate and deterministic. There is no grace period.

| Step | Behaviour |
|---|---|
| 1 | A lifeforce depletion notification is raised naming the character and the item. |
| 2 | Every magic-dependent joint is processed in a fixed order and its child part is detached along with everything downstream. |
| 3 | Detachment stops after 32 iterations. |
| 4 | The item's dependent-joint list is cleared and the item stops being magic-dependent. |
| 5 | A collapse notification is raised with the number of parts detached. |

The practical consequence is that a heavily reinforced weapon does not weaken gradually. It works perfectly until the wielder runs dry, then falls into pieces in a single moment, usually mid-swing.

### 5.2 Instability collapse

Instability is a separate counter with its own thresholds.

| Threshold | Value | Effect |
|---|---|---|
| Maximum | 1000 | Instability is clamped here |
| Critical | 700 | A critical warning is raised the first time this is crossed |
| Collapse | 900 | A collapse notification is raised and a collapse-triggered flag is returned |

### 5.3 Instability accumulation

Instability is only added when the item is already magic-dependent.

| Source | Amount per event |
|---|---|
| Mining swing | 0.05 |
| Melee hit | 0.05 times strike intensity |

| Level from zero | Mining swings needed | Melee hits at full intensity |
|---|---|---|
| Critical, 700 | 14000 | 14000 |
| Collapse, 900 | 18000 | 18000 |
| Maximum, 1000 | 20000 | 20000 |

## 6. How magic interacts with durability and combat

### 6.1 Instability accelerates wear

Durability wear on the contact part is multiplied by 1.0 plus (instability divided by 1000) times 0.5.

| Instability | Wear multiplier |
|---|---|
| 0 | 1.00 |
| 250 | 1.125 |
| 500 | 1.25 |
| 700 (critical) | 1.35 |
| 900 (collapse) | 1.45 |
| 1000 (maximum) | 1.50 |

### 6.2 Magic does not wear

Durability loss scales down a part's effective structural strength, durability, and flexibility, but never its magical affinity or magical conductivity. A weapon that is nearly destroyed conducts magic exactly as well as a new one, so reinforcement stays as cheap as ever even as the physical capacity it is trying to prop up collapses. This is deliberate: as a magic weapon degrades it becomes progressively more dependent on lifeforce, because its physical capacity falls while its reinforcement efficiency does not.

### 6.3 The impact sequence

Each weapon impact resolves in this fixed order:

| Step | What happens |
|---|---|
| 1 | Joint stress is applied, reinforcement is evaluated, and the joint may fail and detach. |
| 2 | Durability wear is applied to the contact part and propagated through the item. |
| 3 | If the item is magic-dependent, instability is added. |
| 4 | If a joint failed, the cascade pass runs and detaches any other over-capacity joints. |
| 5 | If enabled, a passive magic tick runs and drains lifeforce. |

A strike counts as heavy when strike intensity reaches 0.8.

### 6.4 Attack gating

An attack cannot be initiated when the handling ratio falls below 0.05, regardless of magic. Magic never reduces handling demand; only Assembly Quality does, by up to 35 percent.

## 7. The item effects engine

Parts can carry effect bindings that fire on defined triggers. The engine is fully implemented, deterministic, and bounded. **No effects are authored in the shipped game data**, so nothing described in this section currently fires in play.

### 7.1 Effect definition

| Field | Meaning |
|---|---|
| Category | Damage Modifier, Status, Structural, or Resource |
| Trigger | On Attack Initiation, On Impact, On Heavy Strike, On Reinforcement Activation, or Passive |
| Stacking rule | Does Not Stack, Stack Up To N, Replace Weaker, or Refresh Duration |
| Maximum stacks | integer, clamped to the global cap |
| Magnitude | flat amount, multiplier, armour penetration, and an optional elemental overlay with an element identifier and amount |
| Scaling inputs | list of approved axes, all multiplied together |
| Resource cost | optional lifeforce cost and stamina cost |
| Instability impact | optional amount added per trigger and amount added per second while passive |

### 7.2 Categories

| Category | Behaviour |
|---|---|
| Damage Modifier | Adds a flat amount times the scalar, and contributes a multiplier. The multiplier contribution is 1 plus (multiplier minus 1) times the scalar, and the running total is capped at 2.0 across all effects on the item. An elemental overlay raises a notification with the element and the scaled amount but is otherwise treated as damage. |
| Status | Applies a status with a duration and a stack count. Duration comes from the binding override or defaults to 3.0 seconds. Stacks are clamped to 1 through 8. |
| Resource | Uses the flat magnitude times the scalar as a lifeforce change, positive to restore and negative to drain. Positive restores are capped at 5 percent of the wielder's maximum lifeforce per trigger. Any declared resource cost is then subtracted from lifeforce and stamina. |
| Structural | Raises a notification that the effect is active. The stress and magic systems are expected to query it, but no subsystem currently does. |

### 7.3 Scaling inputs

Each declared input produces a value clamped to 0 to 1, and all of them are multiplied together. The final scalar is clamped to 0 through 5. An effect with no declared inputs uses a scalar of exactly 1.0.

| Input | Normalisation |
|---|---|
| Edge Mass | edge mass divided by 50 |
| Leverage | leverage divided by 10 |
| Strike Intensity | used directly |
| Amplification Magnitude | amplification divided by 5 |
| Instability Level | instability divided by 1000 |
| Handling Ratio | handling ratio divided by 2 |
| Complexity Score | complexity divided by 500 |
| Material Quality | MQ divided by 1000 |
| Assembly Quality | AQ divided by 1000 |

### 7.4 Stacking

| Rule | Behaviour when several parts supply the same effect |
|---|---|
| Does Not Stack | Only the first instance applies, with 1 stack. |
| Stack Up To N | One instance applies, with stacks equal to the lesser of the effect's maximum stacks and the number of contributing parts. |
| Replace Weaker | The instance with the highest sum of flat magnitude and multiplier applies, with 1 stack. Ties break by source part identity. |
| Refresh Duration | One instance applies, with 1 stack. Refreshing is expected to be handled by game state. |

### 7.5 Caps

| Cap | Value |
|---|---|
| Maximum simultaneous status effects from one item | 8 |
| Maximum stacks per effect type | 8 |
| Maximum total damage multiplier from effects | 2.0 |
| Maximum on-hit lifeforce restore, as a fraction of maximum lifeforce | 0.05 |
| Maximum active amplifiers | 16 |
| Default status duration | 3.0 seconds |
| Scalar clamp | 0.0 to 5.0 |

### 7.6 Determinism

Effects are collected only from parts currently attached to the item, so a detached part stops contributing immediately. Bindings are ordered by part identity and then by effect identity, and stacking groups are processed in effect-identity order, so the same item in the same state always produces the same result.

## 8. Summary of magic constants

| Constant | Value |
|---|---|
| Default lifeforce, current and maximum | 100.0 |
| Default lifeforce regeneration | 1.0 per second |
| Maximum reinforcement multiplier per joint | 5.0 |
| Reinforcement lifeforce cost per unit of stress | 0.0025 |
| Reinforcement efficiency from conductivity | up to 0.75 added |
| Reinforcement efficiency from affinity | up to 0.25 added |
| Maximum passive drain, fraction of maximum lifeforce per minute | 0.25 |
| Passive drain per magic-dependent joint | 10 percent of the cap |
| Resting passive drain multiplier | 0.75 |
| Instability maximum | 1000 |
| Instability critical threshold | 700 |
| Instability collapse threshold | 900 |
| Instability per mining swing | 0.05 |
| Instability per melee hit | 0.05 times strike intensity |
| Instability wear amplification | up to 50 percent extra wear |
| Joint capacity scale | 320 |
| Minimum joint assembly quality factor | 0.2 |
| Maximum stress on a joint | 1000000 |
| Maximum detach cascade iterations | 32 |
| Heavy strike threshold | strike intensity 0.8 |
| Heavy strike joint damage multiplier | 1.35 |
| Mining joint damage scale | 0.00115 |
| Combat joint damage scale | 0.05 |
| Minimum handling ratio to initiate an attack | 0.05 |

## Gaps and inconsistencies

- **No effects are authored anywhere in the game.** No effect definitions exist in the shipped data and no part definition declares an effect binding. The entire effects engine, including all four categories, five triggers, four stacking rules, nine scaling inputs, and every cap, is dead code that never executes in play.
- **Structural effects lead nowhere.** The Structural category raises a notification and nothing else. The comment states that the stress and magic subsystems should query active effects by identity, but neither of them does, so a structural effect would have no mechanical result even if one were authored.
- **The instability collapse flag is ignored.** The instability engine returns a collapse-triggered flag when the level reaches 900, but the impact pipeline discards the result and never acts on it. Instability can reach the maximum of 1000 with no consequence other than the 50 percent wear multiplier and a notification.
- **Instability is effectively unreachable in play.** At 0.05 per swing, reaching the critical threshold of 700 takes 14000 swings and the collapse threshold takes 18000, and only on an item that is already magic-dependent. No shipped content approaches those numbers.
- **Passive magic drain never runs during combat.** The impact pipeline passes an elapsed time of 0.0 seconds to the passive tick, so the drain amount is always zero and lifeforce collapse can never be triggered from the combat path.
- **Lifeforce is drained twice on the passive path.** The passive tick already subtracts the drained amount from the wielder, and the impact pipeline then subtracts the same reported amount again. This is currently harmless only because the elapsed time is zero.
- **Two incompatible lifeforce regeneration paths exist.** One consumes essence and one does not. Nothing declares which is authoritative, and a system that calls the direct path gives the character free lifeforce.
- **Reinforcement cost reduction from Assembly Quality is declared but never applied.** A cap of 35 percent exists for it, but the cost formula only uses conductivity and affinity.
- **The anchor tolerance multiplier from Assembly Quality is declared but never applied.** A cap of 2.0 exists for it and nothing reads it.
- **The maximum active amplifiers limit of 16 is never enforced.** No amplifier system exists.
- **The maximum simultaneous status effects limit of 8 is never enforced.** Only the per-effect stack cap is applied.
- **The armour penetration field on effect magnitude is never read.** It is stored and round-tripped but has no effect.
- **The instability impact field on effect definitions is never read.** Effects declare an amount added per trigger and per second, but the effects engine does not touch instability at all; only the impact pipeline does, and it uses fixed tuning constants.
- **The amplification magnitude scaling input has no source.** There is no amplification system, so that axis always reads whatever default the context supplies.
- **Joint capacity ignores real assembly quality.** The assembly quality factor divides by 1000 but is floored at 0.2, and all shipped content authors AQ between 45 and 100. Every joint in the game therefore sits exactly on the floor, and improving assembly quality from 45 to 100 changes joint strength by nothing at all.
- **Joint stress never decays.** Accumulated damage on a joint is permanent for the life of the item. There is no repair, maintenance, or rest recovery, so every joint eventually fails from ordinary use no matter how well made.
- **The whole-item stress fields are unused.** Items carry a current stress value, a tolerance of 100, and an overstressed flag, none of which are ever written.
- **Reinforcement can drain a wielder to zero for no benefit.** When lifeforce is positive but below the required cost, the entire remaining pool is drained and the reinforcement still fails. The joint then also fails on the same hit, so the player pays everything and receives nothing.
- **Magic-dependent joints cannot be released deliberately.** There is no way to stop reinforcing a joint, accept the detachment, and stop the drain. Once a joint becomes dependent it remains so until the connection is destroyed.
- **Instability is per-item, but parts also carry their own instability counter** which is stored, persisted, and never modified by any system.
