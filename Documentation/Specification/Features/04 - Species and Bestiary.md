# Species and Bestiary

Random Dungeon Fighter defines six species. Each one is a complete physical template: a set of body part slots with dimension ranges, a list of internal organs, a total height range, a combat profile, and a spawn profile. Bodies are generated procedurally from these templates, so no two individuals of a species are identical, and mass, blood volume and every wound threshold follow from the rolled dimensions rather than from authored numbers. Only one species currently appears in normal play. This document lists all six in full, states which of them actually spawn, and identifies the places where the same species is described twice with different numbers.

Conventions used throughout: one tile is 0.5 metres, one voxel is 0.125 cubic metres, blood volume is 0.07 litres per kilogram of body mass, bleeding is measured in litres per second, and the game clock runs at 10 game seconds per real second. MQ is Material Quality (0-100) and AQ is Assembly Quality (0-100). All body material is flesh, at a density of 1050 kilograms per cubic metre, a structural strength of 0.05 and a durability of 0.1.

## 1. Roster overview

| Species | Display name | Height range (m) | Spawn chance weight | Max per level | Minimum depth | Appears in normal play |
| --- | --- | --- | --- | --- | --- | --- |
| Human | Human | 1.6 to 1.9 | 0.0 | 20 | 0 | No, player only |
| Elf | Elf | 1.7 to 2.1 | 0.0 | 15 | 0 | No |
| Dwarf | Dwarf | 0.9 to 1.3 | 0.0 | 20 | 0 | No |
| Orc | Orc | 1.7 to 2.2 | 0.9 | 15 | 0 | Yes, the only randomly spawned monster |
| Orc Boss | Orc Boss | 4.125 to 4.75 | 0.0 | 1 | 0 | Yes, but only through explicit boss placement |
| Orc Spider | Orc Spider | 1.7 to 2.2 | 0.0 | 5 | 0 | No |

A spawn chance of 0.0 excludes a species from the random spawn pool entirely. The pool is weighted by spawn chance, so with only the orc eligible, every randomly placed monster is an orc. The orc boss is placed directly into the designated boss room rather than through the pool. Humans are used as the player's default species.

## 2. How derived values follow from the template

Because nothing is authored as a final number, the same three-step derivation applies to every species.

1. A total height is rolled uniformly between the species minimum and maximum.
2. A reference height is computed as the sum of the mid-point heights of one instance of each top-level part slot. Instance counts do not affect this sum, so a four-legged species uses the same reference as a two-legged one.
3. A single scale factor of target height divided by reference height multiplies all three dimensions of every part, including sub-parts.

Mass is then dimensions multiplied by flesh density, and blood volume is total mass multiplied by 0.07 litres per kilogram.

| Species | Reference height (m) | Height at midpoint (m) | Scale factor | Volume factor |
| --- | --- | --- | --- | --- |
| Human | 2.6865 | 1.75 | 0.651 | 0.276 |
| Elf | 2.6825 | 1.90 | 0.708 | 0.355 |
| Dwarf | 1.8775 | 1.10 | 0.586 | 0.201 |
| Orc | 2.5600 | 1.95 | 0.762 | 0.442 |
| Orc Boss | 3.2150 | 4.4375 | 1.380 | 2.629 |
| Orc Spider | 2.6500 | 1.95 | 0.736 | 0.398 |

Resulting body mass and blood volume at mid-range rolls:

| Species | Body mass (kg) | Blood volume (litres) |
| --- | --- | --- |
| Human | about 32.8 | about 2.30 |
| Elf | about 25.1 | about 1.75 |
| Dwarf | about 28.2 | about 1.98 |
| Orc | about 80.2 | about 5.61 |
| Orc Boss | about 937 | about 65.6 |
| Orc Spider | about 123 | about 8.61 |

Every organ is a fixed 0.05 metre cube regardless of species, giving 0.13125 kilograms and 0.0091875 litres of blood each.

## 3. Human

The baseline humanoid: balanced proportions, no exaggerated features. Used as the player species.

### 3.1 Attributes and spawn profile

| Value | Number |
| --- | --- |
| Base stat minimum | 1000 |
| Base stat maximum | 1020 |
| Stat scaling per depth level | 0.5 |
| Base stamina | 1000.0 |
| Stamina regeneration | 10.0 per second |
| Base health | 80.0 |
| Health regeneration | 0.5 per second |
| Movement speed | 3.0 tiles per second |
| Collision radius | 0.4 tiles |

Strength, dexterity and intelligence are each rolled independently in the range from base stat minimum to base stat maximum, both shifted upward by depth level multiplied by the stat scale.

### 3.2 Combat profile

| Value | Number |
| --- | --- |
| Base damage | 8.0 |
| Attack cooldown | 1.1 s |
| Attack range | 1.5 tiles |
| Vision range | 40 tiles |
| Vision arc | 120 degrees |
| Loot material | Meat |
| Loot count | 1 |

### 3.3 Body part slots

Dimension ranges are in metres before the scale factor is applied.

| Part | Count | Width min-max | Height min-max | Depth min-max | Bleed multiplier | Tissues |
| --- | --- | --- | --- | --- | --- | --- |
| Head | 1 | 0.17 - 0.22 | 0.21 - 0.26 | 0.17 - 0.21 | 1.5 | skin, flesh, bone |
| Torso | 1 | 0.35 - 0.50 | 0.50 - 0.65 | 0.20 - 0.28 | 1.5 | skin, flesh, bone |
| Shoulder | 2 | 0.100 - 0.115 | 0.035 - 0.058 | 0.100 - 0.115 | 0.8 | skin, flesh, bone |
| UpperArm | 2 | 0.12 | 0.25 | 0.12 | 1.2 | skin, flesh, bone |
| LowerArm | 2 | 0.08 | 0.24 | 0.08 | 1.0 | skin, flesh, bone |
| Hand | 2 | 0.08 | 0.10 | 0.02 - 0.04 | 0.5 | skin, flesh, bone |
| Finger | 5 per hand | 0.01 | 0.08 | 0.01 | 0.1 | skin, flesh, bone |
| UpperLeg | 2 | 0.14 | 0.60 | 0.09 - 0.14 | 2.0 | skin, flesh, bone |
| LowerLeg | 2 | 0.10 | 0.60 | 0.07 - 0.11 | 1.8 | skin, flesh, bone |
| Foot | 2 | 0.10 | 0.04 | 0.20 | 0.5 | skin, flesh, bone |
| Toe | 5 per foot | 0.01 - 0.02 | 0.03 - 0.05 | 0.02 - 0.04 | 0.05 | skin, flesh, bone |
| Eye | 2 per head | 0.02 - 0.03 | 0.02 - 0.03 | 0.020 - 0.025 | 0.2 | flesh |
| Ear | 2 per head | 0.02 - 0.04 | 0.05 - 0.07 | 0.01 - 0.02 | 0.3 | skin, flesh |
| Nose | 1 per head | 0.02 - 0.04 | 0.03 - 0.05 | 0.02 - 0.04 | 0.4 | skin, flesh |

Total part count: 33 external parts plus 4 organs.

### 3.4 Organs

| Organ | Count | Contained in | Vital | Failure threshold | Death countdown |
| --- | --- | --- | --- | --- | --- |
| Brain | 1 | Head | yes | 0.35 | none, instant death |
| Heart | 1 | Torso | yes | 0.0 | 300 game seconds (30 real) |
| Lung | 2 | Torso | yes | 0.0 | 600 game seconds (60 real) |

### 3.5 Natural weapons and armour

Humans have no natural weapons and no natural armour. Unarmed strikes use the generic fallback values of 0.6 kilograms and 0.0004 cubic metres of contact volume. All protection comes from worn items.

## 4. Elf

Tall and slender: narrow torso, long thin limbs, small delicate hands and feet, tall pointed ears.

### 4.1 Attributes and spawn profile

| Value | Number |
| --- | --- |
| Base stat minimum | 100 |
| Base stat maximum | 120 |
| Stat scaling per depth level | 0.6 |
| Base stamina | 900.0 |
| Stamina regeneration | 6.0 per second |
| Base health | 70.0 |
| Health regeneration | 0.3 per second |
| Movement speed | 3.5 tiles per second |
| Collision radius | 0.35 tiles |

### 4.2 Combat profile

| Value | Number |
| --- | --- |
| Base damage | 7.0 |
| Attack cooldown | 0.9 s |
| Attack range | 1.5 tiles |
| Vision range | 45 tiles |
| Vision arc | 140 degrees |
| Loot material | Meat |
| Loot count | 1 |

### 4.3 Body part slots

| Part | Count | Width min-max | Height min-max | Depth min-max | Bleed multiplier | Tissues |
| --- | --- | --- | --- | --- | --- | --- |
| Head | 1 | 0.14 - 0.18 | 0.22 - 0.28 | 0.14 - 0.17 | 1.5 | skin, flesh, bone |
| Torso | 1 | 0.28 - 0.40 | 0.55 - 0.72 | 0.16 - 0.22 | 1.3 | skin, flesh, bone |
| Shoulder | 2 | 0.05 - 0.08 | 0.030 - 0.045 | 0.05 - 0.08 | 0.7 | skin, flesh, bone |
| UpperArm | 2 | 0.04 - 0.07 | 0.30 - 0.40 | 0.04 - 0.07 | 1.0 | skin, flesh, bone |
| LowerArm | 2 | 0.035 - 0.06 | 0.28 - 0.36 | 0.035 - 0.06 | 0.8 | skin, flesh, bone |
| Hand | 2 | 0.05 - 0.08 | 0.09 - 0.12 | 0.015 - 0.03 | 0.4 | skin, flesh, bone |
| Finger | 5 per hand | 0.008 - 0.015 | 0.07 - 0.10 | 0.008 - 0.015 | 0.08 | skin, flesh, bone |
| UpperLeg | 2 | 0.07 - 0.11 | 0.42 - 0.55 | 0.07 - 0.11 | 1.8 | skin, flesh, bone |
| LowerLeg | 2 | 0.05 - 0.09 | 0.40 - 0.50 | 0.05 - 0.09 | 1.5 | skin, flesh, bone |
| Foot | 2 | 0.06 - 0.09 | 0.04 - 0.06 | 0.20 - 0.26 | 0.4 | skin, flesh, bone |
| Toe | 5 per foot | 0.008 - 0.015 | 0.025 - 0.04 | 0.015 - 0.03 | 0.04 | skin, flesh, bone |
| Eye | 2 per head | 0.02 - 0.03 | 0.02 - 0.03 | 0.020 - 0.025 | 0.2 | flesh |
| Ear | 2 per head | 0.02 - 0.04 | 0.08 - 0.12 | 0.01 - 0.02 | 0.3 | skin, flesh |
| Nose | 1 per head | 0.02 - 0.04 | 0.03 - 0.05 | 0.02 - 0.04 | 0.4 | skin, flesh |

### 4.4 Organs

Identical to the human set: one brain in the head with a 0.35 failure threshold and instant death, one heart in the torso on a 300 game-second countdown, two lungs in the torso on a 600 game-second countdown.

### 4.5 Natural weapons and armour

None. Elves have the same unarmed fallback as humans.

## 5. Dwarf

Short and stocky: very wide barrel torso, thick short limbs, oversized hands and feet, broad head, small rounded ears.

### 5.1 Attributes and spawn profile

| Value | Number |
| --- | --- |
| Base stat minimum | 2 |
| Base stat maximum | 6 |
| Stat scaling per depth level | 0.4 |
| Base stamina | 120.0 |
| Stamina regeneration | 4.0 per second |
| Base health | 100.0 |
| Health regeneration | 0.8 per second |
| Movement speed | 2.0 tiles per second |
| Collision radius | 0.45 tiles |

### 5.2 Combat profile

| Value | Number |
| --- | --- |
| Base damage | 10.0 |
| Attack cooldown | 1.3 s |
| Attack range | 1.2 tiles |
| Vision range | 30 tiles |
| Vision arc | 110 degrees |
| Loot material | Meat |
| Loot count | 1 |

### 5.3 Body part slots

| Part | Count | Width min-max | Height min-max | Depth min-max | Bleed multiplier | Tissues |
| --- | --- | --- | --- | --- | --- | --- |
| Head | 1 | 0.20 - 0.28 | 0.19 - 0.24 | 0.20 - 0.26 | 1.5 | skin, flesh, bone |
| Torso | 1 | 0.45 - 0.65 | 0.40 - 0.52 | 0.28 - 0.38 | 1.8 | skin, flesh, bone |
| Shoulder | 2 | 0.09 - 0.14 | 0.040 - 0.065 | 0.09 - 0.14 | 0.9 | skin, flesh, bone |
| UpperArm | 2 | 0.08 - 0.13 | 0.18 - 0.25 | 0.08 - 0.13 | 1.4 | skin, flesh, bone |
| LowerArm | 2 | 0.07 - 0.11 | 0.16 - 0.22 | 0.07 - 0.11 | 1.2 | skin, flesh, bone |
| Hand | 2 | 0.09 - 0.13 | 0.10 - 0.15 | 0.03 - 0.05 | 0.6 | skin, flesh, bone |
| Finger | 5 per hand | 0.012 - 0.025 | 0.04 - 0.07 | 0.012 - 0.025 | 0.12 | skin, flesh, bone |
| UpperLeg | 2 | 0.12 - 0.18 | 0.25 - 0.34 | 0.12 - 0.18 | 2.2 | skin, flesh, bone |
| LowerLeg | 2 | 0.10 - 0.15 | 0.22 - 0.30 | 0.10 - 0.15 | 2.0 | skin, flesh, bone |
| Foot | 2 | 0.10 - 0.14 | 0.05 - 0.08 | 0.20 - 0.26 | 0.6 | skin, flesh, bone |
| Toe | 5 per foot | 0.012 - 0.022 | 0.03 - 0.05 | 0.02 - 0.04 | 0.06 | skin, flesh, bone |
| Eye | 2 per head | 0.02 - 0.03 | 0.02 - 0.03 | 0.020 - 0.025 | 0.2 | flesh |
| Ear | 2 per head | 0.02 - 0.04 | 0.04 - 0.06 | 0.01 - 0.02 | 0.3 | skin, flesh |
| Nose | 1 per head | 0.02 - 0.04 | 0.03 - 0.05 | 0.02 - 0.04 | 0.4 | skin, flesh |

### 5.4 Organs

Identical to the human set.

### 5.5 Natural weapons and armour

None.

## 6. Orc

Massive and brutish: the widest torso of any base species, thick powerful arms, oversized hands, wide-stance legs, slightly pointed ears. The only species that appears through random spawning.

### 6.1 Attributes and spawn profile

| Value | Number |
| --- | --- |
| Base stat minimum | 2 |
| Base stat maximum | 7 |
| Stat scaling per depth level | 0.7 |
| Base stamina | 150.0 |
| Stamina regeneration | 3.0 per second |
| Base health | 80.0 |
| Health regeneration | 0.5 per second |
| Movement speed | 2.5 tiles per second |
| Collision radius | 0.4 tiles |
| Spawn chance weight | 0.9 |
| Maximum per level | 15 |

At depth 0 an orc rolls each of strength, dexterity and intelligence in the range 2 to 7. At depth 10 the range becomes 9 to 14, and at depth 20 it becomes 16 to 21. Both ends of the range shift by the depth level multiplied by 0.7, truncated to a whole number.

### 6.2 Combat profile

| Value | Number |
| --- | --- |
| Base damage | 15.0 |
| Attack cooldown | 1.2 s |
| Attack range | 1.8 tiles |
| Vision range | 40 tiles |
| Vision arc | 120 degrees |
| Loot material | Meat |
| Loot count | 2 |

### 6.3 Body part slots

| Part | Count | Width min-max | Height min-max | Depth min-max | Bleed multiplier | Tissues |
| --- | --- | --- | --- | --- | --- | --- |
| Head | 1 | 0.20 - 0.27 | 0.22 - 0.28 | 0.20 - 0.26 | 1.5 | skin, flesh, bone |
| Torso | 1 | 0.48 - 0.68 | 0.52 - 0.70 | 0.26 - 0.36 | 1.8 | skin, flesh, bone |
| Shoulder | 2 | 0.10 - 0.15 | 0.04 - 0.07 | 0.10 - 0.15 | 0.9 | skin, flesh, bone |
| UpperArm | 2 | 0.09 - 0.14 | 0.28 - 0.38 | 0.09 - 0.14 | 1.4 | skin, flesh, bone |
| LowerArm | 2 | 0.07 - 0.11 | 0.26 - 0.34 | 0.07 - 0.11 | 1.2 | skin, flesh, bone |
| Hand | 2 | 0.09 - 0.14 | 0.11 - 0.16 | 0.03 - 0.05 | 0.6 | skin, flesh, bone |
| Finger | 5 per hand | 0.012 - 0.025 | 0.05 - 0.08 | 0.012 - 0.025 | 0.12 | skin, flesh, bone |
| UpperLeg | 2 | 0.11 - 0.17 | 0.36 - 0.48 | 0.11 - 0.17 | 2.2 | skin, flesh, bone |
| LowerLeg | 2 | 0.09 - 0.14 | 0.34 - 0.44 | 0.09 - 0.14 | 2.0 | skin, flesh, bone |
| Foot | 2 | 0.09 - 0.14 | 0.05 - 0.09 | 0.24 - 0.32 | 0.6 | skin, flesh, bone |
| Toe | 5 per foot | 0.012 - 0.022 | 0.03 - 0.06 | 0.022 - 0.045 | 0.06 | skin, flesh, bone |
| Eye | 2 per head | 0.02 - 0.03 | 0.02 - 0.03 | 0.020 - 0.025 | 0.2 | flesh |
| Ear | 2 per head | 0.02 - 0.04 | 0.05 - 0.08 | 0.01 - 0.02 | 0.3 | skin, flesh |
| Nose | 1 per head | 0.02 - 0.04 | 0.03 - 0.05 | 0.02 - 0.04 | 0.4 | skin, flesh |

### 6.4 Organs

| Organ | Count | Contained in | Vital | Failure threshold | Death countdown |
| --- | --- | --- | --- | --- | --- |
| Brain | 1 | Head | yes | 0.35 | none, instant death |
| Heart | 1 | Torso | yes | 0.0 | 240 game seconds (24 real) |
| Lung | 2 | Torso | yes | 0.0 | 480 game seconds (48 real) |

Orcs die faster than humans from organ trauma: the heart countdown is 20% shorter and the lung countdown 20% shorter.

### 6.5 Natural weapons and armour

None. Orcs spawn with a procedurally generated weapon in hand and procedurally generated armour on roughly half of their eligible slots, so their effective protection is entirely equipment-based.

### 6.6 Species injury rules

Orcs are the only species with their own injury effect rules. They differ from the shared generic set on the eye only.

| Part | Minimum severity | Stat | Generic multiplier | Orc multiplier |
| --- | --- | --- | --- | --- |
| Eye | Deep wound | Speed | not present | 0.85 |
| Eye | Deep wound | Accuracy | 0.80 | 0.75 |
| Eye | Deep wound | Awareness | 0.85 | not present |

Every other orc rule is identical to the generic set: upper leg cut 0.70 speed, lower leg cut 0.75 speed, upper leg severed 0.10 speed plus Cannot walk, upper arm cut 0.75 strength and 0.80 attack speed, lower arm cut 0.80 strength and 0.85 attack speed, hand deep wound 0.70 accuracy, hand severed 0.10 accuracy plus Drop held item, ear severed 0.90 awareness.

## 7. Orc Boss

The same anatomy as the orc, with every dimension range multiplied by 1.25 and a height range multiplied by 2.5 relative to a normal orc, which after the proportional scaling produces a creature more than twice as tall and about twelve times as heavy.

### 7.1 Attributes and spawn profile

| Value | Number |
| --- | --- |
| Base stat minimum | 4 |
| Base stat maximum | 14 |
| Stat scaling per depth level | 0.7 |
| Base stamina | 250.0 |
| Stamina regeneration | 4.0 per second |
| Base health | 240.0 |
| Health regeneration | 1.0 per second |
| Movement speed | 2.0 tiles per second |
| Collision radius | 0.5 tiles (fallback, overridden by the body-derived radius) |
| Spawn chance weight | 0.0, never in the random pool |
| Maximum per level | 1 |
| Height range | 4.125 to 4.75 metres |

### 7.2 Combat profile

| Value | Number |
| --- | --- |
| Base damage | 30.0 |
| Attack cooldown | 1.0 s |
| Attack range | 2.25 tiles |
| Vision range | 50 tiles |
| Vision arc | 140 degrees |
| Loot material | Meat |
| Loot count | 4 |

### 7.3 Body part slots

| Part | Count | Width min-max | Height min-max | Depth min-max | Bleed multiplier |
| --- | --- | --- | --- | --- | --- |
| Head | 1 | 0.25 - 0.34 | 0.28 - 0.35 | 0.25 - 0.33 | 1.5 |
| Torso | 1 | 0.60 - 0.85 | 0.65 - 0.88 | 0.33 - 0.45 | 1.8 |
| Shoulder | 2 | 0.13 - 0.19 | 0.05 - 0.09 | 0.13 - 0.19 | 0.9 |
| UpperArm | 2 | 0.11 - 0.18 | 0.35 - 0.48 | 0.11 - 0.18 | 1.4 |
| LowerArm | 2 | 0.09 - 0.14 | 0.33 - 0.43 | 0.09 - 0.14 | 1.2 |
| Hand | 2 | 0.11 - 0.18 | 0.14 - 0.20 | 0.04 - 0.06 | 0.6 |
| Finger | 5 per hand | 0.015 - 0.031 | 0.06 - 0.10 | 0.015 - 0.031 | 0.12 |
| UpperLeg | 2 | 0.14 - 0.21 | 0.45 - 0.60 | 0.14 - 0.21 | 2.2 |
| LowerLeg | 2 | 0.11 - 0.18 | 0.43 - 0.55 | 0.11 - 0.18 | 2.0 |
| Foot | 2 | 0.11 - 0.18 | 0.06 - 0.11 | 0.30 - 0.40 | 0.6 |
| Toe | 5 per foot | 0.015 - 0.028 | 0.04 - 0.08 | 0.028 - 0.056 | 0.06 |
| Eye | 2 per head | 0.02 - 0.03 | 0.02 - 0.03 | 0.020 - 0.025 | 0.2 |
| Ear | 2 per head | 0.02 - 0.04 | 0.06 - 0.10 | 0.01 - 0.02 | 0.3 |
| Nose | 1 per head | 0.02 - 0.04 | 0.03 - 0.05 | 0.02 - 0.04 | 0.4 |

All tissue compositions match the orc.

### 7.4 Organs

| Organ | Count | Contained in | Vital | Failure threshold | Death countdown |
| --- | --- | --- | --- | --- | --- |
| Brain | 1 | Head | yes | 0.35 | none, instant death |
| Heart | 1 | Torso | yes | 0.0 | 360 game seconds (36 real) |
| Lung | 2 | Torso | yes | 0.0 | 720 game seconds (72 real) |

### 7.5 Practical consequences of boss scale

| Consequence | Detail |
| --- | --- |
| Blood pool | About 65.6 litres, roughly 12 times a normal orc |
| Severance difficulty | The mid-range boss thigh is about 44 kg, so severing it with a slashing weapon requires about 88 damage past armour in one hit |
| Torso wounds | The mid-range boss torso is about 597 kg, so a cut needs about 60 damage and a deep wound about 179 |
| Hit distribution | The torso dominates volume weighting even more than on a normal orc |
| Reach | 2.25 tiles, 1.125 metres |

Boss corpses additionally carry generated ingot reward chunks and completing them clears the level objective.

## 8. Orc Spider

Orc proportions with duplicated limbs: two heads, four arms, four legs, sixteen fingers, four eyes, four ears.

### 8.1 Attributes and spawn profile

| Value | Number |
| --- | --- |
| Base stat minimum | 3 |
| Base stat maximum | 9 |
| Stat scaling per depth level | 0.8 |
| Base stamina | 200.0 |
| Stamina regeneration | 4.0 per second |
| Base health | 140.0 |
| Health regeneration | 0.8 per second |
| Movement speed | 3.0 tiles per second |
| Collision radius | 0.5 tiles |
| Spawn chance weight | 0.0, never in the random pool |
| Maximum per level | 5 |
| Height range | 1.7 to 2.2 metres |

### 8.2 Combat profile

| Value | Number |
| --- | --- |
| Base damage | 18.0 |
| Attack cooldown | 1.0 s |
| Attack range | 2.0 tiles |
| Vision range | 50 tiles |
| Vision arc | 180 degrees |
| Loot material | Meat |
| Loot count | 3 |

The 180 degree vision arc is the widest of any species, giving the orc spider a full forward hemisphere of sight.

### 8.3 Body part slots

| Part | Count | Width min-max | Height min-max | Depth min-max | Bleed multiplier |
| --- | --- | --- | --- | --- | --- |
| Head | 2 | 0.20 - 0.27 | 0.22 - 0.28 | 0.20 - 0.26 | 1.5 |
| Torso | 1 | 0.55 - 0.78 | 0.60 - 0.80 | 0.30 - 0.42 | 1.8 |
| Shoulder | 4 | 0.10 - 0.15 | 0.04 - 0.07 | 0.10 - 0.15 | 0.9 |
| UpperArm | 4 | 0.09 - 0.14 | 0.28 - 0.38 | 0.09 - 0.14 | 1.4 |
| LowerArm | 4 | 0.07 - 0.11 | 0.26 - 0.34 | 0.07 - 0.11 | 1.2 |
| Hand | 4 | 0.09 - 0.14 | 0.11 - 0.16 | 0.03 - 0.05 | 0.6 |
| Finger | 4 per hand | 0.012 - 0.025 | 0.05 - 0.08 | 0.012 - 0.025 | 0.12 |
| UpperLeg | 4 | 0.11 - 0.17 | 0.36 - 0.48 | 0.11 - 0.17 | 2.2 |
| LowerLeg | 4 | 0.09 - 0.14 | 0.34 - 0.44 | 0.09 - 0.14 | 2.0 |
| Foot | 4 | 0.09 - 0.14 | 0.05 - 0.09 | 0.24 - 0.32 | 0.6 |
| Toe | 5 per foot | 0.012 - 0.022 | 0.03 - 0.06 | 0.022 - 0.045 | 0.06 |
| Eye | 2 per head | 0.02 - 0.03 | 0.02 - 0.03 | 0.020 - 0.025 | 0.2 |
| Ear | 2 per head | 0.02 - 0.04 | 0.05 - 0.08 | 0.01 - 0.02 | 0.3 |
| Nose | 1 per head | 0.02 - 0.04 | 0.03 - 0.05 | 0.02 - 0.04 | 0.4 |

Total part count: 63 external parts plus 8 organs.

### 8.4 Organs

| Organ | Count | Contained in | Vital | Failure threshold | Death countdown |
| --- | --- | --- | --- | --- | --- |
| Brain | 2 | Head | yes | 0.35 | none, instant death |
| Heart | 2 | Torso | yes | 0.0 | 240 game seconds (24 real) |
| Lung | 4 | Torso | yes | 0.0 | 480 game seconds (48 real) |

Duplicated vital organs are a genuine survivability feature: a vital organ group only kills the creature when every organ of that type has failed, so the orc spider survives one destroyed brain, one destroyed heart, or up to three destroyed lungs.

### 8.5 Practical consequences of extra limbs

| Consequence | Detail |
| --- | --- |
| Injury stacking | Cumulative injury rules apply once per qualifying part, so four cut thighs give 0.70 to the fourth power, or 0.2401 speed |
| Hit dilution | 63 external parts spread the volume-weighted hit roll wider, so a specific limb is harder to target than on a two-limbed species |
| Redundancy | Losing one full arm or leg leaves three of each |
| Decapitation | Severing the head is still instantly fatal, and only one head can be lethal in that way |

## 9. Shared wear and detachment data

All six species use the identical humanoid wear capability table and the identical detached limb groups.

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

| Detached group | Root | Includes | Name shown |
| --- | --- | --- | --- |
| Full arm | UpperArm | UpperArm, LowerArm, Hand, Finger | Severed Full Arm |
| Part arm | LowerArm | LowerArm, Hand, Finger | Severed Part Arm |
| Hand | Hand | Hand, Finger | Severed Hand |
| Full leg | UpperLeg | UpperLeg, LowerLeg, Foot, Toe | Severed Full Leg |
| Part leg | LowerLeg | LowerLeg, Foot, Toe | Severed Part Leg |
| Foot | Foot | Foot, Toe | Severed Foot |

Note that the orc spider uses this humanoid table unchanged even though it has four arms and four legs, so all four of its arms and legs are wearable and all four hands can hold items.

## 10. Spawn economics

Placement cost is computed per monster and charged against a per-level budget.

| Term | Rule |
| --- | --- |
| Vitality term | Total blood volume divided by 40, capped at 150; 100 if blood volume is zero |
| Cost | Vitality + movement speed + strength + dexterity + intelligence + strength again |
| Minimum cost | 1 |
| Level budget | (500 + depth level x 100) rolled up to 2.5 times that baseline, capped at 100000 |
| Overshoot allowance | 10% above the budget |

For an orc at depth 0 with mid-range mass, the vitality term is 5.61 divided by 40, which is 0.14, and stats total roughly 13 with strength counted twice, so a typical depth 0 orc costs about 16 points against a budget of 500 to 1250. That means the budget is effectively never the limiting factor and the per-room and per-corridor caps decide monster counts instead.

## 11. Which species reach the player

| Species | Route into play | Notes |
| --- | --- | --- |
| Human | Player character, and arena rosters | Spawn chance 0.0, so never a dungeon monster |
| Elf | None | Fully defined, no route in |
| Dwarf | None | Fully defined, no route in |
| Orc | Random spawn pool | Only species in the pool, so all random monsters are orcs |
| Orc Boss | Explicit boss room placement | One per level, tied to the level objective |
| Orc Spider | None in normal play | Selectable in the combat test harness |

The three unused species carry spawn chance comments indicating they lack rendering assets, which matches their sprite paths pointing at monster folders that the orc family does not use.

## Gaps and inconsistencies

### Code and data seeding conflict

Species are seeded twice: once as built-in defaults and once as data files that are loaded afterwards and overwrite whatever the defaults registered. Only two data files exist, for human and orc, so those two species have two different definitions and the other four have only one. The following values conflict directly.

Human, built-in default versus data file:

| Value | Built-in | Data file |
| --- | --- | --- |
| Shoulder width and depth minimum | 0.100 | 0.069 |
| UpperArm width | 0.12 flat | 0.06 - 0.10 |
| UpperArm height | 0.25 flat | 0.075 - 0.10 |
| UpperArm depth | 0.12 flat | 0.06 - 0.10 |
| LowerArm width | 0.08 flat | 0.05 - 0.08 |
| LowerArm height | 0.24 flat | 0.07 - 0.09 |
| LowerArm depth | 0.08 flat | 0.05 - 0.08 |
| Hand width | 0.08 flat | 0.07 - 0.10 |
| Hand height | 0.10 flat | 0.10 - 0.14 |
| Finger width and depth | 0.01 flat | 0.01 - 0.02 |
| Finger height | 0.08 flat | 0.06 - 0.09 |
| UpperLeg width | 0.14 flat | 0.09 - 0.14 |
| UpperLeg height | 0.60 flat | 0.38 - 0.48 |
| UpperLeg depth | 0.09 - 0.14 | 0.09 - 0.14 (same) |
| LowerLeg width | 0.10 flat | 0.07 - 0.11 |
| LowerLeg height | 0.60 flat | 0.36 - 0.44 |
| Foot width | 0.10 flat | 0.07 - 0.11 |
| Foot height | 0.04 flat | 0.05 - 0.08 |
| Foot depth | 0.20 flat | 0.22 - 0.28 |
| Toe height | 0.03 - 0.05 | 0.03 - 0.05 (same) |
| Severance bleed rates | not set at all | full table authored |
| Aimed strike penalties | not set at all | full table authored |
| Joint constraints | not set at all | authored per part |

The arm and leg height differences are the most consequential. The built-in human has a 0.25 metre upper arm and a 0.075 to 0.10 metre one in the data file, and 0.60 metre legs against 0.38 to 0.48. That changes the reference height from 2.6865 to 2.039, which changes the scale factor from 0.651 to 0.858 and the volume factor from 0.276 to 0.632. A data-driven human is therefore roughly 2.3 times heavier per unit volume than a built-in one, with much shorter arms, and correspondingly more blood and much higher wound thresholds.

Orc, built-in default versus data file:

| Value | Built-in | Data file |
| --- | --- | --- |
| Total height range | 1.7 - 2.2 | 1.8 - 2.2 |
| Head width | 0.20 - 0.27 | 0.22 - 0.28 |
| Head height | 0.22 - 0.28 | 0.25 - 0.30 |
| Head depth | 0.20 - 0.26 | 0.20 - 0.25 |
| Torso width | 0.48 - 0.68 | 0.45 - 0.60 |
| Torso height | 0.52 - 0.70 | 0.55 - 0.70 |
| Torso depth | 0.26 - 0.36 | 0.25 - 0.35 |
| Torso bleed multiplier | 1.8 | 1.5 |
| Shoulder slot | present, 2 of them | absent entirely |
| UpperArm width | 0.09 - 0.14 | 0.10 - 0.16 |
| UpperArm height | 0.28 - 0.38 | 0.085 - 0.11 |
| LowerArm height | 0.26 - 0.34 | 0.08 - 0.10 |
| Hand width | 0.09 - 0.14 | 0.10 - 0.14 |
| Hand height | 0.11 - 0.16 | 0.12 - 0.18 |
| Finger width and depth | 0.012 - 0.025 | 0.015 - 0.025 |
| Finger height | 0.05 - 0.08 | 0.07 - 0.11 |
| UpperLeg | 0.11 - 0.17 wide, 0.36 - 0.48 tall | 0.13 - 0.18 wide, 0.42 - 0.52 tall |
| LowerLeg | 0.09 - 0.14 wide, 0.34 - 0.44 tall | 0.10 - 0.14 wide, 0.40 - 0.50 tall |
| Foot height and depth | 0.05 - 0.09, 0.24 - 0.32 | 0.06 - 0.10, 0.25 - 0.32 |
| Toe slot | present, 5 per foot | absent entirely |
| Nose sub-part | present | absent |
| Eye size | 0.02 - 0.03 | 0.03 - 0.04 |
| Ear size | 0.02 - 0.04 wide, 0.05 - 0.08 tall | 0.03 - 0.05 wide, 0.06 - 0.09 tall |
| Leg bleed multipliers | 2.2 upper, 2.0 lower | 2.0 upper, 1.8 lower |
| Arm and hand bleed multipliers | 1.4, 1.2, 0.6 | 1.2, 1.0, 0.5 |
| Shoulder bleed multiplier | 0.9 | not applicable, no shoulder |
| Severance bleed rates | not set at all | full table authored |
| Aimed strike penalties | not set at all | full table authored |

The structural differences matter most: the data-file orc has no shoulders and no toes, which removes 2 and 10 body parts respectively, changes the arm attachment chain (upper arms would hang off a shoulder that does not exist), and changes the reference height sum. It also loses its nose. Combined with the arm heights dropping from 0.28-0.38 to 0.085-0.11, a data-driven orc is a substantially different creature from a built-in one.

### Deployment inconsistency

The species data files and the injury effect files are not copied into the main game's output, so the main game runs on the built-in defaults only. This means the main game has no severance bleed rates (every stump falls back to 0.05 litres per second), no aimed strike penalties, and no orc-specific injury rules, so orcs use the generic eye rules instead of their own. The combat test harness does copy those files, so it runs the data-driven versions with the full stump bleed table and the orc eye rules. The two environments therefore behave measurably differently on identical inputs.

### Other gaps

- The human injury effect file is byte-for-byte identical to the generic file, so it adds nothing and only the orc file differs.
- Base health values (human 80, elf 70, dwarf 100, orc 80, orc spider 140, orc boss 240) are never used, because maximum health is hard-coded to 100 for every creature and displayed health is blood ratio scaled to that. The intended durability differentiation between species therefore does not exist; only blood volume differentiates them.
- Health regeneration per second (0.3 to 1.0 across the species) has no effect, because health is derived from blood and nothing regenerates blood.
- Base damage per species (7 to 30) is marked as superseded by weapon damage and is not used to damage creatures. It is still used for the player's damage against walls, doors and corpses, and it is passed into the spawn cost calculation but then ignored there as well.
- Loot material and loot count are stored on every spawned monster (meat, 1 to 4 units) but nothing consumes them, so no monster drops meat. The only things that come off a corpse are broken armour turned to scrap and, for bosses, generated ingot chunks.
- Base stat ranges are wildly inconsistent between species. The human range is 1000 to 1020 while the dwarf and orc ranges are single digits (2 to 6 and 2 to 7). Since strength feeds the hit chance handling check and dexterity feeds hit chance directly, the human numbers are three orders of magnitude out of line with the monsters. Because humans never spawn as monsters this does not affect play, but it does mean any use of the human profile as a monster would produce a hit chance pinned to the 0.95 cap.
- The orc boss collision radius of 0.5 tiles is documented as a fallback overridden by a body-derived radius, but the boss is 4.4 metres tall and about 937 kilograms, so 0.5 tiles (0.25 metres) is far too small if the override does not happen.
- All species declare 5 toes per foot except the orc spider's hands, which have 4 fingers. The orc spider's feet still have 5 toes each, giving 16 fingers but 20 toes.
- Joint types and rotation constraints (ball socket at the head and shoulders, hinge at the elbow and knee, with authored minimum, maximum and rest angles) exist only in the data files and are never applied to generated parts, which all use the default fixed joint.
- The hand count field in the data files is set to 2 for both human and orc, which duplicates information already implied by the hand slot count and does not describe the four-handed orc spider.
- Organ dimensions are fixed at 0.05 metres in all directions for every species, so an orc boss brain and a dwarf brain are identical in mass and blood content. Organ mass therefore does not scale with the creature.
- All organs of a type are placed in the first matching container, so both orc spider brains are in the first head and the second head is empty. Severing the first head destroys the whole brain group and kills the creature, while severing the second head has no organ consequence.
- No species defines a tail, wing, antenna or mandible, though all four part types exist in the anatomy hierarchy.
- No species defines any natural weapon or natural armour. All damage and all protection is equipment-based, and unarmed attacks fall back to a single generic 0.6 kilogram, 0.0004 cubic metre profile regardless of species and size.
