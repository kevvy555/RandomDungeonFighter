# Equipment, Armour and Inventory

Characters in Random Dungeon Fighter do not have an abstract equipment panel. Armour is worn on specific body parts, layered from the skin outward, and every worn piece occupies a physical wear budget on that part. Carrying capacity is not a slot count either: items live inside real container compartments with litre and kilogram limits, and total carried mass feeds an encumbrance curve that slows movement and starves stamina and lifeforce regeneration. This document defines wear slots, layering, armour protection and hit resolution, containers, encumbrance, and the rules for equipping, dropping, picking up, and looting.

One tile is 0.5 metres. Volumes are cubic metres unless stated as litres. Armour thickness is authored in millimetres and converted to metres for all combat maths.

## 1. Wear slots

Every body part that can wear anything has a wear-slot budget. A worn item consumes slots according to the material layer it belongs to.

### 1.1 Slot budgets for a human

| Body part | Can wear | Can hold | Max wear slots | Max rings |
|---|---|---|---|---|
| Head | yes | no | 3 | 0 |
| Torso | yes | no | 6 | 0 |
| Shoulder | not listed | no | not wearable | 0 |
| Upper Arm | yes | no | 2 | 0 |
| Lower Arm | yes | no | 2 | 0 |
| Hand | yes | yes | 2 | 0 |
| Finger | yes | no | 1 | 1 |
| Upper Leg | yes | no | 3 | 0 |
| Lower Leg | yes | no | 3 | 0 |
| Foot | yes | no | 2 | 0 |

Species that do not declare a wear capability for a body part default to 6 wear slots and 1 ring, but a body part absent from the species list cannot wear anything at all.

### 1.2 Slot costs by layer

| Layer | Material examples | Slot cost | Layer order |
|---|---|---|---|
| Light | Cloth, silk | 1 | 1 (innermost) |
| Medium | Leather, hide | 2 | 2 |
| Heavy | Metal, plate | 3 | 3 (outermost) |
| Unknown category | anything unmapped | 1 | 0 |

The Torso budget of 6 is sized exactly so that Cloth (1) plus Leather (2) plus Metal (3) fills it completely. Every other body part is deliberately smaller, so a full three-layer stack is only possible on the torso.

| Body part | Cloth + Leather + Metal | What actually fits |
|---|---|---|
| Torso | 6 of 6 | full stack |
| Head | 3 of 3 | metal alone, or cloth plus leather |
| Upper Leg | 3 of 3 | metal alone, or cloth plus leather |
| Lower Leg | 3 of 3 | metal alone, or cloth plus leather |
| Upper Arm | 2 of 2 | leather alone, or two cloth |
| Lower Arm | 2 of 2 | leather alone, or two cloth |
| Hand | 2 of 2 | leather alone, or two cloth |
| Foot | 2 of 2 | leather alone, or two cloth |
| Finger | 1 of 1 | one ring |

Metal armour therefore cannot be worn on arms, hands, or feet at all, because a heavy layer costs 3 slots and those parts only have 2.

### 1.3 What fits where

Each armour part is bound to exactly one body part type.

| Armour part | Body part | Thickness (mm) | Volume (cubic m) |
|---|---|---|---|
| Chestplate | Torso | 4.0 | 0.33660 |
| Helmet | Head | 3.0 | 0.03927 |
| Mantle | Shoulder | 1.5 | 0.01440 |
| Pauldron | Upper Arm | 2.5 | 0.01555 |
| Gauntlet | Lower Arm | 2.0 | 0.01393 |
| Hand Wrap | Hand | 1.0 | 0.00336 |
| Finger Wrap | Finger | 0.5 | 0.00018 |
| Greave | Upper Leg | 2.5 | 0.02646 |
| Greave (Lower) | Lower Leg | 2.0 | 0.01986 |
| Boot | Foot | 2.0 | 0.00792 |

Any armour part whose identifier is not recognised falls back to the Chestplate, and therefore to the Torso.

## 2. Layering

### 2.1 Equip ordering

Layers must be built from the skin outward. A new item can only be added if its layer order is greater than or equal to the highest layer order already present on that body part.

| Situation | Result |
|---|---|
| Nothing worn | any layer accepted |
| Cloth worn, adding Leather | accepted (2 is at least 1) |
| Leather worn, adding Metal | accepted (3 is at least 2) |
| Metal worn, adding Cloth | rejected, message asks for outer layers to be removed first |
| Metal worn, adding Metal | accepted if slots remain |
| Slot budget would be exceeded | rejected with the used and maximum slot counts reported |

Each accepted item is assigned the next free layer index, starting at 0.

### 2.2 Unequip ordering

Removal is strictly reverse order. Only the item with the highest layer index on a body part may be removed. Attempting to remove an inner item while an outer item remains is rejected.

Two exceptions bypass the ordering entirely:

| Case | Behaviour |
|---|---|
| Body part severed | all worn items are force-removed regardless of layer order |
| Multi-part item removal | every part of the item is removed from every body part at once, ignoring layer order |

### 2.3 Equip modes

| Mode | Meaning |
|---|---|
| Individual | The item covers one body part and is equipped and removed on its own. All shipped armour uses this mode. |
| Separable | A multi-part item that can be equipped in one action and also removed piece by piece. |
| Inseparable | A multi-part item equipped and removed as a single unit. Parts that fail validation are skipped, so the item can be worn with coverage gaps. |

Multi-part equipping validates every mapping before applying any of them, except in Inseparable mode where failures are skipped rather than aborting.

### 2.4 Rings

Rings are handled separately from layers. A ring can only go on a Finger, the finger must not be severed, and the finger's ring limit applies. For a human the limit is 1 ring per finger, giving 10 rings across both hands.

## 3. Armour coverage and hit resolution

### 3.1 Coverage percentage

When an armour piece is equipped, its coverage of the body part is computed as armour volume divided by body part volume, clamped to the range 0.0 to 1.0. If body part volume is missing or zero, coverage defaults to 1.0.

For a typical human, every shipped armour piece is larger than the body part it covers, so all coverage values clamp to 100 percent:

| Body part | Typical body volume (cubic m) | Armour volume (cubic m) | Raw ratio | Coverage used |
|---|---|---|---|---|
| Head | 0.00871 | 0.03927 | 4.51 | 100 percent |
| Torso | 0.05865 | 0.33660 | 5.74 | 100 percent |
| Shoulder | 0.00039 | 0.01440 | 36.6 | 100 percent |
| Upper Arm | 0.00056 | 0.01555 | 27.8 | 100 percent |
| Lower Arm | 0.00034 | 0.01393 | 41.2 | 100 percent |
| Hand | 0.00031 | 0.00336 | 11.0 | 100 percent |
| Finger | 0.0000169 | 0.00018 | 10.7 | 100 percent |
| Upper Leg | 0.00569 | 0.02646 | 4.65 | 100 percent |
| Lower Leg | 0.00324 | 0.01986 | 6.13 | 100 percent |
| Foot | 0.00146 | 0.00792 | 5.42 | 100 percent |

### 3.2 Resolving a hit

Worn layers are evaluated outermost first. For each layer covering the struck body part:

| Step | Rule |
|---|---|
| 1 | Skip the layer if it does not cover this body part or is already destroyed. |
| 2 | Roll a random number from 0 to 1. If it is above the coverage percentage, the hit slips past this layer and a partial coverage bypass is recorded. |
| 3 | Compute the layer's condition factor as current durability divided by maximum durability, clamped to 0 to 1. A layer at zero condition is skipped. |
| 4 | Compute the protection rating and subtract it from the remaining damage, never absorbing more than the damage remaining. |
| 5 | Apply durability loss to the layer. |
| 6 | If the layer's durability reaches zero, record a break for that part. |
| 7 | Stop once remaining damage reaches zero. |

Damage that survives every layer is applied to the body part.

### 3.3 Protection formula

| Term | Formula |
|---|---|
| Thickness in metres | thickness in millimetres divided by 1000, floored at 0.01 mm |
| Volume support | 1.0 plus the square root of armour mass times 0.15 |
| Material strength | the material structural strength, floored at 0.1 |
| Protection rating | thickness in metres times material strength times volume support times condition factor times 100 |

Armour mass is armour volume times material density, so heavier materials both add mass to the wearer and increase absorption.

Worked examples at full condition, using the shipped thickness values and heavy-layer scaling:

| Item | Material | Thickness (mm) | Mass (kg) | Volume support | Protection |
|---|---|---|---|---|---|
| Chestplate | Steel | 4.0 | 2659 | 8.73 | 12.6 |
| Chestplate | Leather | 4.0 | 320 | 3.68 | 4.4 |
| Chestplate | Cloth | 4.0 | 101 | 2.51 | 0.5 |
| Helmet | Steel | 3.0 | 310 | 3.64 | 9.8 |
| Boot | Steel | 2.0 | 63 | 2.19 | 3.9 |

### 3.4 Armour durability

| Term | Formula |
|---|---|
| Maximum durability | material durability times (thickness in metres plus armour mass times 0.1) times 5000 |
| Minimum by layer | Light 15, Medium 35, Heavy 70, unknown 25 |
| Impact load | raw damage times strike intensity (floored at 0.1) times (1 plus weapon mass times 0.35) times (1 plus weapon contact volume times 500) times (1 plus weapon surface hardness times 0.25) |
| Armour wear resistance | material durability times material strength times (1 plus thickness in metres times 100) times (1 plus armour mass times 0.25) |
| Durability loss per hit | impact load divided by wear resistance (floored at 0.1), times 0.01 |
| Loss clamp | minimum 0.01, maximum 1.0 per hit |

Because the per-hit loss is clamped to at least 0.01, every hit on armour costs at least a small amount of condition no matter how weak the attack.

### 3.5 Armour destruction

When every coverage entry on an armour item reaches zero durability the item is marked as scrap, its physical lifecycle becomes Destroyed, it stops being wearable, it is force-removed from every body part it was worn on, and it is dropped on the floor at the wearer's position.

### 3.6 Material thickness scaling

Authored thickness is multiplied by a scale determined by the material's wear layer.

| Layer | Thickness scale | Effective chestplate thickness |
|---|---|---|
| Light | 0.17 | 0.68 mm |
| Medium | 0.50 | 2.00 mm |
| Heavy | 1.00 | 4.00 mm |
| Unknown | 1.00 | 4.00 mm |

Effective thickness is floored at 0.01 mm.

## 4. Containers

### 4.1 The container catalogue

| Container | Capacity (litres) | Weight limit (kg) | Wearable on | Dimensions (m) |
|---|---|---|---|---|
| Small Pouch | 2.0 | 3.0 | not wearable | 0.15 x 0.10 x 0.05 |
| Cloth Bag | 5.0 | 6.0 | Torso | 0.20 x 0.22 x 0.10 |
| Leather Bag | 10.0 | 15.0 | Torso | 0.25 x 0.30 x 0.15 |
| Backpack | 25.0 | 30.0 | Torso | 0.30 x 0.45 x 0.20 |
| Large Sack | 30.0 | 40.0 | Torso | 0.35 x 0.50 x 0.25 |

### 4.2 Compartments

A container item owns one compartment per container-capable part. Each compartment has:

| Field | Meaning | Default |
|---|---|---|
| Maximum volume | litres it can hold | from the part definition |
| Maximum weight | kilograms it can support | from the part definition |
| Current volume | litres in use | 0 |
| Current weight | kilograms in use | 0 |
| Access speed | relative retrieval speed, 1.0 being standard | 1.0 |
| Detachable | whether the compartment can be removed and placed as a standalone container | false |
| Display name | suppressed in the interface when the item has only one compartment | blank |

### 4.3 Item volume and weight

An item's storage footprint is the sum across all its parts: volume in cubic metres converted to litres by multiplying by 1000, and mass in kilograms summed directly.

### 4.4 Choosing a container

When an item needs storing, every compartment on every held and worn item is inspected and the one with the most remaining volume wins. Held items are checked before worn items. If no compartment has any remaining volume, storage fails.

### 4.5 Nesting

Containers may be placed inside other containers. The declared limit is a maximum nesting depth of 10 levels, enforced at insertion time.

### 4.6 Transfers

Moving an item between containers removes it from the source, then attempts to add it to the destination with its computed volume and weight. If the destination rejects it, the item is returned to the source and the transfer reports failure.

## 5. Inventory capacity

There are three separate carrying systems.

| System | What it holds | Capacity rule |
|---|---|---|
| Container compartments | assembled items | litres and kilograms per compartment |
| Material stacks | processed and raw materials, keyed by material, MQ, and yield | no declared limit |
| Resource chunks | freshly mined chunks, merged when purity is within 10 percent | no declared limit |
| Held body parts | severed limbs picked up from the floor | no declared limit |
| Hands | one item per hand that can hold | one item, hands only |

A character also keeps an owned-item list that records ownership independently of where the item physically sits.

## 6. Encumbrance

### 6.1 Carry mass

| Value | Default |
|---|---|
| Maximum carry mass | 100 kg |
| Current carry mass | 0 kg |
| Encumbrance ratio | total carried mass divided by maximum carry mass |

Total carried mass is the character's existing carry mass plus the derived mass of every resolved item being considered.

### 6.2 Penalties

| Effect | Formula | Floor |
|---|---|---|
| Movement speed multiplier | 1 divided by (1 plus ratio squared) | 0.05 |
| Stamina regeneration multiplier | 1 divided by (1 plus ratio) | 0.10 |
| Lifeforce regeneration multiplier | 1 divided by (1 plus ratio times 0.75) | 0.25 |

| Ratio | Movement | Stamina regen | Lifeforce regen |
|---|---|---|---|
| 0.00 | 1.000 | 1.000 | 1.000 |
| 0.25 | 0.941 | 0.800 | 0.842 |
| 0.50 | 0.800 | 0.667 | 0.727 |
| 0.75 | 0.640 | 0.571 | 0.640 |
| 1.00 | 0.500 | 0.500 | 0.571 |
| 1.50 | 0.308 | 0.400 | 0.471 |
| 2.00 | 0.200 | 0.333 | 0.400 |
| 3.00 | 0.100 | 0.250 | 0.308 |
| 4.36 | 0.050 (floor) | 0.187 | 0.234 |

### 6.3 Encumbrance and stamina drain

Encumbrance also multiplies the stamina cost of activity. This is a separate curve from the regeneration penalty above.

| Activity | Base drain per second | Encumbrance multiplier |
|---|---|---|
| Walking | 6 | 1 plus ratio squared |
| Running | 20 | 1 plus ratio squared times 3 |
| Mining | 3 | 1 plus ratio times 0.5 |
| Melee swing | 10 per swing | none |

The run speed multiplier that separates walking from running is 3. Second Wind recovery requires 2.5 seconds of idle time.

| Ratio | Walk drain per second | Run drain per second | Mining drain per second |
|---|---|---|---|
| 0.00 | 6.0 | 20.0 | 3.0 |
| 0.50 | 7.5 | 35.0 | 3.75 |
| 1.00 | 12.0 | 80.0 | 4.5 |
| 1.50 | 19.5 | 155.0 | 5.25 |
| 2.00 | 30.0 | 260.0 | 6.0 |

### 6.4 Encumbrance and grip

Weapon grip style is chosen from mass bands expressed as fractions of maximum carry mass. When maximum carry mass is not set, the fallback is the greater of 25 kg and strength times 5.

| Band | Threshold |
|---|---|
| Light | 8 percent of maximum carry mass |
| Medium | 15 percent of maximum carry mass |
| Heavy | 25 percent of maximum carry mass |

Dual and triple wielding require every held weapon to be at or below the light threshold. At the default 100 kg carry mass that means 8 kg per weapon.

## 7. Equipping and unequipping

### 7.1 Preconditions

An equip attempt fails if any of the following is true:

| Condition | Message |
|---|---|
| Body part is severed | cannot equip onto a severed body part |
| Target is an internal organ | cannot equip onto an internal organ |
| Species does not allow wearing on that part | body part cannot wear equipment |
| Slot budget would be exceeded | insufficient wear slots, with counts reported |
| New layer is inside an existing layer | cannot equip lighter layer on top of heavier layer |

Holding an item has its own checks: the body part must not be severed, must not be an internal organ, must be allowed to hold, and must not already be holding something.

### 7.2 Timing

There is no cast time, animation lock, or turn cost on equipping or unequipping. Every equip, unequip, hold, and release resolves instantly in a single action. Compartment access speed exists as a value on each compartment but is not applied to retrieval time.

## 8. Item pickup

### 8.1 Acquisition priority

When a character picks up an item, ownership is assigned and the item is registered, then the game tries these routes in order:

| Priority | Route | Condition |
|---|---|---|
| 1 | Wear as a container | The item's root part has a compartment and declares wearable body parts. Tries each declared body part in priority order. |
| 2 | Wear as armour | The item is flagged wearable and its root part maps to a body part type. Tries each matching body part until one accepts. |
| 3 | Store in a container | Placed in the compartment with the most remaining volume. |
| 4 | Hold in the main hand | Only for non-wearable items, and only if the main hand is empty. |
| 5 | Fail | Reported as no space. |

A container that cannot be worn on any body part reports a wear failure and is not stored or held.

### 8.2 Layer category from material

The layer a worn item counts as is read from the material's wear-layer group.

| Material group | Layer label used |
|---|---|
| Light | Cloth |
| Medium | Leather |
| Heavy | Metal |
| Unresolvable material | Cloth |

### 8.3 Pickup ranges

| Target | Range |
|---|---|
| Standard floor drop (parts, keys) | half-extent of 0.25 tiles |
| Placed item | half-extent derived from item draw size, with a minimum |
| Resource chunk | half-extent of half the cube root of chunk volume in metres, converted to tiles, minimum 0.01 tiles |
| Corpse loot | Chebyshev distance of 1 tile, diagonals included |

### 8.4 Special pickup cases

| Case | Behaviour |
|---|---|
| Salvaged part | A detached weapon part becomes a finalized item named "Salvaged Part" and is acquired through the normal priority list. Reports "Picked up part!". |
| Key | Any item tagged "key", or dropped by the key source, reports "Picked up key" instead of the item name. |
| Severed body part | Added to a dedicated held-body-part list with a fixed pickup footprint of 0.10 by 0.15 by 0.05 metres. Reports "Picked up severed" plus the part name. |
| Unnamed item | Falls back to the literal word "item" in the message. |
| No character present | Pickup still reports success but nothing is stored. |

## 9. Dropping items

Dropping places the item as a floor object at a resolved location.

| Mode | Behaviour |
|---|---|
| Immediate point | The item lands at the drop origin, optionally scattered. |
| Ballistic landing | The item follows a ballistic path to a resolved landing tile. |

Dropped content is categorised as Item, Body Part, or Debris. Salvage drops are marked as both Debris and Item. Resource chunks are dropped into the world chunk list rather than the placed-object list, keeping their exact world coordinates.

## 10. Looting from corpses

| Rule | Value |
|---|---|
| Interaction range | Chebyshev distance of 1 tile from the corpse centre, diagonals allowed |
| Interaction model | A multi-item selection popup, not a single-click grab |
| Acquisition | Each chosen item goes through the standard pickup priority list |
| Key wording | Items tagged "key" report "Found Key"; everything else reports "Looted" plus the item name |
| Corpse decay to Rotten | 3 game-days after death |
| Rotten to Skeleton | 60 further game-days |
| Decay switch | Corpses only rot when rotting is enabled in settings |
| Environmental decay | Declared as a flag but not applied |

Armour destroyed during combat is dropped on the floor at the wearer's position rather than remaining on the corpse.

## Gaps and inconsistencies

- **Partial coverage never triggers with shipped content.** Coverage is armour volume over body part volume, and every shipped armour piece is between 4.5 and 41 times the volume of the body part it covers. All coverage values clamp to 100 percent, so the coverage roll always passes and the partial-coverage bypass counter is always zero. The mechanic exists and is fully implemented but is unreachable.
- **Metal armour cannot be worn on limbs.** A heavy layer costs 3 wear slots, but the upper arm, lower arm, hand, and foot only have 2. Pauldrons, gauntlets, hand wraps, and boots made of metal can never be equipped on a human.
- **Shoulders cannot wear anything.** The Mantle is bound to the Shoulder body part, but the human species does not list Shoulder in its wear capabilities, so mantles can never be equipped.
- **Wear-layer data is missing from the shipped material set,** so in practice every material resolves to the Light layer at slot cost 1. This unintentionally makes metal armour equippable everywhere, at one slot, with its thickness scaled to 0.17 and its protection cut to roughly a sixth. The two problems above are masked by this third one rather than fixed by it.
- **Container capacity is never consumed.** Storing an item appends it to a compartment's contents list without increasing the compartment's current volume or current weight. The only check is that remaining volume is greater than zero, which is always true for an empty compartment, so a Small Pouch will accept an unlimited number of chestplates.
- **Container weight limits are never checked at all** on the character storage path. Weight is only enforced on the generic transfer path, which the game does not use for pickup.
- **No concrete container implementation exists.** The container contract, including the maximum nesting depth of 10, is only implemented by test doubles. Nesting depth is therefore never validated in play, and containers can be nested without limit.
- **The Small Pouch can never be worn.** It declares capacity but no wearable body parts, so pickup reports a wear failure and refuses to store or hold it. It is effectively unobtainable as a usable container.
- **Compartment access speed has no effect.** Every compartment carries a relative access speed value, but retrieval is instantaneous everywhere.
- **Detachable compartments are declared but unreachable.** The flag exists and is described as requiring advanced crafting skill, but nothing sets it and nothing acts on it.
- **Equipping and unequipping are free actions.** There is no timing, stamina cost, or vulnerability window for changing armour, even mid-combat.
- **Two encumbrance curves disagree.** Stamina regeneration is multiplied by 1 divided by (1 plus ratio), while stamina drain is multiplied by 1 plus ratio squared, and the two are computed in different places from different mass sources. Nothing reconciles them.
- **Armour protection ignores Material Quality.** The protection rating, wear resistance, and maximum durability all read base material properties, so a masterwork steel plate performs identically to a crude one. Weapons do use quality-modified properties.
- **Armour mass is a snapshot.** Armour mass is computed once at equip time from the part's default volume and material density, and is not recomputed if the part is rescaled or the material replaced.
- **Minimum armour wear per hit is a flat 0.01.** Because the floor is applied after all mitigation, an extremely weak hit on extremely tough armour still removes the same condition as a moderate one, so armour wears out at a fixed worst-case rate against chip damage.
- **The finger ring path bypasses layer accounting.** Rings are added straight to the worn list with the material category "Ring", which no layer resolver recognises, so they cost 1 slot and carry layer order 0. A ring can therefore be added under a metal gauntlet and then blocks removal of nothing, because it is added last and becomes the outermost layer by index.
- **Corpse decay is presentation only.** The three decay stages and their timings exist, but nothing about looting, item condition, or material yield changes between Fresh, Rotten, and Skeleton.
- **The corpse loot pickup target is a stub** that always reports out of range, because the actual interaction is driven by an interface popup rather than the shared pickup pipeline.
- **Material stacks, resource chunks, and severed body parts have no capacity limits.** Only assembled items are subject to container capacity, which itself is not enforced, so inventory is effectively unlimited.
