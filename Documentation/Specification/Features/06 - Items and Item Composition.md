# Items and Item Composition

Every item in Random Dungeon Fighter is a small physical assembly rather than a single opaque object. An item is a graph of parts joined at anchor points, where each part carries its own material, dimensions, quality, and condition. Nothing about a weapon, tool, armour piece, or bag is authored as a finished stat block: mass, reach, damage, swing speed, handling, and durability are all recomputed from the parts that are currently attached. This document defines what a part is, how parts join, how the derived numbers are produced, and how items wear out and break.

All part dimensions are metres. One tile is 0.5 metres, so a length in metres divided by 0.5 gives tiles. One voxel is 0.125 cubic metres. MQ is Material Quality and AQ is Assembly Quality.

## 1. What an item is

An item consists of:

| Element | Description |
|---|---|
| Root part | One part designated as the structural origin of the item. Every other part must be reachable from it. |
| Parts | A set of part instances, each with a part definition, a material, MQ, AQ, a 3D transform, dimensions, durability and instability. |
| Connections | Directed parent-to-child links, each bound to a named anchor slot on the parent and one of three anchor kinds. |
| Name | A free-text display name. Blank names fall back to the literal word "item" in messages. |
| Tags | A case-insensitive set of string tags. Only "key" is currently used by gameplay. |
| Owner | The character who owns the item, or none if the item is loose in the world. |
| Lifecycle state | Draft, Finalized, Invalid, or Broken. |
| Physical lifecycle state | Active, Damaged, or Destroyed. Tracked separately from the construction lifecycle. |
| Stress state | Accumulated damage per joint, plus a legacy whole-item stress value and a tolerance of 100. |
| Magic state | Stored energy, instability level, magic-dependent joint list, and passive drain estimate. See document 09. |
| Armour coverage | Present only on worn armour. See document 08. |
| Placement flags | Whether the item can be placed in the world and whether it can be worn. |
| Equip mode | Individual, Separable, or Inseparable. See document 08. |
| Scrap flag | Marks the item as a remnant of a destroyed item. |

An item with zero parts has an overall condition of 0.

### 1.1 Item lifecycle states

| State | Meaning |
|---|---|
| Draft | Under construction. This is the default for a newly created item. |
| Finalized | Complete and usable. |
| Invalid | Failed validation. |
| Broken | The root structural part has been worn down to zero durability. The item can no longer be used for combat or mining. |

## 2. Part definitions

A part definition is the authored template a part instance is stamped from. Each definition supplies:

| Field | Units | Purpose |
|---|---|---|
| Display name | text | Shown in the UI. |
| Category | Structural, Finishing, or Augment | Drives validation caps, contact eligibility, and reach. |
| Default width, height, depth | metres | Base bounding box. Multiplied by the instance transform scale to give volume. |
| Anchors | list | Attachment points. See section 3. |
| Structural assembly role | Unspecified, WeaponFrame, WearableArmour, ContainerFrame, FurnitureFrame, GeneralFrame | Semantic role for structural parts. |
| Finishing assembly role | Unspecified, WeaponStriking, SurfaceOrnament, GeneralFinishing | Semantic role for finishing parts. |
| Combat damage type | Blunt, Slashing, or Piercing | Damage type inflicted when this part is the striking surface. Defaults to Blunt. |
| Contact weight | relative number | Likelihood of being selected as the striking part. Default 0.2. |
| Thickness | millimetres | Armour material thickness. 0 for non-armour parts. |
| Compartment max volume | litres | Storage capacity for container parts. Unset for non-containers. |
| Compartment max weight | kilograms | Weight the container can support. Unset for non-containers. |
| Wearable on body parts | list | Body parts a container may be worn on, in priority order. |
| Allowed material categories | set | Restricts which materials the part can be made from. |
| Default sprite and visual variants | asset references | Presentation only. Variants are chosen deterministically from the part instance identity. |

### 2.1 Allowed material categories by part category

| Part category | Allowed material categories |
|---|---|
| Structural | Refined Metal, Organic |
| Finishing | Refined Metal, Crystal, Exotic |
| Augment | Crystal, Exotic, Refined Metal |

### 2.2 Part instance fields

| Field | Range | Notes |
|---|---|---|
| MQ | 0 to 100 as authored, clamped to 1 to 1000 by hard limits | Material Quality of this part. |
| AQ | 0 to 100 as authored, clamped to 1 to 1000 by hard limits | Assembly Quality of this part. |
| Durability | 0.0 to 1.0 | Fraction of remaining condition. |
| Instability | integer, 0 upward | Per-part magical instability counter. |
| Width, height, depth | metres | Copied from the definition and scalable by the transform. |
| Transform | position, rotation in degrees, scale on three axes | Placement inside the item. |
| Compartment | optional | Storage volume owned by this part. |

## 3. Anchors and joints

An anchor is a named attachment slot on a part. Every anchor declares its kind, whether it allows multiple children, and a maximum child count.

| Anchor kind | Purpose | Typical max children |
|---|---|---|
| Major | Load-bearing structural joint. Carries stress, transmits impact, and defines the reachability graph. | 1 |
| Augment | Decorative or magical attachment point for augment parts. | 1 |
| Grip | Hand position marker. Holds no children at all. | 0 |

### 3.1 Anchor placement rules

All seeded parts generate their anchors procedurally from an anchor count:

| Rule | Value |
|---|---|
| Major anchor horizontal position | 0.5 of part width, always centred |
| Major anchor vertical position with one anchor | 0.5 of part height |
| Major anchor vertical position with N anchors | index divided by (N - 1), giving 0.0 for the first and 1.0 for the last |
| Augment anchor angle for index i of N | 45 degrees plus (i divided by N) of a full turn |
| Augment anchor position | 0.5 plus 0.5 times the cosine of the angle horizontally, 0.5 plus 0.5 times the sine vertically |
| Snap radius for major and augment anchors | 30 local units |
| Snap radius for the grip anchor | 20 local units |
| Grip anchor position | 0.5 of width, 0.88 of height |
| Allows multiple children | false for all seeded anchors |
| Max children | 1 for major and augment, 0 for grip |

A grip anchor is only added when the part is Structural and its structural assembly role is WeaponFrame. When several grip anchors exist, the one flagged as primary is used for combat hitboxes and for the held-item draw pivot. If a weapon has no grip anchor at all, the grip falls back to the bottom-centre of the item bounding box, specifically the horizontal centre and 98 percent of the way down the vertical extent.

### 3.2 Structural graph limits

| Limit | Value |
|---|---|
| Maximum total parts per item | 128 |
| Maximum structural parts | 64 |
| Maximum finishing parts | 64 |
| Maximum augment parts | 256 |
| Maximum major links | 128 |
| Maximum major-link depth | 32 |
| Maximum cycles in the major graph | 16 |
| Maximum finishing parts on one major anchor | 8 |
| Maximum augments on one host part | 16 |
| Maximum augment nesting depth | 8 |
| Maximum total augments | 256 |
| Maximum part scale multiplier | 20.0 |
| Maximum item extent | 64 tiles |
| Maximum item mass | 5000 kg |
| Sanity cap on children of a single slot | 64 |

Validation also rejects: a missing root part, connections that reference missing parts, a connection from a part to itself, and a major connection with no anchor slot name. For the Equip, Runtime, Load, MultiplayerReceive, and PvPEntry validation scopes, any part not reachable from the root through major anchors is reported as an orphan.

## 4. The seeded part catalogue

The game ships with 46 part definitions. They are written to the part library on first run and become hand-editable data thereafter.

### 4.1 Structural weapon frames (8)

All of these carry a primary grip anchor, are made from Refined Metal or Organic material, use Blunt as their damage type, and have the WeaponFrame structural role.

| Id | Name | Width (m) | Height (m) | Depth (m) | Major anchors | Augment anchors | Contact weight |
|---|---|---|---|---|---|---|---|
| struct_pole_short | Short Pole | 0.030 | 0.95 | 0.045 | 2 | 1 | 0.20 |
| struct_pole_long | Long Pole | 0.032 | 1.65 | 0.048 | 2 | 2 | 0.20 |
| struct_handle | Handle | 0.038 | 0.13 | 0.042 | 2 | 1 | 0.25 |
| struct_grip_dagger | Dagger Grip | 0.032 | 0.085 | 0.038 | 1 | 0 | 0.25 |
| struct_haft_small | Small Haft | 0.030 | 0.72 | 0.044 | 2 | 1 | 0.22 |
| struct_haft_medium | Medium Haft | 0.036 | 1.08 | 0.048 | 2 | 1 | 0.20 |
| struct_haft_great | Great Haft | 0.042 | 1.42 | 0.052 | 2 | 3 | 0.18 |
| struct_staff | Staff | 0.028 | 1.95 | 0.045 | 2 | 2 | 0.20 |

### 4.2 Finishing parts (20)

All finishing parts accept Refined Metal, Crystal, or Exotic materials. All except the Dungeon Key use the WeaponStriking finishing role.

| Id | Name | Width (m) | Height (m) | Depth (m) | Major | Augment | Damage type | Contact weight |
|---|---|---|---|---|---|---|---|---|
| finish_blade_short | Short Blade | 0.042 | 0.58 | 0.018 | 1 | 2 | Slashing | 0.90 |
| finish_blade_long | Long Blade | 0.048 | 0.88 | 0.020 | 1 | 3 | Slashing | 0.90 |
| finish_blade_dagger | Dagger Blade | 0.032 | 0.20 | 0.014 | 1 | 1 | Slashing | 0.90 |
| finish_blade_great | Greatsword Blade | 0.085 | 1.15 | 0.022 | 1 | 3 | Slashing | 0.90 |
| finish_axe_head | Axe Head | 0.170 | 0.20 | 0.095 | 1 | 1 | Slashing | 0.85 |
| finish_axe_small | Small Axe Head | 0.110 | 0.14 | 0.075 | 1 | 1 | Slashing | 0.85 |
| finish_axe_large | Large Axe Head | 0.210 | 0.26 | 0.120 | 1 | 1 | Slashing | 0.85 |
| finish_spear_point | Spear Point | 0.035 | 0.32 | 0.028 | 1 | 1 | Piercing | 0.90 |
| finish_hammer_head | Hammer Head | 0.150 | 0.11 | 0.100 | 1 | 1 | Blunt | 0.85 |
| finish_hammer_small | Small Hammer Head | 0.095 | 0.075 | 0.085 | 1 | 1 | Blunt | 0.85 |
| finish_hammer_large | Large Hammer Head | 0.190 | 0.14 | 0.110 | 1 | 1 | Blunt | 0.85 |
| finish_sledge_head | Mining Sledge Hammer Head | 0.190 | 0.14 | 0.110 | 1 | 1 | Blunt | 0.85 |
| finish_mace_head | Mace Head | 0.130 | 0.13 | 0.120 | 1 | 1 | Blunt | 0.90 |
| finish_mace_small | Small Mace Head | 0.075 | 0.075 | 0.075 | 1 | 1 | Blunt | 0.90 |
| finish_mace_large | Large Mace Head | 0.150 | 0.15 | 0.130 | 1 | 1 | Blunt | 0.90 |
| finish_flail_head | Flail Head | 0.110 | 0.11 | 0.100 | 1 | 1 | Blunt | 0.85 |
| finish_pick_head_small | Mining Pick Head Small | 0.500 | 0.10 | 0.100 | 1 | 1 | Piercing | 0.90 |
| finish_pick_head_medium | Mining Pick Head Medium | 1.000 | 0.20 | 0.200 | 1 | 1 | Piercing | 1.80 |
| finish_pick_head_large | Mining Pick Head Large | 2.000 | 0.30 | 0.300 | 1 | 1 | Piercing | 3.60 |
| key | Dungeon Key | 0.020 | 0.03 | 0.005 | 0 | 0 | Blunt | 0.20 |

Visual variants: Short Blade has 4 blade sprites, Long Blade has 4, Axe Head has 3, Spear Point has 4, and Dungeon Key has 3. All other finishing parts use a single sprite.

### 4.3 Container parts (5)

These are Structural parts with the ContainerFrame role, no major anchors, and no augment anchors.

| Id | Name | Width (m) | Height (m) | Depth (m) | Capacity (litres) | Weight limit (kg) | Wearable on |
|---|---|---|---|---|---|---|---|
| container_pouch | Small Pouch | 0.15 | 0.10 | 0.05 | 2.0 | 3.0 | not wearable |
| container_cloth_bag | Cloth Bag | 0.20 | 0.22 | 0.10 | 5.0 | 6.0 | Torso |
| container_bag | Leather Bag | 0.25 | 0.30 | 0.15 | 10.0 | 15.0 | Torso |
| container_backpack | Backpack | 0.30 | 0.45 | 0.20 | 25.0 | 30.0 | Torso |
| container_sack | Large Sack | 0.35 | 0.50 | 0.25 | 30.0 | 40.0 | Torso |

### 4.4 Augment parts (3)

Augments have no major anchors and exactly one augment anchor, which serves as their own attach point. They never act as a striking surface and never contribute to reach.

| Id | Name | Width (m) | Height (m) | Depth (m) | Major | Augment |
|---|---|---|---|---|---|---|
| aug_gem_small | Small Gem | 0.012 | 0.012 | 0.010 | 0 | 1 |
| aug_spike | Spike | 0.012 | 0.038 | 0.012 | 0 | 1 |
| aug_rune_slot | Rune Slot | 0.022 | 0.022 | 0.008 | 0 | 1 |

### 4.5 Armour parts (10)

All are Structural parts with the WearableArmour role and no major anchors. Only the chestplate and helmet carry an augment anchor.

| Id | Name | Width (m) | Height (m) | Depth (m) | Volume (cubic m) | Thickness (mm) | Augment anchors |
|---|---|---|---|---|---|---|---|
| armour_chestplate | Chestplate | 0.85 | 0.88 | 0.45 | 0.33660 | 4.0 | 1 |
| armour_helmet | Helmet | 0.34 | 0.35 | 0.33 | 0.03927 | 3.0 | 1 |
| armour_pauldron | Pauldron | 0.18 | 0.48 | 0.18 | 0.01555 | 2.5 | 0 |
| armour_mantle | Mantle | 0.24 | 0.40 | 0.15 | 0.01440 | 1.5 | 0 |
| armour_gauntlet | Gauntlet | 0.18 | 0.43 | 0.18 | 0.01393 | 2.0 | 0 |
| armour_greave | Greave | 0.21 | 0.60 | 0.21 | 0.02646 | 2.5 | 0 |
| armour_greave_lower | Greave (Lower) | 0.19 | 0.55 | 0.19 | 0.01986 | 2.0 | 0 |
| armour_boot | Boot | 0.18 | 0.11 | 0.40 | 0.00792 | 2.0 | 0 |
| armour_hand_wrap | Hand Wrap | 0.14 | 0.20 | 0.12 | 0.00336 | 1.0 | 0 |
| armour_finger_wrap | Finger Wrap | 0.05 | 0.07 | 0.05 | 0.00018 | 0.5 | 0 |

## 5. Derived item statistics

Every derived number is recomputed from the current parts, materials, transforms, and quality values. The computation is deterministic: the same item state always produces the same numbers.

### 5.1 Mass

Per-part mass is width times height times depth times the three transform scale factors, multiplied by the effective material density. Each part's mass is capped at the 5000 kg item mass limit. Raw total mass is the sum of part masses. If the total is zero or negative it is forced to a tiny positive value so downstream division is safe.

MQ then lightens the assembly:

| Step | Formula |
|---|---|
| Normalised MQ | mass-weighted average MQ divided by 1000 |
| Diminishing returns curve | 1 minus e raised to the power of (negative normalised value times 2.0) |
| MQ density reduction | 0.25 times the diminishing returns of normalised MQ |
| Effective mass | raw mass times (1 minus the MQ density reduction) |

At the maximum MQ the diminishing returns curve reaches about 0.865, so the largest possible mass reduction is about 21.6 percent of raw mass.

### 5.2 Balance point and rotational inertia

The centre of mass is the mass-weighted average of part positions, using pre-MQ masses so that a lighter material cannot shift the balance point. Rotational inertia is the sum, over all parts, of the part mass times the square of its distance from the centre of mass, with the MQ mass scale applied uniformly. The greatest of those distances is recorded as the maximum radius.

Leverage is the maximum radius, with a floor of 0.25.

### 5.3 Complexity

Complexity is the number of parts plus the number of connections plus five times the approximate cycle count, clamped between 0 and 10000. The cycle approximation is major-anchor edges minus part count plus one, floored at zero.

### 5.4 Handling demand

| Step | Formula |
|---|---|
| Complexity factor | 1.0 plus complexity divided by 100 |
| Dynamic load | square root of (effective mass times leverage) |
| Raw handling | dynamic load times complexity factor times 2.35 |
| AQ handling reduction | 0.35 times the diminishing returns of normalised AQ |
| Final handling demand | raw handling times (1 minus the AQ handling reduction), floored at 0.000001 |

### 5.5 Damage potential

| Step | Formula |
|---|---|
| Edge mass | total mass of all parts whose definition id contains "blade", "edge", "head", "spike", "axe", "hammer", or "mace". If no part matches, edge mass is 35 percent of the total mass. |
| Bulk damage | square root of (effective mass times leverage) times 5.75 |
| AQ edge precision bonus | 0.35 times the diminishing returns of normalised AQ |
| Damage potential | (edge mass plus bulk damage) times (1 plus the AQ edge precision bonus) |

Per-part damage, used when a specific part is the contact surface, is the square root of (part mass times leverage), times wielder strength divided by 50, times (1 plus the AQ edge precision bonus), times 5.75. Augment parts get no combat profile at all. Each part's surface hardness is its effective material structural strength, and its damage type comes from the part definition.

### 5.6 Swing speed

Attack speed factor is 0.25 plus 1.25 times (wielder strength divided by handling demand), clamped between 0.05 and 2.5. When no wielder is supplied, strength defaults to 50. An attack cannot be initiated at all when the handling ratio falls below 0.05.

### 5.7 Reach

Reach in metres is the sum of the heights of all non-augment parts. Reach in tiles is that value divided by 0.5.

### 5.8 Instability risk indicator

Complexity divided by 10, plus effective mass divided by 380, clamped between 0 and 1000 and truncated to an integer. This is a display estimate only, separate from the live instability level described in document 09.

### 5.9 Summary of derived stat constants

| Constant | Value |
|---|---|
| Diminishing returns scale | 2.0 |
| Handling demand square-root scale | 2.35 |
| Bulk damage square-root scale | 5.75 |
| Strength baseline for per-part damage | 50 |
| Attack speed base offset | 0.25 |
| Attack speed handling multiplier | 1.25 |
| Attack speed clamp | 0.05 to 2.5 |
| Leverage floor | 0.25 |
| Complexity clamp | 0 to 10000 |
| Cycle weight in complexity | 5 per cycle |
| Instability mass divisor | 380 kg |
| Default edge mass fraction when no edge part is found | 0.35 |
| Metres per tile | 0.5 |

## 6. Condition and durability

Each part carries a durability value from 0.0 to 1.0. The item's overall condition is the average of its parts' durability values, with every part weighted equally.

### 6.1 Condition labels

| Durability | Label |
|---|---|
| 0.80 and above | Pristine |
| 0.50 to below 0.80 | Worn |
| 0.20 to below 0.50 | Damaged |
| 0.05 to below 0.20 | Critical |
| below 0.05 | Broken |

### 6.2 Effectiveness from condition

Durability scales the part's physical material properties: structural strength, durability, and flexibility are all multiplied by the effectiveness factor. Magical affinity and conductivity are never reduced, because magic does not wear.

| Durability band | Effectiveness factor |
|---|---|
| 0.80 to 1.00 | 1.00 |
| 0.50 to below 0.80 | 0.85 plus (durability minus 0.5) times 0.5, giving 0.85 to 1.00 |
| 0.20 to below 0.50 | 0.60 plus (durability minus 0.2) times 0.8333, giving 0.60 to 0.85 |
| 0.05 to below 0.20 | 0.20 plus (durability minus 0.05) times 2.6667, giving 0.20 to 0.60 |
| below 0.05 | durability times 4.0, giving 0.00 to 0.20 |

Because effective properties feed joint capacity, damage potential, and armour protection, a badly worn item is weaker in every dimension at once.

## 7. Wear and degradation

Wear is applied per swing, to the part that made contact and, at reduced strength, to everything connected to it.

### 7.1 Contact part wear

| Term | Value or formula |
|---|---|
| Base wear per swing | 0.0001 of durability |
| MQ multiplier | 1.0 plus (part MQ divided by 1000) times 2.0 |
| Wear before amplification | base wear times impact severity times target hardness, divided by (effective material durability times the MQ multiplier) |
| Material durability floor | 0.01 |
| Instability amplification | multiply wear by 1.0 plus (item instability divided by 1000) times 0.5 |

At the maximum instability level of 1000, wear is 50 percent higher.

### 7.2 Vibration propagation

Wear travels outward from the contact part through the connection graph. A part that is N connection hops away takes the contact wear multiplied by 0.3 raised to the power N.

| Hops from contact | Fraction of contact wear |
|---|---|
| 0 | 100 percent |
| 1 | 30 percent |
| 2 | 9 percent |
| 3 | 2.7 percent |
| 4 | 0.81 percent |

Propagation stops when the computed wear falls below 0.00000001.

### 7.3 Wear reporting

Each wear application reports the before and after durability of every affected part, and raises a notification whenever a part crosses a condition label boundary or reaches zero durability.

## 8. Sharpness and edge state

There is no sharpness or edge-state model in the game. What stands in for it:

- Each finishing part declares a fixed damage type (Blunt, Slashing, or Piercing) that never changes with use.
- Cutting effectiveness varies only through the part's effective material structural strength, which is scaled by the durability effectiveness factor. A blade at 30 percent durability strikes with about 68 percent of its structural strength.
- AQ contributes an edge precision bonus of up to 35 percent to damage, but this is fixed at assembly time and does not degrade.
- There is no sharpening action, no separate edge value, and no penalty specific to slashing weapons as they wear.

## 9. Breakage rules

Breakage happens at two independent levels: joints fail, and parts are spent.

### 9.1 Joint failure

Each major joint accumulates damage from impacts. When accumulated damage reaches the joint's effective capacity, the child part and everything downstream of it detaches from the item.

| Term | Formula |
|---|---|
| Bond strength | average of the parent and child effective structural strength |
| Geometry factor | average of the parent and child absolute horizontal-by-vertical scale product, each floored at 0.05 |
| Assembly quality factor | average of parent and child AQ divided by 1000, clamped between 0.2 and 1.0 |
| Joint capacity | 320 times the assembly quality factor times bond strength times the geometry factor |
| Capacity floor | 0.000001 |
| Capacity ceiling | 1000000 |

Strike energy delivered into the joint:

| Mode | Formula |
|---|---|
| Mining | per-part damage potential times (strength divided by 50) times 0.00115 |
| Combat | per-part damage potential times 0.05 |

Applied joint damage is strike energy times strike intensity (clamped to 0 to 1) times target hardness, multiplied by 1.35 for a heavy strike.

If the contact part has no incoming major joint, no joint damage is applied at all and the hit is reported as jointless.

### 9.2 Detachment

Detachment removes the failing child part and every part reachable downstream of it, along with all connections touching those parts. Stress records for connections that no longer exist are cleared. A cascade is bounded at 32 detach iterations.

### 9.3 Part spend and item break

A part is spent when its durability reaches zero. When the root structural part is spent, the whole item is set to the Broken lifecycle state and can no longer be used in combat or mining.

## 10. Item stacking

Crafted items never stack. Every item instance has a unique identity and carries its own parts, condition, and quality, so two identical swords are always two separate inventory entries.

Raw and processed materials do stack. A material stack is defined by material identity, MQ, and yield. Stacks merge only when all three match; the same material at a different MQ or a different yield stays in a separate stack. Quantity is a fractional number, and a stack is removed entirely once its quantity falls to 0.001 or below. Yield is stored as an integer with a default of 100.

Resource chunks mined from the world and severed body parts are tracked as separate inventory lists and do not merge with material stacks.

## 11. Item identity and naming

| Aspect | Rule |
|---|---|
| Identity | Every item has a globally unique identity assigned at creation. Every part inside it also has its own unique identity. |
| Display name | Free text, set by the generator or by hand. Examples in the shipped content are "Small Mithril mining pick" and "Mithril mining pick". |
| Empty name fallback | Messages substitute the literal word "item". |
| Salvage naming | A part recovered after detachment becomes an item named "Salvaged Part" in the Finalized state. |
| Destruction remnants | A destroyed item leaves a world object named "Scrap" with half the original mass, carrying the material of the first part. Unresolvable contents become "Debris". |
| Tags | A case-insensitive tag set. The only tag with gameplay meaning is "key", which changes pickup messages to key-specific wording. |
| Versioning | Each item records a schema version and a definition version. Loading an item whose definition version does not match the required version produces a validation error. |
| Determinism | Items hash to a stable value from their parts and connections, so identical assemblies compare identically across sessions and across multiplayer clients. |

## 12. Item generation defaults

Procedurally generated items use these values.

| Generator | Setting | Value |
|---|---|---|
| Weapon | MQ | 50 plus a random 0 to 50 |
| Weapon | AQ | 50 |
| Weapon | Dual-head chance when the frame has 2 or more major anchors | 25 percent |
| Armour | MQ | 50 plus a random 0 to 50 |
| Armour | AQ | 50 |
| Armour | Chance per body slot | 50 percent |
| Armour | Layer choice | equal chance of Cloth, Leather, or Metal |
| Armour | Metal material pool | Iron, Copper, Bronze, defaulting to Iron |
| Container | MQ | 50 plus a random 0 to 50 |
| Container | AQ | 50 |
| Container | Chance per creature | 35 percent |
| Starter mining tools | MQ and AQ | 100 and 100, always Mithril |
| Starter cloth bag | MQ | 45 plus a random 0 to 15, AQ 50, material Cloth |

## Gaps and inconsistencies

- **Part count mismatch with planning material.** The shipped part library contains 46 definitions, not 43. The extra entries are the lower greave, the hand wrap, and the finger wrap, all added after the original armour set.
- **No sharpness or edge state exists.** Damage type is a fixed authored tag. There is no sharpening, no dulling, and no slashing-specific degradation, despite the item model implying an edge concept through the AQ "edge precision" bonus and the "edge mass" term.
- **Edge mass is inferred from text in identifiers.** Damage potential decides which parts count as the cutting mass by searching the part identifier for the substrings "blade", "edge", "head", "spike", "axe", "hammer", and "mace". Any future part named outside that vocabulary silently contributes no edge mass, and the Dungeon Key is excluded only by accident of naming.
- **Overall condition weighting is documented but not implemented.** The durability system states that structural parts weigh 1.0, finishing parts 0.7, and augment parts 0.3 in the overall condition average. The implemented weight is 1.0 for every part, so a chipped gem counts as much as a shattered haft.
- **Two different overall-condition calculations exist.** The derived-stats path and the durability path each compute overall condition independently, both currently with uniform weights, so they agree today but can drift.
- **The base wear constant contradicts its own documentation.** The wear-per-swing value is 0.0001, but the accompanying note describes it as 0.001, or "0.1 percent per hit, about 1000 swings". The real figure is roughly 10000 swings at full durability against a hardness of 1.0.
- **MQ and AQ ranges disagree.** Part instances describe MQ and AQ as 0 to 100 and all generators produce values in that band, but the hard limits define the range as 1 to 1000 and every normalisation divides by 1000. In practice a "perfect" MQ 100 item is treated as 10 percent quality, so quality bonuses never rise above about 18 percent of their caps.
- **Cycle counting differs between validation and derived stats.** Validation uses an exact undirected cycle count, while derived stats use an approximation that assumes a single connected component. The two can disagree on a disconnected assembly.
- **Category counting in validation is a naming heuristic.** Structural, finishing, and augment caps are enforced by searching part identifiers for "augment" and "finish". Anything else counts as structural, so the augment parts, whose identifiers begin with "aug_", are counted as structural and the per-category caps do not do what they claim.
- **Per-anchor child limits are not enforced by validation.** The only checks are a hard sanity bound of 64 children per slot and a coarse major-anchor bound of the multi-finishing cap plus 8. Real per-anchor limits are only applied by the interactive assembly path.
- **The mining pick contact weights break the stated convention.** Contact weights are documented as 0.8 to 1.0 for finishing parts and 0.2 to 0.3 for structural parts, but the medium and large pick heads use 1.8 and 3.6. Since weights are normalised across all parts at selection time this works, but the values are outside the documented band and make those two heads almost always the contact part.
- **Whole-item stress fields are unused.** Items carry a current stress value and a maximum tolerance of 100, plus an overstressed flag, but all real stress accounting happens per joint. Nothing writes to the whole-item values.
- **Container parts are Structural, not a separate category.** There is no Container part category. Containers are identified only by their structural assembly role and by the presence of a compartment, so any category-based rule treats a backpack as a weapon frame.
- **The FurnitureFrame, GeneralFrame, SurfaceOrnament, and GeneralFinishing assembly roles are never used** by any seeded part.
- **The Small Pouch is unreachable as worn gear.** It declares capacity but no wearable body parts, so unlike the other four containers it can never be worn and can only be carried inside another container.
- **Two hammer heads are identical.** The Large Hammer Head and the Mining Sledge Hammer Head have exactly the same dimensions, damage type, and contact weight, differing only in name and sprite.
