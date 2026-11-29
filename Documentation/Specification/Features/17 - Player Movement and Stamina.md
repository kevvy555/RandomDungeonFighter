# Player Movement and Stamina

The player moves in continuous space, not on a grid. Movement is facing-relative: the character walks forward and backward along its own facing and sidesteps perpendicular to it, while turning is a separate held input rather than an instant snap. Every step costs stamina, and stamina in turn feeds back into how fast the character can move and how hard it can hit. The result is a loop where sprinting is cheap in the short term and expensive over a fight.

Shared conventions used below: one tile = 0.5 metres, one voxel = 0.125 cubic metres, the game clock runs at 10 game seconds per real second, MQ = Material Quality (0-100), AQ = Assembly Quality (0-100). All speeds are quoted in tiles per real second unless noted; divide by two to get metres per real second.

---

## 1. The four movement modes

The player is always in exactly one of four modes, and each handles movement differently.

| Mode | When it applies | How movement works |
| --- | --- | --- |
| Free roam | Flat map, not on a planet surface, not underground | Direct sliding movement across the tile map with wall and entity collision |
| Surface | Standing on the outside of a planet | Rolling-ball movement: input becomes rotation along a great circle of the sphere |
| Underground | Inside a planet after digging in | Same as free roam but on a cross-section slice, with a forced collision radius of 0.35 tiles |
| Space | Altitude 10 tiles or more above a planet surface | Free flight with thrust, gravity, drag and a speed cap; no walking, no stamina cost |

Mode changes are automatic in one direction (rising above 10 tiles of altitude launches into space; drifting within 0.3 units of a sphere surface re-enters that surface) and explicit in the other (descending underground and climbing back out are triggered by keys).

---

## 2. Walking

### 2.1 Direction

Input is resolved against the character's facing angle, where 0 radians is straight up on screen and the angle increases clockwise.

| Input | Direction produced |
| --- | --- |
| Forward | Along the facing vector |
| Backward | Opposite the facing vector |
| Strafe left | 90 degrees anticlockwise from facing |
| Strafe right | 90 degrees clockwise from facing |

When more than one direction is held, the summed vector is normalised to length 1 before the step is applied, so diagonal movement is not faster than cardinal movement. If the summed vector is zero, no movement occurs and no stamina is drained.

Backward walking and strafing use the same speed as forward walking. There is no backpedal penalty.

### 2.2 Base speed and the speed chain

| Value | Number |
| --- | --- |
| Base walk speed | 6.0 tiles/second (3.0 m/s) |
| Base walk speed adjustable range (debug keys) | 2.0 to 40.0 tiles/second, in steps of 2.0 |
| Run multiplier | 3.0x |
| Jump multiplier | 6.0x |
| Turn speed | 4.0 radians/second (about 229 degrees/second, a full turn in 1.57 seconds) |

The effective speed used for a frame is the product of the whole chain:

effective speed = base walk speed x run multiplier x stamina zone multiplier x blood multiplier x injury multiplier x entity collision multiplier x stride multiplier

| Factor | Range | Notes |
| --- | --- | --- |
| Run multiplier | 1.0 or 3.0 | 3.0 only while the run input is held, the character is moving, and the stamina zone is not Spent |
| Stamina zone multiplier | 0.60 to 1.00 | See section 6 |
| Blood multiplier | 0.00 to 1.00 | Equal to the current blood ratio, exactly linear. Returns 1.0 when the character has no body parts |
| Injury multiplier | 0.00 to 1.00 | Aggregated from active wound effects. Forced to 0.0 when an injury carries the "cannot walk" flag |
| Entity collision multiplier | 0.4 or 1.0 | 0.4 while standing on a single corpse, 1.0 otherwise. Applied in free roam and underground only, not on a planet surface |
| Stride multiplier | Oscillates around 1.0 | Set every frame by the animation system so body displacement matches the leg phase |

Reported effective speed is zero on any frame with no movement input, even though the underlying speed value is still computed.

Worked examples at the default 6.0 base:

| Situation | Effective speed |
| --- | --- |
| Fresh, unwounded, unencumbered walk | 6.0 tiles/s (3.0 m/s) |
| Fresh sprint | 18.0 tiles/s (9.0 m/s) |
| Winded walk | 5.4 tiles/s |
| Fatigued walk | 4.5 tiles/s |
| Spent walk (sprint unavailable) | 3.6 tiles/s |
| Fresh walk at 50 percent blood | 3.0 tiles/s |
| Fresh walk over a single corpse | 2.4 tiles/s |
| Spent walk, 50 percent blood, over a corpse | 0.72 tiles/s |

### 2.3 What does not modify speed

- Encumbrance does not modify walking speed. An encumbrance movement multiplier of 1 / (1 + ratio squared) with a floor of 0.05 is computed by the derived stats layer, but the player movement path never applies it. Encumbrance only affects stamina drain and stamina regeneration.
- Terrain type does not modify speed. The surface is tagged per tile as rock or grass (roughly one tile in seven is grass, chosen by a deterministic hash of the tile coordinates), but that tag is visual only.
- Race does not modify speed. Each race carries a declared movement speed (Elf 3.5, Human 3.0, Dwarf 2.0 tiles/second) but those values are only read by monsters.
- Slope, depth and altitude do not modify speed.

---

## 3. Running and sprinting

Running is a held modifier, not a toggle.

| Rule | Detail |
| --- | --- |
| Activation | Requires the run input held, at least one movement direction held, and a stamina zone other than Spent |
| Speed | 3.0x base walk speed |
| Stamina cost | 20.0 per second before encumbrance, against 6.0 per second for walking |
| Cut off | The moment stamina drops into the Spent zone (10 percent or less) the run flag turns off and speed falls back to walking, further reduced by the 0.60 Spent zone multiplier |
| Cooldown | None. Running can resume the instant stamina rises back above the Spent threshold |

There is no separate "jog" tier and no acceleration or deceleration ramp; speed changes are instantaneous.

---

## 4. Jumping

Jumping is a committed leap: once started, direction and duration are locked and the player cannot steer or cancel.

| Value | Number |
| --- | --- |
| Base distance | 2.0 tiles (1.0 metre) at Strength 10 |
| Distance bonus | 0.1 tiles per point of Strength above 10, never negative |
| Total distance | 2.0 + max(0, (Strength - 10) x 0.1) tiles |
| Jump speed | 6.0x base walk speed, that is 36.0 tiles/second at the default base |
| Duration | total distance / jump speed |
| Stamina drain during the leap | Charged at the running rate of 20.0 per second, because the 6.0x jump multiplier exceeds the 3.0x run threshold |
| Progress readout | 0 at launch, 0.5 at apex, 1.0 on landing |

Entry conditions, all required:

- The jump input is pressed.
- At least one movement direction is held. A standing jump is not possible.
- The stamina zone is not Spent.

While airborne:

- The direction vector is frozen at launch and normalised.
- The stamina zone speed multiplier, blood multiplier and injury multiplier are all ignored; the leap always travels at the full 6x speed.
- Wall and entity collision still apply through the same sliding movement, so a jump into a wall simply stops short.
- On the surface, the input state is frozen at launch and replayed each frame for the duration of the leap.

Distance by race at starting attributes:

| Race | Starting Strength | Jump distance | Duration at 36 tiles/second |
| --- | --- | --- | --- |
| Dwarf | 2 - 6 | 2.0 tiles (1.0 m) | 0.056 s |
| Elf | 100 - 120 | 11.0 - 13.0 tiles (5.5 - 6.5 m) | 0.31 - 0.36 s |
| Human | 1000 - 1020 | 101.0 - 103.0 tiles (50.5 - 51.5 m) | 2.81 - 2.86 s |

---

## 5. Facing, turning and collision

### 5.1 Turning

- Turn left and turn right are held inputs that rotate the facing angle at 4.0 radians per second.
- Turning left takes priority when both are held.
- The angle is normalised into the range 0 to 2 pi after every update.
- Turning is possible while stationary, while walking, and while jumping.
- Mouse movement does not steer the character. There is no mouse look and no aim direction.

### 5.2 Weapon-aware turning

When a weapon is held, a turn that would push any part of the weapon's oriented bounding box into a wall is reverted, snapping the facing back to its previous value for that frame. This means a long weapon can physically prevent the player from rotating in a tight corridor.

### 5.3 Collision and blocking

Movement is resolved with a slide response, so running into a wall at an angle keeps the component of motion parallel to the wall.

| Obstacle | Result |
| --- | --- |
| Wall or solid tile | Blocks; movement slides along the surface |
| Weapon clipping a wall | The whole step is refused when any weapon part box would intersect a wall |
| Live monster | Interpenetration is resolved by pushing both bodies apart. The split is by strength share: the player is moved by monster Strength / (player Strength + monster Strength) of the correction, so a stronger player pushes through and a weaker one is shoved back. The resolution runs three sweeps per frame to stop crowds from producing jitter |
| Single corpse | Passable, but movement speed is multiplied by 0.4 and the player sprite is scaled up by 1.15x to read as stepping over the body |
| Two or more stacked corpses | Fully blocks; the player is reverted to the previous position |
| Closed door (underground) | Blocks, and is pushed open progressively as the player presses into it |

Collision shapes:

- The player has a circular collision radius taken from the race profile (Elf 0.35, Human 0.40, Dwarf 0.45 tiles), used for wall and door probes.
- Underground the radius is forced to 0.35 tiles for every race so tunnels remain passable.
- Entity-versus-entity collision uses an oriented torso box rather than the circle.

### 5.4 Push-to-open doors

Underground, walking into an unlocked door opens it by leaning on it.

| Value | Number |
| --- | --- |
| Push accumulator smoothing rate | 8.0 per second toward the current push distance |
| Retreat tolerance before the door starts closing | 1.0 degree |
| Angle below which the door counts as closed | 0.5 degrees |
| Push distance needed to resume opening a closing door | 0.05 |

The swing angle tracks the player's perpendicular distance past the door plane, capped by the door's maximum swing. Backing off lets the door close again. One-way doors refuse to be pushed from the wrong side. A door already opening from a right-click takes priority and the push system yields to it.

---

## 6. Stamina

### 6.1 The pool

| Value | Source | Numbers |
| --- | --- | --- |
| Maximum stamina | Race profile | Elf 900, Human 1000, Dwarf 120. Entities without a profile default to 100 |
| Starting stamina | Set to maximum at creation | Full |
| Peak regeneration rate | Race profile times a scale that is always 1.0 for new characters | Elf 6.0/s, Human 10.0/s, Dwarf 4.0/s. Entity default is 30.0/s |
| Exhaustion debt | Starts at 0, capped at maximum stamina | |
| Second wind used flag | Starts false | |

### 6.2 Zones

The stamina ratio (current divided by maximum) puts the character in one of four zones. A character with a maximum stamina of zero or less is always treated as Spent.

| Zone | Ratio | Move speed multiplier | Action damage multiplier | Cost multiplier on tool swings |
| --- | --- | --- | --- | --- |
| Fresh | Above 0.60 | 1.00 | 1.00 | 1.0 |
| Winded | Above 0.30 up to 0.60 | 0.90 | 0.85 | 1.0 |
| Fatigued | Above 0.10 up to 0.30 | 0.75 | 0.65 | 1.2 |
| Spent | 0.10 or below | 0.60 | 0.40 | 1.5 |

Absolute thresholds by race:

| Race | Fresh above | Winded above | Fatigued above | Spent at or below |
| --- | --- | --- | --- | --- |
| Elf (900 max) | 540 | 270 | 90 | 90 |
| Human (1000 max) | 600 | 300 | 100 | 100 |
| Dwarf (120 max) | 72 | 36 | 12 | 12 |

### 6.3 Drain rates

| Action | Base drain | Encumbrance scaling |
| --- | --- | --- |
| Walking | 6.0 per second | x (1 + ratio squared) |
| Running | 20.0 per second | x (1 + ratio squared x 3) |
| Jumping | 20.0 per second (uses the running branch) | x (1 + ratio squared x 3) |
| Melee swing | 10.0 flat per swing | None |
| Mining or tool swing | See below | Included in the formula |

"Ratio" is current carry mass divided by maximum carry mass. Encumbrance therefore punishes sprinting three times as hard as walking, and both scale with the square of the load.

Encumbrance drain examples for walking and running:

| Carry ratio | Walk multiplier | Walk drain/s | Run multiplier | Run drain/s |
| --- | --- | --- | --- | --- |
| 0.00 | 1.00 | 6.0 | 1.00 | 20.0 |
| 0.25 | 1.06 | 6.4 | 1.19 | 23.8 |
| 0.50 | 1.25 | 7.5 | 1.75 | 35.0 |
| 0.75 | 1.56 | 9.4 | 2.69 | 53.8 |
| 1.00 | 2.00 | 12.0 | 4.00 | 80.0 |
| 2.00 | 5.00 | 30.0 | 13.00 | 260.0 |

Tool and mining swing cost:

cost = 5.5 x (1 + complexity score x 0.01) x (1 / max(0.3, Strength / handling demand)) x (1 + carry ratio x 0.5), floored at 1.0, then multiplied by the zone cost multiplier from section 6.2.

| Term | Value |
| --- | --- |
| Base cost per swing | 5.5 |
| Minimum cost per swing | 1.0 |
| Complexity scale | 0.01 per complexity point |
| Handling penalty floor | 0.3, so poor handling can triple the cost at most from that term |
| Encumbrance scale | 0.5, so a fully loaded character pays 50 percent more |

A swing is refused outright when Strength divided by handling demand falls below the minimum handling ratio, so an underpowered character cannot even start the swing.

Time to empty from full, walking and running unencumbered, ignoring the fact that regeneration is suppressed while moving:

| Race | Full pool | Walk time to empty | Run time to empty |
| --- | --- | --- | --- |
| Elf | 900 | 150.0 s | 45.0 s |
| Human | 1000 | 166.7 s | 50.0 s |
| Dwarf | 120 | 20.0 s | 6.0 s |

### 6.4 Regeneration

Regeneration only runs on frames where no movement direction is held. Any movement, any melee swing, any tool swing suppresses it for that frame.

regenerated = peak rate x (deficit / maximum) x seconds x encumbrance multiplier x debt multiplier

| Term | Formula | Bounds |
| --- | --- | --- |
| Deficit fraction | (maximum - current) / maximum | 0 to 1 |
| Encumbrance multiplier | 1 / (1 + carry ratio) | Floored at 0.10 |
| Debt multiplier | 1 - min(0.5, exhaustion debt / maximum) | 0.5 to 1.0 |

Because the deficit fraction shrinks as the bar fills, recovery is an exponential approach: fast when empty, slow near full. At the peak rate the pool refills to about 63 percent of the deficit in (maximum / peak rate) seconds.

| Race | Peak rate | Time constant (max / peak rate) | Approximate time from empty to 63 percent |
| --- | --- | --- | --- |
| Elf | 6.0/s | 150 s | 150 s |
| Human | 10.0/s | 100 s | 100 s |
| Dwarf | 4.0/s | 30 s | 30 s |

Regeneration also does two housekeeping jobs on every call:

- Exhaustion debt decays by 50.0 per second, regardless of how much stamina was regained.
- When stamina reaches maximum, the second wind flag resets so the burst can fire again.

Health and lifeforce regeneration are ticked on the same idle frames. Lifeforce regeneration is paid for out of the character's Essence reserve.

---

## 7. Exhaustion and exhaustion debt

Exhaustion debt is a hidden penalty pool that punishes fighting on past empty.

| Rule | Value |
| --- | --- |
| When debt accumulates | Only when stamina is drained while the character is already in the Spent zone. The zone is sampled before the drain is applied |
| Accumulation rate | 0.5 of the amount actually drained, so 1 point of debt per 2 points of over-exertion |
| Cap | Maximum stamina |
| Effect | Reduces stamina regeneration by up to 50 percent. Penalty fraction = min(0.5, debt / maximum) |
| Decay | 50.0 per second, on every frame that regeneration is called (that is, only while idle) |
| Time to clear a full debt | Maximum stamina divided by 50 seconds: Elf 18.0 s, Human 20.0 s, Dwarf 2.4 s |

Debt is capped at maximum stamina, and the penalty caps at half the regeneration rate, so the worst case is a character that recovers at half speed until it has stood still long enough to burn the debt off.

### 7.1 Penalties while exhausted

Being in the Spent zone applies, all at once:

| Penalty | Effect |
| --- | --- |
| Cannot run | The run input is ignored; the run flag turns off |
| Cannot jump | The jump input is ignored |
| Movement speed | 0.60x |
| Melee damage output | 0.40x |
| Tool swing cost | 1.5x |
| Debt accrual | Every further point of drain adds 0.5 to debt |

Fatigued is a softer version of the same: 0.75x speed, 0.65x damage, 1.2x tool cost, but running and jumping are still allowed.

Note that draining is never hard-blocked. Both melee and tool swings drain whatever is left and go through even at zero stamina; the punishment is the damage multiplier and the debt, not a refusal.

---

## 8. Second wind

Second wind is an automatic recovery burst for a player who stops to catch their breath.

| Condition | Value |
| --- | --- |
| Idle time required | 2.5 seconds with no stamina-draining action |
| Zone required | Fatigued or Spent |
| Once per cycle | Only fires if it has not already fired since stamina was last full |
| Burst size | 20 percent of maximum stamina, clamped at maximum |
| After firing | The idle timer resets to zero |

Burst size by race: Elf 180, Human 200, Dwarf 24.

The idle timer is reset to zero by any movement drain, any melee swing, and any mining drain, so it only accumulates while genuinely standing still.

---

## 9. Surface and space movement

### 9.1 Surface (rolling ball)

On a planet surface the player does not translate across a map; the world rotates underneath them.

| Rule | Detail |
| --- | --- |
| Angular speed | effective speed in tiles per second / (sphere radius x segment size in tiles) radians per second |
| Path | A great-circle step along the tangent direction derived from the input and the local north and east basis vectors |
| Player screen position | Pinned to the centre of the segment plus a sub-tile fractional offset, so the character stays centred |
| Speed chain | Same as free roam except the entity collision multiplier is not applied |
| Stamina | Same drain and regeneration rules as free roam |
| Altitude | Raised by the up input at base walk speed per second, floored at 0 |
| Terrain | Tiles are tagged rock or grass by a coordinate hash (about 1 in 7 tiles is grass) purely for visuals |

### 9.2 Space (free flight)

| Value | Number |
| --- | --- |
| Altitude that triggers launch | 10.0 tiles |
| Thrust acceleration | base walk speed x 10.0 / segment size in tiles, per second |
| Gravity from each sphere | 0.1 x radius squared / distance squared, applied toward that sphere's centre |
| Drag | Velocity multiplied by e raised to (-0.5 x seconds), that is 50 percent per second |
| Speed cap | 5.0 |
| Escape velocity on launch | 0.5 outward |
| Re-entry grace period | 2.0 seconds after launch |
| Re-entry distance | Within 0.3 of a sphere surface |

Space movement uses screen-cardinal thrust rather than facing-relative movement, and costs no stamina at all. Reported effective speed is forced to zero, so the walk animation stops.

---

## 10. Summary of every movement constant

| Constant | Value |
| --- | --- |
| Base walk speed | 6.0 tiles/s |
| Walk speed debug range | 2.0 - 40.0 tiles/s, step 2.0 |
| Run multiplier | 3.0 |
| Jump speed multiplier | 6.0 |
| Jump base distance | 2.0 tiles |
| Jump strength scale | 0.1 tiles per Strength point above 10 |
| Turn speed | 4.0 rad/s |
| Underground collision radius | 0.35 tiles |
| Corpse speed bump | 0.4x |
| Corpse block threshold | 2 stacked corpses |
| Corpse player scale boost | 1.15x |
| Walk stamina drain | 6.0/s |
| Run stamina drain | 20.0/s |
| Melee swing stamina cost | 10.0 |
| Base tool swing stamina cost | 5.5 (minimum 1.0) |
| Second wind idle threshold | 2.5 s |
| Second wind burst | 20 percent of maximum |
| Fresh / Winded / Fatigued thresholds | 0.60 / 0.30 / 0.10 of maximum |
| Debt accumulation rate | 0.5 per point drained while Spent |
| Debt decay | 50.0/s |
| Maximum debt regeneration penalty | 50 percent |
| Encumbrance regeneration floor | 0.10 |
| Space launch altitude | 10.0 tiles |
| Space maximum speed | 5.0 |
| Space drag | 0.5 per second |
| Space gravity strength | 0.1 |

---

## Gaps and inconsistencies

- **Encumbrance does not slow the player down.** A movement multiplier of 1 / (1 + ratio squared) with a 0.05 floor is computed and returned by the derived stats layer, but the movement code never reads it. Overloading a character costs stamina and nothing else. This is the single largest gap between the declared design and what the game does.
- **A per-second mining stamina drain exists but is never called.** A 3.0 per second mining drain with a 1 + (carry ratio x 0.5) encumbrance multiplier is fully implemented and has no caller. Mining stamina is actually charged per swing through the tool swing formula, which uses a different base (5.5) and a different encumbrance curve. Two mining stamina models exist and one is dead.
- **A declared jump base duration of 0.35 seconds is never used.** Duration is always recomputed as distance divided by speed, so the constant has no effect. At default settings a Strength 10 character jumps for 0.056 seconds, not 0.35.
- **Jump distance scales without a cap.** With no upper bound on the Strength bonus, a starting Human leaps 101 tiles (about 50 metres) in a single 2.8 second bound, straight through the level. There is no landing check beyond ordinary collision.
- **Jump requires movement input.** A standing vertical jump is impossible, and there is no vertical component at all: the "jump" is a horizontal dash with a progress value that the renderer interprets as an arc.
- **Jumping ignores every speed penalty.** Blood loss, injuries, fatigue zone and corpses are all bypassed during the leap, so a nearly dead character jumps exactly as fast as a healthy one.
- **Race movement speeds are declared but inert for the player.** Elf 3.5, Human 3.0, Dwarf 2.0 tiles per second exist in the race data and only monsters read them. The player is a flat 6.0 for every race.
- **Terrain type has no effect.** The rock and grass classification exists per tile with a fixed 1-in-7 grass frequency and is purely cosmetic. There is no mud, no water, no ice, no slope cost.
- **The corpse speed penalty does not apply on a planet surface.** Surface mode skips the entity collision multiplier entirely, so corpses do not slow the player there.
- **The zone-based drain multiplier only applies to tool swings.** Walking, running, jumping and melee swings all ignore it, so the intended "tired actions cost more" rule is applied inconsistently.
- **Melee and tool swings are never blocked by low stamina.** An affordability check exists and is exposed through the item system, but the melee path drains unconditionally. A character at zero stamina can keep swinging forever at 0.40x damage while accruing debt.
- **Dwarf stamina is out of proportion with the drain rates.** A Dwarf empties its 120-point pool in 6 seconds of sprinting and 20 seconds of walking, while a Human lasts 50 and 167 seconds. Combined with a 4.0 per second peak regeneration against the Human's 10.0, the Dwarf is effectively unable to sprint at all.
- **Second wind is silent.** There is no message, sound or on-screen cue defined for the burst, so a 20 percent refill happens without the player being told why.
- **Exhaustion debt is invisible.** It is not surfaced anywhere in the interface, so a player experiencing halved regeneration has no way to know the cause.
- **Debt decay is tied to the regeneration call.** Because regeneration only runs on idle frames, debt does not decay at all while the player keeps moving, even slowly. There is no partial decay during light activity.
- **Turning has no stamina cost and no speed penalty**, so spinning in place is free and instantaneous within the 4 radians per second limit.
- **Weapon-blocked turning has no feedback.** When a long weapon prevents a rotation the facing simply snaps back with no indication, which reads as unresponsive controls.
- **Surface mode does not apply the entity collision multiplier or corpse blocking**, so the collision model differs between planet surface and underground for no stated reason.
- **Space mode uses screen-cardinal thrust while every other mode is facing-relative**, which means the same keys mean different directions depending on mode.
