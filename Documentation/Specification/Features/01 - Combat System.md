# Combat System

Melee combat in Random Dungeon Fighter is a physical simulation rather than a hit-point exchange. A swing moves a real weapon shape through the world, that shape either overlaps a target body or it does not, and if it does the game resolves a nine-stage injury chain that decides which body part was struck, what armour stood in the way, how deep the wound went, whether an organ was reached, whether the limb came off, and how fast the victim now bleeds. Creatures have no separate health pool: what players read as "health" is the fraction of blood a creature still holds. This document covers the full attack lifecycle and lists every constant that drives it.

Conventions used throughout: one tile is 0.5 metres, one voxel is 0.125 cubic metres, blood volume is 0.07 litres per kilogram of body mass, bleeding is measured in litres per second, and the game clock runs at 10 game seconds per real second. MQ is Material Quality (0-100) and AQ is Assembly Quality (0-100). Unless stated otherwise, timings in this document are real seconds, because swing animation, recovery and cooldowns all run on wall-clock time; only death timers and corpse decay use game time.

## 1. Starting a swing

The player selects one of five swing kinds and cycles through them in a fixed order. Three are combat swings and two are mining swings; mining swings never resolve creature combat.

| Swing kind | Category | Cycle position |
| --- | --- | --- |
| Mining Angled | Mining | 1 |
| Mining Overhead | Mining | 2 |
| Combat Side | Combat | 3 |
| Combat Forward | Combat | 4 |
| Combat Whirl | Combat | 5 |

### 1.1 Preconditions

A combat swing only starts when every condition below holds. A failed check produces no swing and, where noted, a message.

| Condition | Failure feedback |
| --- | --- |
| Selected swing is a combat kind (not mining) | none |
| No swing is already running | none |
| Recovery timer has reached zero | none |
| A character exists and is active | none |
| Character holds a weapon or has a natural attack | "No weapon equipped", 1.5 s lifetime, re-shown at most once every 1.5 s |
| Held weapon is usable for melee | "Weapon broken!", 1.0 s lifetime |

A weapon is unusable for melee when it is missing, when it has been marked broken, or when its root structural part has reached 0.0 durability.

### 1.2 Cost and recovery

| Value | Number |
| --- | --- |
| Stamina cost per player combat swing | 10.0 |
| Base post-swing recovery | 0.35 s |
| Effective recovery | 0.35 s divided by the injury attack-speed multiplier, which is floored at 0.1 |

Stamina is always spent even when the player is already in the Spent zone; the drain is never refused. If the player is in the Spent zone at the moment of the swing, the message "Attacks weakened!" is shown centre-screen for 1.0 s.

## 2. Swing timing and phases

Swing length derives from a single baseline profile (0.25 s, a 90 degree arc, and a 0.30 windup ratio) multiplied per attack. The whole clip is then divided by the attacker's injury attack-speed multiplier (floored at 0.1), so injured attackers swing more slowly.

| Attack | Duration multiplier | Extra mining presentation scale | Resulting clip length at full health |
| --- | --- | --- | --- |
| Combat Forward | 1.45 | - | 0.3625 s |
| Combat Side | 1.32 | - | 0.3300 s |
| Combat Whirl | 2.05 | - | 0.5125 s |
| Mining Angled | 3.00 | 2.0 | 1.5000 s |
| Mining Overhead | 3.20 | 2.0 | 1.6000 s |

Dual wielding lengthens the clip. Each additional participating hand adds `0.25 s x extra-per-hand`:

| Attack | Extra per additional hand |
| --- | --- |
| Mining Angled | 0.38 |
| Mining Overhead | 0.36 |
| All other attacks | 0.45 |

Alternative grip baselines exist for mining presentation length: one-hand light 0.20 s, one-hand medium 0.25 s, one-hand heavy 0.30 s, two-hand light 0.30 s, two-hand heavy 0.40 s, dual wield 0.25 s, triple wield 0.25 s. The mining dig cooldown is the greater of the weapon's own interval and the full presentation length divided by the attack-speed scale.

### 2.1 Phase layout and when hits are tested

Forward and Side are single-phase swings that test for contact once, at the phase midpoint. Whirl has three phases and only the middle one can hit.

| Attack | Phase | Share of clip | Hit policy | Facing change over phase |
| --- | --- | --- | --- | --- |
| Forward | active | 1.00 | Single test at phase midpoint | none |
| Side | active | 1.00 | Single test at phase midpoint | none |
| Whirl | extend | 0.18 | No hits | none |
| Whirl | spin | 0.60 | Continuous, once per target | full 360 degree rotation |
| Whirl | recover | 0.22 | No hits | unwinds back to 0 |
| Mining Angled | active | 1.00 | Single test at phase midpoint | none |
| Mining Overhead | active | 1.00 | Single test at phase midpoint | none |

Available hit policies are: no hits, continuous once-per-target, continuous multi-hit, single at phase start, single at phase mid, and single at phase end. Only "no hits", "continuous once per target" and "single at phase mid" are used by the built-in swings. During a whirl the game keeps a list of defenders already struck this swing, so a single spin cannot hit the same creature twice.

## 3. Swing arc, reach and contact geometry

All five built-in swings share one contact geometry:

| Geometry value | Number |
| --- | --- |
| Reach multiplier | 1 |
| Half angle | 90 degrees |
| Contact band thickness | 0.01 tiles |
| Minimum contact distance | 0.01 tiles |

Reach itself comes from the equipped weapon's derived reach in tiles. When no weapon reach is available the fallback is the monster's own attack range for monsters and 2.0 tiles for the player.

The long axis of the strike volume follows the attacker's facing for Forward, Whirl and both mining swings, and follows the attacker's side vector for Side swings.

## 4. Which weapon part connects

The game does not treat a weapon as one box. Every part of the assembled weapon gets its own oriented box in world space, positioned relative to the primary grip anchor and rotated by the attacker's facing.

| Rule | Number |
| --- | --- |
| Minimum part length along the weapon axis | 0.03 tiles |
| Minimum part width | 0.03 tiles |
| Minimum half extent in either direction | 0.015 tiles |
| Half extent across the swing | half the part width plus half the contact band |
| Maximum usable reach | max(0.05, weapon reach x reach multiplier) tiles |

The defender is represented by a single oriented box derived from the widest non-severed torso. If no torso half-extents are available, the collision radius is used for both axes; if that is also missing, the fallback box is 0.01 by 0.01 tiles.

Each weapon part box is tested for overlap against the defender box. Among all overlapping parts, the winner is chosen by:

1. Highest impact score, where impact score is the part's clamped distance from the grip along the swing axis plus its half length. In practice this favours the tip.
2. If impact scores tie within 0.0001, the part nearest the defender centre wins.
3. If both tie, the lower part identifier wins, so results are deterministic.

The selected part identifier is what the damage packet, the durability wear and the joint stress are all attributed to.

## 5. Height and reach geometry

Contact also has to succeed vertically. Both attacker and defender are reduced to a vertical band in metres, built from their non-severed body parts, and the two bands must overlap within a 0.00001 metre tolerance.

| Value | Rule |
| --- | --- |
| Attacker band centre | body minimum + body height x (0.5 + 0.4 x vertical aim) |
| Vertical aim | -1 low, 0 mid, +1 high; all built-in swings use 0 |
| Attacker band half range | max(weapon reach in metres, body height x 0.25) x posture height scale, scale floored at 0.1 |
| Posture lift | added to the band centre in metres; all built-in swings use 0 |
| Minimum body height used | 0.05 metres |
| Fallback band when a creature has no usable parts | 0.0 to 1.7 metres |

Weapon reach converts from tiles to metres at 0.5 metres per tile.

## 6. To-hit resolution

Once geometric and vertical contact succeed, line of sight is checked (see section 12), and then a single probability roll decides whether the strike lands.

| Value | Number |
| --- | --- |
| Base hit chance | 0.70 |
| Chance per point of dexterity advantage | 0.02 |
| Minimum final chance | 0.25 |
| Maximum final chance | 0.95 |

The full expression is:

`chance = (0.70 + (attacker dexterity - defender dexterity) x 0.02) x handling penalty x injury accuracy multiplier`, clamped to the range 0.25 to 0.95.

Handling penalty models whether the attacker can physically control the weapon:

| Step | Rule |
| --- | --- |
| Effective strength | attacker strength x blood strength multiplier x injury strength multiplier, each factor floored at 0 |
| Handling ratio | effective strength divided by the weapon's handling demand |
| Ratio clamp | 0.05 to 12.0 |
| Curve | ratio raised to the power 0.62 |
| Result clamp | 0.14 to 1.0 |
| No weapon or zero demand | penalty is exactly 1.0 |

Blood strength multiplier equals the creature's current blood ratio, so a creature at half blood swings with half the effective strength for handling purposes.

A failed roll is reported as a miss. A miss still consumes the swing against that target.

## 7. Hit location: which body part is struck

Hit location is chosen by volume-weighted random selection over the defender's eligible parts.

| Rule | Detail |
| --- | --- |
| Zone used in live combat | Random (all parts eligible) |
| Excluded from selection | severed parts, organs |
| Weight | the part's volume |
| Weight for zero-volume parts | 0.001 |
| Fallback if no part matches | uniform pick among all non-severed, non-organ parts |

Because weighting is by volume, a torso is struck far more often than a finger, and larger species present larger targets on every part.

The zone system exists but is never narrowed in live play. For reference the zone membership is:

| Zone | Parts |
| --- | --- |
| Upper | Head, Ear, Eye, Nose, Antenna |
| Middle | Torso, UpperArm, LowerArm, Hand, Finger, Wing |
| Lower | UpperLeg, LowerLeg, Foot, Toe, Tail |
| Random | all parts |

## 8. Armour interaction and penetration

Worn armour is resolved layer by layer from the outermost inwards, and only layers that actually cover the struck part participate.

| Constant | Number |
| --- | --- |
| Damage absorbed per unit of thickness x material strength | 100.0 |
| Weapon mass wear scale | 0.35 |
| Weapon contact volume wear scale | 500.0 |
| Weapon hardness wear scale | 0.25 |
| Armour thickness wear scale | 100.0 |
| Armour mass wear resistance scale | 0.25 |
| Global armour wear scale | 0.01 |
| Minimum armour wear per hit | 0.01 |
| Maximum armour wear per hit | 1.00 |
| Minimum material structural strength used | 0.1 |
| Minimum material durability used | 0.1 |
| Minimum recorded maximum durability | 0.0001 |

### 8.1 Per-layer sequence

1. Skip the layer if it does not cover the struck part or is already destroyed.
2. Roll against coverage percentage. If the roll exceeds coverage the strike slips past that layer entirely and a partial-coverage bypass is recorded. Coverage is therefore a literal per-hit miss chance on the armour.
3. Compute condition factor as current durability divided by maximum durability, clamped 0 to 1. A layer at zero condition is skipped.
4. Compute volume support as `1 + sqrt(armour mass at part) x 0.15`.
5. Compute protection as `thickness in metres x material strength x volume support x condition factor x 100`.
6. Absorb the lesser of remaining damage and protection.
7. Compute impact load as `raw damage x max(strike intensity, 0.1) x (1 + weapon mass x 0.35) x (1 + weapon contact volume x 500) x (1 + weapon surface hardness x 0.25)`.
8. Compute wear resistance as `material durability x material strength x (1 + thickness in metres x 100) x (1 + armour mass x 0.25)`.
9. Durability loss is `impact load / max(wear resistance, 0.1) x 0.01`, clamped to 0.01 to 1.00.
10. If the layer reaches zero durability it is recorded as broken and the body part underneath becomes exposed.
11. Stop early once remaining damage reaches zero.

Damage that survives all layers is the damage that enters the wound stages. When an armour item has no coverage row left above zero durability it is turned into scrap, marked destroyed, made unwearable, and dropped on the floor if it was being worn.

## 9. The damage pipeline, stage by stage

Every landed strike runs the same ordered nine stages. Stages 1 and 2 can be skipped for environmental damage, which forces a target part and ignores armour.

| Stage | Name | What it decides |
| --- | --- | --- |
| 1 | Hit location | Which body part is struck (section 7) |
| 2 | Armour resolution | Damage after armour, armour wear, armour breaks (section 8) |
| 3 | Wound | Wound class applied to the struck part (section 10) |
| 4 | Tissue depth | How far through skin, flesh and bone the strike reaches (section 11) |
| 5 | Wound depth | Whether an organ inside the part is reached (section 11) |
| 6 | Organ damage | How much organ health is lost (section 11) |
| 7 | Injury effect | Which stat penalties and special effects are now active (section 13) |
| 8 | Critical injury | Instant death or start of a death countdown (section 14) |
| 9 | Bleed | Reported change in bleed rate (section 15) |

Before the stages run, the game snapshots the pre-hit injury effects, the set of already destroyed organs, and the struck part's current bleed rate, so that stages 7 and 9 can report only what this strike added.

Side effects that are not calculations happen after the pipeline: armour durability is written back, lethal outcomes commit death, and severance runs its cascade. If severance destroys organs, the critical injury check runs a second time.

## 10. Damage types, wound classes and severance thresholds

Wound class is decided by the ratio of post-armour damage to the mass of the struck part, not by an absolute damage number. A heavy orc thigh needs far more damage for the same wound class than a finger does.

| Ratio of damage to part mass | Wound class |
| --- | --- |
| Below 0.10 | Scratch |
| 0.10 up to 0.30 | Cut |
| 0.30 or more (below the sever threshold) | Deep wound |
| At or above the sever threshold | Severed |

The sever threshold is 2.00 times part mass, multiplied by a weapon-type factor:

| Weapon type | Sever threshold multiplier | Effective threshold as ratio of part mass |
| --- | --- | --- |
| Slashing | 1.0 | 2.00 |
| Piercing | 1.5 | 3.00 |
| Blunt | 3.0 | 6.00 |

Severance is only possible on parts that can physically come off. Organs can never be severed, and the torso can never be severed.

### 10.1 Edge versus blunt

Blunt trauma is tracked separately and never bleeds. Cuts and deep wounds from blunt weapons increment separate blunt counters, so a creature beaten with a hammer shows heavy injury and stat penalties but loses no blood from those wounds. Scratches are always cosmetic regardless of weapon type.

| Weapon type | Penetration modifier | Bone damage modifier |
| --- | --- | --- |
| Piercing | +0.6 | 0.3 |
| Slashing | -0.2 | 0.5 |
| Blunt | -0.4 | 1.2 |

Fallback physical values used when the weapon has no real data:

| Weapon type | Mass (kg) | Contact volume (cubic metres) |
| --- | --- | --- |
| Piercing | 0.35 | 0.00005 |
| Slashing | 1.2 | 0.00015 |
| Blunt | 2.5 | 0.00035 |
| Generic default | 1.0 | 0.0002 |
| Unarmed or natural attack | 0.6 | 0.0004 |

Weapon mass is floored at 0.25 kg and contact volume at 0.000000001 cubic metres.

## 11. Tissue depth, wound depth and organ damage

### 11.1 Tissue depth

Wound class maps to a base penetration depth, then weapon type can upgrade it, then tissue composition can pull it back.

| Wound class | Base depth |
| --- | --- |
| None | None |
| Scratch | Surface |
| Cut | Flesh |
| Deep wound | Bone |
| Severed | Organ reach |

A weapon with a penetration modifier above +0.3 (in practice only piercing, at +0.6) upgrades the depth by one level, unless it is already at organ reach. If the resulting depth is Bone but the struck part contains no bone tissue, the depth drops back to Flesh.

### 11.2 Reaching an organ

Only Head and Torso can contain organs, so limbs, hands, feet and extremities never risk organ damage. There are three ways an organ can be reached.

| Path | Requirement | Chance |
| --- | --- | --- |
| Decapitation | Head classified as severed | Brain destroyed outright, organ health set to 0 |
| Blunt force transmission | Deep wound on Head or Torso | 30% |
| Blunt force transmission | Severed classification on Head or Torso | 60% |
| Penetration | Depth is Organ reach, on Head or Torso | 0.5 + penetration modifier x 0.3, clamped 0.1 to 0.95 |

Applied to the three weapon types, the penetration path chance is:

| Weapon type | Organ hit chance on the penetration path |
| --- | --- |
| Piercing | 0.68 |
| Slashing | 0.44 |
| Blunt | 0.38 |

Candidate organs are all non-severed organs inside the struck part, and one is chosen uniformly.

### 11.3 Organ damage amount

Organ health runs from 1.0 (healthy) to 0.0 (destroyed). Loss per hit blends the wound bucket with the continuous depth of the external hit:

| Term | Value |
| --- | --- |
| Severity scalar, Scratch | 0.1 |
| Severity scalar, Cut | 0.3 |
| Severity scalar, Deep wound | 0.7 |
| Severity scalar, Severed | 1.0 |
| Depth scalar | (damage-to-mass ratio - 0.10) / (2.00 - 0.10), clamped 0 to 1 |
| Organ health lost | clamp(0.5 x severity scalar + 0.5 x depth scalar, 0.02, 1.0) |

So even the weakest qualifying hit removes at least 0.02 organ health, and a truly massive hit can destroy an organ in one blow.

## 12. Blocked, missed and no-contact outcomes

Combat resolution reports one of the following outcomes per target, and each drives different feedback.

| Outcome | Cause |
| --- | --- |
| No target in range | No weapon box overlapped a body, or vertical bands did not overlap, or the defender was filtered out |
| Line of sight blocked | A wall tile, a blocking corpse stack, or a closed door lies on the line between attacker and defender |
| Weapon broken | The held weapon is unusable for melee |
| Pre-roll miss | Geometry connected but the to-hit roll failed |
| Landed no damage | The strike landed but all damage was absorbed, which is what the player reads as "Blocked!" |
| Damaged | Landed with damage greater than zero |
| Severed | A limb came off, or the strike classified as severing |
| Killed | The defender is dead or at zero health after the strike |

Line of sight uses a tile-stepping line between attacker and defender. A tile blocks when it is not dug out, when an extra blocker such as a corpse stack of two or more reports blocked, or when a door there blocks sight.

Targets are resolved nearest-first by squared distance, with ties broken by identifier. Every target in contact is processed in that order, and the swing stops early if the attacker's weapon becomes unusable partway through.

## 13. Injury effects on the wounded creature

Wound state produces multiplicative stat penalties that feed straight back into movement, accuracy, attack cadence and perception. All penalties compound. Rules match on part type plus a minimum wound severity, and rules flagged cumulative apply once per matching part rather than once per rule.

Generic rule set, used for every species without its own file:

| Part | Minimum severity | Stat | Multiplier | Cumulative | Special effect |
| --- | --- | --- | --- | --- | --- |
| UpperLeg | Cut | Speed | 0.70 | yes | - |
| LowerLeg | Cut | Speed | 0.75 | yes | - |
| UpperLeg | Severed | Speed | 0.10 | no | Cannot walk |
| UpperArm | Cut | Strength | 0.75 | yes | - |
| UpperArm | Cut | Attack speed | 0.80 | yes | - |
| LowerArm | Cut | Strength | 0.80 | yes | - |
| LowerArm | Cut | Attack speed | 0.85 | yes | - |
| Hand | Deep wound | Accuracy | 0.70 | yes | - |
| Hand | Severed | Accuracy | 0.10 | no | Drop held item |
| Eye | Deep wound | Accuracy | 0.80 | yes | - |
| Eye | Deep wound | Awareness | 0.85 | yes | - |
| Ear | Severed | Awareness | 0.90 | yes | - |

On top of the rules, if every eye a creature has is severed, its accuracy multiplier is forced to 0.10 regardless of what the rules produced.

Available special effects are Cannot walk and Drop held item. Tracked multipliers are Speed, Strength, Accuracy, Awareness and Attack speed, all defaulting to 1.0.

Because wound severity is computed from all wound counters including the blunt ones, blunt injuries do trigger these stat penalties even though they cause no bleeding.

Injury multipliers feed back into combat as follows:

| Multiplier | Effect |
| --- | --- |
| Strength | Scales the weapon's raw damage and strike intensity for the strike, and lowers effective strength in the handling check |
| Accuracy | Scales the final hit chance directly |
| Attack speed | Divides swing clip length and recovery time; floored at 0.1 |
| Speed | Scales monster movement speed |
| Awareness | Scales monster vision range |

## 14. Critical injury and death

Fatal conditions are checked in priority order after the wound and organ stages.

1. Head severed. Instant death, cause recorded as "Head severed". This also fires when the current strike merely classifies the head as severed, before the severance cascade has committed.
2. Each vital organ group that has become non-viable. If every organ of that type is non-viable, the fatality rule for that organ fires.

An organ is non-viable when its declared failure threshold is above zero and organ health is at or below that threshold, or when the threshold is zero and organ health has reached zero or below.

If the organ's rule declares no countdown, death is instant. Otherwise a countdown timer is started for the declared number of game seconds. Multiple failures can run concurrent independent timers, and the creature dies when the first of them expires; the rest are then cleared. Timers can be paused and resumed. Brain destruction always produces an immediately expired timer, so it resolves as instant death.

Death timers advance on game time, so a 300 game-second heart timer expires after 30 real seconds at the standard 10x clock.

On death the creature stays in the world as a corpse, is randomly laid out prone or supine with an even split, has its direct health forced to zero, and records its cause of death.

## 15. Bleed initiation

Bleeding is a property of wounds, not a status effect. Each body part computes its own rate every frame.

| Wound on the part | Bleed contribution per wound |
| --- | --- |
| Scratch | 0.000 litres per second |
| Cut (edged or piercing) | 0.003 litres per second |
| Deep wound (edged or piercing) | 0.015 litres per second |
| Blunt cut or blunt deep wound | 0.000 litres per second |
| Severed stump with species data | the species rate for that part type |
| Severed stump without species data | 0.05 litres per second |

The subtotal is then multiplied by the part's bleed rate multiplier, which is authored per part type per species. Typical values are 1.5 for head and torso, 2.0 to 2.2 for upper legs, 1.8 to 2.0 for lower legs, 0.1 for fingers, and 0.0 for organs.

The pipeline additionally reports a bleed rate change per hit, calculated as the struck part's post-hit rate minus its pre-hit rate, plus 0.02 for each organ newly destroyed by that hit. This figure is used for logging and readouts.

## 16. Weapon durability, joint stress and breakage

Every landed melee hit runs the weapon through joint stress, then durability wear, then instability, then a detachment cascade if a joint failed.

| Constant | Number |
| --- | --- |
| Base durability wear per swing on the contact part | 0.0001 |
| Vibration falloff per connection hop | 0.3 |
| Instability wear amplification at maximum instability | +50% |
| Joint capacity scale | 320.0 |
| Minimum assembly-quality factor for joint capacity | 0.2 |
| Joint damage scale, combat | 0.05 |
| Joint damage scale, mining | 0.00115 |
| Instability added per melee hit | 0.05 x strike intensity |
| Instability added per mining swing | 0.05 |
| Heavy strike threshold | strike intensity at or above 0.8 |
| Structural weight in overall condition | 1.0 for every part |

### 16.1 Wear propagation

Wear on the contact part is `0.0001 x strike intensity x target hardness / (material durability x MQ multiplier)`, where the MQ multiplier is `1 + (MQ / MQ maximum) x the definition store's maximum durability multiplier from MQ`, and material durability is floored at 0.01. Instability multiplies that result.

Wear then spreads outward through the weapon's connection graph, at 0.3 to the power of the hop count. Parts one hop away take 30% of contact wear, two hops away 9%, three hops 2.7%, and propagation stops once the amount falls below 0.00000001.

Each part that crosses a condition tier boundary raises a durability threshold notice. A part that reaches zero durability is reported as spent.

### 16.2 Breakage mid-swing

If the weapon's root structural part reaches zero durability, the whole weapon is marked broken. This has immediate consequences:

- The current multi-target swing stops before resolving any remaining targets.
- The broken weapon is turned into scrap, marked destroyed, unhanded, and dropped on the floor.
- The floating text "Weapon shattered!" is shown at the attacker.
- Any subsequent attempt to swing fails the precondition check and shows "Weapon broken!" instead.

Target hardness for wear purposes is the defender's surface hardness, which resolves from the body material's structural strength (0.05 for flesh) and falls back to the creature's raw strength if the material cannot be resolved.

## 17. Stamina cost of fighting

| Value | Number |
| --- | --- |
| Player combat swing cost | 10.0 |
| Monster attack cost | 10.0 |
| Walking drain | 6.0 per second |
| Running drain | 20.0 per second |
| Mining drain | 3.0 per second |
| Run speed multiplier that classifies movement as running | 3.0 |
| Second Wind idle requirement | 2.5 s of no stamina-spending action |

Encumbrance raises drain. Running multiplies drain by `1 + carry ratio squared x 3`, walking by `1 + carry ratio squared`, mining by `1 + carry ratio x 0.5`.

### 17.1 Stamina zones

| Zone | Stamina ratio | Drain multiplier | Action damage multiplier | Move speed multiplier |
| --- | --- | --- | --- | --- |
| Fresh | above 0.60 | 1.0 | 1.00 | 1.00 |
| Winded | above 0.30 to 0.60 | 1.0 | 0.85 | 0.90 |
| Fatigued | above 0.10 to 0.30 | 1.2 | 0.65 | 0.75 |
| Spent | 0.10 and below | 1.5 | 0.40 | 0.60 |

### 17.2 Exhaustion debt and recovery

| Value | Number |
| --- | --- |
| Debt gained per unit drained while already Spent | 0.50 of that amount, capped at maximum stamina |
| Debt decay during regeneration | 50.0 per second |
| Maximum regeneration penalty from debt | 50% |
| Second Wind burst | 20% of maximum stamina |

Regeneration is an exponential approach: the per-second rate is the creature's peak regeneration scaled by the current deficit fraction, then multiplied by an encumbrance factor of `max(0.10, 1 / (1 + carry ratio))` and a debt factor of `1 - min(0.5, debt / maximum stamina)`. Reaching full stamina re-arms Second Wind. Second Wind only fires from the Fatigued or Spent zone and only once per recovery cycle.

## 18. Player feedback

### 18.1 Floating text

| Text | Lifetime | Trigger |
| --- | --- | --- |
| "Miss!" | 1.0 s | Pre-roll miss, or strike resolved with no contact |
| "Blocked!" | 1.0 s | Landed but all damage absorbed |
| "Hit! -N" | 1.2 s | Player hit a monster for N damage |
| "-N" | 1.2 s | Monster hit the player for N damage |
| "Severed!" | 1.3 s | Severing outcome with no damage number |
| "Killed!" | 1.3 s | Target died with no damage number |
| "<Part> severed!" | 1.5 s, drawn 20 pixels higher | Per severed limb |
| "Weapon broken!" | 1.0 s | Swing refused, or resolution found the weapon unusable |
| "Weapon shattered!" | 1.2 s | Weapon reduced to scrap by this swing |
| "Attacks weakened!" | 1.0 s | Swing started while in the Spent zone |
| "No weapon equipped" | 1.5 s | No weapon and no natural attack |

### 18.2 Sounds

| Event | Sounds played |
| --- | --- |
| Swing start | Player swing |
| Impact on any target | Weapon hit |
| Player hurts a monster | Weapon hit plus Monster damage |
| Monster hurts the player | Weapon hit plus Player damage |
| Miss | Weapon miss |
| Blocked | Weapon hit only |
| Footstep animation event | Player footstep |

### 18.3 Gore and physical reaction

| Effect | Rule |
| --- | --- |
| Knockback | 0.3 tiles along the attacker-to-defender direction, only on Damaged, Severed or Killed |
| Knockback side effect on monsters | Their attack cooldown is raised to at least 0.15 s |
| Blood burst | Queued on Damaged, Severed or Killed, scaled by damage against maximum health, using the species blood colour; a severing hit with no damage number still bursts with a value of 1.0 |
| Severed limb | Spawns a flying limb carrying its part type, mass, damage dealt, species, material, blood volume and blood colour, thrown along the attacker-to-defender direction |
| Bleeding trail | Driven by the creature's summed active bleed rate |

## 19. Non-creature targets

The same swing can also strike the world. Wall tiles, hovered doors and corpses are damaged at the moment the swing starts rather than at the contact frame, using a damage value of `character base damage x stamina action damage multiplier`.

Corpses can be attacked while they remain dead, active and carrying a death record. Damage to a corpse or any environmental target is first reduced by surface hardness: `effective damage = raw damage / (1 + surface hardness)`. Flesh has a structural strength of 0.05, so flesh targets lose about 5% of incoming damage to hardness.

Monsters attack locked doors in their path for `max(strength, 1.0) x blood strength multiplier` damage, on their normal attack cooldown, and pay the 10.0 stamina attack cost to do it. Unlocked closed doors are simply opened.

## 20. Edge cases

| Situation | Behaviour |
| --- | --- |
| Already severed part is hit again | No further wound is applied; the part reports its existing bleed rate |
| Part has zero mass, or damage is zero or negative | No wound applied |
| Weapon has no parts | Hit resolution fails with an error rather than producing a silent no-hit |
| Weapon reach resolves to zero or less | Hit resolution fails with an error |
| Whirl hits the same target twice in one spin | Prevented by the per-swing already-hit list |
| Defender on a different depth level or different dungeon | Filtered out before contact tests |
| Attacker's weapon breaks partway through a multi-target swing | Remaining targets are skipped |
| Creature with no body parts | Damage falls back to direct health subtraction and death at zero |
| Severance removes blood held in the limb | That blood volume is subtracted from the creature immediately |
| Non-armour worn items on a severed limb | Survive intact; armour becomes scrap at half mass |
| Armour layer coverage roll fails | The layer is bypassed entirely and takes no wear |
| Organ is already destroyed | It contributes no additional organ-destruction bleed on later hits |

## Gaps and inconsistencies

- The player's stamina-based damage multiplier (1.00 / 0.85 / 0.65 / 0.40 by zone) is only applied to wall, door and corpse damage. Creature combat damage comes from the weapon attack builder and is never multiplied by the stamina zone, so fatigue does not weaken the player's actual attacks against monsters. The "Attacks weakened!" message therefore overstates what happens.
- Body part transforms are never assigned anywhere in the game, so every part sits at vertical position zero. The vertical strike band and the defender's body band are consequently both centred on zero and sized by the single tallest part, not by a real skeleton. Height aiming and posture exist in the data model but every built-in swing passes neutral aim (0) and neutral posture (lift 0, scale 1), so the height system currently cannot cause a miss that plain geometry would not already cause.
- The bone damage modifier per weapon type (piercing 0.3, slashing 0.5, blunt 1.2) is declared but never read by any calculation. Bone tissue only affects whether a Bone-depth wound is downgraded to Flesh.
- Tissue depth is documented as "piercing increases depth, slashing and blunt decrease" but only the increase is implemented. The negative penetration modifiers for slashing and blunt never reduce depth; they only reduce the organ hit chance on the penetration path.
- The reported bleed rate change, including the 0.02 per newly destroyed organ, is used only for logging and readouts. Actual blood loss is recalculated from wound counters, so organ destruction contributes no ongoing bleeding at all.
- Hit zones (Upper, Middle, Lower) are fully implemented in hit-location selection but live combat always requests the Random zone, so the three narrowed zones never occur.
- Aimed strikes exist only as a debug HUD tool. The per-part aimed strike accuracy penalties authored in species data (for example Head 0.15, Hand 0.25, Finger 0.50, Eye 0.55) are loaded onto body parts and saved to disk but never read by the hit chance calculation, and the debug path does not apply them either.
- The severance bleed rates that make stumps dangerous are only defined in the species JSON files, which are not copied into the main game's output. In the main game every stump therefore falls back to the flat 0.05 litres per second, roughly 60 times lower than the authored orc head rate of 3.5. The combat test harness does copy that data, so the two environments bleed at very different rates.
- Severed-limb blood drain (15.0 seconds per litre, exhausted below 0.001 litres, exponential decay reaching about 95% drained over the full window) is implemented and wired to visuals, but the drained blood is subtracted from the creature at the moment of severance rather than over the drain window, so the drain curve is presentation only.
- Maximum health is always 100 for every creature, so the base health values authored per species (human 80, dwarf 100, orc 80, orc spider 140, orc boss 240) never take effect. Since displayed health is blood ratio multiplied by maximum health, all creatures read 0-100 regardless of species.
- Overall weapon condition is described as weighting structural parts 1.0, finishing 0.7 and augment 0.3, but the implementation returns 1.0 for every part, so all parts weigh equally.
- Continuous multi-hit, single-at-phase-start and single-at-phase-end hit policies are defined but unused by every built-in swing.
- Blunt wounds increment separate non-bleeding counters, yet the combined wound severity used for injury effects and organ rolls does not distinguish them. A creature with only blunt injuries suffers the full stat penalties of an equivalent bleeding wound.
- Whirl declares a 360 degree facing rotation over its spin phase, but the contact geometry uses a fixed 90 degree half angle shared with all other swings, so the arc value in the geometry does not describe the whirl's actual sweep.
