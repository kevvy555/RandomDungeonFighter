# Doors, Keys and Locks

Doors are physical objects with real swing geometry rather than tiles that toggle between blocking and not blocking. A door panel occupies space, sweeps through space as it opens, can be pushed by walking into it, can be locked, and can be smashed apart with a weapon. This document covers the full door lifecycle, the swing model, the material and durability tables, and how locks and keys are generated and matched.

## 1. Door anatomy

A doorway is one tile deep and spans a number of tiles along the wall face. The panel that fills it is called a leaf.

| Property | Value |
| --- | --- |
| Doorway depth | 1 tile (0.5 metres) |
| Doorway width | 1 to 10 tiles (setup screen allows 1 to 3) |
| Panel thickness | 0.25 tiles, that is 0.125 tiles either side of the centre line (0.125 metres total) |
| Leaves for a 1 to 2 tile doorway | 1 |
| Leaves for a 3 tile or wider doorway | 2, mirrored |
| Face direction | One of the four cardinal directions, perpendicular to the wall |

For a double doorway of width W, the left leaf is W divided by 2 rounded down and the right leaf takes the remainder. A 3 tile doorway therefore has a 1 tile left leaf and a 2 tile right leaf. The two leaves are permanently paired: unlocking one unlocks the other.

Doors only ever exist where they connect two real spaces. During generation, a corridor-side door is discarded if a room cannot be placed behind it, so a door never opens into solid rock.

## 2. Door states

| State | Blocks movement at the doorway | Blocks line of sight | Notes |
| --- | --- | --- | --- |
| Closed | Yes | Yes | Angle is below 0.5 degrees |
| Opening | Yes, on the tiles the panel currently covers | Yes while the angle is below 30 degrees | Animating towards the target angle |
| Open | No | No | Angle is within 0.5 degrees of the maximum |
| Closing | Yes, on the tiles the panel currently covers | Yes while the angle is below 30 degrees | Animating back towards zero |
| Destroyed | No | No | The panel is gone permanently and the doorway becomes ordinary corridor |

Locked is a separate flag layered on top of these states, not a state of its own. A locked door is always in the Closed state and refuses every open command until it is unlocked or destroyed.

There is no damaged-but-standing state. A door is intact until its durability hits zero, at which point it is removed entirely.

| Angle threshold | Meaning |
| --- | --- |
| Below 0.5 degrees | Treated as fully closed |
| Below 30 degrees | Still blocks line of sight |
| At or above maximum minus 0.5 degrees | Treated as fully open |

## 3. Swing geometry

Each leaf hinges on one edge of its doorway and rotates in the horizontal plane. The panel is modelled as a straight line of the leaf's width, extending from the hinge, and it physically occupies every tile it crosses.

### 3.1 Base orientation

| Face direction | Closed panel angle |
| --- | --- |
| North | 0 degrees |
| East | 90 degrees |
| South | 180 degrees |
| West | -90 degrees |

A Left swing rotates counterclockwise from the base angle and a Right swing rotates clockwise.

### 3.2 Choosing the swing side and arc

At generation time the game probes the space either side of the doorway to decide which way the door should open and how far.

| Step | Rule |
| --- | --- |
| Probe distance | Up to 4 tiles on each side of the doorway |
| Probe validity | A tile counts as free only if it is carved and is not a stair tile |
| Per-side depth | The minimum free depth measured across every column of the doorway width |
| Side chosen | The side with the greater depth; ties go to the face-normal side, which swings Left |
| Both sides blocked | Swing Left, maximum arc 90 degrees |
| Depth of exactly 1 | Maximum arc 90 degrees |
| Depth of 2 or more | Test the arc from 95 to 180 degrees in 15 degree steps; if every tile the panel would cross is carved, the maximum arc is 180 degrees, otherwise 90 degrees |

Double doors run the same analysis once for the whole doorway and both leaves receive the same maximum arc, one swinging Left and one Right.

### 3.3 Per-level swing configuration

Some door properties are rolled once per dungeon level and shared by every single door on it.

| Property | Options | Roll |
| --- | --- | --- |
| Hinge side | Room side or corridor side | 50 / 50 |
| Default swing direction | Left or Right | 50 / 50, overridden per door by the space analysis |
| Two-way or one-way | Both | Determined by the door swing mode setting |

| Door swing mode setting | Result |
| --- | --- |
| Both ways | Every level uses two-way doors |
| One way | Every level uses one-way doors |
| Random (default) | Each level rolls 50 / 50 |

A two-way door swings away from whoever pushes it. A one-way door only opens when pushed from its face side and behaves like a wall from the other side.

### 3.4 How the panel blocks movement

| Rule | Value |
| --- | --- |
| Doorway tiles | Blocked whenever the door is Closed, Opening or Closing |
| Swept tiles | Every tile the panel currently crosses is blocked once the angle is 0.5 degrees or more |
| Physical collision shape | A line segment from the hinge edge to the panel tip, of length equal to the leaf width |
| Effective push-out radius | The moving creature's collision radius plus 0.125 tiles |

A creature that walks into the flat of a swinging panel is pushed out along the shortest line away from the segment. This is what makes a half-open door feel solid rather than a soft trigger.

## 4. Opening and closing

### 4.1 Click to open

| Rule | Value |
| --- | --- |
| Maximum interaction distance from the door centre | 1.8 tiles (0.9 metres) |
| Swing speed | 120 degrees per second |
| Time to open a 90 degree door | 0.75 game seconds |
| Time to open a 180 degree door | 1.5 game seconds |
| Clicking an open door | Closes it at the same speed |
| Clicking a locked door | Fails; the door does not move |

Distances for interaction are measured to the centre of the door tile.

### 4.2 Push to open

Walking into an unlocked door pushes it open progressively rather than triggering an animation.

| Rule | Value |
| --- | --- |
| Push to angle conversion | 1 tile of penetration equals 90 degrees of swing |
| Angle clamp | 0 to the door's maximum arc |
| Smoothing rate | 8 per second towards the target angle |
| Retreat tolerance | 1 degree; the door follows the player back as they withdraw |
| Close threshold | Below 0.5 degrees the door snaps to Closed |
| Minimum push to resume opening | 0.05 tiles |
| Two-way door pushed from the face side | Swings Left |
| Two-way door pushed from the back side | Swings Right |
| One-way door pushed from the wrong side | Does not move |

A click-driven open takes priority: while a door is animating from a click, push input is ignored until the animation finishes.

Doors never close on their own. A door left open stays open until something closes it.

### 4.3 Monsters and doors

Monsters that are chasing or searching open any unlocked door that blocks their path, instantly and at full swing. They cannot open locked doors; instead they treat a locked door as a wall for pathing and will attack it if it stands between them and their target.

## 5. Materials and depth

Every door is assigned a material when it is created, drawn from a weighted table filtered by the dungeon level index. Deeper levels unlock tougher materials but never lose access to the cheaper ones.

| Material | Available from level | Weight | Base durability | Surface hardness |
| --- | --- | --- | --- | --- |
| Wood | 0 | 60 | 100 | 20 |
| Iron | 3 | 30 | 250 | 55 |
| Stone | 6 | 10 | 400 | 70 |

Resulting probabilities by depth:

| Level index | Wood | Iron | Stone |
| --- | --- | --- | --- |
| 0 to 2 | 100.0 percent | - | - |
| 3 to 5 | 66.7 percent | 33.3 percent | - |
| 6 and deeper | 60.0 percent | 30.0 percent | 10.0 percent |

Surface hardness has a second job beyond flavour: it drives weapon wear, so hacking through stone doors damages the player's weapon far faster than hacking through wooden ones.

## 6. Durability and breaking doors down

A door is a damageable object and uses the same damage pipeline as a creature.

| Rule | Value |
| --- | --- |
| Starting durability | The material's base durability |
| Damage source | The player's equipped weapon swing, or a monster's strength-based strike |
| Requirement | The player must have a weapon equipped; an unarmed swing at a door does nothing |
| Attack distance | 1.8 tiles from the door centre |
| Destruction threshold | Durability reaches 0 |
| On destruction | The panel is removed, the doorway becomes ordinary carved floor, and a "Door destroyed" message is shown |
| Monster attack stamina cost | 10 stamina per swing |

Expected swings to break a door, given a weapon that deals D damage per hit:

| Material | Durability | Swings at 10 damage | Swings at 25 damage | Swings at 50 damage |
| --- | --- | --- | --- | --- |
| Wood | 100 | 10 | 4 | 2 |
| Iron | 250 | 25 | 10 | 5 |
| Stone | 400 | 40 | 16 | 8 |

### 6.1 Salvage

When the player breaks a door, they recover material from it.

| Property | Value |
| --- | --- |
| Mass recovered | 1.0 kg |
| Purity | 0.70 |
| Material | The door's own material |
| Delivery | Added straight to the player's carried resource chunks |

The mass is a flat 1.0 kg regardless of the door's width or material, so a 3 tile stone double door yields exactly as much as a 1 tile wooden door. Monsters that destroy doors produce no salvage at all.

## 7. Locks

Locking happens after a dungeon level's geometry is finished.

| Rule | Value |
| --- | --- |
| Locked share | The locked door percent setting, default 15 percent |
| Selection | The full door list is shuffled and the first share is locked |
| Rounding | Nearest whole door |
| Lock properties | A locked flag and a single key identifier |
| Effect | Refuses click-open, push-open and monster-open |
| Removal | Unlock with the matching key, or destroy the door |
| Double doors | Both leaves lock and unlock together |

There is no lock strength value, no lock tier, no lock type, and no distinction between a rusty padlock and a vault door. Every lock in the game is functionally identical: the correct key opens it and nothing else does. There is no lockpicking mechanic, no lockpick item, no skill check, and no way to force a lock other than smashing the door.

The only way a lock scales with depth is indirectly: locked doors on deeper levels are more likely to be made of iron or stone, so brute-forcing past them costs more swings.

## 8. Keys

### 8.1 Generation

A unique key identifier is created at the moment a door is locked. The physical key item is not created until the player first arrives on that level.

| Key property | Value |
| --- | --- |
| Item name | Dungeon Key |
| Tag | key |
| Visual variants | 3, chosen by hashing the key identifier |
| Display scale | 0.12 to 0.19 |
| Material | Iron |
| Physical size | 0.02 m x 0.03 m x 0.005 m |
| Material quality | 50 |
| Aesthetic quality | 50 |
| Durability | 1.0 |
| Keys per locked door | Exactly 1 |

### 8.2 Placement

For each locked door on the level, the game decides between a carrier and a floor drop.

| Rule | Value |
| --- | --- |
| Chance the key is carried by a monster | 50 percent, provided an eligible monster exists |
| Eligible carrier | Alive, on the same level, not already carrying a key |
| Keys per monster | At most 1 |
| Floor drop location | A random room on the level |
| Offset within that room | Random, from minus (room radius minus 1) to plus (room radius minus 1) tiles on each axis |
| Fallback when the level has no rooms | Within 3 tiles of the locked door on each axis |
| Duplicate avoidance | Up to 20 nudges of plus or minus 2 tiles to avoid stacking two keys on one tile |

A key carried by a monster drops when that monster dies, so a locked door on a heavily populated level is effectively a "kill things until the key turns up" objective.

### 8.3 Matching and use

| Rule | Behaviour |
| --- | --- |
| Matching | Only the exact key issued for that door will open it. Keys are not interchangeable and are not shared between doors. |
| Where the key must be | In the player's inventory |
| Use | Interacting with a locked door while holding its key unlocks the door |
| Consumption | The key is consumed on use |
| Cross-level use | A key spawned on one level opens only its own door; keys are never generated for doors on other levels |

## Gaps and inconsistencies

- **Lock strength and lock types do not exist.** A lock is a single yes or no flag plus a key identifier. There is no tiering, no quality, and nothing that a stat, skill or tool could interact with.
- **Lockpicking does not exist.** There is no lockpick item, no skill, and no alternative to finding the key or destroying the door.
- **The locking pass runs once per level but selects from every door generated so far.** Each finished level re-shuffles the entire accumulated door list for the whole planet and locks a fresh 15 percent of it. Doors are never unlocked, so shallow doors are re-rolled once per level and the overall locked share climbs well above the configured percentage. After 5 levels roughly 56 percent of the level 0 doors end up locked rather than 15 percent.
- **Re-locking issues a new key identifier.** A door that is picked twice by the locking pass is given a second key identifier, discarding the first. Because all generation finishes before any key item is created this does not orphan a physical key in practice, but nothing enforces that ordering.
- **Key placement is not reproducible.** Key spawning seeds its randomness partly from the system clock, so the same world seed places keys differently on every playthrough while every other part of the dungeon is deterministic.
- **Door material depth is measured in level index, not distance.** A door is "deep" based on how many staircases down it sits, not how far below the surface it is, so a dungeon with a large level spacing has wooden doors far deeper underground than one with tight spacing.
- **Salvage is flat.** Every destroyed door yields exactly 1.0 kg at 0.70 purity regardless of material, width or leaf count, and stone doors yield the same mass as wood despite taking four times as many swings.
- **Monsters destroy doors for nothing.** A door destroyed by a monster produces no salvage and no drop, so the player loses the material by letting a monster break through first.
- **The swept-arc helper is unused for gameplay.** A routine exists that samples the tiles a door crosses between two angles at 5 degree steps, but movement blocking uses the panel's current position only, so nothing prevents a creature from being caught inside a closing door's arc.
- **The default maximum swing is never the real one.** Doors are declared with a 180 degree default arc, but generation always overwrites it with either 90 or 180 from the space analysis, so the declared default only matters for doors created outside generation.
- **The setup screen and the underlying limits disagree on door width.** Doors support widths up to 10 tiles, but the setup screen caps maximum door width at 3, so widths 4 through 10 and their multi-leaf behaviour are unreachable in normal play.
- **Doors never auto-close.** Once opened, every door in a dungeon stays open for the rest of the session, so line of sight and pathing steadily open up as the player explores and there is no way to re-secure a corridor.
