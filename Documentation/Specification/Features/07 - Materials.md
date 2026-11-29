# Materials

Materials are the single largest driver of item behaviour in Random Dungeon Fighter. Every part of every item is made of exactly one material, and that material supplies eight numeric properties that flow into mass, damage, protection, wear rate, joint strength, magical cost, and processing yield. There are no authored "iron sword" stat blocks: an iron sword is heavy and moderately strong because iron is dense and moderately strong. This document defines the property model, the complete seeded catalogue, how Material Quality modifies properties, how purity and refinement work, and how a material choice propagates into finished weapon and armour performance.

MQ is Material Quality. Densities are kilograms per cubic metre. One voxel is 0.125 cubic metres.

## 1. The material property model

Every material carries the same eight base properties. Six of them are 0.0 to 1.0 normalised scales, one is a 0 to 100 percentage, and one is an absolute density.

| Property | Scale | What it does |
|---|---|---|
| Density | kg per cubic metre, 300 to 21450 in the shipped set | Multiplied by part volume to give part mass. Mass drives total item mass, centre of mass, rotational inertia, handling demand, swing speed, damage potential, encumbrance, and armour wear resistance. |
| Structural Strength | 0.0 to 1.0 | Surface hardness when striking, joint bond strength, armour protection rating, and armour wear resistance. Also used as the mining hardness of a world block made of this material. |
| Durability | 0.0 to 1.0 | Divides into the wear formula, so higher durability means slower degradation. Also sets armour maximum durability and armour wear resistance. |
| Flexibility | 0.0 to 1.0 | Carried through the effective property model and displayed in the crafting workshop. It has no combat or armour effect at present. |
| Magical Affinity | 0.0 to 1.0 | Reduces the lifeforce cost of magically reinforcing a joint. |
| Magical Conductivity | 0.0 to 1.0 | Determines whether a joint can be magically reinforced at all and how much reinforcement it receives. |
| Stability | 0.0 to 100.0 | Resists destabilisation during magically augmented processing and feeds the thermal processing quality factor. |
| Inherent Essence | absolute, 0.2 to 100.0 in the shipped set | The amount of essence extracted per kilogram during essence extraction. Essence fuels lifeforce regeneration. |

Three further data fields describe how the material behaves outside of item physics.

| Field | Default | Purpose |
|---|---|---|
| World rarity | 1.0 | Scales vein occurrence when generating the world. 0 means never, 1 means common, higher means rarer. |
| Mining purity range | 0.30 to 1.00 | The band a mined chunk's purity is drawn from. Overridden per material. |
| Mining yield range | 0.01 to 1.00 | The band a mined chunk's yield is drawn from. Overridden per material. |

Three fields describe how the material behaves as worn armour.

| Field | Default | Purpose |
|---|---|---|
| Category group | Light Layer | Light, Medium, or Heavy. Sets armour thickness scaling and layering order. |
| Slots consumed | 1 | Wear slots used when the material is worn on a body part. |
| Layer order | 1 | Position in the layering stack, lower being closer to the skin. |

## 2. Material families

Every material belongs to one of eight families. The family restricts which parts the material can be used for.

| Family | Members in the shipped set | Usable for |
|---|---|---|
| Raw | 18 | Not usable for parts. Mined or gathered inputs and unrefined rock. |
| Refined Metal | 13 | Structural, finishing, and augment parts. |
| Organic | 9 | Structural parts only. |
| Crystal | 1 | Finishing and augment parts. |
| Rock | 0 | Nothing. The family exists but no seeded material uses it. |
| Waste | 2 | Not usable for parts. Processing by-products. |
| Intermediate | 9 | Not usable for parts. Mid-process states such as crushed ore and molten metal. |
| Exotic | 4 | Finishing and augment parts. |

Part-category restrictions:

| Part category | Allowed families |
|---|---|
| Structural | Refined Metal, Organic |
| Finishing | Refined Metal, Crystal, Exotic |
| Augment | Crystal, Exotic, Refined Metal |

## 3. The complete material catalogue

All 56 seeded materials, with every base property. Abbreviations: SS is Structural Strength, Dur is Durability, Flex is Flexibility, Aff is Magical Affinity, Cond is Magical Conductivity, Stab is Stability, Ess is Inherent Essence.

### 3.1 Raw materials (18)

| Name | Density | SS | Dur | Flex | Aff | Cond | Stab | Ess | Rarity |
|---|---|---|---|---|---|---|---|---|---|
| Iron Ore | 5200 | 0.30 | 0.40 | 0.10 | 0.10 | 0.20 | 35 | 12.0 | 1.5 |
| Sand | 1600 | 0.10 | 0.10 | 0.00 | 0.05 | 0.05 | 20 | 1.0 | 1.0 |
| Granite | 2700 | 0.80 | 0.85 | 0.05 | 0.05 | 0.05 | 70 | 2.0 | 1.0 |
| Sandstone | 2300 | 0.40 | 0.45 | 0.10 | 0.05 | 0.05 | 45 | 1.5 | 1.0 |
| Limestone | 2500 | 0.50 | 0.50 | 0.08 | 0.10 | 0.08 | 50 | 3.0 | 1.0 |
| Obsidian Ore | 2400 | 0.55 | 0.65 | 0.02 | 0.35 | 0.30 | 50 | 15.0 | 4.0 |
| Basalt | 3000 | 0.70 | 0.75 | 0.05 | 0.08 | 0.06 | 65 | 2.5 | 1.0 |
| Coal | 1300 | 0.20 | 0.25 | 0.05 | 0.02 | 0.01 | 25 | 1.0 | 1.0 |
| Copper Ore | 4200 | 0.35 | 0.40 | 0.15 | 0.15 | 0.25 | 38 | 8.0 | 2.0 |
| Gold Ore | 5800 | 0.25 | 0.30 | 0.20 | 0.30 | 0.40 | 42 | 20.0 | 5.0 |
| Dirt | 1500 | 0.10 | 0.10 | 0.15 | 0.02 | 0.02 | 15 | 0.5 | 1.0 |
| Clay | 1800 | 0.15 | 0.20 | 0.30 | 0.08 | 0.05 | 22 | 1.0 | 1.0 |
| Gravel | 1800 | 0.12 | 0.15 | 0.02 | 0.03 | 0.02 | 18 | 0.3 | 1.0 |
| Crushed Granite | 2600 | 0.70 | 0.75 | 0.04 | 0.05 | 0.05 | 68 | 2.0 | 1.0 |
| Crushed Sandstone | 2200 | 0.35 | 0.40 | 0.08 | 0.05 | 0.05 | 43 | 1.5 | 1.0 |
| Crushed Limestone | 2400 | 0.45 | 0.45 | 0.06 | 0.10 | 0.08 | 48 | 3.0 | 1.0 |
| Crushed Basalt | 2900 | 0.60 | 0.65 | 0.04 | 0.08 | 0.06 | 63 | 2.5 | 1.0 |
| Crushed Obsidian Ore | 2300 | 0.50 | 0.60 | 0.02 | 0.35 | 0.30 | 48 | 15.0 | 1.0 |

### 3.2 Refined metals (13)

| Name | Density | SS | Dur | Flex | Aff | Cond | Stab | Ess |
|---|---|---|---|---|---|---|---|---|
| Iron | 7800 | 0.70 | 0.80 | 0.30 | 0.20 | 0.40 | 60 | 5.0 |
| Iron Ingot | 7800 | 0.75 | 0.85 | 0.35 | 0.20 | 0.40 | 62 | 4.0 |
| Refined Iron Ingot | 7850 | 0.82 | 0.90 | 0.38 | 0.22 | 0.42 | 68 | 3.5 |
| Pure Iron | 7900 | 0.90 | 0.95 | 0.40 | 0.15 | 0.45 | 75 | 3.0 |
| Steel | 7900 | 0.90 | 0.90 | 0.40 | 0.10 | 0.30 | 70 | 3.0 |
| Blacksteel | 8200 | 0.92 | 0.93 | 0.30 | 0.30 | 0.25 | 78 | 8.0 |
| Copper | 8900 | 0.50 | 0.60 | 0.50 | 0.20 | 0.70 | 55 | 5.0 |
| Copper Ingot | 8900 | 0.50 | 0.60 | 0.50 | 0.20 | 0.70 | 55 | 5.0 |
| Bronze | 8700 | 0.65 | 0.70 | 0.30 | 0.15 | 0.35 | 58 | 4.0 |
| Tin | 7300 | 0.35 | 0.40 | 0.50 | 0.10 | 0.20 | 40 | 3.0 |
| Silver | 10500 | 0.45 | 0.50 | 0.55 | 0.60 | 0.80 | 52 | 15.0 |
| Gold Ingot | 19300 | 0.25 | 0.30 | 0.60 | 0.40 | 0.55 | 60 | 22.0 |
| Platinum | 21450 | 0.55 | 0.65 | 0.45 | 0.50 | 0.60 | 72 | 30.0 |

### 3.3 Organic materials (9)

| Name | Density | SS | Dur | Flex | Aff | Cond | Stab | Ess |
|---|---|---|---|---|---|---|---|---|
| Oak Wood | 700 | 0.40 | 0.50 | 0.50 | 0.30 | 0.20 | 40 | 8.0 |
| Ash Wood | 650 | 0.50 | 0.60 | 0.70 | 0.40 | 0.30 | 45 | 10.0 |
| Yew Wood | 670 | 0.55 | 0.60 | 0.75 | 0.35 | 0.25 | 48 | 12.0 |
| Ebony Wood | 1100 | 0.70 | 0.75 | 0.30 | 0.50 | 0.40 | 60 | 18.0 |
| Ogre Bone | 2200 | 0.60 | 0.70 | 0.30 | 0.40 | 0.30 | 55 | 28.0 |
| Leather | 950 | 0.30 | 0.60 | 0.80 | 0.10 | 0.10 | 35 | 2.0 |
| Cloth | 300 | 0.05 | 0.30 | 0.95 | 0.05 | 0.05 | 20 | 1.0 |
| Flesh | 1050 | 0.10 | 0.30 | 0.80 | 0.05 | 0.05 | 20 | 2.0 |
| Meat | 800 | 0.05 | 0.10 | 0.90 | 0.02 | 0.02 | 10 | 1.0 |

### 3.4 Exotic materials (4)

| Name | Density | SS | Dur | Flex | Aff | Cond | Stab | Ess |
|---|---|---|---|---|---|---|---|---|
| Mithril | 3500 | 1.00 | 1.00 | 0.60 | 0.80 | 0.90 | 80 | 25.0 |
| Orichalcum | 6500 | 0.95 | 0.95 | 0.50 | 0.85 | 0.85 | 85 | 40.0 |
| Dragon Bone | 2500 | 0.80 | 0.90 | 0.40 | 0.70 | 0.60 | 75 | 50.0 |
| Obsidian | 2400 | 0.60 | 0.70 | 0.02 | 0.40 | 0.35 | 55 | 15.0 |

Note that Obsidian appears twice in the world: the raw ore listed in section 3.1 and this refined Exotic form.

### 3.5 Crystal (1)

| Name | Density | SS | Dur | Flex | Aff | Cond | Stab | Ess |
|---|---|---|---|---|---|---|---|---|
| Crystal | 2600 | 0.50 | 0.40 | 0.10 | 1.00 | 1.00 | 30 | 100.0 |

Crystal is the only material with perfect magical affinity and conductivity, and it has by far the highest essence content in the game at 100 per kilogram.

### 3.6 Intermediate materials (9)

| Name | Density | SS | Dur | Flex | Aff | Cond | Stab | Ess |
|---|---|---|---|---|---|---|---|---|
| Crushed Iron Ore | 5100 | 0.25 | 0.35 | 0.08 | 0.10 | 0.20 | 34 | 12.0 |
| Iron Ore Powder | 5000 | 0.20 | 0.30 | 0.05 | 0.10 | 0.20 | 33 | 12.0 |
| Molten Iron | 7000 | 0.80 | 0.50 | 0.90 | 0.15 | 0.50 | 40 | 6.0 |
| Crushed Copper Ore | 4100 | 0.30 | 0.35 | 0.12 | 0.15 | 0.25 | 37 | 8.0 |
| Molten Copper | 8000 | 0.40 | 0.30 | 0.95 | 0.18 | 0.60 | 38 | 6.0 |
| Crushed Gold Ore | 5800 | 0.20 | 0.25 | 0.18 | 0.30 | 0.40 | 40 | 20.0 |
| Molten Gold | 17300 | 0.30 | 0.20 | 0.98 | 0.35 | 0.50 | 40 | 18.0 |
| Coke | 1100 | 0.25 | 0.30 | 0.03 | 0.03 | 0.02 | 30 | 0.5 |
| Ground Bone | 1500 | 0.35 | 0.40 | 0.10 | 0.45 | 0.35 | 48 | 24.0 |

### 3.7 Waste materials (2)

| Name | Density | SS | Dur | Flex | Aff | Cond | Stab | Ess |
|---|---|---|---|---|---|---|---|---|
| Slag | 3000 | 0.30 | 0.20 | 0.00 | 0.00 | 0.00 | 50 | 0.5 |
| Iron Impurities | 4500 | 0.20 | 0.15 | 0.05 | 0.05 | 0.10 | 30 | 0.2 |

### 3.8 Extremes across the catalogue

| Property | Lowest | Highest |
|---|---|---|
| Density | Cloth at 300 | Platinum at 21450 |
| Structural Strength | Cloth and Meat at 0.05 | Mithril at 1.00 |
| Durability | Meat, Sand, and Dirt at 0.10 | Mithril at 1.00 |
| Flexibility | Sand, Slag at 0.00 | Molten Gold at 0.98 |
| Magical Affinity | Slag at 0.00 | Crystal at 1.00 |
| Magical Conductivity | Slag at 0.00 | Crystal at 1.00 |
| Stability | Meat at 10 | Orichalcum at 85 |
| Inherent Essence | Iron Impurities at 0.2 | Crystal at 100.0 |

## 4. Material Quality

Material Quality is a per-part number recorded when the part is made. It does not change the material identity, only how good that particular piece of the material is.

### 4.1 Quality bands

| Range | Note |
|---|---|
| 0 to 100 | The design range. All content generators produce MQ in this band. |
| 1 to 1000 | The clamp actually enforced, and the divisor used by every quality formula. |

### 4.2 Effects of MQ on material properties

MQ is normalised against the enforced range and then run through a square-root curve before being applied.

| Effect | Formula | Cap |
|---|---|---|
| Structural strength multiplier | 1.0 plus the square-root curve times 1.0 | 2.0 at maximum MQ |
| Durability multiplier | 1.0 plus the square-root curve times 1.0 | 2.0 at maximum MQ |
| Magical conductivity multiplier | 1.0 plus the square-root curve times 1.0 | 2.0 at maximum MQ |
| Density reduction | the square-root curve times 0.25 | 25 percent lighter at maximum MQ |
| Stability | unchanged | not affected by MQ |
| Inherent essence | unchanged | not affected by MQ |
| Flexibility | unchanged by MQ | see AQ below |
| Magical affinity | unchanged by MQ | see AQ below |

Assembly Quality is applied at the same time and gives a small proxy bonus:

| Effect | Formula | Cap |
|---|---|---|
| Flexibility multiplier | 1.0 plus the square-root curve of normalised AQ times 0.10 | 1.10 |
| Magical affinity multiplier | 1.0 plus the square-root curve of normalised AQ times 0.10 | 1.10 |

Because normalisation uses a 1 to 1000 range, common in-game quality values produce small bonuses:

| Authored MQ | Normalised | Square-root curve | Strength multiplier | Density multiplier |
|---|---|---|---|---|
| 1 | 0.000 | 0.000 | 1.000 | 1.000 |
| 25 | 0.024 | 0.155 | 1.155 | 0.961 |
| 50 | 0.049 | 0.221 | 1.221 | 0.945 |
| 75 | 0.074 | 0.272 | 1.272 | 0.932 |
| 100 | 0.099 | 0.315 | 1.315 | 0.921 |
| 500 | 0.500 | 0.707 | 1.707 | 0.823 |
| 1000 | 1.000 | 1.000 | 2.000 | 0.750 |

### 4.3 MQ at the whole-item level

A second, separate MQ effect operates on the item as a whole. There the mass-weighted average MQ is normalised the same way but run through an exponential diminishing-returns curve instead of a square root:

| Term | Formula |
|---|---|
| Curve | 1 minus e raised to the power of (negative normalised MQ times 2.0) |
| Item mass reduction | 0.25 times that curve |

At MQ 1000 this reaches about 21.6 percent; at MQ 100 it is about 4.5 percent. This reduction is applied on top of the per-part density reduction, so high MQ lightens an item twice.

### 4.4 Blending secondary materials

When extra resource chunks are folded into a part, their mass-weighted average properties are blended toward the primary material. The blend weight is total added mass divided by (total added mass plus 10), capped at 0.35. A primary material can therefore never be diluted by more than 35 percent no matter how much secondary material is added.

| Added mass (kg) | Influence |
|---|---|
| 1 | 0.091 |
| 2.5 | 0.200 |
| 5.4 | 0.350 (cap reached) |
| 100 | 0.350 |

## 5. Purity

Purity is a 0.0 to 1.0 property of a quantity of material rather than of a material type. It represents how clean the sample is.

| Rule | Value |
|---|---|
| Valid range | 0.0 to 1.0 inclusive. Anything outside this is rejected before processing. |
| Default purity for material created in the workshop | 1.0 |
| Purity of mined chunks | drawn from the material's mining purity range, rounded to 2 decimal places |
| Default mining purity range | 0.30 to 1.00 |
| Purity floor applied in processing | 0.10, so even worthless ore produces something |
| Purity gain per processing step | multiplied by 1.10, capped at 1.00 |
| Purity of a waste output | fixed at 0.10 |
| Purity of an extracted essence output | fixed at 1.00 |
| Purity of a warped output | original purity plus or minus (a random value times severity times 0.3), clamped to 0.10 to 1.00 |
| Combined-output purity | mass-weighted average of the outputs, clamped to 0.0 to 1.0 and rounded to 2 places |

Purity affects the quality of processed output properties, not the quantity:

| Term | Formula |
|---|---|
| Output structural strength | input strength times (1 plus quality factor times 0.2 times purity) |
| Output durability | input durability times (1 plus quality factor times 0.2 times purity) |
| Output quantity | input mass times the recipe quantity multiplier times the yield factor, never exceeding the input mass |

The best possible purity and quality therefore yield a 20 percent property improvement per processing step.

### 5.1 Per-material mining ranges

Only five materials override the defaults.

| Material | Purity range | Yield range | World rarity |
|---|---|---|---|
| Iron Ore | 0.25 to 0.75 | 0.30 to 0.80 | 1.5 |
| Copper Ore | 0.20 to 0.65 | 0.25 to 0.75 | 2.0 |
| Gold Ore | 0.15 to 0.70 | 0.05 to 0.35 | 5.0 |
| Obsidian Ore | 0.20 to 0.70 | 0.25 to 0.75 | 4.0 |
| Coal | 0.40 to 0.70 | 0.40 to 0.90 | 1.0 |
| All other materials | 0.30 to 1.00 | 0.01 to 1.00 | 1.0 |

Purity and yield are not rolled per swing. They are derived from a hash of the eight-tile region the block sits in, so an entire vein has a single consistent quality. Yield is rounded to 4 decimal places.

## 6. Ore versus refined forms

Ore is the Raw form, is never usable in a part, and always has markedly lower structural strength and durability than its refined counterpart. Refinement raises strength, durability, and stability, and usually raises density toward the true metal value.

| Chain | Raw | Intermediate | Refined | Waste |
|---|---|---|---|---|
| Iron | Iron Ore (5200, SS 0.30) | Crushed Iron Ore, Iron Ore Powder, Molten Iron | Iron Ingot (SS 0.75), Refined Iron Ingot (SS 0.82), Pure Iron (SS 0.90) | Slag, Iron Impurities |
| Copper | Copper Ore (4200, SS 0.35) | Crushed Copper Ore, Molten Copper | Copper Ingot (8900, SS 0.50) | none |
| Gold | Gold Ore (5800, SS 0.25) | Crushed Gold Ore, Molten Gold | Gold Ingot (19300, SS 0.25) | none |
| Coal | Coal (1300, SS 0.20) | Coke (1100, SS 0.25) | none | none |
| Ogre bone | Ogre Bone (2200, SS 0.60) | Ground Bone (1500, SS 0.35) | none | none |
| Obsidian | Obsidian Ore (2400, SS 0.55) | Crushed Obsidian Ore (2300, SS 0.50) | Obsidian (2400, SS 0.60) | none |
| Rock | Granite, Sandstone, Limestone, Basalt | Crushed forms of each | none | none |

Iron progresses across four refinement tiers, gaining 0.20 structural strength and 0.15 durability from ore-grade ingot to pure iron. No other chain has that depth.

## 7. How material choice reaches the player

### 7.1 Weapons

| Effect | Driven by | Direction |
|---|---|---|
| Weapon mass | Density | Higher density means heavier |
| Swing speed | Density, via handling demand | Heavier means slower |
| Damage potential | Density (bulk term) and Structural Strength (contact hardness) | Both raise damage |
| Wear rate | Durability | Higher durability means slower wear |
| Joint strength | Structural Strength | Stronger material means joints survive more impacts |
| Reinforcement cost | Magical Affinity | Higher affinity means cheaper reinforcement |
| Reinforcement eligibility | Magical Conductivity | Below 0.05 the joint cannot be reinforced at all |

A concrete comparison of identical geometry, MQ 100, AQ 50:

| Material | Density | Relative mass | SS (contact hardness) | Wear resistance rank |
|---|---|---|---|---|
| Cloth | 300 | 1.0x | 0.05 | worst |
| Oak Wood | 700 | 2.3x | 0.40 | poor |
| Mithril | 3500 | 11.7x | 1.00 | best |
| Iron | 7800 | 26.0x | 0.70 | good |
| Steel | 7900 | 26.3x | 0.90 | very good |
| Copper | 8900 | 29.7x | 0.50 | moderate |
| Gold Ingot | 19300 | 64.3x | 0.25 | poor |
| Platinum | 21450 | 71.5x | 0.55 | moderate |

Gold and platinum are deliberately dreadful weapon materials: they are the two heaviest substances in the game and both have below-average strength, so a gold sword is slow, exhausting, and no harder than copper.

Mithril is the standout: it has maximum strength and durability at only 3500 density, less than half the weight of steel, plus 0.80 affinity and 0.90 conductivity. The starter mining tools are Mithril at MQ 100 and AQ 100 for exactly this reason.

### 7.2 Armour

Armour protection uses the material base properties directly, before any MQ modification.

| Term | Formula |
|---|---|
| Effective thickness | part thickness in millimetres times the layer scale, floored at the armour minimum thickness |
| Layer thickness scale | Light 0.17, Medium 0.50, Heavy 1.00 |
| Armour mass | part volume times material density |
| Volume support factor | 1.0 plus the square root of armour mass times 0.15 |
| Protection rating | effective thickness in metres times structural strength (floored at 0.1) times the volume support factor times 100 |
| Wear resistance | durability (floored at 0.1) times structural strength (floored at 0.1) times thickness in metres times (1 plus armour mass times 0.25) |
| Maximum durability | material durability times (thickness in metres plus armour mass times 0.1) times 5000 |
| Minimum durability by layer | Light 15, Medium 35, Heavy 70, other 25 |

Because armour mass appears in both the volume support factor and the wear resistance term, dense materials gain protection twice over: once through their own weight and once through the support bonus. Density therefore dominates armour quality far more than it dominates weapon quality, which is the opposite of the weapon case.

### 7.3 Magic

| Effect | Driven by | Threshold |
|---|---|---|
| Can a joint be reinforced | average magical conductivity of the two joined parts | must be above 0.05 |
| Reinforcement strength | average conductivity, scaled to a maximum multiplier of 5.0 | none |
| Lifeforce cost of reinforcement | reduced by average magical affinity | none |
| Passive magic drain | scales with the number of magic-dependent joints | capped at 25 percent of maximum lifeforce per minute |
| Essence yield | Inherent Essence times extraction efficiency times mass | none |

Only three materials exceed 0.80 magical conductivity: Crystal at 1.00, Mithril at 0.90, and Silver at 0.80. Orichalcum reaches 0.85. Fourteen materials sit at or below 0.05 conductivity and cannot form reinforceable joints at all: Slag at 0.00, Coal at 0.01, Meat at 0.02, Dirt at 0.02, Gravel at 0.02, Coke at 0.02, Cloth at 0.05, Flesh at 0.05, Sand at 0.05, Clay at 0.05, Granite at 0.05, Crushed Granite at 0.05, Sandstone at 0.05, and Crushed Sandstone at 0.05.

## Gaps and inconsistencies

- **Gold Ore density conflicts between the two material data sets.** The main seed set gives Gold Ore a density of 5800 kg per cubic metre; the smaller test set gives 19300, the density of pure gold. This is the largest single numeric disagreement in the game data and changes the mass of anything made from Gold Ore by a factor of 3.33.
- **The full list of conflicts between the two material data sets.** The test set contains 37 materials, 34 of which also exist in the main seed set. Of those 34, the following disagree:

| Material | Property | Seed set | Test set |
|---|---|---|---|
| Gold Ore | Density | 5800 | 19300 |
| Gold Ore | Structural Strength | 0.25 | 0.20 |
| Gold Ore | Flexibility | 0.20 | 0.15 |
| Gold Ore | Magical Affinity | 0.30 | 0.40 |
| Gold Ore | Magical Conductivity | 0.40 | 0.50 |
| Gold Ore | Stability | 42 | 30 |
| Gold Ingot | Structural Strength | 0.25 | 0.50 |
| Gold Ingot | Durability | 0.30 | 0.60 |
| Gold Ingot | Magical Affinity | 0.40 | 0.60 |
| Gold Ingot | Magical Conductivity | 0.55 | 0.70 |
| Gold Ingot | Stability | 60 | 55 |
| Gold Ingot | Inherent Essence | 22.0 | 18.0 |
| Granite | Density | 2700 | 2750 |
| Granite | Structural Strength | 0.80 | 0.50 |
| Granite | Durability | 0.85 | 0.60 |
| Granite | Flexibility | 0.05 | 0.00 |
| Granite | Magical Affinity | 0.05 | 0.02 |
| Granite | Magical Conductivity | 0.05 | 0.02 |
| Granite | Stability | 70 | 50 |
| Granite | Inherent Essence | 2.0 | 1.0 |
| Granite | Family | Raw | Rock |
| Crushed Granite | Density | 2600 | 2700 |
| Crushed Granite | Structural Strength | 0.70 | 0.30 |
| Crushed Granite | Durability | 0.75 | 0.40 |
| Crushed Granite | Flexibility | 0.04 | 0.00 |
| Crushed Granite | Magical Affinity | 0.05 | 0.02 |
| Crushed Granite | Magical Conductivity | 0.05 | 0.02 |
| Crushed Granite | Stability | 68 | 40 |
| Crushed Granite | Inherent Essence | 2.0 | 0.5 |
| Crushed Granite | Family | Raw | Rock |
| Coke | Density | 1100 | 1000 |
| Coke | Structural Strength | 0.25 | 0.10 |
| Coke | Durability | 0.30 | 0.10 |
| Coke | Flexibility | 0.03 | 0.00 |
| Coke | Magical Affinity | 0.03 | 0.00 |
| Coke | Magical Conductivity | 0.02 | 0.00 |
| Coke | Stability | 30 | 15 |
| Flesh | Structural Strength | 0.10 | 0.05 |
| Flesh | Durability | 0.30 | 0.10 |
| Flesh | Magical Affinity | 0.05 | 0.00 |
| Flesh | Magical Conductivity | 0.05 | 0.00 |
| Flesh | Stability | 20 | 10 |
| Flesh | Inherent Essence | 2.0 | 1.0 |
| Leather | Density | 950 | 900 |
| Mithril | Family | Exotic | Refined Metal |

- **Wear-layer data is missing from the main seed set.** In the main seed set only Cloth carries an explicit wear-layer group, and it is set to the default value anyway. Every other material, including Iron, Steel, Mithril, Bronze, Silver, Platinum, Blacksteel, Tin, and Leather, falls back to Light Layer, slot cost 1, layer order 1. The test set assigns Heavy Layer with slot cost 3 to all eight of those metals and Medium Layer with slot cost 2 to Leather. With the main seed set in play, plate armour costs the same wear slot as a shirt, layering ordering collapses to a single tier, and the armour thickness scale is 0.17 instead of 1.00, cutting metal armour protection to about a sixth of intended.
- **Two materials exist only in the test set** and cannot be obtained in the game proper: Bone (density 1900, strength 0.60) and Cartilage (density 1100, strength 0.15).
- **The Rock family has no members in the main seed set.** Granite, Sandstone, Limestone, Basalt, and their crushed forms are all filed as Raw. The Rock family is only used by the test set.
- **MQ and AQ ranges disagree with the design range.** Design and all content generators use 0 to 100. The enforced clamp and every normalisation divisor use 1 to 1000. A "perfect" MQ 100 item therefore receives about 32 percent of the strength bonus and 9 percent of the density reduction it should. This is the single most impactful numeric inconsistency in the material model.
- **Two different quality curves are in use.** Per-part material properties use a square-root curve, while whole-item mass reduction uses an exponential diminishing-returns curve with a scale of 2.0. The two produce different values for the same MQ, and the density reduction is applied by both, so it compounds.
- **Flexibility has no mechanical effect.** It is computed, modified by AQ, scaled by durability, and displayed, but nothing in combat, armour, mining, or magic reads it.
- **Stability only matters during processing.** It has no effect on finished items, despite being described as a resistance to destabilisation and instability being a live item property.
- **Duplicate material identities.** Copper and Copper Ingot are byte-identical apart from the identifier, as are Iron and Iron Ingot except for a 0.05 difference in strength, durability, and flexibility and a 1.0 difference in essence. The duplicates exist so that gameplay code can use short identifiers, but they double the maintenance surface.
- **Molten Gold density is inconsistent with its solid form.** Molten Gold is 17300 while Gold Ingot is 19300, a 10 percent contraction that matches reality, but Molten Iron is 7000 against Iron at 7800, a 10 percent contraction, while Molten Copper is 8000 against Copper at 8900, also 10 percent. Crushed Gold Ore, however, keeps the ore density of 5800 rather than reducing it like Crushed Iron Ore does.
- **Obsidian exists as both a Raw ore and an Exotic refined material with almost identical numbers**, differing only by 0.05 strength, 0.05 durability, 0.05 affinity, 0.05 conductivity, and 5 stability. The refining step gains the player almost nothing.
- **Armour uses base material properties, not effective ones.** Armour protection, wear resistance, and maximum durability all read the raw material numbers and ignore MQ entirely, so a high-quality steel plate protects exactly as much as a poor one. Weapons do use MQ-modified properties, so the two systems disagree about what quality means.
- **Density is never reduced for armour.** The MQ density reduction is applied to weapon mass and item mass, but armour mass is recomputed from the raw density, so a high-MQ breastplate is lighter for encumbrance purposes and heavier for protection purposes at the same time.
