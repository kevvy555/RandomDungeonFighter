# Creature Anatomy and Injury

Every creature in Random Dungeon Fighter is a physical assembly of body parts with real dimensions, real mass and real internal organs. Nothing about a creature's durability is authored as a hit point total. A creature's size determines its mass, its mass determines how much blood it holds, and its blood is the only thing standing between it and death. Wounds are counted per body part, bleeding is the sum of every open wound, and limbs come off when a single blow overwhelms the mass holding them on. This document describes that model and every number that drives it.

Conventions used throughout: one tile is 0.5 metres, one voxel is 0.125 cubic metres, blood volume is 0.07 litres per kilogram of body mass, bleeding is measured in litres per second, and the game clock runs at 10 game seconds per real second. MQ is Material Quality (0-100) and AQ is Assembly Quality (0-100).

## 1. The body part model

### 1.1 What a part is

Each body part carries the following authored or derived properties.

| Property | Meaning |
| --- | --- |
| Part type | Its anatomical role, from the fixed list in section 1.2 |
| Width, height, depth | Real dimensions in metres |
| Volume | Width x height x depth, in cubic metres |
| Material | Body material, flesh for every current species |
| Mass | Material density x volume, in kilograms |
| Blood volume | Mass x 0.07 litres |
| Tissue layers | Any combination of skin, flesh and bone |
| Bleed rate multiplier | Scales all bleeding from this part |
| Side index | 0-based side identifier used to pair left and right |
| Joint type | How the part attaches; defaults to fixed |
| Can regenerate | Defaults to true |
| Aimed strike penalty | Authored accuracy penalty for aiming at this part |
| Sprite path template | Optional per-part sprite override |

Flesh has a density of 1050 kilograms per cubic metre, a structural strength of 0.05 and a durability of 0.1.

### 1.2 Part types and hierarchy

The skeleton is a strict tree rooted at the torso. Severing a part detaches everything below it.

| Part type | Attaches to |
| --- | --- |
| Torso | nothing (root) |
| Head | Torso |
| Shoulder | Torso |
| UpperLeg | Torso |
| Tail | Torso |
| Wing | Torso |
| UpperArm | Shoulder |
| LowerArm | UpperArm |
| Hand | LowerArm |
| Finger | Hand |
| LowerLeg | UpperLeg |
| Foot | LowerLeg |
| Toe | Foot |
| Ear | Head |
| Eye | Head |
| Nose | Head |
| Antenna | Head |
| Mandible | Head |

Organ part types (Brain, Heart, Lung and others) sit outside this tree and are attached directly to a containing part instead.

### 1.3 Severability and coverage

| Rule | Detail |
| --- | --- |
| Organs can be severed | Never |
| Torso can be severed | Never |
| All other parts | Severable |
| Organs can be directly hit | Never; only reached through an organ roll |
| Hit selection weight | The part's volume, or 0.001 if the volume is zero |
| Severed parts | Excluded from hit selection and from the body's vertical extent |

Coverage in this game is a property of worn armour rather than of the body. Each armour row declares which body part it covers and a coverage percentage, and that percentage is rolled per hit: a failed roll means the strike slips past that layer entirely.

Wear capability is authored per part type. The humanoid layout is:

| Part | Can wear | Can hold | Wear slots | Ring slots |
| --- | --- | --- | --- | --- |
| Head | yes | no | 3 | 0 |
| Torso | yes | no | 6 | 0 |
| UpperArm | yes | no | 2 | 0 |
| LowerArm | yes | no | 2 | 0 |
| Hand | yes | yes | 2 | 0 |
| Finger | yes | no | 1 | 1 |
| UpperLeg | yes | no | 3 | 0 |
| LowerLeg | yes | no | 3 | 0 |
| Foot | yes | no | 2 | 0 |

Shoulders, and all face and extremity sub-parts, cannot wear anything.

### 1.4 How a body is generated

Bodies are built procedurally from the species template with a seed, so the same seed always produces the same individual.

1. A target total height is rolled uniformly between the species minimum and maximum total height.
2. A reference height is computed as the sum of the mid-point heights of one instance of each top-level part slot.
3. A single uniform scale factor is derived as target height divided by that reference height.
4. For each slot, an instance count is rolled between the slot minimum and maximum, then each instance rolls its own width, height and depth uniformly between the slot minimum and maximum, and all three are multiplied by the scale factor.
5. Sub-parts reuse the parent's scale factor rather than deriving their own.
6. Organs are created last, as fixed 0.05 by 0.05 by 0.05 metre cubes, and are linked to the first matching container part.

Side index assignment: a top-level slot's instances are numbered 0, 1, 2 and so on. A sub-part slot with exactly two instances numbers them 0 and 1 so left and right are distinguishable, and any other sub-part count inherits the parent's side index, so all five fingers of one hand share that hand's side.

Worked example for a human at the 1.75 metre midpoint, using mid-range dimension rolls. The reference height sums to 2.6865 metres, giving a scale factor of about 0.651 and therefore a volume factor of about 0.276.

| Part | Count | Mass each (kg) | Mass total (kg) |
| --- | --- | --- | --- |
| Head | 1 | 2.53 | 2.53 |
| Torso | 1 | 17.02 | 17.02 |
| Shoulder | 2 | 0.16 | 0.31 |
| UpperArm | 2 | 1.04 | 2.09 |
| LowerArm | 2 | 0.45 | 0.89 |
| Hand | 2 | 0.07 | 0.14 |
| Finger | 10 | 0.002 | 0.02 |
| UpperLeg | 2 | 2.80 | 5.61 |
| LowerLeg | 2 | 1.57 | 3.13 |
| Foot | 2 | 0.23 | 0.46 |
| Toe | 10 | 0.005 | 0.05 |
| Eye | 2 | 0.004 | 0.01 |
| Ear | 2 | 0.008 | 0.02 |
| Nose | 1 | 0.010 | 0.01 |
| Brain, Heart, Lung x2 | 4 | 0.131 | 0.53 |
| Total | | | about 32.8 |

That total mass gives roughly 2.30 litres of blood for a mid-size human.

## 2. Organs

Organs are body parts with no external presence. They are never hit directly, cannot be severed, and never bleed on their own.

| Property | Value |
| --- | --- |
| Dimensions | 0.05 x 0.05 x 0.05 metres, not scaled by body size |
| Volume | 0.000125 cubic metres |
| Mass in flesh | 0.13125 kg |
| Blood volume | 0.0091875 litres |
| Bleed rate multiplier | 0.0 |
| Can regenerate | No |
| Organ health | 1.0 at creation, 0.0 when destroyed |

Each organ definition declares its type, how many instances exist, which part contains it, whether it is vital, an optional death countdown in game seconds, and a failure threshold. Full per-species organ tables appear in the Species and Bestiary document; the shared pattern is one brain in the head with a 0.35 failure threshold and no countdown, one heart in the torso with a countdown, and two lungs in the torso with a longer countdown.

Because organs are only ever placed in the first matching container, a two-headed creature carries all of its brains in its first head.

## 3. Blood volume and derived health

| Rule | Value |
| --- | --- |
| Total blood volume | Total body mass, including organs, x 0.07 litres per kg |
| Current volume at creation | Full |
| Blood ratio | Current volume divided by total volume |
| Lethal loss | Current volume at or below 0.0 litres |
| Displayed health | Blood ratio x maximum health |
| Maximum health | 100 for every creature |

There is no separate health pool, no damage number subtracted from health, and no healing item that restores health directly. A creature at 60% blood displays 60 health. Blood is recalculated whenever the body part list changes, which resets current volume to full, so equipping or regenerating body parts fully restores a creature.

Severance also removes blood physically: the total blood held by every part in the detached chain is subtracted from the creature's current volume at the moment the limb comes off.

## 4. The wound model

### 4.1 Wound counters

Wounds do not escalate. Each qualifying hit adds one to a counter on the struck part, and the part reports the worst counter it holds.

| Counter | Bleeds | Notes |
| --- | --- | --- |
| Scratch count | No | Purely cosmetic |
| Cut count | Yes | 0.003 litres per second each |
| Deep wound count | Yes | 0.015 litres per second each |
| Blunt cut count | No | Bruise equivalent of a cut |
| Blunt deep wound count | No | Bruise equivalent of a deep wound |
| Severed flag | Yes | Stump rate, see section 5 |

Reported severity resolves in this order: severed, then deep wound (either kind), then cut (either kind), then scratch, then none. Blunt injuries therefore count fully towards stat penalties and organ rolls even though they cause no bleeding.

### 4.2 Wound classification

Classification compares post-armour damage against the mass of the struck part, so identical damage produces very different wounds on a torso and on a finger.

| Damage as a fraction of part mass | Result |
| --- | --- |
| Below 0.10 | Scratch |
| 0.10 to below 0.30 | Cut |
| 0.30 up to the sever threshold | Deep wound |
| At or above the sever threshold | Severed |

The sever threshold is 2.00 times part mass, scaled by weapon type: slashing 1.0 (threshold 2.00), piercing 1.5 (threshold 3.00), blunt 3.0 (threshold 6.00).

No wound is applied when the part is already severed, when the part has zero mass, or when the damage is zero or negative.

### 4.3 Wound depth

Depth is a separate axis from wound class. It determines whether the strike reached only skin, went into flesh, hit bone, or penetrated far enough to threaten an organ.

| Wound class | Base depth |
| --- | --- |
| None | None |
| Scratch | Surface |
| Cut | Flesh |
| Deep wound | Bone |
| Severed | Organ reach |

A piercing weapon (penetration modifier +0.6, above the +0.3 upgrade line) raises the depth one level unless it is already at organ reach. A depth of Bone falls back to Flesh when the struck part contains no bone tissue, which applies to eyes (flesh only) and to ears and noses (skin and flesh).

Only the Head and Torso contain organs, so only they can suffer organ damage. Reaching an organ happens by one of three routes:

| Route | Requirement | Chance |
| --- | --- | --- |
| Decapitation | Head classified as severed | Brain set to 0 health outright |
| Blunt transmission | Deep wound on Head or Torso | 30% |
| Blunt transmission | Severed classification on Head or Torso | 60% |
| Penetration | Depth is organ reach, Head or Torso | 0.68 piercing, 0.44 slashing, 0.38 blunt |

Organ health lost per hit is `clamp(0.5 x severity scalar + 0.5 x depth scalar, 0.02, 1.0)`, where the severity scalar is 0.1 for a scratch, 0.3 for a cut, 0.7 for a deep wound and 1.0 for a severing hit, and the depth scalar is the damage-to-mass ratio remapped from the 0.10 to 2.00 band onto 0 to 1.

### 4.4 Wound size

There is no separate wound size or wound area value. Effective severity is carried entirely by the damage-to-mass ratio, the wound class, and the depth. The mass of the struck part is what makes a wound large or small in practice.

## 5. Bleeding

### 5.1 Rate calculation

Each part computes its own rate every tick, and the creature's bleeding is the sum across all parts.

`part rate = (severance rate if severed, else 0 + cut count x 0.003 + deep wound count x 0.015) x part bleed rate multiplier`

| Term | Value |
| --- | --- |
| Cut contribution | 0.003 litres per second per cut |
| Deep wound contribution | 0.015 litres per second per deep wound |
| Blunt wound contribution | 0.000 |
| Scratch contribution | 0.000 |
| Stump rate with species data | The authored severance rate for that part type |
| Stump rate without species data | 0.05 litres per second |

Wounds stack linearly and without limit: three cuts and two deep wounds on one part produce 0.009 plus 0.030, or 0.039 litres per second before the multiplier. A stump keeps whatever cuts and deep wounds it already carried, added on top of the stump rate.

### 5.2 Bleed rate multipliers by part

Authored per species. Human values, which the other humanoids follow closely:

| Part | Multiplier |
| --- | --- |
| Head | 1.5 |
| Torso | 1.5 (dwarf, orc, orc boss and orc spider use 1.8; elf uses 1.3) |
| Shoulder | 0.8 |
| UpperArm | 1.2 |
| LowerArm | 1.0 |
| Hand | 0.5 |
| Finger | 0.1 |
| UpperLeg | 2.0 |
| LowerLeg | 1.8 |
| Foot | 0.5 |
| Toe | 0.05 |
| Eye | 0.2 |
| Ear | 0.3 |
| Nose | 0.4 |
| Any organ | 0.0 |

Dwarf, orc, orc boss and orc spider raise legs to 2.2 upper and 2.0 lower, shoulders to 0.9, upper arms to 1.4, lower arms to 1.2, hands and feet to 0.6, and fingers and toes to 0.12 and 0.06. The elf lowers arms and legs relative to human: upper arm 1.0, lower arm 0.8, hand 0.4, upper leg 1.8, lower leg 1.5, foot 0.4, finger 0.08, toe 0.04, shoulder 0.7.

### 5.3 Authored stump rates

These rates only exist in the species data files.

| Part | Human stump rate | Orc stump rate |
| --- | --- | --- |
| Head | 3.0 | 3.5 |
| UpperArm | 2.5 | 2.8 |
| LowerArm | 2.0 | 2.2 |
| Hand | 1.5 | 1.8 |
| Finger | 0.3 | 0.4 |
| UpperLeg | 3.5 | 4.0 |
| LowerLeg | 2.8 | 3.2 |
| Foot | 1.5 | 1.8 |
| Toe | 0.2 | not authored |
| Ear | 0.5 | 0.6 |
| Nose | 0.8 | not authored |
| Eye | 0.4 | 0.5 |

A severed human upper leg at 3.5 litres per second multiplied by the 2.0 leg multiplier drains 7.0 litres per second, which empties a mid-size human's 2.3 litres in about a third of a second. The 0.05 fallback rate multiplied by 2.0 drains 0.1 litres per second instead, which takes 23 seconds. Which of those applies depends on whether the species data files are present, and in the main game they are not (see the Gaps section).

### 5.4 Clotting and healing

There is no clotting. Wounds never close, wound counters never decrease over time, and bleed rate never falls on its own. Once a creature is cut it bleeds at that rate until it dies or the wound counters are cleared by a body rebuild.

Health regeneration is authored per species (0.3 to 1.0 points per second) but because health is derived from blood, and blood is not regenerated by that value, health regeneration has no effect on a creature with body parts.

### 5.5 Severed limbs on the floor

A limb lying on the ground drains its own blood into a growing pool.

| Value | Number |
| --- | --- |
| Drain duration basis | 15.0 seconds per litre held |
| Decay shape | Exponential, with a constant chosen so about 95% drains over the full window |
| Exhausted below | 0.001 litres |
| Species drain rate multiplier | 1.0 by default |

## 6. Limb loss

### 6.1 The severance cascade

When a part is severed the game runs five steps.

1. Resolve the detached chain: the severed part plus every descendant part on the same side that is not already severed or an organ. A severed upper arm therefore takes the lower arm, hand and all fingers with it.
2. Detach worn items from every part in the chain. Armour becomes scrap at half mass. Non-armour items such as rings and amulets survive intact.
3. Destroy every organ contained in any detached part, setting organ health to 0.
4. Commit the species stump bleed rate onto the severed part, or 0 if no species rate exists.
5. Subtract the blood held by the entire detached chain from the creature's current volume, then place a single physical object on the floor carrying the combined mass.

The detached object is named from the species limb groups when the whole group came off:

| Group | Root part | Includes | Display name |
| --- | --- | --- | --- |
| full_arm | UpperArm | UpperArm, LowerArm, Hand, Finger | Severed Full Arm |
| partial_arm | LowerArm | LowerArm, Hand, Finger | Severed Part Arm |
| hand | Hand | Hand, Finger | Severed Hand |
| full_leg | UpperLeg | UpperLeg, LowerLeg, Foot, Toe | Severed Full Leg |
| partial_leg | LowerLeg | LowerLeg, Foot, Toe | Severed Part Leg |
| foot | Foot | Foot, Toe | Severed Foot |

Anything else is named "Severed <part type>".

### 6.2 What a lost limb costs

Limb loss is expressed entirely through the injury effect rules, which apply multiplicative penalties. The generic rule set used by all species is:

| Part | Minimum severity | Stat affected | Multiplier | Applies per part | Special effect |
| --- | --- | --- | --- | --- | --- |
| UpperLeg | Cut | Speed | 0.70 | yes | - |
| LowerLeg | Cut | Speed | 0.75 | yes | - |
| UpperLeg | Severed | Speed | 0.10 | once | Cannot walk |
| UpperArm | Cut | Strength | 0.75 | yes | - |
| UpperArm | Cut | Attack speed | 0.80 | yes | - |
| LowerArm | Cut | Strength | 0.80 | yes | - |
| LowerArm | Cut | Attack speed | 0.85 | yes | - |
| Hand | Deep wound | Accuracy | 0.70 | yes | - |
| Hand | Severed | Accuracy | 0.10 | once | Drop held item |
| Eye | Deep wound | Accuracy | 0.80 | yes | - |
| Eye | Deep wound | Awareness | 0.85 | yes | - |
| Ear | Severed | Awareness | 0.90 | yes | - |

On top of the rules, losing every eye forces the accuracy multiplier to 0.10 outright.

Because severed counts as at or above every lower severity, a severed upper leg triggers both the 0.70 cut rule and the 0.10 severed rule, giving 0.07 speed, and a creature with both upper legs gone reaches 0.049. Every rule marked "applies per part" compounds once for each qualifying part, so two cut thighs give 0.49 speed and four cut thighs on an orc spider give 0.2401.

### 6.3 Abilities removed

| Special effect | Consequence |
| --- | --- |
| Cannot walk | Declared when an upper leg is severed |
| Drop held item | Declared when a hand is severed |

Both are recorded on the creature's injury state. Neither is currently read by movement or by inventory handling, so in practice a creature with a severed leg still walks at its heavily reduced speed and a creature with a severed hand keeps holding its weapon.

### 6.4 Where the multipliers land

| Multiplier | Consumer |
| --- | --- |
| Speed | Monster movement speed |
| Strength | Weapon raw damage, weapon strike intensity, effective strength in the handling check |
| Accuracy | Final hit chance |
| Attack speed | Swing clip duration and post-swing recovery, floored at 0.1 |
| Awareness | Monster vision range |

## 7. Death conditions

There are four ways for a creature to die.

| Condition | Trigger | Timing |
| --- | --- | --- |
| Blood loss | Current blood volume reaches 0.0 litres | Immediate, on the next bleed tick |
| Decapitation | Head severed, or a strike classified as severing the head | Immediate |
| Vital organ failure with no countdown | Every organ of a vital type becomes non-viable | Immediate |
| Vital organ failure with a countdown | Every organ of a vital type becomes non-viable | After the countdown, in game seconds |

An organ is non-viable when its failure threshold is above zero and organ health is at or below that threshold, or when the threshold is zero and organ health has reached zero. With the standard brain threshold of 0.35, a brain reduced to 0.35 health or lower is fatal even though it is not destroyed. Hearts and lungs use a threshold of 0, so they must be fully destroyed.

Because the rule requires every organ of that type to fail, a two-lung creature survives one destroyed lung, and the orc spider with two brains, two hearts and four lungs must lose all instances of a type before that type kills it.

### 7.1 Death timers

| Species | Heart countdown | Lung countdown | Brain countdown |
| --- | --- | --- | --- |
| Human | 300 game seconds (30 real seconds) | 600 game seconds (60 real) | none, instant |
| Elf | 300 (30 real) | 600 (60 real) | none, instant |
| Dwarf | 300 (30 real) | 600 (60 real) | none, instant |
| Orc | 240 (24 real) | 480 (48 real) | none, instant |
| Orc Boss | 360 (36 real) | 720 (72 real) | none, instant |
| Orc Spider | 240 (24 real) | 480 (48 real) | none, instant |

Multiple failures run independent concurrent timers, and the first to expire kills the creature; the remainder are cleared on death. Timers can be paused and resumed. A creature with a destroyed heart and destroyed lungs therefore dies on the heart timer.

Brain destruction is expressed as an already-expired timer, so it resolves as instant death in the same pass.

### 7.2 What death does

| Effect | Detail |
| --- | --- |
| Marked dead | Yes, with a recorded cause of death string |
| Orientation | Prone or supine, chosen with an even split |
| Direct health | Forced to 0 |
| Body | Remains in the world as a corpse |
| Active death timers | Cleared |

Recorded causes seen in play include "Head severed", "Blood loss", the specific organ failure text, and "Killed by <attacker name>".

## 8. Corpses

### 8.1 Corpse state

A corpse is the same physical body, still carrying all its wound counters, worn items and remaining blood. Corpses can be attacked while they remain dead, active and carrying a death record. Damage to a corpse is reduced by surface hardness: effective damage is raw damage divided by (1 + surface hardness). Flesh contributes a hardness of 0.05, so about 5% of incoming damage is lost.

Corpses occupy space. Bodies stack up to 3 high on a single tile; a fourth corpse slides to a neighbouring tile. A stack of 2 or more blocks line of sight, which means piled bodies genuinely obstruct both attacks and vision.

### 8.2 Decay

| Stage | Reached after |
| --- | --- |
| Fresh | On death |
| Rotten | 3 game days after death |
| Skeleton | 60 game days after death |

Decay is controlled by a global switch which is off by default, so in normal play corpses never rot and remain fresh indefinitely. When enabled, decay advances on the game clock: 3 game days is 72 game hours, which at 10 game seconds per real second is about 7.2 real hours.

### 8.3 Cleanup and drops

| Rule | Detail |
| --- | --- |
| Despawn | Corpses are not removed on a timer |
| Destroyed corpse | Removed from the world when its body is destroyed by further damage |
| Worn armour on a destroyed layer | Becomes scrap and drops to the floor |
| Loose scrap on the floor | Cleaned up when the level unloads |
| Boss corpses | Additionally carry generated ingot reward chunks |

## 9. Blood ratio feedback into attributes

Blood ratio is not just a health readout. It scales two derived multipliers, both equal to the ratio itself.

| Multiplier | Value | Consumer |
| --- | --- | --- |
| Blood strength multiplier | Blood ratio | Effective strength in the hit chance handling check; monster door-breaking damage |
| Blood speed multiplier | Blood ratio | Intended movement scaling |

The practical consequence for combat is a compounding death spiral: bleeding lowers blood ratio, which lowers effective strength, which lowers the handling ratio, which lowers hit chance. A creature at 40% blood controls its weapon as if it had 40% of its strength.

Combining blood ratio with injury multipliers, a creature that has lost a lot of blood and both thighs is slow, weak, inaccurate and slow to swing, all at once, with every factor multiplying.

## Gaps and inconsistencies

- Maximum health is hard-coded to 100 for every creature, so the per-species base health values (human 80, elf 70, dwarf 100, orc 80, orc spider 140, orc boss 240) never take effect. Displayed health is always blood ratio scaled to 0-100 regardless of species.
- Health regeneration per second is authored per species (0.3 to 1.0) but health is derived from blood, and nothing regenerates blood, so health regeneration is inert for any creature with body parts.
- There is no clotting, wound closure, bandaging or bleed decay of any kind. Bleeding is permanent until death.
- Severance marks only the root part as severed. The rest of the detached chain (for example the lower arm, hand and fingers that came off with an upper arm) keeps its unsevered flag and stays in the body part list. Those parts remain eligible hit targets, still contribute to the body's vertical extent, and still count towards injury effect rules, even though they are physically lying on the floor.
- The Cannot walk and Drop held item special effects are produced by the injury system but never consumed by movement or inventory. A creature with a severed leg still moves at 7% speed instead of stopping, and a creature with a severed hand keeps its weapon.
- The blood speed multiplier is exposed as blood ratio but is not applied to any movement calculation, so blood loss slows creatures only indirectly through injury rules, not through the intended blood-based scaling.
- Severed-limb blood drain is a presentation system only. The blood held in a detached limb is removed from the creature instantly at the moment of severance, so the 15 seconds per litre exponential drain describes how the floor pool grows, not any gameplay effect.
- The bleed rate change reported per hit, including a 0.02 contribution for each newly destroyed organ, is informational. Actual bleeding is recomputed from wound counters, so destroyed organs contribute no bleeding at all.
- Severance stump bleed rates and aimed strike penalties are only present in the species data files, which are not deployed with the main game. In the main game every stump falls back to 0.05 litres per second, roughly 60 to 80 times lower than the authored rates, which makes limb loss dramatically less lethal than the data intends. The combat test harness does deploy these files, so the two environments behave very differently.
- Aimed strike penalties (Head 0.15, UpperArm 0.10, LowerArm 0.15, Hand 0.25, Finger 0.50, UpperLeg 0.10, LowerLeg 0.15, Foot 0.25, Toe 0.50, Eye 0.55, Ear 0.40, Nose 0.35, Torso 0.0) are loaded onto body parts and saved to disk but never read by any hit chance calculation. Aimed strikes themselves are only reachable through a debug tool, which does not apply the penalty either.
- Body part positions are never assigned, so every part sits at vertical position zero. The body's vertical extent for reach checks is therefore derived from the single tallest part rather than from a stacked skeleton, and a creature's real head height is never used.
- Blunt wounds are tracked in separate non-bleeding counters, but the combined severity used for injury effects, organ rolls and death checks does not distinguish them. A purely blunt injury inflicts the full stat penalties of an equivalent bleeding wound.
- Joint types and joint rotation constraints are authored in the species data files (ball socket, hinge, minimum, maximum and rest rotations per part) but every generated part uses the default fixed joint, and no rotation limit is applied anywhere.
- Organs are always placed in the first matching container part. On the orc spider, both brains sit in the first head, so severing that head destroys the entire brain group and kills the creature, while the second head contains nothing.
- Organ size is a fixed 0.05 metre cube regardless of species and body size, so an orc boss brain has the same mass and blood content as a dwarf brain.
- The proportional scaling scheme divides all three dimensions by the sum of every slot's mid height, which produces low body masses: a 1.75 metre human comes out at about 33 kg and 2.3 litres of blood, against a realistic 70 kg and 5 litres. All wound thresholds are relative to part mass, so this is internally consistent, but absolute blood figures are about half of realistic.
- Body parts declare a can-regenerate flag, defaulting to true for external parts and false for organs, but nothing regenerates.
- Corpse rotting is disabled by default, so the 3 game day and 60 game day decay stages are unreachable in normal play. The recorded time of death is also not written when a creature dies, which means decay would compute its age from an unset value even if rotting were switched on.
- The tail, wing, antenna and mandible part types exist in the hierarchy but no species defines any of them.
- Armour coverage percentage acts as a per-hit bypass roll rather than as a spatial coverage area, so a 60% coverage plate is bypassed entirely on 40% of hits rather than protecting 60% of the part's surface.
