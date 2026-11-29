# World Structure and Dungeon Generation

Random Dungeon Fighter builds its world from spherical planets rather than flat maps. Every planet is a solid ball of rock made of voxels, and dungeons are carved into that ball from the surface downwards. This document describes the world model, the units used everywhere in the game, how planet material is decided by depth, how randomness is seeded, and the complete step-by-step procedure that produces a dungeon, ending with a full table of every generation parameter.

## 1. Units and scale

All spatial values in the game are expressed in tiles. Real-world units are derived from tiles.

| Quantity | Value | Notes |
| --- | --- | --- |
| 1 tile (edge length) | 0.5 metres | Horizontal and vertical |
| 1 voxel volume | 0.125 cubic metres | A 0.5 m cube |
| 1 depth level step | 1 tile = 0.5 metres | Z levels are tile-sized |
| Player collision radius | Derived from body torso | Fallback 0.4 tiles for a human |
| Game clock rate | 10 game seconds per real second | Applies to all timers described in game seconds |

A wall 1 tile thick is 0.5 m thick. A room described as "7 tiles across" is 3.5 m across. A dungeon level 10 levels below the surface is 5 m below it.

## 2. Region hierarchy

The universe is a nested tree of regions. Each level of the tree owns the level below it and supplies the seed that generates it.

| Tier | Contains | Count |
| --- | --- | --- |
| Universe root | One galaxy | 1 |
| Galaxy | One solar system | 1 |
| Solar system | Celestial bodies (planets, moons, asteroids, stars) | 6 |
| Celestial body | Dungeons carved into the body | 1 or more per body |
| Dungeon | Dungeon levels | 1 or more per dungeon |
| Dungeon level | Corridors, junctions, rooms, doors, stairs | Varies |

Region types that exist as classifications are: Galaxy, SolarSystem, CelestialBody, Dungeon, Forest, Beach, City, Sea, Mountain, Cave, Kingdom. Only Galaxy, SolarSystem, CelestialBody and Dungeon are produced by generation today; the remaining seven are declared but never assigned.

### 2.1 Segments

Space is divided into cubic segments. A segment is the unit of storage, streaming and allocation.

| Property | Value |
| --- | --- |
| Allowed segment sizes (tiles per edge) | 8, 16, 32, 64, 128, 256 |
| Default segment size | 64 tiles per edge |
| Segment shape | Cube: size x size x size tiles |
| Voxels per default segment | 262,144 |
| Physical size of a default segment | 32 m x 32 m x 32 m |

Segment coordinates are integer triples. A segment occupies one unit cube in segment space, so segment (0,0,0) spans 0.0 to 1.0 on each axis and has its centre at (0.5, 0.5, 0.5).

## 3. Planets

Six celestial bodies exist in every solar system. The first is the primary body the player starts on; the other five sit at fixed positions.

| Order | Default name | Centre (segment coordinates) |
| --- | --- | --- |
| 1 | Configurable, default "Dungeon Planet" | 0.5, 0.5, 0.5 |
| 2 | Nearby Moon | 10.5, 0.5, 0.5 |
| 3 | Gas Giant | 0.5, 14.5, 0.5 |
| 4 | Ice World | -8.5, -5.5, 8.5 |
| 5 | Mining Asteroid | 5.5, 3.5, -6.5 |
| 6 | Distant Star | 22.5, 0.5, 16.5 |

Each body is a perfect sphere. Its radius is measured in segments and rolled independently per body from a single seeded sequence, so one seed always produces the same six radii.

| Property | Value |
| --- | --- |
| Radius range (segments) | 1 to 10 |
| Default minimum radius used by the setup screen | 2 |
| Default maximum radius used by the setup screen | 4 |
| Radius in tiles | radius in segments x segment size |
| Radius in metres | radius in tiles x 0.5 |

Worked examples at the default segment size of 64 tiles:

| Radius (segments) | Radius (tiles) | Radius (metres) | Diameter (metres) |
| --- | --- | --- | --- |
| 1 | 64 | 32 | 64 |
| 2 | 128 | 64 | 128 |
| 4 | 256 | 128 | 256 |
| 10 | 640 | 320 | 640 |

A body only occupies the segments its sphere actually overlaps. Segments entirely outside the sphere hold nothing but empty space.

## 4. Surface and underground

The game presents a single horizontal slice of the planet at a time. The slice is a cross-section through the sphere at the player's current Z level.

| Mode | What the player sees | What is walkable |
| --- | --- | --- |
| Surface | The circular cross-section of the planet at that Z. Everything inside the circle is ground; everything outside is empty space and is impassable. | The whole cross-section interior |
| Underground | The same circular cross-section, but only tiles that have been carved out by dungeon generation or by digging are open. Untouched rock is solid. | Carved tiles only |

The radius of the visible cross-section at a given Z is smaller the further that Z is from the planet's equatorial plane. A slice near the top or bottom of the sphere is a small circle; a slice through the centre is the full planet radius. This directly limits how large a dungeon level can be at extreme depths.

Tile classifications used underground:

| Tile class | Meaning |
| --- | --- |
| Outside sphere | Beyond the planet surface at this Z. Impassable void. |
| Rock | Solid, undug planet material. Impassable until dug. |
| Floor | Generic carved open ground. |
| Corridor | Carved corridor tile. |
| Room | Carved room tile. |
| Doorway | Carved tile occupied by a door. |
| Stairs | Carved tile that permits a Z transition. |
| Shaft | Vertical opening. Impassable to monsters. |
| Junction variants | Carved junction tiles, tagged by junction kind for rendering |

## 5. Depth bands and materials

Depth is expressed as a fraction of the planet radius: 0.0 at the surface, 1.0 at the exact centre. Each band covers a fraction range and supplies one primary rock type plus a set of possible veins. Bands are checked in order, and a depth matches a band when it is greater than or equal to the band minimum and less than the band maximum.

| Band | Depth fraction | Primary material | Depth at radius 128 tiles (metres below surface) |
| --- | --- | --- | --- |
| Near surface | 0.00 to 0.05 | Dirt | 0.0 to 3.2 |
| Shallow rock | 0.05 to 0.20 | Sandstone | 3.2 to 12.8 |
| Mid rock | 0.20 to 0.50 | Limestone | 12.8 to 32.0 |
| Deep rock | 0.50 to 0.80 | Granite | 32.0 to 51.2 |
| Core | 0.80 to 1.00 | Basalt | 51.2 to 64.0 |

Any depth that matches no band falls back to the body default material, which is granite.

### 5.1 Ore veins

Within a band, secondary materials appear as roughly spherical clumps. Clump centres are scattered on a coarse grid: the planet is divided into cubic cells of the vein's cell size, and each cell either holds one clump centre or does not. A voxel is part of a vein when it falls inside any clump from its own cell or from any of the 26 neighbouring cells.

| Property | Rule |
| --- | --- |
| Candidate centres | One per coarse grid cell, positioned randomly within the cell |
| Chance a cell holds a centre | Spawn chance divided by the square root of rarity |
| Clump radius | Minimum radius plus (maximum minus minimum) multiplied by a 0 to 1 roll raised to the size exponent |
| Search neighbourhood | 3 x 3 x 3 cells around the voxel |
| Precedence | The first vein entry in the band that contains the voxel wins |

Because the size roll is raised to an exponent of 3 or more, small clumps are common and maximum-size clumps are extremely rare. With an exponent of 3, only about one clump in a thousand exceeds 90 percent of the maximum radius.

Full vein table:

| Band | Vein material | Cell size (tiles) | Spawn chance | Rarity | Effective chance per cell | Min radius (tiles) | Max radius (tiles) | Size exponent |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Near surface | Gravel | 12 | 0.70 | 1.0 | 0.700 | 1 | 6 | 3.0 |
| Near surface | Clay | 14 | 0.60 | 1.0 | 0.600 | 1 | 5 | 3.0 |
| Shallow rock | Coal | 14 | 0.70 | 1.0 | 0.700 | 1 | 8 | 3.0 |
| Shallow rock | Copper ore | 18 | 0.60 | 2.0 | 0.424 | 1 | 6 | 3.5 |
| Mid rock | Iron ore | 16 | 0.65 | 1.5 | 0.531 | 1 | 8 | 3.0 |
| Mid rock | Copper ore | 20 | 0.55 | 2.0 | 0.389 | 1 | 6 | 3.5 |
| Deep rock | Iron ore | 18 | 0.60 | 1.5 | 0.490 | 1 | 7 | 3.0 |
| Deep rock | Gold ore | 22 | 0.50 | 5.0 | 0.224 | 1 | 5 | 4.0 |
| Deep rock | Basalt | 12 | 0.70 | 1.0 | 0.700 | 2 | 10 | 3.0 |
| Core | Obsidian ore | 20 | 0.55 | 4.0 | 0.275 | 1 | 6 | 3.5 |
| Core | Gold ore | 24 | 0.45 | 5.0 | 0.201 | 1 | 5 | 4.0 |

Design consequences: copper is the only ore that spans two bands, iron is the workhorse of the middle and deep planet, gold only appears below the halfway point, and obsidian is exclusive to the core.

## 6. Seeding and determinism

Everything above is driven from a single master seed entered at world creation. The same seed reproduces the same universe.

| Derived value | How it is produced |
| --- | --- |
| Planet radii | One shared random sequence started from the master seed mixed with a fixed salt |
| Galaxy seed | Derived from the master seed and the galaxy identity |
| Solar system seed | Derived from the galaxy seed and the system identity |
| Celestial body seed | Derived from the solar system seed and that body's fixed identity |
| Segment seed | Derived from the owning region seed and the segment coordinates |
| Dungeon level seed | Body seed plus 1000 multiplied by the level index |
| Surface entrance placement | Body seed mixed with the dungeon index |
| Material and vein rolls | Body seed mixed with the coarse cell coordinates |

Bodies use fixed identities, so the second body always resolves the same way for a given master seed regardless of what happened on the first.

A dedicated dungeon seed override exists. When it is left at 0, the derived body seed is used. When it is set to anything else, that value replaces the derived seed for dungeon layout, letting a designer reproduce a specific dungeon without changing the rest of the world.

Ore and rock material is not stored. It is recomputed on demand from the seed and the voxel position, so the same voxel always yields the same material.

## 7. Dungeon generation

Dungeon generation runs per celestial body. It produces one or more dungeons, each with one or more levels, each level a connected network of corridors, junctions, rooms, doors and one staircase.

### 7.1 Order of operations

1. **Choose segments.** Either every segment the sphere overlaps is used, or a random count between the minimum and maximum segment settings is drawn from the overlapping set.
2. **Choose the Z range.** The allowed Z range is the sphere's own vertical extent, further narrowed by the minimum and maximum level settings when those are non-zero.
3. **Choose the dungeon count.** A random count between the minimum and maximum dungeon count.
4. **For each dungeon, choose the level count.** A random count between the minimum and maximum dungeon levels.
5. **Place the surface entrance.**
6. **Choose the Z of level 0.**
7. **Grow level 0** from the entrance.
8. **Descend** through the staircase into the next level and repeat until the level count is reached or no valid Z remains.
9. **Lock a share of the doors** and issue the matching keys.

### 7.2 Surface entrances

Entrances are spread evenly over the sphere using a spiral that walks down the sphere in equal-area steps while advancing around it by the golden angle each time.

| Property | Value |
| --- | --- |
| Polar angle for entrance i of n | arc cosine of (1 - 2 x (i + 0.5) / n) |
| Azimuth advance per entrance | 2.39996 radians (137.51 degrees) |
| Random jitter applied to both angles | plus or minus 0.25 radians (14.3 degrees) |
| Polar angle clamp | 0.01 to (pi - 0.01) radians |
| Surface opening carved | 2 x 2 voxels |
| Initial inward carve | 1 tile |

With one dungeon the entrance sits near the equator. With six dungeons they are spread from near-pole to near-pole and roughly 137 degrees apart in longitude, which is what stops them clustering.

### 7.3 Choosing the first level depth

The first level cannot sit where the cross-section is too small to hold a room. The generator starts at the entrance Z, clamps it into the allowed Z range, and then steps towards the planet centre until the cross-section is large enough.

| Rule | Value |
| --- | --- |
| Boundary margin kept clear inside the sphere edge | 4 tiles |
| Required cross-section radius for level 0 | boundary margin plus the greater of 4 and (maximum room size plus 2) |
| Maximum search steps | 128 |
| Abort threshold | Cross-section radius below 8 tiles |

Once level 0 is fixed, the descent direction is locked for the whole dungeon: if level 0 is above the planet centre the dungeon descends downward, otherwise it descends upward. Levels always march towards the centre, which is where the cross-section keeps growing.

### 7.4 Entrance junction

The first structure placed on level 0 is an entrance junction that holds the stairs coming down from the surface. Its size equals a randomly chosen corridor width. If it does not fit, the generator nudges it inward towards the centre up to 32 times, shrinking the size by one each time it exhausts the nudges, down to a minimum size of 1.

### 7.5 Growth loop

Generation is a depth-first crawl. A stack holds pending work items, each recording a position, a direction to grow in, and the corridor width to carry forward. Four kinds of work item exist: grow a corridor, resolve a corridor end into a junction or a room, grow a room from a door, and carve stairs.

**Corridors.** A corridor is always straight and axis-aligned.

| Rule | Value |
| --- | --- |
| Length | Random between minimum and maximum corridor length, inclusive |
| Width | Random between minimum and maximum corridor width, inclusive, chosen once and carried through junctions |
| Failure handling | Shrink the length by one and retry, down to length 1 |
| Total failure | Place a dead end junction instead |

**Doors along a corridor.** After a corridor is carved, doors are placed on its side walls.

| Rule | Value |
| --- | --- |
| Door count | Random between minimum and maximum doors per corridor |
| Cap | Never more than one door per tile of corridor length |
| Candidate order | Positions along the corridor are shuffled |
| Minimum spacing | The minimum door spacing setting, measured between door positions on the same corridor |
| Door width | Random between minimum and maximum door width, capped by the corridor length |
| Validation | A room must successfully generate behind the door. If it does not, the door is removed. |

This is why the game never has a corridor door that opens into solid rock.

**Corridor ends.** When a corridor finishes, the generator decides what sits at the end:

1. If the dungeon still owes another level and no staircase exists yet on this level, roll the stair chance. On success, carve stairs.
2. Otherwise roll the junction-or-room chance. On success, place a junction; on failure, place a room.

**Junction types.** When a junction is placed, its kind is drawn from cumulative weights.

| Junction | Setting used | Outputs |
| --- | --- | --- |
| Cross | Cross junction percent | Straight ahead, left, right |
| T junction | T junction percent | Left and right |
| Right turn | Right turn percent | Right only |
| Left turn | Left turn percent | Left only |
| Dead end | Whatever probability remains after the four above | None; branch terminates |

Junctions are square and match the width of the corridor that fed them. The corridor width propagates through the junction into all of its outputs.

**Rooms.** A room is attempted up to the maximum placement attempts.

| Rule | Value |
| --- | --- |
| Shape | Drawn at random from the shapes enabled in settings |
| Fallback when no shape is enabled | Circle, square and rectangle all become available |
| Half extent | Random from half the minimum room size up to half the maximum room size plus one |
| Rectangle | Rolls its half width and half height independently |
| Polygon vertex count | Random between the minimum and maximum polygon vertices, hard-clamped to 3 to 32 |
| Polygon vertex radius | 50 to 100 percent of the half extent, per vertex, then filled by scanline |
| Anchoring | A randomly chosen tile of the room footprint is aligned to the connection point, so the room is not always centred on the doorway |
| Rejection | Overlap with existing structures, violation of the minimum structure spacing, or crossing the boundary margin inside the sphere edge |

**Room doors.** Each successfully placed room then gets its own doors.

| Rule | Value |
| --- | --- |
| Door count | Random between minimum and maximum doors per room |
| Attempts | Up to three times the requested door count |
| Face | Randomly one of the four cardinal walls |
| Position | A random wall tile on that face |
| Result | Each accepted door pushes a new corridor work item, which is how the dungeon keeps branching |

**Minimum room guarantee.** After the growth stack empties, if fewer rooms were placed than the minimum room count, the generator forces additional rooms next to existing corridor ends and unused junction outputs until the minimum is met. The minimum is first clamped so it can never exceed the maximum room count.

### 7.6 Stairs and descending

| Rule | Value |
| --- | --- |
| Staircases per level | Exactly one |
| Vertical distance to the next level | Random between the minimum and maximum level spacing, in tiles |
| Direction | Always towards the planet centre, fixed at level 0 |
| Landing pads | A square pad of the stair width is carved at the top and at the bottom |
| Treads | One carved tile per Z step between the pads |
| Validity checks | The target Z must lie in the allowed Z range, the cross-section radius at the target Z must be at least 8 tiles, and at least one allocated segment must cover that Z |
| Forced placement | If a level finished without stairs and more levels are still owed, a staircase is forced at the best remaining location |

The child level is then generated recursively, with its entrance junction placed at the bottom landing.

### 7.7 Connectivity and dead ends

Connectivity is guaranteed by construction rather than by a repair pass. Every structure is grown out of an existing one: corridors grow from junction outputs or from room doors, rooms grow from corridor ends or from corridor-side doors, and stairs grow from corridor ends. Nothing is ever placed in isolation, so the whole level is a single connected tree with the entrance at its root.

Dead ends occur in three ways: a dead end junction is rolled, a corridor fails to place at any length and is capped with a dead end, or a junction output fails to grow anything. Dead ends are left in place and are a deliberate part of the maze feel.

### 7.8 Locking doors

Once a level finishes generating, a share of doors is locked and each locked door is issued a unique key identifier. See the doors document for how keys are placed and used.

## 8. Complete generation parameter table

Two default values exist for most settings: the value baked into the game's own default configuration, and the value the dungeon setup screen presents to the player. Where they differ, both are listed. Minimum and maximum are the limits the setup screen enforces.

### 8.1 World and segment settings

| Parameter | Config default | Setup screen default | Min | Max |
| --- | --- | --- | --- | --- |
| Segment size (tiles per edge) | 64 | 64 | 8 | 256 (allowed: 8, 16, 32, 64, 128, 256) |
| Minimum planet radius (segments) | - | 2 | 1 | 10 |
| Maximum planet radius (segments) | - | 4 | 1 | 10 |
| Master seed | Supplied at world creation | - | - | - |
| Dungeon seed override | 0 (use derived seed) | 0 | - | - |
| Player speed (tiles per second) | 6.0 | 6.0 | - | - |

### 8.2 Allocation settings

| Parameter | Config default | Setup screen default | Min | Max |
| --- | --- | --- | --- | --- |
| Use all segments | true | true | - | - |
| Use random segments | false | false | - | - |
| Minimum segments | 1 | 1 | 1 | Derived from planet radius |
| Maximum segments | 27 | Derived | 1 | Derived from planet radius |
| Minimum Z level | -64 | Derived from planet radius | Derived | Derived |
| Maximum Z level | 192 | Derived from planet radius | Derived | Derived |
| Minimum dungeon count | 1 | 1 | 1 | Derived, capped at 1000 |
| Maximum dungeon count | 1 | 1 | 1 | Derived, capped at 1000 |
| Minimum dungeon levels | 1 | 2 | 1 | 100 |
| Maximum dungeon levels | 144 | 10 | 1 | 100 |
| Minimum level spacing (tiles) | 1 | 1 | 1 | 50 |
| Maximum level spacing (tiles) | 1 | 3 | 1 | 50 |

### 8.3 Room settings

| Parameter | Config default | Setup screen default | Min | Max |
| --- | --- | --- | --- | --- |
| Room count (maximum) | 44 | 20 | 1 | 1000 |
| Minimum room count | 48 | 1 | 1 | 1000 |
| Minimum room size (tiles) | 7 | 8 | 1 | 1000 |
| Maximum room size (tiles) | 7 | 24 | 1 | 1000 |
| Minimum room spacing (tiles) | 10 | 10 | 1 | 1000 |
| Maximum room spacing (tiles) | 50 | 100 | 1 | 1000 |
| Enable circle rooms | false | true | - | - |
| Enable square rooms | true | true | - | - |
| Enable rectangle rooms | false | true | - | - |
| Enable polygon rooms | false | true | - | - |
| Minimum polygon vertices | 5 | 5 | 3 | 32 |
| Maximum polygon vertices | 24 | 12 | 3 | 32 |

### 8.4 Corridor and junction settings

| Parameter | Config default | Setup screen default | Min | Max |
| --- | --- | --- | --- | --- |
| Minimum corridor length (tiles) | 10 | 5 | 1 | 1000 |
| Maximum corridor length (tiles) | 20 | 50 | 1 | 1000 |
| Minimum corridor width (tiles) | 1 | 2 | 1 | 20 |
| Maximum corridor width (tiles) | 1 | 6 | 1 | 20 |
| Minimum passage width (tiles) | 1 | 2 | 1 | 20 |
| Maximum passage width (tiles) | 1 | 6 | 1 | 20 |
| Junction or room chance (percent) | 47 | 50 | 0 | 100 |
| Cross junction (percent) | 9 | 20 | 0 | 100 |
| T junction (percent) | 25 | 20 | 0 | 100 |
| Right turn (percent) | 34 | 15 | 0 | 100 |
| Left turn (percent) | 24 | 15 | 0 | 100 |
| Dead end (percent) | 8 | 15 | 0 | 100 |
| Stair chance (percent) | 50 | 15 | 1 | 100 |
| Minimum structure spacing (tiles) | 1 | 2 | 0 | 100 |
| Maximum placement attempts | 24 | 20 | 1 | 100 |

### 8.5 Door settings

| Parameter | Config default | Setup screen default | Min | Max |
| --- | --- | --- | --- | --- |
| Minimum doors per corridor | 1 | 0 | 0 | 100 |
| Maximum doors per corridor | 1 | 3 | 0 | 100 |
| Minimum doors per room | 1 | 1 | 0 | 100 |
| Maximum doors per room | 1 | 4 | 0 | 100 |
| Minimum door width (tiles) | 1 | 1 | 1 | 10 |
| Maximum door width (tiles) | 1 | 3 | 1 | 10 |
| Minimum door spacing (tiles) | 2 | 3 | 1 | 10 |
| Locked door percent | 15 | 15 | 0 | 100 |
| Door swing mode | Random | Random | Both ways (0) | Random (2) |

### 8.6 Monster population settings

| Parameter | Config default | Setup screen default | Min | Max |
| --- | --- | --- | --- | --- |
| Monster base budget | 500 | 500 | 1 | 100000 |
| Maximum monsters per room | 20 | 20 | 1 | 200 |
| Maximum monsters per corridor | 5 | 5 | 1 | 50 |
| Maximum monsters per level | 2000 | 2000 | 1 | 2000 |

### 8.7 Fixed internal constants

These are not exposed to the player.

| Constant | Value |
| --- | --- |
| Boundary margin inside the sphere edge | 4 tiles |
| Minimum cross-section radius for a new level | 8 tiles |
| Entrance nudge attempts before shrinking | 32 |
| Maximum Z search steps for level 0 | 128 |
| Polygon vertex hard clamp | 3 to 32 |
| Polygon vertex radius range | 50 to 100 percent of the half extent |
| Golden angle between surface entrances | 2.39996 radians |
| Surface entrance angular jitter | plus or minus 0.25 radians |
| Surface opening size | 2 x 2 voxels |
| Initial inward carve from the surface | 1 tile |

## Gaps and inconsistencies

- **Dead end percent is never read.** The four junction weights are checked in order and anything that falls past the last one becomes a dead end. The dead end percentage setting therefore has no effect; the real dead end rate is 100 minus the sum of the other four. The config defaults happen to sum to 100 exactly (9 + 25 + 34 + 24 + 8), so the stated 8 percent is coincidentally correct. The setup screen defaults sum to only 85 for the first four, so the real dead end rate there is 15 percent, which also coincidentally matches the displayed value. Nothing validates that the five values sum to 100, so a designer can produce weights that silently do not add up.
- **Minimum room count exceeds the room count in the shipped config.** The default configuration asks for at least 48 rooms but caps the total at 44. The minimum is clamped down to 44, so the minimum-room guarantee always fires and every level is pushed to the maximum room count.
- **Minimum and maximum room size are identical in the shipped config.** Both are 7, so every room in the default configuration is exactly 7 tiles across and the shape variety settings have almost nothing to work with.
- **Room spacing and passage width do not affect dungeon generation.** Minimum and maximum room spacing and minimum and maximum passage width are exposed on the setup screen but are only consumed by the older flat-layer generator and by the estimate of how many dungeons could fit. The underground generator ignores them entirely.
- **Zero is overloaded on the Z range.** A minimum or maximum Z level of 0 means "use the sphere's own extent" rather than "level zero". A designer cannot express a range whose boundary genuinely is Z 0.
- **Maximum dungeon levels default exceeds its own limit.** The config default is 144 while the setup screen clamps the field to 100.
- **Only one staircase per level.** There is no branching between levels and no way to have two routes down, so every dungeon is a single vertical chain.
- **Monsters cannot use the stairs.** Stair tiles are excluded from monster pathing, so a dungeon that is generated as a connected multi-level space behaves, for the monsters, as a set of isolated levels.
- **The vein documentation contradicts the vein numbers.** The maximum clump radius is described as covering roughly 500 tiles, but the largest configured radius is 10 tiles, which is roughly 4200 voxels in volume, and radii that large occur in about one clump in a thousand.
- **Rarity is applied as a square root, not a division.** The stated rule is that rarity divides the spawn chance, but the actual scaling is a division by the square root of rarity, so rare veins are roughly twice as common as the description implies.
- **The exact planet centre matches no depth band.** Bands are half-open, so a depth fraction of exactly 1.0 falls through to the default granite rather than the core basalt band. This affects a single voxel per planet.
- **Legacy layout fields survive in the configuration.** Minimum and maximum level count, dungeon width, dungeon length, dungeon height, and maximum dungeon segments are still present and settable but only feed the older flat-layer generator used by preview screens.
- **The derived maximum segment count is not the real one.** The maximum number of segments offered is computed as the full bounding cube of the sphere rather than the number of segments the sphere actually overlaps, so the offered upper bound is far higher than the number of segments a dungeon can really use.
- **Seven region classifications are unused.** Forest, Beach, City, Sea, Mountain, Cave and Kingdom exist as region types but are never produced.
