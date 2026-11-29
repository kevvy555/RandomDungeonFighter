# Mining and Resource Gathering

Mining is how the player turns the world into raw material. The world is a solid sphere made of voxels, each with its own material and its own pool of hit points derived from that material's density, strength and durability. Every swing of a held weapon chips away a slice of the voxel proportional to the damage dealt, drops a chunk of ore on the floor, and wears the weapon a little further. This document covers voxel hit points, swing timing, damage, yields, chunk handling, tool wear and joint failure, what happens to the terrain, how depth bands and ore veins are generated, and where the player is and is not allowed to dig.

Conventions: one tile is 0.5 metres, and one voxel occupies 0.125 cubic metres (a 0.5 m cube). Depth is expressed as a fraction of the celestial body's radius, where 0.0 is the surface and 1.0 is the centre.

## 1. How digging works

### 1.1 The swing cycle

| Step | Rule |
| --- | --- |
| 1 | The player holds the attack input; a swing fires whenever the dig cooldown reaches zero |
| 2 | If no weapon is equipped in the main hand, the swing is refused, "Need a weapon to mine!" is shown, and a 0.25 second cooldown is applied |
| 3 | The cooldown is recomputed from the weapon's swing interval, adjusted for injury and the chosen swing animation |
| 4 | Underground, the weapon's parts are turned into oriented boxes and tested against every solid tile in front of the player; on the surface, the tile under the cursor is the target |
| 5 | The swing is blocked if the cursor is over an interface panel, or on the surface if no tile is hovered |
| 6 | Contacts are resolved, stamina is spent, damage is computed, and the weapon takes wear and joint stress |
| 7 | Damage is split across the contacted tiles and applied to their voxels |
| 8 | Removed volume is banked, and once enough has accumulated it is emitted as ore chunks and visible erosion |

### 1.2 Contact resolution underground

| Rule | Value |
| --- | --- |
| Weapon reach | Sum of every part's height in metres, divided by 0.5 metres per tile |
| Reach clamp | 1.0 to 6.0 tiles |
| Reach for a weapon with no parts or zero height | 1.5 tiles |
| Tiles considered per weapon part | Every tile in the part's bounding box expanded by 1 tile, tested with an oriented box overlap against the tile's 1x1 area |
| First-wave filter | Only contacts within 0.35 tiles of the nearest contact along the facing direction are kept, so the swing stops at the first wall it meets |
| Preferred contact part | The nearest finishing part; if none, the nearest structural part; ties broken by part identifier |
| Damage split | Each contacted tile receives damage in proportion to how many separate part-tile overlaps landed on it |
| Impact stop factor | Distance from grip to impact divided by reach, clamped 0.05 to 1.0. This shortens the swing animation on a short-range hit |
| Swing interruption | Underground, the swing animation is cut short the moment a wall is struck |

### 1.3 Where the player can dig

| Restriction | Behaviour |
| --- | --- |
| Underground only when underground | Surface digging and underground digging are separate modes; each refuses input in the other |
| Must be inside the body | The target voxel must lie inside the celestial body's cross-section at the current depth slice |
| Already dug voxels | Refused silently |
| Already dug surface cells | Refused silently |
| Surface tiles blocked by map geometry | Refused silently |
| Unknown material | Hard error, "Missing material id for voxel" |
| Zero or negative damage | Hard error, "Mining damage must be positive" |
| Zero or negative resistance | Hard error, "Mining ore resistance must be positive" |
| Handling ratio below 0.05 | Swing blocked, "Can't control weapon!" |
| Weapon in the Broken state | Swing blocked, "Weapon broken!" |
| No stamina | Swing blocked, "Too exhausted!" |

There is no depth limit, no claim system, no protected region, and no tool-tier gate. Any weapon can dig any material given enough swings.

## 2. Voxel hit points and hardness

### 2.1 The hit point formula

```
voxel mass (kg)    = material density * 0.125
structural factor  = 0.25 + structural strength * 2.75
durability factor  = 0.25 + durability * 1.75
voxel HP           = max(1, 10 * voxel mass * max(0.1, structural factor) * max(0.1, durability factor))
```

The global ore resistance scale is 10.0. Raising it slows all mining uniformly.

### 2.2 Voxel hit points by material

Only these materials appear naturally in the world under the default body profile.

| Material | Density | Strength | Durability | Voxel mass (kg) | Structural factor | Durability factor | Voxel HP |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Dirt | 1500 | 0.10 | 0.10 | 187.5 | 0.525 | 0.425 | 418 |
| Sand | 1600 | 0.10 | 0.10 | 200.0 | 0.525 | 0.425 | 446 |
| Gravel | 1800 | 0.12 | 0.15 | 225.0 | 0.580 | 0.513 | 669 |
| Clay | 1800 | 0.15 | 0.20 | 225.0 | 0.663 | 0.600 | 894 |
| Coal | 1300 | 0.20 | 0.25 | 162.5 | 0.800 | 0.688 | 894 |
| Sandstone | 2300 | 0.40 | 0.45 | 287.5 | 1.350 | 1.038 | 4027 |
| Limestone | 2500 | 0.50 | 0.50 | 312.5 | 1.625 | 1.125 | 5713 |
| Gold Ore | 5800 | 0.25 | 0.30 | 725.0 | 0.938 | 0.775 | 5268 |
| Copper Ore | 4200 | 0.35 | 0.40 | 525.0 | 1.213 | 0.950 | 6047 |
| Iron Ore | 5200 | 0.30 | 0.40 | 650.0 | 1.075 | 0.950 | 6638 |
| Obsidian Ore | 2400 | 0.55 | 0.65 | 300.0 | 1.763 | 1.388 | 7336 |
| Basalt | 3000 | 0.70 | 0.75 | 375.0 | 2.175 | 1.563 | 12744 |
| Granite | 2700 | 0.80 | 0.85 | 337.5 | 2.450 | 1.738 | 14367 |

Granite is the toughest natural material at roughly 34 times the hit points of dirt.

### 2.3 Hardness

Hardness is a separate figure from hit points. It is simply the material's structural strength, with a floor of 0.1, and it feeds the wear and joint stress calculations rather than the dig speed.

| Material | Hardness |
| --- | --- |
| Dirt, Sand | 0.10 |
| Gravel | 0.12 |
| Clay | 0.15 |
| Coal | 0.20 |
| Gold Ore | 0.25 |
| Copper Ore | 0.35 |
| Sandstone | 0.40 |
| Limestone | 0.50 |
| Obsidian Ore | 0.55 |
| Basalt | 0.70 |
| Granite | 0.80 |

Hardness has no effect on how fast a voxel breaks. It only determines how quickly the weapon degrades and how much stress builds in its joints, so soft materials are safe to mine and hard materials chew through tools.

## 3. Swing damage and timing

### 3.1 Damage per swing

```
base damage = the contacted part's damage potential, or the whole weapon's damage potential if no
              specific part was resolved
swing damage = base damage * (Strength / 50) * injury strength multiplier * 0.00115
```

The mining damage scale of 0.00115 is calibrated so a starter small mining pick at Strength 50 produces roughly 0.5 kg of iron ore per minute. Blood loss also multiplies raw damage. Damage is never negative.

### 3.2 Swing interval

```
interval = 1.1 / attack speed factor, clamped to 0.35 - 4.0 seconds
interval = interval / max(0.1, injury attack speed multiplier)
interval = max(0.08, interval)
```

| Attack speed factor | Raw interval | After clamp |
| --- | --- | --- |
| 0.25 (the minimum) | 4.40 s | 4.00 s |
| 0.50 | 2.20 s | 2.20 s |
| 1.00 | 1.10 s | 1.10 s |
| 2.00 | 0.55 s | 0.55 s |
| 2.50 (the maximum) | 0.44 s | 0.44 s |

The final dig cooldown is further shaped by the animation length of the selected swing (overhead or angled) and by the injury attack speed multiplier.

### 3.3 Stamina cost

```
complexity penalty = 1 + complexity score * 0.01
handling penalty   = 1 / max(0.3, Strength / handling demand)
encumbrance scale  = 1 + encumbrance ratio * 0.5
stamina cost = max(1.0, 5.5 * complexity penalty * handling penalty * encumbrance scale)
stamina cost = stamina cost * the fatigue zone drain multiplier
```

| Constant | Value |
| --- | --- |
| Base stamina cost per swing | 5.5 |
| Minimum stamina cost per swing | 1.0 |
| Complexity multiplier per point | 0.01 |
| Handling penalty cap | 0.3 (poor handling triples the cost at most) |
| Encumbrance cost scale | 0.5 (a full load adds 50 percent) |
| Default stamina maximum | 100.0 |
| Default stamina regeneration | 5.0 per second |

## 4. Removed volume and yields

### 4.1 Volume removed per swing

```
dealt damage   = min(swing damage, current voxel HP)
removed volume = (dealt damage / voxel HP total) * 0.125 cubic metres
```

Removing a voxel's entire hit point pool therefore removes exactly 0.125 cubic metres of material in total, spread across however many swings it took.

### 4.2 Volume banking and emission

Removed volume is not emitted immediately. It is banked per voxel and released in fixed quanta so a single scrape does not produce a chunk of dust.

| Constant | Value |
| --- | --- |
| Chunk emission subdivisions per axis | 16 |
| Emission quantum volume | 0.125 / 16^3 = 0.0000305 cubic metres |
| Emission rule | Whole multiples of the quantum are released each swing; the remainder is carried over |
| On the killing blow | The entire remaining banked volume is flushed |

### 4.3 Volume jitter

Emitted volume is jittered before it becomes a chunk or an erosion mark, so chunk sizes vary visibly from swing to swing.

| Constant | Value |
| --- | --- |
| Minimum multiplier | 0.2 |
| Maximum multiplier | 1.8 |
| Distribution | Uniform |

Hit point bookkeeping and the banked volume are unaffected by jitter; only the emitted presentation and chunk volume are scaled.

### 4.4 Chunk mass

A chunk's mass is its material density multiplied by its volume, so a fully mined voxel yields the same mass as the voxel weighed.

| Material | Total mass yielded from one fully mined voxel |
| --- | --- |
| Coal | 162.5 kg |
| Dirt | 187.5 kg |
| Sand | 200.0 kg |
| Clay, Gravel | 225.0 kg |
| Sandstone | 287.5 kg |
| Obsidian Ore | 300.0 kg |
| Limestone | 312.5 kg |
| Granite | 337.5 kg |
| Basalt | 375.0 kg |
| Copper Ore | 525.0 kg |
| Iron Ore | 650.0 kg |
| Gold Ore | 725.0 kg |

### 4.5 Purity and yield of what drops

Purity and yield are not random per swing. They are derived from a deterministic hash of the voxel's position, taken at a coarse granularity, so a whole pocket of ore has a consistent quality and the player can tell a rich seam from a poor one.

| Rule | Value |
| --- | --- |
| Region granularity | 8 by 8 by 8 tiles (the absolute coordinates are shifted right by 3) |
| Purity hash seed | 7919 |
| Yield hash seed | 6271 |
| Purity rounding | 2 decimal places |
| Yield rounding | 4 decimal places |
| Default purity range when a material declares none | 0.30 to 1.00 |
| Default yield range when a material declares none | 0.01 to 1.00 |

Materials that declare their own ranges:

| Material | Purity range | Yield range | World rarity | Note |
| --- | --- | --- | --- | --- |
| Iron Ore | 0.25 - 0.75 | 0.30 - 0.80 | 1.5 | Common ore, moderate purity |
| Coal | 0.40 - 0.70 | 0.40 - 0.90 | 1.0 | Carbon purity is fairly consistent |
| Copper Ore | 0.20 - 0.65 | 0.25 - 0.75 | 2.0 | Often mixed with other minerals |
| Gold Ore | 0.15 - 0.70 | 0.05 - 0.35 | 5.0 | Highly variable, poor to exceptional seams |
| Obsidian Ore | 0.20 - 0.70 | 0.25 - 0.75 | 4.0 | |

Every other mineable material (dirt, clay, gravel, sand, sandstone, limestone, granite, basalt) falls back to the 0.30-1.00 purity and 0.01-1.00 yield defaults.

Purity becomes the material's Material Quality when it is later used for crafting (MQ equals purity times 100). Yield determines how much of a smelted batch becomes usable metal versus slag.

| Yield | Displayed grade |
| --- | --- |
| 0.67 and above | High |
| 0.34 to 0.6699 | Medium |
| Below 0.34 | Low |

## 5. Chunk items

### 5.1 Chunk shape and properties

| Property | Rule |
| --- | --- |
| Shape | Always a cube; each side is the cube root of the emitted volume |
| Mass | Material density times volume |
| Purity | From the position hash, as above |
| Yield | From the position hash, as above |
| Surface hardness | The material's structural strength |
| Name | The material's display name |

### 5.2 Where chunks land

Chunks scatter on walkable floor around the miner rather than appearing in the inventory.

| Constant | Value |
| --- | --- |
| Base scatter radius | 1.5 tiles |
| Radius random factor | 0.75 to 1.25 |
| Maximum scatter radius | 1.875 tiles |
| Placement attempts | 32 |
| Distance distribution | Square root of a uniform roll, giving an even spread across the disk |
| Fallback if no walkable tile is found | The centre of the origin tile, with plus or minus 0.1 tiles of jitter |
| Final fallback | The exact origin point |

If there is no dig state (for example on a surface without persistent terrain), the chunk goes straight into the character's carried resources instead.

### 5.3 Merging and stacking

| Rule | Value |
| --- | --- |
| Merge requires | The same material |
| Purity tolerance for merging | 0.10 |
| Merged purity | Mass-weighted average |
| Merged yield | Mass-weighted average |
| Merged shape | Recomputed as a cube from the combined volume |

Chunks with the same material but purity more than 0.10 apart stay as separate piles, which is what keeps a rich seam distinguishable from a poor one in the inventory.

### 5.4 Consuming a chunk

| Rule | Value |
| --- | --- |
| Consumption order when drawing from many chunks | Largest chunks first |
| Shrink rule | The cube's sides are each scaled by the cube root of the remaining mass fraction |
| Exhaustion threshold | Below 0.001 kg remaining, the chunk is zeroed and deactivated |

## 6. Tool wear from digging

### 6.1 Durability wear

Wear lands on the part that made contact and radiates outward through the weapon's joints.

```
wear = 0.0001 * strike intensity * target hardness / (effective material durability * (1 + MQ / 1000))
wear = wear * (1 + instability level / 1000 * 0.5)
wear on a part N joints away = contact wear * 0.3^N
```

Strike intensity is always 1.0 for mining swings.

| Constant | Value |
| --- | --- |
| Base wear per swing | 0.0001 (0.01 percent of a part's durability) |
| Vibration falloff per joint hop | 0.3 |
| Instability wear amplification | 0.5 at maximum instability |
| Wear cutoff | Secondary wear below 0.00000001 is skipped |

Because wear divides by hardness-independent durability and multiplies by hardness, the same tool wears eight times faster on granite (hardness 0.80) than on dirt (hardness 0.10).

Worked example, an iron part at MQ 60 (effective durability roughly 0.99) striking granite:

```
wear per swing = 0.0001 * 1.0 * 0.80 / (0.99 * 1.06) = 0.0000762
swings to destroy the part = 1 / 0.0000762 = about 13,100
```

The same part on dirt lasts about 105,000 swings.

### 6.2 Condition thresholds

| Durability | Effectiveness factor | Condition label |
| --- | --- | --- |
| 1.00 to 0.80 | 1.000 | Pristine |
| 0.80 down to 0.50 | 1.000 down to 0.850 | Worn |
| 0.50 down to 0.20 | 0.850 down to 0.600 | Damaged |
| 0.20 down to 0.05 | 0.600 down to 0.200 | Critical |
| Below 0.05 | 0.200 down to 0.000 | Broken |

Crossing a threshold raises a condition-change notice. When a part reaches 0 durability the player sees "Blade dulled!". When the weapon's root part reaches 0 the whole weapon becomes Broken and cannot be swung again.

### 6.3 Joint stress and parts falling off

Every mining hit also accumulates stress in the joint that holds the contact part on.

```
strike energy = contact part damage potential * (Strength / 50) * 0.00115
joint damage  = strike energy * strike intensity * hardness * 1.35
```

The 1.35 heavy-strike bonus always applies to mining because strike intensity is fixed at 1.0, which is above the 0.8 heavy threshold.

Joint capacity:

```
bond strength = average of the parent's and child's effective structural strength
geometry      = average of the parent's and child's absolute scale product, each floored at 0.05
AQ term       = clamp(average AQ / 1000, 0.2, 1.0)
capacity      = 320 * AQ term * bond strength * geometry, capped at 1,000,000
```

When accumulated stress reaches capacity, the child part and everything attached beyond it detaches, drops on the floor as salvage, and the player sees "Part detached!". A cascade check then runs, up to 32 iterations, in case the loss destabilised further joints.

### 6.4 Magic instability

| Constant | Value |
| --- | --- |
| Instability added per mining swing (magic-dependent weapons only) | 0.05 |
| Critical threshold | 700 |
| Collapse threshold | 900 |
| Maximum | 1000 |

At 0.05 per swing it takes 14,000 swings to reach the critical threshold from zero. Detached and dropped parts land within 1.5 tiles of the player in each axis.

## 7. What happens to the terrain

### 7.1 Erosion before breakthrough

A voxel that has been hit but not destroyed shows partial excavation. Each voxel face carries a removal mask.

| Constant | Value |
| --- | --- |
| Erosion mask resolution | 64 by 64 pixels per voxel |
| Maximum stamps per swing | 16 |
| Stamp mask source size | 48 pixels |
| Stamp variants | 8 |
| Stamp count | Removed volume divided by the emission quantum, capped at 16, minimum 1 |
| Stamp diameter | The cube root of the per-stamp volume, converted to a fraction of a tile, clamped to 2 to 64 pixels |
| Placement mode | Frontier-biased, favouring pixels next to already-removed pixels and biased toward the side the player struck from |
| Side band depth | 15 percent of the mask plus 75 percent of the current fill ratio, so early digging is tightly bound to the struck face and widens inward |
| Weight range for the direction bias | 0.2 to 2.4 |
| Safety cap | At least one pixel must remain solid while the voxel still has hit points; the removable fraction is (1 - HP fraction + 0.01), capped at 0.999 |

The eight erosion sides are north, north-east, east, south-east, south, south-west, west and north-west, chosen from the direction between the miner and the voxel centre.

### 7.2 On breakthrough

| Effect | Behaviour |
| --- | --- |
| Voxel marked dug | The voxel joins the dug set for the celestial body and is now open space |
| Hit points cleared | The voxel's hit point entry is removed |
| Erosion mask cleared | The partial mask is discarded |
| Banked volume flushed | All remaining banked volume is emitted at once |
| Map refresh | The current depth slice or the surface projection is rebuilt so the new opening is walkable |

### 7.3 Passability and structure

| Terrain state | Meaning |
| --- | --- |
| Solid | Blocks movement, can be mined |
| Dug | Open, walkable |
| Shaft | A dug voxel additionally flagged as a vertical connector, letting the player move up and down |
| Stairs | A dug voxel additionally flagged as a connector between dungeon levels |
| Surface dug | A surface grid cell that has been excavated, tracked separately from underground voxels |

Digging can be reversed: a voxel can be returned to solid rock, which does not clear its shaft or stairs flags.

There is no collapse, cave-in, load-bearing or support system. Removing every voxel around an overhang leaves it floating.

## 8. Depth bands

The celestial body's composition is defined by ordered depth bands. Depth is a fraction of the radius, computed from the voxel's distance to the body's centre:

```
depth fraction = clamp(1 - (distance to centre / radius), 0, 1)
```

A voxel matches the first band whose range contains its depth fraction. If no band matches, the body's default material is used, which is granite in the standard profile.

### 8.1 The default earth-like profile

| Band | Depth fraction | Primary rock | Vein materials |
| --- | --- | --- | --- |
| Near-surface | 0.00 to 0.05 | Dirt | Gravel, Clay |
| Shallow rock | 0.05 to 0.20 | Sandstone | Coal, Copper Ore |
| Mid rock | 0.20 to 0.50 | Limestone | Iron Ore, Copper Ore |
| Deep rock | 0.50 to 0.80 | Granite | Iron Ore, Gold Ore, Basalt |
| Core | 0.80 to 1.00 | Basalt | Obsidian Ore, Gold Ore |

Consequences for the player:

- Coal is only found in the top fifth of the body and never deeper.
- Copper appears in two adjacent bands, from 0.05 all the way to 0.50, making it the widest-spread ore.
- Iron spans 0.20 to 0.80, the deepest common metal.
- Gold appears only below the halfway point and is the rarest ore in both bands it occupies.
- Obsidian ore exists only in the core band below 0.80.
- Sand, which has a mining profile and an extraction recipe, never appears in any band.

## 9. Ore vein generation

### 9.1 The clump model

Veins are placed on a coarse grid rather than by noise, which produces discrete pockets with clear boundaries.

| Step | Rule |
| --- | --- |
| 1 | The world is divided into cubic cells of the vein's cell size, measured in tiles |
| 2 | For the tile being tested, all 27 cells in the surrounding 3 by 3 by 3 neighbourhood are examined so clumps near a cell edge still reach across |
| 3 | Each cell is hashed with a seed unique to the vein type and the cell position |
| 4 | A cell spawns a vein centre if its spawn roll is below (spawn chance divided by the square root of rarity) |
| 5 | The clump radius is min radius + (max radius - min radius) * (a second roll raised to the size exponent) |
| 6 | The clump centre sits at a hashed random position within the cell |
| 7 | If the tile is within the radius of any spawned clump, that vein's material is used |
| 8 | Veins are evaluated in the order listed for the band; the first match wins |

Rarity scaling by square root means rarity 1 gives the full spawn chance, rarity 4 halves it, and rarity 9 gives a third.

The size exponent controls how rare big pockets are. With an exponent of 3, only 12.5 percent of clumps reach half the maximum radius or more; with an exponent of 4 it drops to 6.25 percent.

### 9.2 Complete vein table

| Band | Vein | Cell size (tiles) | Base spawn chance | Rarity | Effective spawn chance | Min radius | Max radius | Size exponent |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Near-surface | Gravel | 12 | 0.70 | 1.0 | 0.700 | 1 | 6 | 3.0 |
| Near-surface | Clay | 14 | 0.60 | 1.0 | 0.600 | 1 | 5 | 3.0 |
| Shallow rock | Coal | 14 | 0.70 | 1.0 | 0.700 | 1 | 8 | 3.0 |
| Shallow rock | Copper Ore | 18 | 0.60 | 2.0 | 0.424 | 1 | 6 | 3.5 |
| Mid rock | Iron Ore | 16 | 0.65 | 1.5 | 0.531 | 1 | 8 | 3.0 |
| Mid rock | Copper Ore | 20 | 0.55 | 2.0 | 0.389 | 1 | 6 | 3.5 |
| Deep rock | Iron Ore | 18 | 0.60 | 1.5 | 0.490 | 1 | 7 | 3.0 |
| Deep rock | Gold Ore | 22 | 0.50 | 5.0 | 0.224 | 1 | 5 | 4.0 |
| Deep rock | Basalt | 12 | 0.70 | 1.0 | 0.700 | 2 | 10 | 3.0 |
| Core | Obsidian Ore | 20 | 0.55 | 4.0 | 0.275 | 1 | 6 | 3.5 |
| Core | Gold Ore | 24 | 0.45 | 5.0 | 0.201 | 1 | 5 | 4.0 |

### 9.3 Expected clump sizes

The average radius is min + (max - min) / (exponent + 1).

| Vein | Min | Max | Exponent | Average radius (tiles) | Average radius (metres) |
| --- | --- | --- | --- | --- | --- |
| Gravel | 1 | 6 | 3.0 | 2.25 | 1.13 |
| Clay | 1 | 5 | 3.0 | 2.00 | 1.00 |
| Coal | 1 | 8 | 3.0 | 2.75 | 1.38 |
| Copper Ore (shallow) | 1 | 6 | 3.5 | 2.11 | 1.06 |
| Iron Ore (mid) | 1 | 8 | 3.0 | 2.75 | 1.38 |
| Copper Ore (mid) | 1 | 6 | 3.5 | 2.11 | 1.06 |
| Iron Ore (deep) | 1 | 7 | 3.0 | 2.50 | 1.25 |
| Gold Ore (deep) | 1 | 5 | 4.0 | 1.80 | 0.90 |
| Basalt | 2 | 10 | 3.0 | 4.00 | 2.00 |
| Obsidian Ore | 1 | 6 | 3.5 | 2.11 | 1.06 |
| Gold Ore (core) | 1 | 5 | 4.0 | 1.80 | 0.90 |

A maximum-size iron vein at radius 8 tiles is a sphere roughly 8 metres across containing about 2,145 voxels, which at 650 kg per voxel is close to 1,400 tonnes of ore.

### 9.4 Vein priority

Within a band, veins are checked in listed order and the first hit wins. This means:

- In the deep rock band, iron beats gold beats basalt where clumps overlap, so gold pockets are eaten by any overlapping iron pocket.
- In the core band, obsidian ore takes precedence over gold.
- In the mid rock band, iron takes precedence over copper.

## 10. Reference constants

| Constant | Value |
| --- | --- |
| Metres per tile | 0.5 |
| Voxel volume | 0.125 cubic metres |
| Ore resistance scale | 10.0 |
| Mining damage scale | 0.00115 |
| Mining joint damage scale | 0.00115 |
| Joint capacity scale | 320.0 |
| Minimum joint AQ term | 0.2 |
| Base swing interval | 1.1 s |
| Minimum swing interval | 0.35 s |
| Maximum swing interval | 4.0 s |
| Absolute cooldown floor after injury scaling | 0.08 s |
| No-weapon dig cooldown | 0.25 s |
| Base stamina cost per swing | 5.5 |
| Minimum stamina cost per swing | 1.0 |
| Base wear per swing | 0.0001 |
| Vibration falloff per joint | 0.3 |
| Instability wear amplification | 0.5 |
| Instability per mining swing | 0.05 |
| Volume jitter range | 0.2 to 1.8 |
| Emission subdivisions per axis | 16 |
| Emission quantum volume | 0.0000305 cubic metres |
| Erosion mask resolution | 64 by 64 |
| Maximum erosion stamps per swing | 16 |
| Chunk purity merge tolerance | 0.10 |
| Chunk exhaustion threshold | 0.001 kg |
| Chunk scatter base radius | 1.5 tiles |
| Chunk scatter maximum radius | 1.875 tiles |
| Chunk scatter attempts | 32 |
| Weapon reach clamp | 1.0 to 6.0 tiles |
| Contact seam tolerance | 0.35 tiles |

## Gaps and inconsistencies

- **There are no mining tools, only weapons.** Nothing in the game distinguishes a pick from a sword when digging. There is no tool requirement, no tool tier, no material gate, and no bonus for using an appropriate tool. The three mining pick heads and the mining sledge hammer head are ordinary finishing parts that happen to be large and heavy, and their only advantage is a higher damage potential.
- **Tool effectiveness does not vary by material.** Dig speed is damage divided by voxel hit points, with no interaction between the tool's material or shape and the target's material. A wooden club and a mithril pick differ only in mass.
- **Hardness has no effect on dig speed.** Hardness is only consumed by the wear and joint stress systems, so the granite-versus-dirt difference in dig time comes entirely from voxel hit points, while hardness independently makes tools break faster.
- **Volume jitter breaks mass conservation.** Emitted volume is scaled by a uniform 0.2 to 1.8 multiplier per emission, while hit point bookkeeping stays exact. Over many swings this averages out to the correct 0.125 cubic metres per voxel, but any individual voxel can yield anywhere from a fifth to nearly double its true mass, and the yield is not corrected on breakthrough.
- **No collapse, support or cave-in system exists.** Nothing tracks whether excavated rock is supported. Terrain can be hollowed out completely with no structural consequence, and the terms "collapse" and "support" appear nowhere in the world simulation.
- **A single voxel produces an implausible amount of ore.** One iron ore voxel yields 650 kg and one gold ore voxel yields 725 kg. A single average-size iron vein at radius 8 tiles holds well over a thousand tonnes, which dwarfs any realistic crafting demand (the most expensive weapon in the catalogue costs 21 kg).
- **Sand is unreachable.** Sand has a full material definition, an extraction recipe and a mining profile, but no depth band or vein places it anywhere in the world.
- **Several mineable materials have no processing route.** Dirt, clay, gravel and sand can be mined but can only ever be turned into essence; none of them feeds a crushing, smelting or purification chain.
- **The reach used to find contacts does not match the reach shown to the player.** The contact system sums the heights of every part including augments and clamps the result to 1.0-6.0 tiles. The weapon's displayed reach stat excludes augment parts and is not clamped, so the two figures disagree for any weapon with augments or a total height outside the clamp.
- **Four weapon archetypes have their contact reach forced up.** The Axe, Hammer, Dagger and War Pick all total less than 0.5 metres of part height, which is under 1.0 tile, so the clamp raises their effective mining reach to a full tile regardless of how short they are.
- **Every mining hit counts as a heavy strike.** Strike intensity is hardcoded to 1.0, which exceeds the 0.8 heavy threshold, so the 1.35 heavy multiplier is applied to joint damage on every single swing and the non-heavy path never runs during mining.
- **Assembly Quality does not affect joint survival in practice.** Joint capacity normalises the average AQ against a 1000-point limit and then clamps it to a minimum of 0.2. Since a crafter can only produce AQ up to 100, every player-made tool sits on that floor and loses parts at the same rate regardless of build quality.
- **Overall weapon condition treats every part as equally important.** The condition figure that drives the "Weapon damaged" and "Weapon critical!" warnings is documented as weighting structural parts 1.0, finishing 0.7 and augment 0.3, but the weight is always 1.0. A decorative gem wearing out counts as much as the haft.
- **The joint capacity tuning comment does not match its value.** The tuning notes describe a default of 80 targeting 75 to 225 mining hits on iron ore, but the value in use is 320, which is four times higher.
- **Purity and yield are shared across 8-tile regions regardless of vein boundaries.** Because the quality hash uses coordinates shifted by 3 bits, a single 8 by 8 by 8 region has one purity and one yield value even if it straddles two different vein clumps or a vein and the surrounding rock.
- **Ore quality ignores depth.** A gold vein at depth 0.51 has exactly the same purity distribution as one at depth 0.99, so there is no incentive to dig deeper for better material within a band.
- **Chunks dropped on the surface may vanish.** When no persistent dig state exists, mined chunks are added straight to the character's carried resources rather than dropped, which silently bypasses the carry-weight and scatter systems.
- **Extraction and mining ranges conflict for gold.** Gold ore has the lowest yield range in the game (0.05 to 0.35), so most gold seams smelt into more slag than metal, yet gold ore is the highest-mass voxel in the world at 725 kg, meaning a poor gold seam still produces a very large amount of raw material.
- **Vein priority silently deletes gold.** In both bands where gold appears it is listed after a much more common vein (iron at effective chance 0.490 in deep rock, obsidian at 0.275 in the core), and because the first matching vein wins, any gold clump overlapping one of those is replaced entirely.
