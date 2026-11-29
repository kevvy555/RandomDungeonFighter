# Crafting and Assembly

Crafting in Random Dungeon Fighter is a two-stage activity. First the player fabricates individual parts from refined material, spending material mass and stamping each part with a Material Quality (MQ) and an Assembly Quality (AQ) number. Second the player lays those parts out on an assembly canvas and snaps them together at anchor points, forming a connected graph that becomes a finished item. Nothing about a weapon is authored as a whole: mass, reach, damage, handling, attack speed and joint strength all emerge from which parts were used, what material they were made from, how they were positioned, and how good the crafter was. This document covers the whole loop, the numbers behind it, the full part catalogue, the 16 weapon archetypes, and every validation rule that can stop a build.

Conventions used throughout: one tile equals 0.5 metres. Part dimensions are authored in metres. MQ and AQ are presented to the player on a 0-100 scale, but the underlying limit range is 1-1000 (see section 2.3), which matters for several formulas.

## 1. The crafting loop end to end

### 1.1 Stage order

| Step | What the player does | What the game does |
| --- | --- | --- |
| 1 | Mines or buys raw material | Raw material arrives as resource chunks with a mass, volume, purity and yield |
| 2 | Processes material at a workshop | Purity and properties change (covered in the Material Processing document) |
| 3 | Opens the assembly canvas | An empty item shell is created with no root part |
| 4 | Picks a part definition and a material stack | Material cost is computed and checked against carried mass |
| 5 | Confirms the part | Mass is deducted, the part is fabricated with an MQ and AQ, and it is dropped onto the canvas unconnected |
| 6 | Drags the part near another part | Snap candidates are computed against every compatible anchor slot |
| 7 | Releases inside snap range | The connection is created, the part is repositioned to align anchors, and the item graph is revalidated |
| 8 | Repeats steps 4-7 | Derived stats are recomputed continuously and shown in the summary panel |
| 9 | Names and finalizes the item | Full graph validation runs; on success the item becomes Finalized and usable |

### 1.2 Item lifecycle states

| State | Meaning | Can be finalized? |
| --- | --- | --- |
| Draft | Under construction on the canvas | Yes, if validation passes |
| Finalized | Completed and usable in the world | Already finalized |
| Invalid | Validation failed after a detach or finalize attempt | Blocked |
| Broken | Root structural part durability reached 0 | Blocked |

The finalize button is only enabled while the live validation result is valid. Attempting to finalize an Invalid or Broken item is refused outright with the message "Cannot finalize: item is <state>". A blank or whitespace-only name is refused with "Name is required."

### 1.3 Canvas layout constants

| Constant | Value | Purpose |
| --- | --- | --- |
| Panel margin | 10 px | Outer margin of the three-column workshop layout |
| Panel gap | 8 px | Gap between the three columns |
| Left panel width ratio | 0.25 of usable width | Part and material picker |
| Canvas width ratio | 0.375 of usable width | The assembly surface |
| Summary panel width | Remainder of usable width | Derived stats and validation readout |
| First loose part offset | 100, 100 | Placement of the very first part dropped on an empty canvas |
| Placement base distance | 150 | Radius for the first ring of loose parts |
| Placement ring step | 50 | Extra radius added every 6 parts |
| Placement angle step | 60 degrees | Angular spacing between consecutive loose parts |
| Snap search distance | 50 world units | Maximum distance at which a snap candidate is considered |
| Minimum click half-extent | 6 px | Floor on a part's clickable box so tiny parts stay selectable |

Loose parts are scattered deterministically. Part number N (zero-based) is placed at angle `(N * 60) mod 360` degrees and distance `150 + floor(N / 6) * 50`. The first part on an empty canvas ignores this and is placed at the fixed first-part offset.

## 2. Part fabrication

### 2.1 Inputs

Fabricating one part requires:

- A part definition chosen from the part library.
- A material stack from the crafter's carried resource chunks, aggregated by material id.
- The crafter's crafting skill, which becomes the part's AQ.

### 2.2 Material cost

Material cost is charged in kilograms and is driven purely by the part's authored footprint:

```
material cost (kg) = max(1.0, DefaultWidth * DefaultHeight * 100)
```

Depth is not part of the cost. The floor of 1.0 kg means very small parts (gems, runes, spikes, dagger blades, small mace heads) all cost exactly 1.0 kg.

Cost checks and deduction:

| Rule | Value / behaviour |
| --- | --- |
| Sufficiency test | Carried mass of the chosen material must be greater than or equal to the cost |
| Failure message | "Insufficient material (need X, have Y)" and the part is not created |
| Deduction order | Largest resource chunks are drawn from first |
| Deduction success threshold | At least 99 percent of the required mass must actually be removed |
| Deduction failure message | "Failed to deduct material" and the part is not created |
| Refund on fabrication error | The full cost is returned as a new resource chunk at purity `MQ / 100` |
| Chunk exhaustion | A chunk with less than 0.001 kg remaining is emptied and deactivated |
| Chunk shrink rule | Remaining chunks keep a cube shape; each side is scaled by the cube root of the remaining mass fraction |

### 2.3 How MQ is determined

MQ comes from the material, not from the crafter. Each carried material is summarised across all chunks of that material:

```
average purity = sum(purity_i * weight_i) / sum(weight_i)      where weight_i = chunk mass (or volume if mass is 0)
MQ = round(average purity * 100)
```

So a stack of 0.62-purity iron ore yields MQ 62. Purity is set at mining time and modified by processing, which is the only way a player raises MQ.

### 2.4 How AQ is determined

AQ comes from the crafter, not from the material:

```
AQ = clamp(crafting skill, 0, 100)
```

The fabrication step itself first writes AQ as `clamp(MQ, 0, 100)` and then the canvas immediately overwrites it with the crafter's skill, so the crafter's skill is the value that survives.

### 2.5 Initial instability

Every freshly fabricated part carries a starting instability value:

```
initial instability = floor((1 - AQ/100) * 15)
```

| AQ | Initial instability |
| --- | --- |
| 0 | 15 |
| 25 | 11 |
| 50 | 7 |
| 75 | 3 |
| 100 | 0 |

Freshly fabricated parts always start at durability 1.0 (Pristine).

### 2.6 Material category gating

Each part category only accepts certain material families. Fabrication throws an outright rejection if the chosen material is outside the allowed set.

| Part category | Allowed material categories |
| --- | --- |
| Structural | Refined Metal, Organic |
| Finishing | Refined Metal, Crystal, Exotic |
| Augment | Crystal, Exotic, Refined Metal |

### 2.7 Optional chunk consumption path

A secondary fabrication path exists where explicit resource chunk ids are supplied instead of drawing from an aggregated stack. In that path the required mass is `DefaultWidth * DefaultHeight * DefaultDepth * material density`, i.e. a true volumetric mass rather than the flat footprint cost. All named chunks must be active and must match the primary material id exactly, and the total available mass must reach at least 99 percent of the requirement.

## 3. The part catalogue

All dimensions are in metres. "Cost" is the fabrication material cost in kilograms. "Volume" is width by height by depth in cubic metres, which combined with the material density gives the part's physical mass.

### 3.1 Structural parts (weapon frames)

| Part | Width | Height | Depth | Volume (m3) | Cost (kg) | Major anchors | Augment anchors | Grip | Contact weight | Damage type |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Short Pole | 0.030 | 0.950 | 0.045 | 0.0012825 | 2.85 | 2 | 1 | Yes | 0.20 | Blunt |
| Long Pole | 0.032 | 1.650 | 0.048 | 0.0025344 | 5.28 | 2 | 2 | Yes | 0.20 | Blunt |
| Handle | 0.038 | 0.130 | 0.042 | 0.0002075 | 1.00 | 2 | 1 | Yes | 0.25 | Blunt |
| Dagger Grip | 0.032 | 0.085 | 0.038 | 0.0001034 | 1.00 | 1 | 0 | Yes | 0.25 | Blunt |
| Small Haft | 0.030 | 0.720 | 0.044 | 0.0009504 | 2.16 | 2 | 1 | Yes | 0.22 | Blunt |
| Medium Haft | 0.036 | 1.080 | 0.048 | 0.0018662 | 3.89 | 2 | 1 | Yes | 0.20 | Blunt |
| Great Haft | 0.042 | 1.420 | 0.052 | 0.0031013 | 5.96 | 2 | 3 | Yes | 0.18 | Blunt |
| Staff | 0.028 | 1.950 | 0.045 | 0.0024570 | 5.46 | 2 | 2 | Yes | 0.20 | Blunt |

### 3.2 Finishing parts (striking surfaces)

| Part | Width | Height | Depth | Volume (m3) | Cost (kg) | Major anchors | Augment anchors | Contact weight | Damage type |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Short Blade | 0.042 | 0.580 | 0.018 | 0.0004385 | 2.44 | 1 | 2 | 0.90 | Slashing |
| Long Blade | 0.048 | 0.880 | 0.020 | 0.0008448 | 4.22 | 1 | 3 | 0.90 | Slashing |
| Dagger Blade | 0.032 | 0.200 | 0.014 | 0.0000896 | 1.00 | 1 | 1 | 0.90 | Slashing |
| Greatsword Blade | 0.085 | 1.150 | 0.022 | 0.0021505 | 9.78 | 1 | 3 | 0.90 | Slashing |
| Axe Head | 0.170 | 0.200 | 0.095 | 0.0032300 | 3.40 | 1 | 1 | 0.85 | Slashing |
| Small Axe Head | 0.110 | 0.140 | 0.075 | 0.0011550 | 1.54 | 1 | 1 | 0.85 | Slashing |
| Large Axe Head | 0.210 | 0.260 | 0.120 | 0.0065520 | 5.46 | 1 | 1 | 0.85 | Slashing |
| Spear Point | 0.035 | 0.320 | 0.028 | 0.0003136 | 1.12 | 1 | 1 | 0.90 | Piercing |
| Hammer Head | 0.150 | 0.110 | 0.100 | 0.0016500 | 1.65 | 1 | 1 | 0.85 | Blunt |
| Small Hammer Head | 0.095 | 0.075 | 0.085 | 0.0006056 | 1.00 | 1 | 1 | 0.85 | Blunt |
| Large Hammer Head | 0.190 | 0.140 | 0.110 | 0.0029260 | 2.66 | 1 | 1 | 0.85 | Blunt |
| Mining Sledge Hammer Head | 0.190 | 0.140 | 0.110 | 0.0029260 | 2.66 | 1 | 1 | 0.85 | Blunt |
| Mace Head | 0.130 | 0.130 | 0.120 | 0.0020280 | 1.69 | 1 | 1 | 0.90 | Blunt |
| Small Mace Head | 0.075 | 0.075 | 0.075 | 0.0004219 | 1.00 | 1 | 1 | 0.90 | Blunt |
| Large Mace Head | 0.150 | 0.150 | 0.130 | 0.0029250 | 2.25 | 1 | 1 | 0.90 | Blunt |
| Flail Head | 0.110 | 0.110 | 0.100 | 0.0012100 | 1.21 | 1 | 1 | 0.85 | Blunt |
| Mining Pick Head Small | 0.500 | 0.100 | 0.100 | 0.0050000 | 5.00 | 1 | 1 | 0.90 | Piercing |
| Mining Pick Head Medium | 1.000 | 0.200 | 0.200 | 0.0400000 | 20.00 | 1 | 1 | 1.80 | Piercing |
| Mining Pick Head Large | 2.000 | 0.300 | 0.300 | 0.1800000 | 60.00 | 1 | 1 | 3.60 | Piercing |
| Dungeon Key | 0.020 | 0.030 | 0.005 | 0.0000030 | 1.00 | 0 | 0 | 0.20 | Blunt |

### 3.3 Augment parts

| Part | Width | Height | Depth | Volume (m3) | Cost (kg) | Major anchors | Augment anchors |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Small Gem | 0.012 | 0.012 | 0.010 | 0.00000144 | 1.00 | 0 | 1 |
| Spike | 0.012 | 0.038 | 0.012 | 0.00000547 | 1.00 | 0 | 1 |
| Rune Slot | 0.022 | 0.022 | 0.008 | 0.00000387 | 1.00 | 0 | 1 |

Augment parts contribute no combat profile and no physical reach. They still add mass, complexity and instability.

### 3.4 Container parts

| Part | Width | Height | Depth | Cost (kg) | Compartment volume | Compartment weight | Worn on |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Small Pouch | 0.150 | 0.100 | 0.050 | 1.50 | 2.0 | 3.0 | Not wearable |
| Cloth Bag | 0.200 | 0.220 | 0.100 | 4.40 | 5.0 | 6.0 | Torso |
| Leather Bag | 0.250 | 0.300 | 0.150 | 7.50 | 10.0 | 15.0 | Torso |
| Backpack | 0.300 | 0.450 | 0.200 | 13.50 | 25.0 | 30.0 | Torso |
| Large Sack | 0.350 | 0.500 | 0.250 | 17.50 | 30.0 | 40.0 | Torso |

Containers are structural parts with the container frame role. They have no major anchors and no augment anchors, so they are always single-part items.

### 3.5 Armour parts

| Part | Width | Height | Depth | Thickness | Cost (kg) | Augment anchors |
| --- | --- | --- | --- | --- | --- | --- |
| Chestplate | 0.850 | 0.880 | 0.450 | 4.0 | 74.80 | 1 |
| Helmet | 0.340 | 0.350 | 0.330 | 3.0 | 11.90 | 1 |
| Pauldron | 0.180 | 0.480 | 0.180 | 2.5 | 8.64 | 0 |
| Gauntlet | 0.180 | 0.430 | 0.180 | 2.0 | 7.74 | 0 |
| Greave | 0.210 | 0.600 | 0.210 | 2.5 | 12.60 | 0 |
| Greave (Lower) | 0.190 | 0.550 | 0.190 | 2.0 | 10.45 | 0 |
| Boot | 0.180 | 0.110 | 0.400 | 2.0 | 1.98 | 0 |
| Mantle | 0.240 | 0.400 | 0.150 | 1.5 | 9.60 | 0 |
| Hand Wrap | 0.140 | 0.200 | 0.120 | 1.0 | 2.80 | 0 |
| Finger Wrap | 0.050 | 0.070 | 0.050 | 0.5 | 1.00 | 0 |

## 4. Anchors, snapping and connections

### 4.1 Anchor kinds

| Kind | Purpose | Allows multiple children | Max children | Snap radius (local) |
| --- | --- | --- | --- | --- |
| Major | Load-bearing structural connection between frames and heads | No | 1 | 30.0 |
| Augment | Decorative or magical attachment point | No | 1 | 30.0 |
| Grip | Marks where hands hold the weapon | No | 0 | 20.0 |

### 4.2 Anchor placement on a part

Anchor positions are generated from the part's authored anchor counts, expressed in normalised part space where 0,0 is one corner and 1,1 the opposite corner.

| Anchor set | Position rule |
| --- | --- |
| Major anchor i of N, when N is 1 | x = 0.5, y = 0.5 |
| Major anchor i of N, when N is 2 or more | x = 0.5, y = i / (N - 1), so the first sits at one end and the last at the other |
| Augment anchor i of N | angle = 45 degrees + (i / N) * 360 degrees, x = 0.5 + cos(angle) * 0.5, y = 0.5 + sin(angle) * 0.5 |
| Primary grip | x = 0.5, y = 0.88, snap rotation 0 degrees |

A primary grip anchor is only generated on structural parts whose assembly role is weapon frame. All eight weapon frame parts have one.

### 4.3 Which anchor kind a dragged part uses

| Dragged part category | Anchor kind used for snapping |
| --- | --- |
| Structural | Major |
| Finishing | Major |
| Augment | Augment |
| Anything else | Major |

### 4.4 Snap candidate search

When a part is dragged, every anchor of the matching kind on every other part in the item is evaluated:

1. The parent anchor must pass the full attachment feasibility test in section 4.6.
2. The parent anchor's world position is the parent's transform plus its local anchor offset, scaled by the parent's scale and rotated by the parent's rotation.
3. Every anchor of the matching kind on the dragged part is measured against that parent anchor; the closest one wins.
4. The effective maximum distance is `min(50.0, parent snap radius * average of the parent's absolute X and Y scale)`.
5. Candidates further away than that are discarded.
6. Score is `1 - (distance / max distance)`, so a perfect overlap scores 1.0 and a candidate at the edge of range scores 0.0.
7. Candidates are ordered by descending score, then by part id, then by anchor slot id. The highest scoring candidate is the one applied.

### 4.5 Snapped transform

Once a candidate is applied, the child is repositioned so its chosen anchor lands exactly on the parent's anchor:

```
new rotation = normalize(parent rotation + anchor snap rotation + child's own rotation)
rotated offset = child anchor local offset (scaled by child scale) rotated by the new rotation
new position = parent anchor world position - rotated offset
```

Child scale is preserved. Rotation is normalised into 0-360 degrees. The default anchor snap rotation is 0 degrees for every anchor in the seeded part library, so in practice the child inherits the parent's rotation plus whatever rotation the player applied to the child.

### 4.6 Attachment feasibility rules

A proposed connection is rejected if any of these hold:

| Rule | Failure reason shown |
| --- | --- |
| Parent part not in the item | "Parent part not found in item." |
| Child part not in the item | "Child part not found in item." |
| Parent and child are the same part | "Cannot attach a part to itself." |
| Major connection without a slot id | "Major attachments require an explicit anchorSlotId." |
| Named slot does not exist on the parent, or its kind does not match | "Anchor slot 'X' not found for kind 'Y'." |
| Slot already has a child and does not allow multiple | "Anchor slot 'X' does not allow multiple children." |
| Slot is at its child cap | "Anchor slot 'X' is at MaxChildren (N)." |
| The exact same parent, child, kind and slot connection already exists | "This exact connection already exists." |
| Adding a major link would exceed the major link cap | "Exceeds MaxMajorLinks (128)." |
| The child would sit deeper than the major depth cap | "Exceeds MaxMajorDepth (32)." |
| The undirected cycle count would exceed the cycle cap | "Exceeds MaxCycles (16)." |
| The child can already reach the parent through major links | "Would create a directed loop (child is already an ancestor of parent)." |

If a snap is refused the canvas shows "Cannot snap: " followed by the joined list of reasons.

### 4.7 Overlap and orientation

There is no geometric overlap test. Parts may visually intersect freely; the only spatial constraint on a connection is the snap distance. Orientation is not constrained either: a part can be rotated to any angle and will still snap, inheriting the parent's rotation plus its own.

Part selection on the canvas uses an axis-aligned box test. A click selects the part whose box contains the cursor and whose centre is nearest; the half-extent of that box is `max(default size * scale / 2, 6 px)`.

### 4.8 Attach and detach behaviour

| Operation | Behaviour |
| --- | --- |
| Attach | The connection is added, the whole graph is validated, and on failure the connection is rolled back and the item is left untouched |
| Detach a connected part | All incoming connections to that part are removed, then every part no longer reachable from the root through major links is removed from the item |
| Detach a loose part | The part is simply removed from the canvas |
| Detach result | If the remaining graph fails validation, the item is marked Invalid |
| Delete the root part | Refused with "Cannot delete root part" |
| Selection after delete | Selection returns to the root part |

The first part added to an item with no valid root is automatically promoted to root.

## 5. Quality limits and how MQ and AQ change an item

### 5.1 Hard limits

| Limit | Value |
| --- | --- |
| Max total parts | 128 |
| Max structural parts | 64 |
| Max finishing parts | 64 |
| Max augment parts | 256 |
| Max major links | 128 |
| Max major depth | 32 |
| Max undirected cycles | 16 |
| Max multi-finishing per major anchor | 8 |
| Max augments per host part | 16 |
| Max augment nesting depth | 8 |
| Max total augments | 256 |
| Max active amplifiers | 16 |
| Max part scale multiplier | 20.0 |
| Max item extent | 64.0 tiles |
| Max item mass | 5000.0 kg |
| MQ range | 1 to 1000 |
| AQ range | 1 to 1000 |
| Instability max | 1000 |
| Instability critical threshold | 700 |
| Instability collapse threshold | 900 |
| Max detach cascade iterations | 32 |
| Max stress | 1,000,000 |
| Min handling ratio to start an attack | 0.05 |

### 5.2 MQ effects on material properties

MQ is normalised across the full 1-1000 limit range and then run through a square-root curve, so early MQ points matter far more than later ones.

```
mqNorm = (MQ - 1) / 999
mqCurve = sqrt(mqNorm)
```

| Property | Multiplier | Value at MQ 60 | Value at MQ 100 |
| --- | --- | --- | --- |
| Structural strength | 1 + mqCurve * 1.0 | 1.243 | 1.316 |
| Durability | 1 + mqCurve * 1.0 | 1.243 | 1.316 |
| Magical conductivity | 1 + mqCurve * 1.0 | 1.243 | 1.316 |
| Density | 1 - mqCurve * 0.25 | 0.939 | 0.921 |

Stability and inherent essence are never changed by MQ; they are intrinsic and only move through material processing.

### 5.3 AQ effects on material properties

```
aqNorm = (AQ - 1) / 999
aqCurve = sqrt(aqNorm)
```

| Property | Multiplier | Value at AQ 50 | Value at AQ 100 |
| --- | --- | --- | --- |
| Flexibility | 1 + aqCurve * 0.10 | 1.022 | 1.032 |
| Magical affinity | 1 + aqCurve * 0.10 | 1.022 | 1.032 |

### 5.4 AQ effects at the derived level

The derived stat layer uses a different curve, an exponential diminishing return with scale 2.0. At the maximum normalised quality it delivers about 86 percent of the cap.

```
factor = 1 - e^(-qualityNorm * 2.0)
```

| Derived modifier | Cap | Formula |
| --- | --- | --- |
| Density reduction from MQ | 0.25 | cap * factor(mqNorm) |
| Handling demand reduction from AQ | 0.35 | cap * factor(aqNorm) |
| Edge precision bonus to damage from AQ | 0.35 | cap * factor(aqNorm) |
| Reinforcement drain reduction from AQ | 0.35 | cap * factor(aqNorm) |
| Anchor tolerance multiplier from AQ | 2.0 | Declared but not applied anywhere |

### 5.5 Durability effectiveness

Worn parts contribute weaker physical properties. Structural strength, durability and flexibility are all scaled by an effectiveness factor. Magical properties are never reduced by wear.

| Durability | Effectiveness factor | Condition label |
| --- | --- | --- |
| 1.00 to 0.80 | 1.000 | Pristine |
| 0.80 down to 0.50 | 1.000 down to 0.850 | Worn |
| 0.50 down to 0.20 | 0.850 down to 0.600 | Damaged |
| 0.20 down to 0.05 | 0.600 down to 0.200 | Critical |
| 0.05 down to 0.00 | 0.200 down to 0.000 | Broken |

## 6. Derived stats: how the layout becomes a weapon

Every stat below is recomputed from scratch whenever the graph changes. Nothing is stored.

### 6.1 Mass and centre of mass

| Quantity | Formula |
| --- | --- |
| Part mass | effective material density * (width * height * depth), capped at 5000 kg |
| Raw total mass | Sum of all part masses |
| Effective total mass | Raw total mass * (1 - MQ density reduction) |
| Centre of mass | Mass-weighted average of part positions, using raw (pre-MQ) masses |
| Leverage | max(0.25, distance from the centre of mass to the furthest part) |
| Rotational inertia | Sum over parts of (part mass * MQ mass scale) * (distance from centre of mass squared) |

### 6.2 Complexity

```
cycles    = major link count - part count + 1, floored at 0
complexity = clamp(part count + connection count + cycles * 5, 0, 10000)
```

A simple two-part weapon with one connection has complexity 3. Adding a redundant major link that closes a loop adds 5 on top of the normal 2.

### 6.3 Handling demand

```
dynamicLoad     = sqrt(effective total mass * leverage)
complexityFactor = 1 + complexity / 100
handling        = dynamicLoad * complexityFactor * 2.35 * (1 - AQ handling reduction)
```

Handling is floored at 0.000001. The player's handling ratio is `Strength / handling`; if that ratio falls below 0.05 no swing can be initiated at all.

### 6.4 Damage potential

```
edgeMass       = total mass of every part whose definition id contains "blade", "edge", "head", "spike", "axe", "hammer" or "mace"
                 (falls back to 35 percent of total mass if no part matches)
bulkDamage     = sqrt(effective total mass * leverage) * 5.75
damagePotential = (edgeMass + bulkDamage) * (1 + AQ edge precision bonus)
```

Per-part damage, used when a specific part makes contact, is:

```
partDamage = sqrt(part mass * leverage) * (Strength / 50) * (1 + AQ edge precision bonus) * 5.75
```

Augment parts are excluded from per-part profiles entirely.

### 6.5 Attack speed

```
handlingRatio   = Strength / handling
attackSpeedFactor = clamp(0.25 + handlingRatio * 1.25, 0.05, 2.5)
```

### 6.6 Reach

```
reach (tiles) = sum of every non-augment part's height in metres / 0.5
```

### 6.7 Instability risk indicator

```
indicator = clamp(floor(complexity / 10) + effective total mass / 380, 0, 1000)
```

### 6.8 Encumbrance

| Quantity | Formula | Clamp |
| --- | --- | --- |
| Encumbrance ratio | total carried mass / max carry mass | none |
| Movement speed multiplier | 1 / (1 + ratio^2) | 0.05 to 1.0 |
| Stamina regen multiplier | 1 / (1 + ratio) | 0.10 to 1.0 |
| Lifeforce regen multiplier | 1 / (1 + ratio * 0.75) | 0.25 to 1.0 |

## 7. Design-time analysis panel

The summary panel runs a non-destructive stress and stability preview using the same formulas as the live combat systems.

### 7.1 Stress

| Quantity | Formula |
| --- | --- |
| Gravity constant | 9.81 |
| Design load intensity | 0.5 |
| Gravity stress on a joint | mass of the child subtree * 9.81 |
| Design load stress on a joint | 0.5 * total item mass * 9.81 |
| Joint tolerance | min(parent structural strength, child structural strength) * 100, defaulting to 100 if a material cannot be resolved |
| Worst-case combined stress | highest gravity stress + highest design load stress across all joints |
| Stress headroom | lowest joint tolerance - worst-case combined stress |

### 7.2 Stress ratings

| Ratio of stress to tolerance | Rating |
| --- | --- |
| Tolerance is zero or below, or ratio at or above 1.00 | FAIL |
| 0.75 to 0.9999 | High |
| 0.50 to 0.7499 | Moderate |
| 0.25 to 0.4999 | Low |
| Below 0.25 | Minimal |

### 7.3 Instability ratings

| Item instability level | Rating |
| --- | --- |
| 900 or above | COLLAPSE |
| 700 to 899 | CRITICAL |
| 350 to 699 | Elevated |
| Below 350 | Stable |

Instability headroom is `700 - current instability level`.

### 7.4 Magic dependency estimates

Only shown when the item is magic dependent and has at least one magic-dependent joint.

| Estimate | Formula |
| --- | --- |
| Reinforcement efficiency | 1 + average conductivity * 0.75 + average affinity * 0.25 |
| Reinforcement cost per hit | (0.5 * total mass * 9.81 * 0.0025) / efficiency |
| Passive drain per minute | min(base, base * min(1, 0.10 * magic joint count)) where base = 0.25 * wielder maximum lifeforce |

## 8. Joint strength of the finished item

Joint capacity determines how many impacts a connection survives before the child subtree falls off.

```
bondStrength = (parent effective structural strength + child effective structural strength) / 2
geometry     = (max(0.05, |parent scaleX * scaleY|) + max(0.05, |child scaleX * scaleY|)) / 2
aqNorm       = clamp(average of parent and child AQ / 1000, 0.2, 1.0)
capacity     = 320 * aqNorm * bondStrength * geometry, floored at 0.000001 and capped at 1,000,000
```

Because AQ is normalised against the 1000-point limit but the crafter can only supply 0-100, the AQ term is pinned at its 0.2 floor for every player-crafted item up to AQ 200. In practice AQ therefore has no effect on joint capacity at all in normal play.

## 9. Saving and loading templates

A template records a design so it can be rebuilt later.

| Field | Contents |
| --- | --- |
| Name | Player-supplied, case-insensitive unique key |
| Created date | Stamped automatically at save time |
| Manufacturing quality | The design's MQ |
| Assembly quality | The design's AQ |
| Parts | Ordered list of part entries |

Each part entry stores the part definition id, position X and Y, rotation, scale, an optional material id, and a list of connections. Each connection stores an anchor index on this part, the index of the connected part in the list, and the anchor index on that part.

Template storage rules:

- Saving a template with an existing name replaces the old one silently.
- Lookup, existence checks and deletion are all case-insensitive.
- Templates are held in memory only for the running session and are not written to disk.

## 10. The weapon archetype catalogue

Sixteen archetypes are pre-defined. Every archetype uses the same builder: a structural root part positioned at the origin, plus one or two finishing parts attached to the root's major anchors.

### 10.1 Shared build constants

| Constant | Value |
| --- | --- |
| Default MQ | 60 |
| Default AQ | 50 |
| Default material | Iron |
| Root position | 0, 0 |
| First head offset along the shaft | -(root height * 0.5 + head height * 0.3) |
| Second head offset (dual head only) | +(root height * 0.5 + second head height * 0.3) |
| Starting durability | 1.0 |
| Starting instability | 0 |
| Lifecycle on build | Finalized |
| Generated name (single head) | "<head> on <frame>" |
| Generated name (dual head) | "<head 1> & <head 2> on <frame>" |

A single-head build fails if the frame has no major anchor. A dual-head build fails if the frame has fewer than two major anchors. The first head always uses the frame's first major anchor in definition order; the second uses the second.

### 10.2 The 16 archetypes

Reach is the sum of part heights divided by 0.5 metres per tile. Total mass depends on the material chosen and is not fixed by the archetype.

| # | Archetype | Frame | Head(s) | Heads | Damage type | Total height (m) | Reach (tiles) | Material cost (kg) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Short Sword | Handle | Short Blade | 1 | Slashing | 0.710 | 1.42 | 3.44 |
| 2 | Long Sword | Short Pole | Long Blade | 1 | Slashing | 1.830 | 3.66 | 7.07 |
| 3 | Axe | Handle | Axe Head | 1 | Slashing | 0.330 | 0.66 | 4.40 |
| 4 | Spear | Long Pole | Spear Point | 1 | Piercing | 1.970 | 3.94 | 6.40 |
| 5 | Hammer | Handle | Hammer Head | 1 | Blunt | 0.240 | 0.48 | 2.65 |
| 6 | Mace | Short Pole | Mace Head | 1 | Blunt | 1.080 | 2.16 | 4.54 |
| 7 | Halberd | Long Pole | Axe Head + Spear Point | 2 | Slashing and Piercing | 2.170 | 4.34 | 9.80 |
| 8 | War Hammer | Short Pole | Hammer Head + Mace Head | 2 | Blunt | 1.190 | 2.38 | 6.19 |
| 9 | Dagger | Dagger Grip | Dagger Blade | 1 | Slashing | 0.285 | 0.57 | 2.00 |
| 10 | Greatsword | Great Haft | Greatsword Blade | 1 | Slashing | 2.570 | 5.14 | 15.74 |
| 11 | Hatchet | Small Haft | Small Axe Head | 1 | Slashing | 0.860 | 1.72 | 3.70 |
| 12 | Greataxe | Great Haft | Large Axe Head | 1 | Slashing | 1.680 | 3.36 | 11.42 |
| 13 | Flail | Short Pole | Flail Head | 1 | Blunt | 1.060 | 2.12 | 4.06 |
| 14 | War Pick | Handle | Mining Pick Head Medium | 1 | Piercing | 0.330 | 0.66 | 21.00 |
| 15 | Maul | Great Haft | Large Hammer Head | 1 | Blunt | 1.560 | 3.12 | 8.62 |
| 16 | Quarterstaff | Staff | Small Mace Head x2 | 2 | Blunt | 2.100 | 4.20 | 7.46 |

The Dagger uses the only frame with a single major anchor, so it can never be built as a dual-head weapon.

### 10.3 Archetype character notes

| Archetype | Defining characteristics |
| --- | --- |
| Short Sword | The default starter weapon. Shortest practical blade, very low mass, high attack speed, minimal handling demand |
| Long Sword | Mid-length slashing weapon; the long blade doubles the effective striking surface over the short sword |
| Axe | Very short reach but a bulky head; the highest head-mass-to-length ratio among the one-handed slashers |
| Spear | Longest single-head weapon; a light point on a long shaft, so almost all reach and almost no head mass |
| Hammer | Shortest weapon in the catalogue at 0.24 m; nearly all mass is in the head |
| Mace | Medium blunt weapon; the mace head is the densest of the small blunt heads at 0.12 m depth |
| Halberd | Longest weapon overall at 2.17 m; dual head gives it both slashing and piercing contact surfaces |
| War Hammer | Dual blunt heads on a short pole; two independent contact profiles for concentrated impacts |
| Dagger | The only weapon on the dagger grip; the lowest mass, lowest cost and shortest reach build |
| Greatsword | Highest material cost of the single-head blades at 15.74 kg; 1.15 m of blade alone |
| Hatchet | A compact axe on a small haft; roughly a third of the axe head volume of the standard axe |
| Greataxe | The heaviest axe head in the catalogue at 0.00655 cubic metres |
| Flail | A cubic blunt head on a short pole; between mace and hammer in head volume |
| War Pick | Uses the medium mining pick head, giving it the highest contact weight (1.8) of any weapon head and by far the highest material cost per head at 20 kg |
| Maul | Great haft plus the large hammer head; the heaviest pure blunt weapon |
| Quarterstaff | The only symmetric weapon; two identical small mace heads on the longest frame |

## 11. Auto-generation of weapons

Random weapons (monster loadouts, world drops) are produced from candidate pools rather than the fixed archetype list.

| Step | Rule |
| --- | --- |
| 1 | If any of the material, structural or finishing candidate pools is empty, no weapon is generated |
| 2 | A material is picked uniformly at random from the candidate materials that actually resolve to a definition |
| 3 | A structural part is picked uniformly at random; if it has zero major anchors, generation aborts |
| 4 | A finishing part is picked uniformly at random |
| 5 | If the frame has two or more major anchors, there is a 25 percent chance of rolling a second, independently chosen finishing part |
| 6 | MQ is rolled uniformly in the inclusive range 50 to 100 |
| 7 | AQ is fixed at 50 |

Material candidates for random metal weapons are drawn from materials in the Refined Metal category that have structural swatch artwork defined. Because the second finishing part is rolled independently, a dual-head weapon can legitimately end up with two identical heads.

## 12. Failure and validation cases

### 12.1 Fabrication failures

| Case | Result |
| --- | --- |
| MQ outside 1 to 1000 | Rejected with "MaterialMQ N outside [1,1000]" |
| Part scale above 20.0 on either axis | Rejected with "Scale exceeds MaxPartScaleMultiplier 20" |
| Duplicate anchor override for the same slot | Rejected with a duplicate slot list |
| Negative magic infusion amount | Rejected |
| Unknown part definition id | Rejected |
| Material category not allowed for the part | Rejected naming the material and category |
| Not enough carried material | Blocked before any deduction, with the required and available mass shown |
| Deduction returned less than 99 percent of the cost | Blocked, with "Failed to deduct material" |
| Named resource chunk missing or inactive | Rejected |
| Named resource chunk has the wrong material | Rejected |

### 12.2 Graph validation failures

Run on every attach, every detach and every finalize.

| Code | Condition |
| --- | --- |
| DEF_VERSION_MISMATCH | The item was built against a different definition version |
| ROOT_MISSING | The recorded root part is not in the item |
| MAX_TOTAL_PARTS | More than 128 parts |
| MAX_STRUCTURAL_PARTS | More than 64 structural parts |
| MAX_FINISHING_PARTS | More than 64 finishing parts |
| MAX_AUGMENT_PARTS | More than 256 augment parts |
| PART_DEF_MISSING | A part references a definition that no longer exists |
| CONN_PART_MISSING | A connection references a part that is not in the item |
| CONN_SELF | A connection joins a part to itself |
| MAJOR_SLOT_REQUIRED | A major connection has no anchor slot id |
| SLOT_CHILDREN_SANITY | More than 64 children on one slot |
| MAX_MULTI_FINISHING_PER_MAJOR_ANCHOR_SANITY | More than 16 children on a single major slot |
| MAX_MAJOR_LINKS | More than 128 major links |
| MAX_MAJOR_DEPTH | Major chain deeper than 32 |
| MAX_CYCLES | More than 16 undirected cycles among major links |
| ORPHAN_PARTS | Parts unreachable from the root through major links, checked only when equipping, loading, running, entering PvP or receiving a multiplayer item |

Orphan checking is deliberately skipped while crafting, which is what allows loose unconnected parts to sit on the canvas during a build.

### 12.3 Runtime failure messages surfaced during use

| Event | Message |
| --- | --- |
| Part durability reaches 0 | "Blade dulled!" |
| Root structural part durability reaches 0 | "Weapon broken!" |
| A joint exceeds its capacity | "Part detached!" |
| Instability crosses 700 | "Magic unstable!" |
| Instability crosses 900 | "Magic collapsed!" |
| Magic reserves exhausted | "Magic fading!" |
| Cascading joint failure | "Cascade failure!" |
| Overall condition drops below 0.5 | "Weapon damaged" |
| Overall condition drops below 0.25 | "Weapon critical!" |

## Gaps and inconsistencies

- **AQ cannot influence joint strength.** Joint capacity normalises AQ against the 1000-point limit and then clamps the result to a minimum of 0.2. A crafter's AQ is capped at 100, which normalises to 0.1, below the floor. Every player-crafted item therefore uses exactly the same AQ term (0.2) regardless of crafting skill, and AQ only starts to matter above 200.
- **MQ and AQ scales are inconsistent between systems.** Fabrication and the crafting UI treat MQ and AQ as 0-100. The limit definition, material aggregation and all derived-stat normalisation treat them as 1-1000. As a result the practical range of every quality bonus is confined to the bottom tenth of its designed curve: at MQ 100 the strength multiplier reaches 1.32 out of a possible 2.0.
- **MQ zero is impossible to craft with.** The craft request validator requires MQ to be at least 1, but MQ is computed from average purity rounded to a whole number, so a stack with purity below 0.005 produces MQ 0 and fabrication throws.
- **MQ density reduction is applied twice.** The material aggregation layer already reduces density by up to 25 percent based on MQ, and the derived stat layer then applies a second, independently-curved density reduction of up to 25 percent to the assembled total mass.
- **Grip anchors can never hold anything.** Every weapon frame generates a primary grip anchor with a maximum child count of 0 and multiple children disallowed, so no part can ever be attached to a grip. The grip anchor exists purely as a hand-placement marker.
- **Category caps are counted by name, not by definition.** The graph validator infers a part's category by looking for the substrings "augment" and "finish" in its definition id. Every augment part in the seeded library is named with the "aug_" prefix, so augments are counted as structural. The 256-augment cap and the 64-structural cap are therefore both measuring the wrong thing.
- **Anchor tolerance from AQ is declared but never used.** The limit "max anchor tolerance multiplier from AQ" of 2.0 exists in the limits table and is not read by any system, so AQ never widens snap tolerance.
- **Overall item condition ignores part importance.** The condition calculation documents structural parts weighting 1.0, finishing 0.7 and augment 0.3, but the weight function returns 1.0 unconditionally, so a decorative gem drags the displayed condition down as much as the main shaft.
- **Templates are not persisted.** Template storage is in-memory only. Every saved design is lost when the session ends, despite the save flow presenting itself as permanent.
- **Templates cannot round-trip material quality.** A template stores a single manufacturing quality and assembly quality for the whole design plus one optional material id per part, but parts fabricated on the canvas can each have different MQ values depending on which stack was used. Reloading a template flattens that.
- **The item extent limit is never enforced.** The 64-tile maximum item extent is defined but no validation rule measures the assembled bounding box against it.
- **No overlap rule exists.** Parts may be snapped so that they fully intersect one another. Nothing in validation, snapping or derived stats penalises or detects overlapping geometry.
- **Magic dependency is hardcoded off in derived stats.** The derived stat layer always reports an item as not magic dependent and always reports zero estimated lifeforce drain, while the analysis panel reads magic dependency from a separate item state that can be true. The two readouts can disagree.
- **The edge-mass heuristic matches on substrings.** Damage potential inflates edge mass by matching definition ids against "blade", "edge", "head", "spike", "axe", "hammer" and "mace". Structural parts never match, but any future part named with one of those words, including non-striking parts, will silently be counted as an edge.
- **The reach used for mining differs from the reach shown as a stat.** The displayed reach stat excludes augment parts and is unbounded, while the mining contact system sums the height of every part including augments and clamps the result between 1.0 and 6.0 tiles.
- **Three archetypes have sub-tile reach.** The Axe, Hammer, Dagger and War Pick all compute reaches below 1.0 tile (0.66, 0.48, 0.57 and 0.66 respectively), which is shorter than a single map tile.
- **The War Pick is disproportionately expensive.** Its medium mining pick head costs 20 kg of material, more than the entire Greatsword, because the head is authored 1.0 m wide.
- **Random generation can produce identical dual heads.** The second finishing part in a dual-head roll is chosen independently, so a "dual head" weapon frequently ends up with two copies of the same head, which is only intentional for the Quarterstaff.
