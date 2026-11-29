# Navigation, Perception and Collision

Movement in Random Dungeon Fighter is continuous rather than tile-stepped: creatures occupy real positions with real body sizes, push each other, and are stopped by walls, corpses and door panels. This document describes how monsters find their way around, what they can see, how bodies collide and displace one another, and how the player moves between depth levels.

## 1. Movement and speed

| Creature | Speed (tiles per second) | Speed (metres per second) | Collision radius fallback (tiles) |
| --- | --- | --- | --- |
| Player | 6.0 | 3.0 | Derived from torso, 0.4 typical |
| Human | 3.0 | 1.5 | 0.40 |
| Elf | 3.5 | 1.75 | 0.35 |
| Dwarf | 2.0 | 1.0 | 0.45 |
| Orc | 2.5 | 1.25 | 0.40 |
| Orc Boss | 2.0 | 1.0 | 0.50 |
| Orc Spider | 3.0 | 1.5 | 0.50 |

Collision size is normally derived from the creature's own generated body, using the widest torso part. The listed radius is only a fallback for creatures with no usable body geometry. The last-resort minimum half extent is 0.01 tiles.

The player is roughly twice as fast as anything in the dungeon. Outrunning monsters is always possible; the difficulty comes from being surrounded, cornered, or blocked by geometry.

## 2. Pathfinding

Monsters path on the tile grid using a best-first search with a Manhattan distance estimate.

| Property | Value |
| --- | --- |
| Movement directions considered | 4 (north, east, south, west) |
| Diagonal movement | Not searched |
| Cost per step | 1, uniform |
| Distance estimate | Manhattan distance to the goal |
| Maximum tiles examined | 2000 |
| Vertical scope | One depth level; paths never cross levels |
| Result | A list of tiles from the start to the goal, or nothing |

### 2.1 What is walkable

| Tile | Walkable for a monster |
| --- | --- |
| Carved floor, corridor, room, junction | Yes |
| Solid rock | No |
| Outside the sphere | No |
| Stairs | No |
| Shaft | No |
| Tile with 2 or more stacked corpses | No |
| Tile with an unlocked closed door | Yes while chasing or searching, otherwise no |
| Tile with a locked door | No |
| Tile with a door panel mid-swing across it | No |

A monster that is chasing or searching will path straight through an unlocked closed door and open it on arrival. A monster in any other state routes around closed doors entirely, so a shut door genuinely divides an idle dungeon into separate patrol areas.

### 2.2 Path failure

There is no fallback route, no partial path and no repair. If the search runs out of tiles or the goal is unreachable, the monster is simply given no path and continues doing whatever it was already doing. With a 2000 tile budget, a route longer than roughly 44 tiles in a straight line through an open room, or considerably less through a twisting corridor network, can silently fail.

### 2.3 Path following

| Property | Value |
| --- | --- |
| Decision rate | 10 times per second |
| Repath interval | 0.5 seconds |
| Waypoint reached distance | 0.15 tiles (7.5 cm) |
| Facing turn rate | 8 radians per second (458 degrees per second) |
| Stamina drain while moving | 6 per second |

Movement is applied every frame for smoothness, while the expensive decisions (looking around, choosing a state, requesting a path) run 10 times per second.

## 3. Perception

### 3.1 Vision cones

A monster sees within a forward arc up to a maximum range. Both the arc and the range are species properties.

| Species | Vision range (tiles) | Vision range (metres) | Vision arc (degrees) | Half arc either side |
| --- | --- | --- | --- | --- |
| Human | 40 | 20.0 | 120 | 60 |
| Elf | 45 | 22.5 | 140 | 70 |
| Dwarf | 30 | 15.0 | 110 | 55 |
| Orc | 40 | 20.0 | 120 | 60 |
| Orc Boss | 50 | 25.0 | 140 | 70 |
| Orc Spider | 50 | 25.0 | 180 | 90 |

The generic creature default is 20 tiles and 120 degrees, but every species that actually spawns overrides it, so the default is never used in play.

The test is two steps: the target must be within range, and the angle between the monster's facing and the direction to the target must be no more than half the arc. Injury reduces effective awareness: an awareness multiplier derived from the monster's wounds scales the vision range down, so a badly wounded monster sees less far.

The orc spider's 180 degree arc means it cannot be flanked, only approached from directly behind.

### 3.2 Line of sight

Once a target is inside the cone, a straight line is walked tile by tile from the observer to the target. Anything blocking on that line hides the target.

| Blocker | Blocks sight |
| --- | --- |
| Solid, undug rock | Yes |
| Tile outside the sphere | Yes |
| A stack of 2 or more corpses | Yes |
| A closed door | Yes |
| A door opening or closing at less than 30 degrees | Yes |
| A door open at 30 degrees or more | No |
| A single corpse | No |
| Another creature | No |

Creatures never block each other's sight, so a monster at the back of a pack can see the player through its allies.

When the line steps diagonally, both of the orthogonal tiles it passes between are tested, so a monster cannot see through the seam where two wall corners meet.

A separate, door-only version of the same line test is used for melee attacks, so a monster cannot swing through a closed door even when it knows the player is behind it.

### 3.3 Hearing

There is no hearing system. Monsters cannot be alerted by footsteps, combat noise, breaking doors, mining, or the death of a nearby ally. The only non-visual way a monster becomes aware of the player is being struck: taking damage engages the attacker regardless of sight.

### 3.4 Awareness states and timings

| Behaviour | Trigger | Duration or threshold |
| --- | --- | --- |
| Wander | Idle with nothing seen | New wander target every 3 seconds |
| Chase | Player seen | Persists while the player is visible |
| Chase to Search | Player not seen while chasing | 10 seconds |
| Search | Recently lost the player | 20 seconds, then back to wandering |
| Combat recovery | Stamina falls below 10 percent of maximum | Retreats up to 5 tiles |
| Re-engage after recovery | Stamina back above 60 percent of maximum | - |
| Attack stamina cost | Per swing | 10 |
| Knockback applied on a landed hit | To the target | 0.3 tiles |

## 4. Collision

### 4.1 Creature against terrain

The player's position is validated before any move is committed.

| Check | Rule |
| --- | --- |
| Tile type | The tile under the player must be floor |
| Primary clearance | The distance to the nearest wall must exceed the player's collision radius |
| Fallback margin towards a neighbouring wall | 0.5 tiles from that tile edge |
| Fallback margin towards an open neighbour | 0.05 tiles from that tile edge |
| Failed move | Retry with only the horizontal component, then with only the vertical component |

The retry order is what produces wall sliding: running diagonally into a north wall keeps the eastward part of the movement and drops the northward part.

The 0.5 tile wall margin matches the sprite half width, so the player's body never visually overlaps a wall even in a dead end where the smooth distance measurement would otherwise allow it.

Equipped weapons are also tested against walls. A swing or a rotation that would push the weapon into rock is rejected, so long weapons genuinely do not fit down narrow corridors.

Monsters are clamped back onto walkable tiles after every collision pass, which prevents pushing from squeezing them into rock.

### 4.2 Creature against creature

Bodies are treated as oriented boxes sized from the creature's torso, not as circles.

| Interaction | Resolution |
| --- | --- |
| Player against monster | The overlap is split according to relative Strength. The player absorbs a share equal to the monster's Strength divided by the combined Strength, so a strong player barely moves and shoves the monster instead. |
| Monster against monster | The overlap is split evenly, half each |
| Monster against the player after the monster moves | The monster absorbs the whole correction; the player is not moved |
| Repeat passes | Up to 3 sweeps per resolution, to settle crowds without visible jitter |

Nothing ever fully blocks a creature from approaching another creature. Overlap is corrected, not prevented, so monsters can crowd tightly around the player rather than queueing.

### 4.3 Creature against door panels

| Property | Value |
| --- | --- |
| Panel shape | A line segment from the hinge to the panel tip, of the leaf's width |
| Effective clearance | The creature's collision radius plus 0.125 tiles |
| Resolution | Push the creature out along the shortest line away from the segment |
| Applies to | Player and monsters equally |

## 5. Corpses

Corpses are physical and they accumulate.

| Property | Value |
| --- | --- |
| Maximum corpses per tile | 3 |
| Behaviour of the 4th corpse | Slides to the adjacent open tile with the lowest stack; falls back to the death tile if none is better |
| 1 corpse on a tile | Passable |
| 2 or more corpses on a tile | Impassable, and blocks sight and pathing |
| Player speed while crossing a single corpse | 0.4 times normal |
| Player visual scale while on a single corpse | 1.15 times normal |
| Monster caught in a stack of 2 or more | Pushed out |

The speed penalty and the scale boost together sell the idea of clambering over a body. Two bodies is a barricade: at 2.5 tiles per second of orc movement, a doorway with two corpses in it is closed to monsters until the corpses are destroyed.

Corpses hold whatever the creature carried, including door keys and, for a boss, the refined metal reward. Destroying a corpse spills its contents onto the floor and decrements the stack.

## 6. Ally blocking

Before swinging, a monster checks whether an ally stands between it and the player.

| Property | Value |
| --- | --- |
| Ignored near the attacker | Within 0.3 tiles along the line |
| Ignored near the target | Within 0.3 tiles of the player end of the line |
| Blocking corridor half width | 0.8 tiles perpendicular to the line |
| Effect | The attack is suppressed |

This keeps a pack from attacking through each other and produces natural front-rank behaviour.

## 7. Z level transitions

### 7.1 Stairs

Stairs are a run of tiles that descends along one cardinal direction. The player walks along the run rather than pressing an interact key.

| Requirement | Value |
| --- | --- |
| Player must be standing on | A stair tile |
| Input required | A cardinal movement direction |
| Alignment with the stair run | The dot product of the movement direction and the run direction must be at least 0.3 in magnitude |
| Direction of travel with the run | Descend, Z decreases by 1 |
| Direction of travel against the run | Ascend, Z increases by 1 |
| Target validity | The tile ahead or the current tile must be a stair or carved tile on the target Z |
| On success | The player snaps to the resolved tile on the new Z |
| Cooldown between transitions | 0.15 seconds |

An alignment threshold of 0.3 corresponds to roughly 72 degrees either side of the run direction, so the player does not need to be walking exactly along the staircase for it to trigger.

If a stair tile does not record its own direction, the direction is inferred by looking for stair tiles one level below in each cardinal direction, then one level above.

Monsters cannot use stairs at all. Stair tiles are excluded from monster pathing, which means monsters never pursue the player between levels and each level is, for them, a closed world.

### 7.2 Automatic transitions at the sphere edge

Because a planet is a ball, walking outward eventually hits the curved boundary of the current slice. Rather than stopping the player, the game slides them to a neighbouring Z where the slice is wider.

| Step | Rule |
| --- | --- |
| Trigger | The player is holding a movement direction and the tile ahead is not walkable |
| Probe distance ahead | The player's collision radius plus 0.15 tiles |
| Search order above the planet centre | Try one level down, then one level up |
| Search order below the planet centre | Try one level up, then one level down |
| Acceptance | Both the probed tile and the player's current tile must lie inside the sphere cross-section at the candidate Z |

The result is that walking towards the horizon on the surface curves the player naturally around the planet instead of stopping them at an invisible wall.

## Gaps and inconsistencies

- **There is no hearing.** Nothing in the game produces or propagates sound as a gameplay signal. Combat, breaking doors and mining are all silent to monsters, so stealth has only one dimension and there is no reason to be quiet.
- **Pathfinding has no cost weighting.** Every step costs the same, so monsters have no preference for open ground over corpse-strewn floor, no penalty for routing through a door they will have to open, and no bias towards corridors or away from hazards.
- **Pathfinding is 4-directional only.** Monsters cannot path diagonally, which makes their routes visibly staircase-shaped in open rooms and inflates the true path length by up to 41 percent compared with a straight line.
- **Long paths fail silently.** The 2000 tile examination budget is reached well before a large level is fully explored. A monster on the far side of a level from its target receives no path and simply resumes wandering, with no fallback such as heading in the general direction of the target.
- **Monsters cannot change level.** Stairs are excluded from monster pathing, so no monster ever follows the player up or down. Retreating one level is a guaranteed, cost-free escape from any fight including the boss.
- **The player has no vision cone.** Perception is asymmetric: monsters have arcs and ranges, the player sees the whole slice.
- **The generic vision defaults are dead values.** The fallback of 20 tiles and 120 degrees is overridden by every species that spawns, so it can never take effect.
- **Line of sight is measured between rounded tile centres.** Sub-tile position is discarded before the line is traced, so a creature standing just inside a doorway can be seen or hidden depending on rounding rather than on its actual position.
- **The two corpse blocking tests can disagree.** Corpse blocking for sight and pathing uses the stack count on the tile the corpse snapped to, while physical collision uses the corpse's own body box. A corpse whose body overhangs a tile boundary is solid to one system and not the other.
- **Creature overlap is corrected but never prevented.** Because collision only pushes bodies apart after the fact, a large enough crowd can still compress into a space smaller than it should occupy, and a monster can end a frame partly inside the player.
- **Ally blocking uses fixed distances regardless of body size.** The 0.3 tile end margins and the 0.8 tile blocking half width are constants, so a boss four metres tall blocks a line no more effectively than a regular orc.
- **The two-corpse barricade is not signposted.** Corpses become an impassable wall at exactly 2 deep with no visual difference in the stack that tells the player they have just sealed a corridor.
- **Doors never close, so pathing steadily degrades as a strategy.** Because a door once opened stays open, the pathing distinction between chasing monsters and idle monsters becomes irrelevant over the course of a level.
