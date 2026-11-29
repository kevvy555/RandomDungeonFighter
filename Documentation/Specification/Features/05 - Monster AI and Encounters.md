# Monster AI and Encounters

Monsters in Random Dungeon Fighter run a nine-state behaviour machine driven entirely by what they can actually see. Perception is a real forward cone with real line-of-sight occlusion, so walls, closed doors and even piles of corpses hide the player. Once a monster spots the player it paths toward them, closes to weapon range, stops, and swings on a species cadence until its stamina gives out, at which point it retreats to catch its breath. Losing sight starts a timed search of the last known position, and failing that the monster walks home. This document covers all of that plus how monsters are placed in a level, budgeted, named, equipped, and handled after death.

Conventions used throughout: one tile is 0.5 metres, one voxel is 0.125 cubic metres, blood volume is 0.07 litres per kilogram of body mass, bleeding is measured in litres per second, and the game clock runs at 10 game seconds per real second. MQ is Material Quality (0-100) and AQ is Assembly Quality (0-100). All AI timings below are real seconds.

## 1. Update rates and simulation tiers

Decisions and motion run at different rates. Perception, state changes and pathfinding are throttled; movement, timers and attack execution run every frame.

| Loop | Rate |
| --- | --- |
| Decision loop: perception, state machine, pathfinding | 10 times per second (0.1 s interval) |
| Movement loop: path following, timers, regeneration, attack execution | Every frame |

Distance from the player selects a simulation tier, which gates how much of a monster runs.

| Tier | Condition | Behaviour |
| --- | --- | --- |
| Full | Within 50 tiles of the player, or the monster has ever been activated | Full decisions and movement |
| Reduced | Between 50 and 80 tiles | Runs normally but moves at 50% speed |
| Dormant | Beyond 80 tiles | Skips both the decision loop and the movement loop entirely |

Once a monster has entered a chase it is permanently marked as activated and stays at Full tier for the rest of the level regardless of distance, so a monster that has seen the player once never goes dormant again.

## 2. States and transitions

Nine behaviour states exist.

| State | Purpose |
| --- | --- |
| Idle | Standing around at the spawn point, occasionally turning or pausing |
| Wander | Walking to a random nearby tile |
| Investigate | Declared but unreachable in play |
| Chase | Pathing toward the player's last known position |
| Attack | Standing still at weapon range, facing and swinging |
| CombatRecovery | Retreating to regain stamina |
| Search | Hunting around the last known position after losing sight |
| Return | Walking back to the spawn room |
| Dead | Terminal, no further updates |

### 2.1 Transition table

| From | Condition | To |
| --- | --- | --- |
| Idle | Player visible | Chase |
| Idle | Recently hit and attacker visible | Chase, after snapping to face the attacker |
| Idle | Recently hit and attacker not visible | Search, with the attacker position as last known and a 20 s timer |
| Idle | Idle timer expires, 30% branch | Wander |
| Wander | Player visible | Chase |
| Wander | Recently hit and attacker visible | Chase, after clearing the path and snapping to face |
| Wander | Recently hit and attacker not visible | Search, 20 s timer |
| Wander | Path finished | Idle, with a 0.5 to 2.0 s pause |
| Chase | Player within attack range | Attack, path cleared |
| Chase | Player not visible for 10 s | Search, 20 s timer |
| Chase | Stamina below 10% of maximum | CombatRecovery |
| Attack | Player no longer visible | Chase, 10 s chase timer reset |
| Attack | Player leaves attack range | Chase, 10 s chase timer reset |
| Attack | Stamina below 10% of maximum | CombatRecovery |
| CombatRecovery | Recently hit and player visible | Chase |
| CombatRecovery | Recently hit and player not visible | Search, 20 s timer |
| CombatRecovery | Stamina at or above 60% of maximum, player visible | Chase |
| CombatRecovery | Stamina at or above 60% of maximum, player not visible | Search, 20 s timer |
| Search | Player visible and stamina at or above 60% | Chase |
| Search | Player visible but stamina below 60% | Stays in Search, refreshes last known position |
| Search | 20 s search timer expires, room spawn | Return |
| Search | 20 s search timer expires, corridor spawn | Wander |
| Return | Player visible | Chase |
| Return | Within 2 tiles of the spawn room centre | Idle, wander timer reset to 3 s |
| Investigate | Player visible | Chase |
| Investigate | Timer expires | Return, or Wander for corridor spawns |

### 2.2 State timing constants

| Value | Number |
| --- | --- |
| Chase timeout without sight | 10 s |
| Search duration | 20 s |
| Wander interval | 3 s plus 0 to 2 s random |
| Search wander interval | 1.5 s |
| Repath interval while chasing | 0.5 s |
| Waypoint reached distance | 0.15 tiles |
| Return-home arrival distance | 2 tiles |
| Retreat distance during recovery | 5 tiles |
| Stamina retreat threshold | 10% of maximum |
| Stamina re-engage threshold | 60% of maximum |
| Turn speed while moving | 8 radians per second |
| Turn speed while attacking | 16 radians per second |

### 2.3 Idle sub-behaviours

When the idle timer expires, one of three options is rolled.

| Roll | Outcome | Next timer |
| --- | --- | --- |
| Below 0.40 | Turn in place by a random 30 to 180 degrees, either direction with even odds | 1.0 to 3.0 s |
| 0.40 to below 0.70 | Switch to Wander | 0.5 to 2.0 s |
| 0.70 and above | Extended pause, keep standing still | 2.0 to 4.0 s |

### 2.4 Reactive combat

Being hit while Idle, Wandering or in CombatRecovery interrupts the state immediately. The monster snaps its facing directly to the attacker without the usual turn-rate limit, and then either chases (if it can now see the attacker) or searches the attacker's position. This means a monster attacked from behind always turns to face its attacker in a single frame.

## 3. Perception

### 3.1 Vision

Sight requires three things to succeed in order: same depth level, target inside the forward cone, and an unobstructed line.

| Species | Vision range (tiles) | Vision arc (degrees) | Half arc |
| --- | --- | --- | --- |
| Human | 40 | 120 | 60 |
| Elf | 45 | 140 | 70 |
| Dwarf | 30 | 110 | 55 |
| Orc | 40 | 120 | 60 |
| Orc Boss | 50 | 140 | 70 |
| Orc Spider | 50 | 180 | 90 |

Effective vision range is the species range multiplied by the monster's injury awareness multiplier, so a monster with a severed ear (0.90 awareness) sees 10% less far, and one with a deeply wounded eye is further reduced.

There is no peripheral awareness, no proximity sense, and no minimum detection radius. A monster standing directly behind its target and facing away is completely blind to it until something hits it.

### 3.2 Line of sight

The line between monster and target is walked tile by tile. A tile blocks sight when any of the following is true.

| Blocker | Detail |
| --- | --- |
| Solid rock | The tile has not been dug out |
| Corpse pile | The tile holds a stack of 2 or more corpses |
| Door | A door on that tile is blocking sight |

Diagonal steps additionally test both orthogonal neighbours, so a monster cannot see through the corner gap between two walls.

### 3.3 Hearing

There is no hearing system. Monsters do not react to combat noise, footsteps, mining, or doors opening. The only non-visual stimulus is being hit directly.

## 4. Target selection

There is exactly one target: the player. Monsters do not fight each other, do not fight neutral creatures, and have no threat or aggro table. Consequently:

| Aspect | Behaviour |
| --- | --- |
| Target choice | Always the player |
| Multiple players | Not supported |
| Target switching | Not applicable |
| Ally awareness | Only as a physical obstruction, see below |

Allies do influence attacks. A monster will not swing when another living monster on the same level and in the same dungeon lies between it and the player. The blocking test projects the ally onto the monster-to-player line and blocks when the ally is at least 0.3 tiles along that line, no closer than 0.3 tiles to the player, and within 0.8 tiles perpendicular to the line. This produces natural queueing rather than a whole crowd swinging through each other.

## 5. Attacking

### 5.1 Attack preconditions

Every one of the following must hold in the Attack state before a swing fires.

| Condition | Detail |
| --- | --- |
| Same depth level as the player | Yes |
| Distance within melee reach | Reach is the equipped weapon's derived reach in tiles, floored at 0.1, falling back to the species attack range |
| Swing animation not already running | Yes |
| Attack cooldown at zero | Yes |
| Stamina at least 10 | Yes |
| No ally on the line | See section 4 |
| No door blocking the line | Yes |
| Line of sight not blocked by terrain or corpse pile | Yes |

### 5.2 Attack cadence and costs

| Value | Number |
| --- | --- |
| Stamina cost per swing | 10 |
| Swing animation length | 0.25 s divided by the injury attack speed multiplier, floored at 0.1 |
| Cooldown after a swing | Species attack cooldown divided by the injury attack speed multiplier, floored at 0.1 |
| Knockback dealt on a landed hit | 0.3 tiles |
| Minimum cooldown forced by dealing knockback | 0.15 s |

Species attack cooldowns and ranges:

| Species | Attack cooldown (s) | Attack range fallback (tiles) |
| --- | --- | --- |
| Human | 1.1 | 1.5 |
| Elf | 0.9 | 1.5 |
| Dwarf | 1.3 | 1.2 |
| Orc | 1.2 | 1.8 |
| Orc Boss | 1.0 | 2.25 |
| Orc Spider | 1.0 | 2.0 |

Note that the range used to enter the Attack state is the species attack range, while the range used to actually fire a swing is the weapon's derived reach. When a monster's weapon is shorter than its species range, it can sit in the Attack state without ever being able to swing until the player closes further.

Attacks resolve through the same nine-stage damage pipeline as player attacks, with the same hit chance formula and the same armour, wound, organ and severance rules.

### 5.3 Stamina and regeneration

| Value | Number |
| --- | --- |
| Movement drain while moving | 6 per second |
| Attack cost | 10 per swing |
| Regeneration | Species stamina regeneration per second, but only while not in the Attack state |
| Regeneration is a flat rate | Yes, no exponential curve and no encumbrance for monsters |

Species stamina figures:

| Species | Maximum stamina | Regeneration per second | Swings before retreat | Seconds to recover to 60% |
| --- | --- | --- | --- | --- |
| Human | 1000 | 10.0 | 90 | 50.0 |
| Elf | 900 | 6.0 | 81 | 75.0 |
| Dwarf | 120 | 4.0 | 10 | 15.0 |
| Orc | 150 | 3.0 | 13 | 25.0 |
| Orc Boss | 250 | 4.0 | 22 | 32.5 |
| Orc Spider | 200 | 4.0 | 17 | 20.0 |

Swings before retreat counts from full stamina down to the 10% retreat threshold, ignoring movement drain. Seconds to recover assumes starting from the retreat threshold and regenerating to the 60% re-engage line. A typical orc therefore fights for roughly 15 seconds of sustained swinging, retreats, and needs 25 seconds of not attacking before it comes back.

## 6. Movement and pathfinding

### 6.1 Path following

Pathfinding is A star over dug tiles, excluding stairs and shafts. Paths are only computed in specific states.

| State | Pathfinding behaviour |
| --- | --- |
| Chase | Repath to the last known player position every 0.5 s |
| Attack | No path at all; the monster stands still and turns to face |
| CombatRecovery | Path to a point 5 tiles directly away from the player, computed once and refreshed when the path completes |
| Search | Path to a random tile within 3 tiles of the last known position, every 1.5 s, only if that tile is dug |
| Return | Path to the spawn room centre, computed once |
| Wander, room spawn | Path to a random tile within the spawn room radius |
| Wander, corridor spawn | Single step to a random adjacent dug non-stairs tile |
| Idle, Investigate, Dead | No pathfinding |

Door handling in pathfinding differs by state. When chasing or searching, unlocked closed doors are treated as walkable because the monster will open them on arrival, and locked doors are treated as solid. In every other state all closed doors are solid.

### 6.2 Speed

Per-frame movement distance is the species base speed multiplied by the blood speed multiplier, multiplied by the injury movement multiplier, and halved if the monster is at Reduced tier.

| Species | Base speed (tiles per second) |
| --- | --- |
| Human | 3.0 |
| Elf | 3.5 |
| Dwarf | 2.0 |
| Orc | 2.5 |
| Orc Boss | 2.0 |
| Orc Spider | 3.0 |

A monster whose injuries produce the Cannot walk effect skips all movement. Facing is interpolated toward the direction of travel at 8 radians per second while moving and 16 radians per second while attacking, except for the instant snap when reacting to being hit.

### 6.3 Fallback steering

When a chasing monster has no valid path, or has consumed all its waypoints, it steers straight at the last known position instead of freezing. This stops monsters stalling between the 0.5 s repath ticks or when collision pushback invalidates their waypoints, at the cost of monsters occasionally walking into walls during a chase.

Weapons collide with walls. Each movement step is tested with the monster's weapon boxes against wall tiles, and if the full step would clip a wall the monster tries the X axis alone and then the Y axis alone, sliding along the wall rather than stopping dead. Monsters that end up inside a wall after collision pushback are snapped back to the nearest walkable tile every frame.

### 6.4 Collision

| Interaction | Result |
| --- | --- |
| Player against monster | Strength-based mutual push |
| Player against corpse | Speed penalty, or fully blocked depending on stack height |
| Player against door panel | Pushed out along the panel line |

## 7. Doors

Only monsters in Chase or Search interact with doors, and only with a door on their next path waypoint.

| Door state | Monster action |
| --- | --- |
| Unlocked and blocking movement | Opened instantly, pathing continues the same frame |
| Locked | Attacked, if the attack cooldown is at zero and stamina is at least 10 |
| Destroyed | Ignored, walked through |

Attacking a locked door deals `max(strength, 1.0) x blood strength multiplier` damage, costs 10 stamina, sets the normal species attack cooldown, and faces the monster at the door. A monster attacking a door does not attack the player that frame. Door damage does not go through the weapon combat pipeline at all, so weapons take no wear from breaking doors and door damage does not benefit from a better weapon.

A depth 0 orc with 2 to 7 strength at full blood therefore deals 2 to 7 damage per attempt on a locked door, once every 1.2 seconds.

## 8. Spawning

### 8.1 Placement algorithm

Spawning runs once per dungeon level from a seeded generator, so the same dungeon produces the same monsters.

1. Count monsters already alive on the level, per species.
2. Compute the level budget.
3. For each room on the level, except an optionally excluded boss room, roll a desired monster count from 0 to 10 inclusive.
4. For each corridor on the level, roll a desired monster count from 0 to 3 inclusive.
5. Fill each room's allocation in turn: pick a species, build the monster, compute its cost, and stop filling that room the moment the budget cannot cover it.
6. Fill each corridor's allocation the same way.

| Value | Number |
| --- | --- |
| Maximum monsters allocated per room | 10 |
| Maximum monsters allocated per corridor | 3 |
| Room spawn spread | Random offset within the room radius minus 1, at least 1 |
| Corridor spawn placement | Random fraction along the corridor length, random offset across its width |
| Facing at spawn | Random full circle |

### 8.2 Species selection

Species are picked by weighted random from a pool built each time a slot is filled.

| Filter | Rule |
| --- | --- |
| Spawn chance | Zero or below excludes the species entirely |
| Minimum depth | Species is excluded on levels below its minimum depth |
| Per-level cap | Species is excluded once its live count on the level reaches its cap |
| Weight | The spawn chance value itself |

| Species | Spawn chance | Minimum depth | Cap per level |
| --- | --- | --- | --- |
| Human | 0.0, excluded | 0 | 20 |
| Elf | 0.0, excluded | 0 | 15 |
| Dwarf | 0.0, excluded | 0 | 20 |
| Orc | 0.9 | 0 | 15 |
| Orc Boss | 0.0, excluded | 0 | 1 |
| Orc Spider | 0.0, excluded | 0 | 5 |

Only the orc qualifies, so it wins every roll and every randomly placed monster on every level is an orc. The 15 per level cap is the effective monster ceiling, well below the theoretical room and corridor allocation total.

## 9. Monster budget and difficulty scaling

### 9.1 Budget

| Value | Number |
| --- | --- |
| Base budget | 500 |
| Added per depth level | 100 |
| Randomisation | Rolled uniformly from the baseline up to 2.5 times the baseline |
| Absolute cap | 100000 |
| Overshoot allowance when placing | 10% above the budget |

| Depth | Baseline | Rolled range |
| --- | --- | --- |
| 0 | 500 | 500 to 1250 |
| 5 | 1000 | 1000 to 2500 |
| 10 | 1500 | 1500 to 3750 |
| 20 | 2500 | 2500 to 6250 |
| 50 | 5500 | 5500 to 13750 |

### 9.2 Cost per monster

| Term | Rule |
| --- | --- |
| Vitality | Total blood volume divided by 40, capped at 150; 100 when blood volume is zero |
| Cost | Vitality + speed + strength + dexterity + intelligence + strength again |
| Rounding | Rounded to a whole number, minimum 1 |

A mid-size orc holds about 5.61 litres of blood, so its vitality term is about 0.14. At depth 0 with stats of 2 to 7 each, the total cost lands around 11 to 27 points. Against a budget of at least 500, the budget can afford dozens of orcs, so it never binds and monster counts are decided entirely by the per-room rolls and the 15 per level species cap.

### 9.3 Stat scaling with depth

Both ends of the stat range shift upward by depth level multiplied by the species stat scale, truncated to a whole number. Strength, dexterity and intelligence are then each rolled independently within that range.

| Species | Base range | Scale per level | Range at depth 10 | Range at depth 25 | Range at depth 50 |
| --- | --- | --- | --- | --- | --- |
| Human | 1000 - 1020 | 0.5 | 1005 - 1025 | 1012 - 1032 | 1025 - 1045 |
| Elf | 100 - 120 | 0.6 | 106 - 126 | 115 - 135 | 130 - 150 |
| Dwarf | 2 - 6 | 0.4 | 6 - 10 | 12 - 16 | 22 - 26 |
| Orc | 2 - 7 | 0.7 | 9 - 14 | 19 - 24 | 37 - 42 |
| Orc Boss | 4 - 14 | 0.7 | 11 - 21 | 21 - 31 | 39 - 49 |
| Orc Spider | 3 - 9 | 0.8 | 11 - 17 | 23 - 29 | 43 - 49 |

Depth scaling therefore only changes the three attributes. Body size, blood volume, wound thresholds, attack cooldown, vision, speed and stamina are all constant with depth. The practical effect on combat is that deeper monsters hit more often (dexterity feeds hit chance at 2% per point of advantage) and control heavier weapons better (strength feeds the handling check), but they are no tougher.

The stat range width also stays constant while the floor rises, so relative variance between individuals shrinks with depth.

## 10. Boss spawning

Bosses are placed directly, not through the spawn pool.

| Aspect | Rule |
| --- | --- |
| Species | Orc Boss |
| Count | One per level |
| Location | Centre of the designated boss room |
| Room exclusion | The boss room is excluded from normal monster spawning |
| Tier marker | Marked as boss tier |
| Name | Generated three-part orc name |
| Objective link | The boss identifier becomes the level objective target |
| Objective text | "Kill <boss name> in <dungeon name>" |
| Recorded boss strength | Strength plus dexterity plus intelligence |
| Stat rolls | Same depth-scaled formula as any other monster |

On boss death the objective completes, a completion event fires, and a set of ingot rewards is generated from the scenario difficulty and attached to the boss corpse as resource chunks. Each chunk's dimensions are derived by converting the reward weight to a volume using the material density and taking the cube root, with a purity rolled between 0.9 and 1.0 and a yield of 1.0. Those chunks spill onto the floor within a 1 tile spread when the corpse is destroyed.

## 11. Monster naming

Names are drawn from three word lists of 100 entries each: first names such as Grak and Thog, middle fragments such as Mog and Gor, and epithets such as Skullrender and Bonecrusher.

| Type | Format | Uniqueness attempts | Fallback |
| --- | --- | --- | --- |
| Normal monster | First name only, for example "Grak" | 200 | First name with the used-name count appended, for example "Grak37" |
| Boss | First, middle and epithet, for example "Grak Mog Skullrender" | 500 | The three-part name with the used-name count appended |

Uniqueness is tracked per session in a used-names set, and separate sets are kept for bosses and normal monsters. Because normal monsters use only the 100 first names, the 101st monster in a session is guaranteed to hit the numeric fallback, and in practice repeats start much earlier than that as the random draws collide.

## 12. Loot and equipment

### 12.1 Equipment given at spawn

Dungeon monsters receive a procedurally generated kit at creation, provided the item systems are available.

| Item | Rule |
| --- | --- |
| Weapon | Procedurally generated from the available structural weapon frames, striking finishing parts and weapon materials, then equipped to a hand |
| Armour | Procedurally generated with a 50% chance per eligible slot |
| Containers | Not generated for dungeon monsters |

Weapon generation uses its own seeded generator derived from the spawn seed and a per-monster offset, so a monster's weapon is deterministic for a given dungeon seed. Weapon quality, mass, reach and handling demand all come out of that generation, which in turn drives the monster's real damage, real reach and real hit chance. Two orcs from the same level can therefore be very differently dangerous.

Because armour rolls at 50% per slot, an average orc wears roughly half a set, which combined with per-hit coverage rolls makes protection patchy and unpredictable.

### 12.2 Drops on death

| Item | Behaviour |
| --- | --- |
| Held weapon | Dropped on the floor at the death position |
| Worn armour | Stays on the corpse until a layer is fully worn through, at which point that item turns to scrap and drops |
| Carried dungeon key | Stays on the corpse and only drops when the corpse itself is destroyed |
| Boss ingot rewards | Attached to the corpse, spill within 1 tile when the corpse is destroyed |
| Meat | Never drops, despite every species declaring a meat loot material and a count of 1 to 4 |

### 12.3 Key distribution

Locked doors each have a linked key, and keys are placed once per level.

| Rule | Detail |
| --- | --- |
| Key item | Named "Dungeon Key", made of iron at MQ 50 and AQ 50, 0.02 by 0.03 by 0.005 metres |
| Key visual variant | One of 3, chosen from the key identifier |
| Key display scale | 0.12 to 0.19 |
| Placement | 50% chance to be carried by a random eligible monster, otherwise dropped in a random room |
| Eligible carrier | Alive, on the level, not already carrying a key |
| Room drop position | Random offset within the room radius |
| Fallback drop position | Within 3 tiles of the door itself when the level has no rooms |
| Overlap avoidance | Up to 20 nudge attempts of up to 2 tiles to avoid reusing a tile |

A key carried by a monster only becomes reachable when that corpse is destroyed, which means the player has to keep hitting the body after the kill.

## 13. Death, corpses and despawn

### 13.1 Becoming a corpse

| Step | Detail |
| --- | --- |
| Placement | Corpse is placed at its death tile, or slid to a neighbour if that tile is full |
| Stack limit | 3 corpses per tile; the fourth slides to the adjacent dug tile with the lowest stack |
| Death record | Stores the facing angle at death, the blood colour, and the stack height |
| Weapon | Dropped immediately |
| Objective | Checked if the dead monster was a boss |
| List move | Removed from the live monster list and added to the corpse list |

### 13.2 Corpses as terrain

| Stack height | Effect |
| --- | --- |
| 1 | Speed penalty for the player walking over it |
| 2 or more | Blocks line of sight for both vision and melee, and blocks monster pathfinding |
| 3 | Tile is full for stacking purposes |

Corpse piles are therefore a real tactical feature: three bodies in a doorway blind and block the monsters behind them.

### 13.3 Despawn

| Rule | Detail |
| --- | --- |
| Timed despawn | None; corpses persist indefinitely |
| Removal condition | The corpse's body is destroyed by further damage |
| On removal | Carried keys drop, resource chunks spill within 1 tile, the tile's stack count decrements |
| Decay stages | Fresh, then Rotten after 3 game days, then Skeleton after 60 game days |
| Decay switch | Off by default, so decay never advances in normal play |
| Persistence | Live monsters, corpses and corpse-held chunks are all written into the level state on save or level transition, and the stack grid is rebuilt from the corpse list on load |

## 14. Feedback for the player

| Cue | Rule |
| --- | --- |
| Footsteps | Accumulated from actual distance moved, reset the moment the monster stops |
| Blood burst on being hit | Classified from damage against maximum health: 0.30 and above reads as a deep wound, 0.10 to below 0.30 as a cut, below 0.10 as a scratch |
| Blood colour | Per species, carried on the monster and on every severed limb |
| Bleeding trail | Driven by the monster's summed active bleed rate |
| Monster attack feedback | "Miss!" and "Blocked!" for 1.0 s, damage numbers for 1.2 s, "Severed!" and "Killed!" for 1.3 s |
| Silent outcomes | A monster whose attack is refused for line of sight, no target in range, or a broken weapon produces no feedback at all |

## Gaps and inconsistencies

- The Investigate state is fully implemented but no transition anywhere sets it, so it never runs. Its logic duplicates Search except that it never wanders, so if it were reachable it would simply stand still for its timer and then walk home.
- There is no hearing, noise, or proximity awareness of any kind. A monster facing away from the player is completely blind to them: the player can stand in contact, mine, open doors, and kill its neighbours without being noticed. The only non-visual trigger is being hit directly.
- Entering the Attack state uses the species attack range while firing a swing uses the equipped weapon's derived reach. When the weapon is shorter than the species range, the monster stands in Attack, stops pathing, and cannot swing, so it freezes just out of its own reach until the player moves closer. The orc's 1.8 tile species range against typical generated weapon reaches makes this reachable in normal play.
- Monster health regeneration ticks against maximum health every frame, but health is derived from blood ratio for any creature with body parts, so the assignment is discarded and monsters never heal. Every species authors a regeneration rate (0.3 to 1.0 per second) that does nothing.
- Monster stamina regeneration is a flat rate with no exponential approach, no encumbrance factor, no exhaustion debt and no Second Wind, all of which the player has. The two stamina systems are not the same system.
- Loot material and loot count are set on every spawned monster (meat, 1 to 4 units by species) and are read nowhere, so no monster ever drops meat. The only corpse drops are the held weapon, broken armour turned to scrap, a carried key, and boss ingots.
- Species base damage (7 to 30) is stored on every monster and is used only as an input to the spawn cost function, which then ignores it. Monster damage against the player comes entirely from the generated weapon.
- The spawn cost formula counts strength twice, once inside the stat sum and once again as a combat power proxy, so strength has double the weight of dexterity and intelligence.
- The vitality term divides blood volume by 40 against a cap of 150, but real blood volumes are 1.75 to 65.6 litres, giving vitality values of 0.04 to 1.64. The cap is unreachable by three orders of magnitude, and the term contributes almost nothing to cost. The comments describe a health band of 50 to 150 that no longer exists.
- With base budgets of 500 and up and typical monster costs of 11 to 27, the budget system never limits anything. Monster density is set by the 0 to 10 per room roll and the 15 per level species cap, so the entire difficulty curve from the budget (base 500, plus 100 per level, up to 2.5 times randomisation, capped at 100000) has no observable effect.
- Depth scaling only raises the three attributes. Blood volume, body size, wound thresholds, stamina, speed, vision and attack cadence are identical at depth 0 and depth 50, so deeper monsters are more accurate but not more durable. The only real depth-driven durability change is indirect, through better rolled weapons on the player side.
- The human spawn profile uses stat ranges of 1000 to 1020 while orcs and dwarves use single digits. Since dexterity advantage moves hit chance by 2% per point, a human monster would be pinned at the 0.95 hit chance cap against anything. Humans never spawn, so this does not surface, but the profile is not usable as authored.
- Normal monster names are drawn from a 100-entry first-name list with no combination, so name collisions begin quickly and the 101st monster in a session is guaranteed to receive a numeric suffix. The first-name list also contains "Murg" twice, giving 99 distinct names rather than 100.
- The chase fallback steering ignores pathfinding entirely and walks straight at the last known position, so a chasing monster with a stale path will push into walls until the next repath tick. The wall clamp and weapon slide mitigate the symptom rather than the cause.
- Monsters attack locked doors outside the combat pipeline using raw strength, so a monster with an excellent weapon breaks doors no faster than an unarmed one, and door-breaking causes no weapon wear.
- Corpse decay is switched off by default, making the 3 game day and 60 game day stages unreachable. The time of death is also never recorded on the death record, so decay would have no valid starting point even if the switch were on.
- Corpses never despawn on a timer, and the only removal path is the player destroying the body. Because a carried key only drops when the corpse is destroyed, a player who does not know to attack corpses can be locked out of a door with no visible cause.
- Monsters have no group behaviour beyond physical ally blocking: no alerting, no flanking, no shared last-known position, and no reaction to a nearby ally dying.
- The Cannot walk injury effect stops monster movement, but the Drop held item effect is produced and never consumed, so a monster with a severed hand keeps swinging its weapon.
- Corpse stack heights are tracked on rounded tile coordinates while corpses hold fractional positions, so the grid and the visual positions can disagree by up to half a tile at the edges.
