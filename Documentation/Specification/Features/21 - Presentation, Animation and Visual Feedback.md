# Presentation, Animation and Visual Feedback

This document describes everything the player sees during play: how creatures are assembled and animated limb by limb, how wounds and blood are drawn, what particles fire and when, how the camera behaves, how terrain is rendered including the underground cross-section view, what the floating combat text says, what the HUD shows, and the complete feedback response to each gameplay event. Every timing, size and colour value in use is listed.

## 1. Animation system

### 1.1 Principles

Nothing is drawn from a sprite sheet of pre-made frames. Every creature is assembled from its own body parts and every pose is computed at runtime from joint angles. This means a three-armed creature, a tailed creature and a one-legged creature all animate correctly without any authored art, and losing a limb immediately changes the animation.

Animation is built from three stacked layers. Higher priority replaces or adds on top of lower priority.

| Layer | Priority | Blend | Body parts affected | Used by |
| --- | --- | --- | --- | --- |
| Base | 0 | Replace | All parts | Walk, Idle |
| Leg Kick | 5 | Additive | One leg chain only | Leg kick |
| Action | 10 | Replace | Upper body (torso, all arms, hands) or all heads | Weapon swing, mining swing, mining recovery, head nod |

Because the leg kick is additive and affects only one leg chain, a creature can kick while still walking or standing.

### 1.2 Animation states

| State | Trigger | Duration | Loops | Parts driven |
| --- | --- | --- | --- | --- |
| Idle | Default when not moving | 2.0 s | Yes | Head, torso, arms, tail |
| Walk | Movement begins | 1.0 s full cycle (0.5 s per step) | Yes | Legs, arms, torso, head, tail, wings |
| Swing (Forward) | Melee attack, forward style | Base duration x 1.45 | No | Upper body |
| Swing (Side) | Melee attack, side style | Base duration x 1.32 | No | Upper body |
| Swing (Whirl) | Melee attack, whirl style | Base duration x 2.05 | No | Upper body |
| Mining Angled | Mining swing variant 1 | Base duration x 3.00 | No | Upper body |
| Mining Overhead | Mining swing variant 2 | Base duration x 3.20 | No | Upper body |
| Mining Interrupt Recovery | Mining swing hits a wall | Short blend from the frozen strike pose back to idle | No | Upper body |
| Head Nod | Scripted gesture | 3 segments x 0.22 s | No | All heads |
| Leg Kick | Kick input | 0.52 s | No | One leg chain |

A swing only plays if the creature actually has a grip on a weapon. Unarmed creatures produce no swing animation.

### 1.3 Impact timing

The impact moment inside a swing is a fraction of the clip, not a fixed time. Sound and damage feedback fire at that point.

| Attack | Impact phase | Notes |
| --- | --- | --- |
| Forward | 0.52 | Just past halfway |
| Side | 0.52 | Just past halfway |
| Whirl | 0.18 extend end, 0.78 spin end | Impact is taken at the whirl impact phase |
| Mining Angled | 0.55 | Peak arm pitch 36 degrees |
| Mining Overhead | 0.58 | Peak arm pitch about 42.9 degrees |

Dual-wielding lengthens a whirl: each extra participating hand adds 45 percent of one hand's motion profile duration to the clip.

A mining swing can be capped part-way through. When the weapon reaches the wall the clip is frozen at that normalised time (never earlier than 0.02 of the clip) and playback stops, then the recovery clip blends the frozen pose back to neutral.

### 1.4 Walk cycle detail

| Joint | Peak angle | Notes |
| --- | --- | --- |
| Thigh, in plane | 10 degrees | Forward and back swing |
| Thigh, pitch | 16.4 degrees | Depth motion, foreshortened |
| Knee | 18 degrees | Lower leg pitch peak |
| Ankle, in plane | 4 degrees | |
| Foot pitch | 5 degrees | |
| Upper arm, in plane | 13.8 degrees | Opposite phase to the same-side leg |
| Upper arm, pitch | 6.4 degrees | |
| Lower arm follow | 8 degrees | |
| Hand damping | 0.28 | Fraction of the forearm motion the hand inherits |
| Torso roll | 3.2 degrees | Weight shift lean |
| Torso twist | 2 degrees | |
| Head roll follow | 0.28 | Fraction of the torso roll |
| Head twist follow | 0.35 | Fraction of the torso twist |
| Tail sway | 8 degrees | |
| Wing flap | 20 degrees | |

Joints down a limb lag behind their parent so the limb whips rather than moving rigidly:

| Joint | Lag |
| --- | --- |
| Lower arm | 0.055 s |
| Lower leg | 0.042 s |
| Foot | 0.028 s |

The walk clip is authored for a reference speed of 9.0 tiles per second. Playback speed scales proportionally with actual movement speed and is clamped between 0.3x and 5.0x. When the creature stops, the last non-zero playback ratio is kept so the walk-to-idle transition does not snap.

Two further modulations ride on the walk phase, both oscillating twice per full cycle (once per step):

| Modulation | Amplitude | Effect |
| --- | --- | --- |
| Stride speed | 0.12 | Body speeds up and slows down within each stride by plus or minus 12 percent |
| Body bob | 0.018 | Sprite scale oscillates by plus or minus 1.8 percent, highest at mid-stance |

Both amplitudes and the reference speed are exposed as live tuning sliders in the debug HUD (reference speed 1 to 20 step 0.1, both amplitudes 0 to 1 step 0.01).

### 1.5 Idle cycle detail

| Joint | Peak angle |
| --- | --- |
| Head bob | 2 degrees |
| Torso sway | 1 degree |
| Arm sway | 1.5 degrees |
| Tail idle | 3 degrees |

### 1.6 Leg kick and head nod detail

| Parameter | Value |
| --- | --- |
| Kick leg extension pitch | 70 degrees |
| Kick foot extra pitch | 10 degrees |
| Kick assembly plane angle | 15 degrees |
| Kick duration | 0.52 s |
| Nod forward angle | 28 degrees |
| Nod segment length | 0.22 s |
| Nod pattern | Forward, forward, neutral |

### 1.7 Foreshortening

The game is drawn from above but limbs move in three dimensions. Foreshortening converts the out-of-plane pitch of a limb into a shorter, offset sprite so an arm reaching toward the camera looks like it is reaching toward the camera rather than shrinking oddly.

| Strategy | Applies to | What it does |
| --- | --- | --- |
| Arm foreshortening | Arm chains (upper arm, lower arm, hand, and anything held) | Shortens and offsets each segment according to its pitch and the body's facing |
| Head foreshortening | Heads and their sub-features | Applies yaw, pitch and roll to the head, then reprojects eyes, mouth and other features across the head's curved surface so they slide correctly around the skull |

Which strategies apply is decided by the creature's body plan, so a headless or armless plan simply skips the matching strategy.

### 1.8 Animation events

Clips fire named events at specific times. These are the hook for sound and gameplay feedback.

| Event | Fired by | Consumed by |
| --- | --- | --- |
| Swing Start | Swing clips | Player swing sound |
| Impact | Swing clips at the impact phase | Weapon hit sound (player), monster swing sound (monster) |
| Swing End | Swing clips | Nothing |
| Footstep | Walk clip | Footstep sound |

Footsteps are also driven by distance as a fallback: a step sound plays every 0.55 tiles of movement for both the player and each monster.

### 1.9 Clip caching

Clips are generated once per combination of arm count, leg count, tail count, wing count, head count, hand count, grip style and attack, then reused. Changing weapon grip or losing a limb clears the cache and regenerates.

## 2. Drawing creatures from body parts

Each creature is drawn as a stack of individual body part sprites positioned by the accumulated joint transforms from the animation pose. There is no single creature sprite.

| Rule | Value |
| --- | --- |
| Base sprite size | Tile size in pixels x the creature's sprite scale |
| Player size modifiers | Base size x corpse squash scale x walk bob scale |
| Joint overlap | 3 pixels, so adjacent segments do not show a seam |
| Corpse squash | Eased toward its target each frame at a fixed lerp rate |

Because monsters and the player use the same base sizing rule, a monster of the same species is exactly the same size as the player at the same zoom.

Severed parts are removed from the draw stack immediately and become independent objects (see section 3.5).

## 3. Gore

### 3.1 Wound marks

Wounds are drawn directly onto the body part sprite as curved lines. Placement uses a deterministic random seed per part, so the same wound is always in the same place and never jitters between frames.

| Wound type | Line length (fraction of part) | Line width | Colour (R, G, B, A) | Maximum lines |
| --- | --- | --- | --- | --- |
| Scratch | 0.25 | 1 pixel | 120, 40, 40, 180 | 8 |
| Cut | 0.45 | 2 pixels | 160, 30, 30, 210 | 5 |
| Deep wound | 0.65 | 3 pixels | 180, 20, 20, 240 | 3 |

Each line is drawn as 6 curve segments. Wound lines persist for the life of the body part.

### 3.2 Blood hit bursts

A one-shot particle burst fires on every damaging impact. Size and count scale with the wound severity produced and the fraction of the target's health removed.

| Wound severity | Base particle count | Size multiplier | Speed multiplier | Particle lifetime |
| --- | --- | --- | --- | --- |
| Deep wound | 40 | 1.6 | 1.4 | 0.55 s |
| Cut | 20 | 1.2 | 1.0 | 0.45 s |
| Anything lighter | 8 | 0.8 | 0.7 | 0.35 s |

| Parameter | Value |
| --- | --- |
| Damage ratio boost | Damage ratio x 2.0, clamped to 0.5 to 2.0, multiplying the particle count |
| Hard particle cap | 100 |
| Emission window | 0.05 s (all particles fire at once) |
| Base speed | 60 units, multiplied by the severity speed multiplier |
| Speed variance | 30 units |
| Spray angle | Full 360 degrees (180 degree variance either side) |
| Gravity | 30 downward |
| Start size | 2.0 x severity size multiplier, variance 1.0 |
| End size | 3.5 x severity size multiplier, variance 1.2 |
| Lifetime variance | 0.12 s |
| Spawn spread | 3 x 3 units |
| Start colour | The creature's blood colour at alpha 220 |
| End colour | The creature's blood colour darkened by 30 on each channel, fading to alpha 0 |

A deep wound at maximum damage ratio therefore produces 80 particles, capped by the emitter at 100.

### 3.3 Blood drips

Continuous drip emitters run while a creature is bleeding, and while a severed limb is draining.

| Parameter | Wound drips | Severed limb drips |
| --- | --- | --- |
| Maximum particles | 500 | 500 |
| Particle lifetime | 1.0 s | 1.0 s |
| Emission rate | 6 to 64 per second | 6 to 64 per second |
| Speed | 8 to 20 | 8 to 20 |
| Spread X | 1.2 to 11.5 | 1.2 to 11.5 |
| Spread Y | 1.2 to 10 | 1.2 to 10 |
| Gravity | 0 across, 10 down | 7 across, 368 down |
| Start colour alpha | 180 | 200 |
| Start particle size | 0.2 x 3.04 visual scale | Same |
| End particle size | 2.4 to 36.8, x 3.04 visual scale | Same |
| Speed variance | 10 percent of speed | 10 percent of speed |
| Angle variance | 30 degrees around the flow direction | 30 degrees around the flow direction |

All the ranged values above are interpolated by a single flow factor:

| Input | Contribution |
| --- | --- |
| Bleed rate | Bleed rate divided by 0.12 litres per second, clamped to 0 to 1 |
| Cuts | Multiplies the result by 1 + 0.04 per cut |
| Deep wounds | Multiplies the result by 1 + 0.12 per deep wound |
| Final | Clamped to 0 to 1 |

So a creature bleeding at 0.12 litres per second or more with several deep wounds emits at the full 64 particles per second, while a light scratch bleeding at 0.01 litres per second emits at about 8 per second.

Drip particles collide with the world:

| Collision property | Value |
| --- | --- |
| Radius scale | 0.8 |
| Bounciness | 0.55 |
| Friction | 0.45 |
| Lifetime lost on bounce | 0 |
| Minimum kill speed | 0 |
| Gravity while colliding | 294 across, 522 down |

### 3.4 Blood pools

A pool forms under a severed limb and grows as the limb drains. Pools are permanent once formed; they never fade.

| Parameter | Value |
| --- | --- |
| Radius | Square root of the blood volume in litres x 0.6, giving tiles |
| Flow extension at small volumes | 1.5 x radius |
| Flow extension at large volumes | 3.0 x radius |
| Volume at which flow extension is maximal | 2.0 litres |
| Blobs per pool | 7 |
| Blob flow bias | Random 0.1 to 0.9 along the flow direction |
| Blob perpendicular bias | Random plus or minus 0.3 across the flow direction |
| Blob size multiplier | Random 0.5 to 1.2 |
| Blob vertical squash | 0.7 (pools are ellipses, not circles) |
| Darkening as the pool fills | Up to 40 percent darker at full drain |
| Edge lightening | Blobs further from the centre are up to 20 percent lighter than the core |
| Per-blob colour variance | -15 to +4 on red, one half of that on green, one third on blue |
| Shape seed | Derived from world position, depth and dungeon, so a pool never changes shape |

A 1 litre pool is 0.6 tiles (0.3 metres) in radius. A 4 litre pool is 1.2 tiles (0.6 metres).

Two pools on the same depth level and in the same dungeon merge when the distance between their centres is less than the sum of their radii. On merge:

| Merge rule | Behaviour |
| --- | --- |
| Position | Weighted toward the larger pool by drained volume |
| Volume | Added together |
| Radius | Recomputed from the combined initial volume |
| Drain complete flag | Only stays complete if both pools were complete |

Pools are cleared entirely on a level or room transition, and are not saved.

### 3.5 Severed limbs

A severed limb leaves the body, travels, lands, and then drains into a pool.

| Parameter | Value |
| --- | --- |
| Maximum scatter radius | 2 tiles (1 metre) from the sever point |
| Travel duration | 0.18 s to 0.55 s |
| Intensity from damage | Damage divided by 20, clamped to 0.3 to 1.75 |
| Duration formula | 0.55 s minus intensity x 0.12 s, clamped to the range above |
| Landing direction | Random full circle, random radius within the scatter radius |
| Maximum physics time step | 0.05 s |

Stronger hits make limbs travel faster, not further. On landing the limb begins draining its blood volume, which spawns the pool and the drip emitter.

## 4. Particle effects and their triggers

| Effect | Trigger | One-shot or continuous |
| --- | --- | --- |
| Blood hit burst | Any damaging melee impact on a creature | One-shot, 0.05 s |
| Wound drip | A living creature has a non-zero bleed rate | Continuous while bleeding |
| Severed limb drip | A severed limb has landed and still has blood | Continuous until drained |
| Blood pool growth | Each drain tick of a landed limb | Persistent geometry, not a particle system |

Wound drip particles are drawn on a dedicated floor layer beneath creatures so blood never covers the body that is bleeding.

## 5. Camera

| Behaviour | Value |
| --- | --- |
| Follow style | Smoothed, exponential approach |
| Smoothing constant | 8 per second (the camera closes about 55 percent of the remaining distance every 0.1 s) |
| Scroll margin | 480 pixels from the screen edge before the camera reacts |
| Clamping | The camera is clamped so it cannot show past the edge of the loaded map |
| Debug free camera | 15 tiles per second, with a reset key |

### 5.1 Zoom

| Property | Value |
| --- | --- |
| Unit | Pixels per tile |
| Default | 40 stored, 72 in the dungeon view |
| Minimum | 1.2 pixels per tile |
| Maximum | 200 pixels per tile |
| Step per scroll wheel notch | 4 pixels per tile |
| Dungeon zoom multiplier | 1.35 |

At maximum zoom out (1.2 pixels per tile on a 1920 pixel wide screen) the player sees 1600 tiles, or 800 metres, across. At maximum zoom in (200 pixels per tile) they see 9.6 tiles, or 4.8 metres.

The crafting Assembly Canvas has its own separate zoom: 0.25x to 4.0x in 0.1 steps, zooming toward the mouse cursor.

## 6. Tile and terrain rendering

### 6.1 Render paths

The renderer picks exactly one of four paths each frame.

| Path | Used when | What it draws |
| --- | --- | --- |
| Space | The player is outside any body | Starfield and body silhouettes |
| Layer debug | A specific debug layer is selected | That single depth layer in isolation, in flat colours, with a player marker |
| Contour mask | Contour display is on | The dungeon interior and exterior separated by a stencilled outline |
| Basic tiles | Everything else | Surface or underground tiles, creatures, pickups, blood |

Every path ends by drawing severed limbs, floating text and the completion banner on top.

### 6.2 The underground cross-section view

Underground play is a horizontal slice through a sphere. The visible area at any depth is the circular cross-section of the planet at that vertical slice, so the playable disc is widest at the equator and narrows toward the poles. A tile is only shown if its centre lies inside that circle.

| Rule | Value |
| --- | --- |
| Slice geometry | Circle of the planet at the current vertical slice |
| Default cross-section radius used when rebuilding a layout from a save | 32 tiles |
| Minimum cross-section needed for a dungeon entrance | Boundary margin plus the larger of 4 tiles and the maximum room size plus 2 |
| Vertical slice change | Debug layer up and down; the player's own slice changes with digging |

Only entities at the current depth level and in the current dungeon are drawn. This applies to living monsters, corpses, dropped items and blood pools alike. Corpses additionally require the corpse display toggle to be on.

### 6.3 Contours

The contour outline is extracted with a marching-squares pass over the density map.

| Parameter | Value |
| --- | --- |
| Minimum points for a usable contour | 3 |
| Smoothing passes for 6 points or fewer | 1 |
| Smoothing passes for more than 8 points | 2 |
| Smoothing passes for 7 to 8 points | 0 |
| Exterior contour test | Area greater than 50 percent of the largest contour's area |
| Stencil offset | 0.25 tiles outward for exterior contours, 0.25 tiles inward for interior contours |
| Minimum drawn line thickness | 2 pixels |
| Triangulation safety limit | 10 000 iterations |

### 6.4 Junctions and dropped resources

Corridor junction tiles connect to specific sides depending on the incoming direction:

| Junction type | Connected sides |
| --- | --- |
| Cross | Incoming, forward, right, left |
| T | Incoming, right, left |
| Right | Incoming, right |
| Left | Incoming, left |
| Dead end | Incoming only |
| Entrance | Incoming and forward |
| Stairs | Incoming only |
| Room stairs | Incoming only |

Dropped resource chunks are drawn at their real physical size: the cube root of the chunk volume gives its side length in metres, converted to a fraction of a tile and then to pixels, with a floor of 1 pixel. A chunk is drawn centred on its position.

## 7. Floating combat text

All floating text shares one presentation.

| Property | Value |
| --- | --- |
| Colour | Yellow |
| Shadow | Black at 70 percent of the text's current alpha, offset 1 pixel down and right |
| Text scale | 0.65 |
| Rise speed | 20 pixels per second |
| Horizontal drift | 40 pixels per second, alternating left and right for consecutive messages |
| Fade | Linear over the final 0.3 s of the lifetime |

### 7.1 Messages

| Message | When | Lifetime | Position |
| --- | --- | --- | --- |
| "Hit! -N" | Player damages a monster | 1.2 s | At the impact point |
| "-N" | A monster damages the player, or a door is damaged | 1.2 s | At the impact point (door damage is centred, one tile above centre) |
| "Miss!" | Pre-roll miss, or the strike resolved with no contact | 1.0 s | At the impact point |
| "Blocked!" | The strike landed but dealt no damage | 1.0 s | At the impact point |
| "Severed!" | A part was severed but no damage number was produced | 1.3 s | At the impact point |
| "Killed!" | The target died but no damage number was produced | 1.3 s | At the impact point |
| "<Part> severed!" | Each severed part | 1.5 s | 20 pixels above the impact point |
| "Weapon broken!" | The weapon broke during the swing, or a break event fired | 1.0 s, or 1.2 s from the event path | At the player, or 35 percent down the screen |
| "Weapon shattered!" | The weapon dropped as scrap | 1.2 s | At the player |
| "Attacks weakened!" | Attack capability dropped | 1.2 s | At the player |
| "No weapon equipped" | Attack attempted bare-handed | 1.2 s | At the player |
| "Need a weapon to mine!" | Mining attempted bare-handed | 1.2 s | 35 percent down the screen |
| Remaining tile hit points, or "0" | Every mining hit | 1.0 s | Screen centre, 45 percent down |
| "Corpse destroyed!" | A corpse was destroyed | 1.2 s | At the corpse |
| "Hit corpse! -N" | A corpse was damaged | 1.2 s | At the corpse |
| "+N resources dropped!" | A destroyed corpse released resource chunks | 1.5 s | Half a tile above the corpse |
| "Door destroyed" | A door was destroyed | 1.2 s | At the door |
| "Blade dulled!" | A weapon part was spent | 1.2 s | 35 percent down the screen |
| "Part detached!" | A weapon joint failed | 1.2 s | 35 percent down the screen |
| "Magic unstable!" | Instability reached critical | 1.2 s | 35 percent down the screen |
| "Magic collapsed!" | Instability collapsed | 1.2 s | 35 percent down the screen |
| "Magic fading!" | Magic exhausted | 1.2 s | 35 percent down the screen |
| "Cascade failure!" | Cascading part detachment | 1.2 s | 35 percent down the screen |
| Pickup result messages | Item and corpse pickup attempts | 1.2 s | 35 percent down the screen, multi-line messages stacked 20 pixels apart |

### 7.2 Full-screen banners

| Banner | When | Duration | Scale |
| --- | --- | --- | --- |
| "Dungeon Completed!" | Dungeon objective completed | 5 s, fully opaque for 3 s then fading linearly over the last 2 s | 3x, centred |
| Swing mode overlay | Always in the dungeon | Persistent | Top of screen, 20 pixel top margin |

## 8. HUD

### 8.1 Right column, status panel

| Row | Content |
| --- | --- |
| Mode | "Space", "Surface", or the current body name |
| Dug | Number of tiles excavated |
| Character (header) | |
| Stamina | Bar |
| Lifeforce | Bar |
| Encumbrance | Bar |
| Essence | Bar |
| Weapon (header) | |
| Weapon name | "No character", "No weapon equipped", "Broken", or the condition label |
| Weapon overall condition | Bar |
| Weapon parts | One bar and label per weapon part |
| Attributes (header) | |
| Strength, Dexterity, Intelligence, Crafting, Speed, Toughness, Health | One value row each |

The right HUD column sits 20 pixels from the screen edge.

### 8.2 Other panels

| Panel | Placement | Contents |
| --- | --- | --- |
| Objectives | Top centre, 24 pixel top padding | "Objectives" header in gold, then one name and detail row per objective |
| Dungeon info (surface) | 20 pixels from the edge, top aligned | Dungeon name, theme, difficulty, objective, status, and an "Enter Dungeon" button |
| Dungeon browser | Right side | "Dungeons" header in gold, one button per known dungeon entrance |
| Leave dungeon popup | Centred | "Leave Dungeon" confirmation |
| Bottom right buttons | 20 pixels from the edge | "Back to Lobby", replaced in arena mode as described in document 18 |
| Compact combat condition | Right column | Per body part condition summary with wound actions |
| Limb inspector | Overlay | Detailed limb state |
| Inventory popup | Overlay | Carried items |
| Walk tuning | Bottom, 24 pixel padding | "Walk Tuning" header in gold, three sliders |

### 8.3 Debug panel

| Row | Content |
| --- | --- |
| Map Info | Yellow |
| Rendering (header) | Contours, Mask, Distance Field, Floor, Interior Walls, Exterior Walls, Player |
| Layers (header) | Debug Layer (light grey), Z Slice, Segment (light blue), Nearest Body (light coral, "None" when there is none) |
| Controls (header) | Info, Warn and Error checkboxes; Layer Up and Layer Down buttons; Cell Debug checkbox; Copy button |
| Log | 50 lines |

## 9. Feedback per gameplay event

| Event | Animation | Particles | Text | Sound | Persistent mark |
| --- | --- | --- | --- | --- | --- |
| Move | Walk cycle, stride speed and body bob modulation | None | None | Footstep every 0.55 tiles | None |
| Stop | Idle cycle | None | None | None | None |
| Melee swing | Swing clip for the attack and grip | None | None | Player swing at swing start | None |
| Melee miss | Swing clip completes | None | "Miss!" 1.0 s | Weapon miss | None |
| Melee blocked | Swing clip completes | None | "Blocked!" 1.0 s | Weapon hit | None |
| Melee hit | Swing clip, impact event | Blood hit burst sized by severity and damage ratio | "Hit! -N" 1.2 s | Weapon hit and monster damage | Wound lines on the struck part |
| Limb severed | Limb leaves the draw stack | Burst, then a drip emitter once the limb lands | "Severed!" and "<Part> severed!" | Weapon hit and damage | Blood pool, growing until drained |
| Kill | Target switches to corpse pose and squashes | Final burst | "Killed!" 1.3 s | Weapon hit and damage | Corpse remains at that depth |
| Player takes damage | Knockback applied if the hit carries one | Burst | "-N" 1.2 s | Weapon hit and player damage | Wound lines, bleed drips |
| Bleeding | None | Continuous drips scaled by bleed rate and wound counts | None | None | Blood trail |
| Player death | None | None | None | None | Game Over screen |
| Weapon breaks | Swing aborts | None | "Weapon broken!" | None | Weapon shown as Broken |
| Mining swing | Mining Angled or Overhead clip, frozen at wall contact then recovered | None | Remaining tile hit points, or "0" | Player swing, then weapon hit or weapon miss | Partial tile damage |
| Resource dropped | None | None | "+N resources dropped!" | None | Chunk drawn at real physical size |
| Door opened | None | None | None | Door open, positional | Door state changes |
| Door closed | None | None | None | Door close, positional | Door state changes |
| Door damaged | None | None | "-N", and "Door destroyed" when it breaks | Weapon hit, positional | Door state changes |
| Item picked up | None | None | Pickup result message, multi-line for corpses | None | Item enters inventory |
| Objective completed | None | None | "Dungeon Completed!" banner for 5 s | None | Completion record on the character |
| Arena fight ends | None | None | Result overlay with hit count and duration | None | Combat log exported |

## Gaps and inconsistencies

- Floating combat text accepts a colour when raised from the weapon and magic event path (orange for a dulled blade, red for a broken weapon, medium purple for magic instability, dark violet for magic collapse, orange-red for a cascade failure) but the renderer ignores it and draws every message in yellow. All colour distinction between message types is lost.
- The Swing End animation event is fired and handled but does nothing.
- Blood pools are explicitly permanent and never fade, and they are cleared only on a level transition. A long fight in one room accumulates pools with no cleanup and no upper limit on the number of pools.
- Blood pools, drips and bursts are not saved, so reloading a save shows corpses and severed limbs sitting on clean floor.
- The blood drip visual scale is a hard-coded 3.04 applied to every size value. It is not derived from tile size, so drips do not scale with zoom the way creatures and pools do.
- Wound drip gravity is 0 across and 10 down, while severed limb drip gravity is 7 across and 368 down, and the collision gravity for both is 294 across and 522 down. The three values disagree by nearly two orders of magnitude, so a particle's fall speed changes drastically the moment it touches anything.
- The blood hit burst caps particles at 100 while the sizing rule can request up to 80, so the cap is only ever reached through the plus-ten headroom and is effectively dead.
- The mining floating text is positioned at a fixed screen fraction rather than at the mined tile, because the mining path has no access to the camera. It reads the segment size where a pixel tile size was intended.
- Corpse resource scatter uses a fresh unseeded random source each time a corpse is destroyed, so the scatter is not reproducible from the world seed unlike every other placement in the game.
- Whirl has an extend end phase of 0.18 and a spin end phase of 0.78 but no duration multiplier is listed for its impact phase in the same table as the others; it is resolved from a separate whirl impact phase value.
- The head nod gesture is fully implemented with its own clip but there is no gameplay trigger that plays it.
- The debug camera and debug layer views have no exit indicator, and the debug layer value of -1 meaning "off" is not shown as such in the HUD.
