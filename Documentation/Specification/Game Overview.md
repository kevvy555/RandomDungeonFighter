# Game Overview

## 1. What the game is

Random Dungeon Fighter is a single character, real time, top down action game about
**mining a planet apart, building your own weapons out of the pieces, and fighting with
them until they break**.

There are three interlocking loops:

1. **Dig.** Tunnel into a solid spherical planet. Every voxel of rock has a material, a
   purity and a hardness. Swinging a tool at rock removes real volume and drops real mass.
2. **Refine and build.** Crush, smelt, purify and stabilise what you mined, fabricate parts
   from it, then physically assemble those parts into a weapon on a 2D canvas. Nothing
   about the resulting weapon is authored: its weight, reach, damage, swing speed, balance
   and handling all fall out of the mass and geometry of the parts you chose.
3. **Fight.** Take that weapon into a procedurally generated dungeon carved through the
   planet, kill the boss, and loot whatever the corpses were actually wearing.

The distinctive part of the game is that **everything is physical**. Creatures are bags of
individually simulated body parts with their own mass, blood volume and organs. Weapons are
graphs of individually simulated parts with their own material, durability and joints. When
a weapon connects, the game works out which specific part of the weapon touched which
specific body part, how deep it went, what it hit inside, and how much the joint holding the
blade on was stressed by the impact. The one part of this that is not yet live is vertical
geometry: body parts are never given positions, so every part sits at height zero and the
height and reach targeting rules have nothing to work against.

## 2. Core pillars

**Physical simulation over authored numbers.** There is no "attack rating" and no "armour
value". Damage is derived from part mass and leverage. Protection is derived from armour
thickness, material strength and how much of the body part it actually covers. A weapon
becomes slower when you bolt a heavier head on it, because its rotational inertia went up.

**Attrition, not hit points.** Health is not a pool. It is a read only projection of how
much blood a creature has left. Fights are won by opening wounds that bleed, destroying
organs that start a death timer, or removing the head. Blood ratio feeds directly back into
strength and speed, so a bleeding fighter gets progressively weaker while their clock runs.
Because health is derived rather than stored, maximum health is a fixed 100 for every
creature and the per species health values are inert, and nothing regenerates blood so
nothing regenerates health.

**Everything you make can fail.** Parts wear, joints stress, weapons shatter mid swing, and
magically reinforced constructions collapse when the wielder runs out of lifeforce. Armour
is modelled as partial coverage of a body part, so protection is intended to be a
probability rather than a guarantee - though with the armour currently shipped every piece
is larger than the part it covers, so coverage always resolves to complete. There is no
sharpness or edge state: each part has one fixed damage type for its whole life.

**Determinism where it matters.** The generators are seeded, so a given seed reproduces the
same world, ore veins and dungeon layout. The game does not currently expose that: the
generation screen takes a fresh clock based seed for both preview and play, key placement
mixes in the system clock, and the arena re-randomises on every visit. Combat balance can
be tested headlessly in an arena harness that produces per action reports, but see the
warning in section 8 about that harness not matching the shipping game.

## 3. The player experience end to end

1. **Main Menu** - continue, start a new single player game, go to multiplayer, manage the
   character roster, or open the developer tools.
2. **Character Creation** - name the character, pick a race (Elf, Human, Dwarf) and a class
   (Wizard, Warrior). Attributes are rolled, not allocated. The character receives cloth
   clothing, a random weapon from the archetype catalogue, a cloth bag and three mithril
   mining picks.
3. **Universe and Dungeon Generation** - a large parameter screen for the whole world:
   planet size, segment size, room and corridor shapes and sizes, junction weights, doors,
   locks, stairs, monster budget. Generate a preview, inspect the layout tree, then start.
4. **Surface** - the character stands on the skin of a sphere. Dungeon entrances are marked
   on the surface. Selecting one shows its name, theme, difficulty and objective.
5. **Underground** - the game switches to a cross section view of the planet at the current
   Z level. This is where mining, combat, doors, stairs, looting and objectives happen.
6. **Crafting Workshop** - reachable in game. Refine materials, fabricate parts, assemble
   weapons, browse templates.
7. **Run end** - killing the dungeon boss completes its objective and drops refined metal on
   the corpse. Dying ends that character permanently and shows the Game Over screen; the
   rest of the roster is unaffected. Note that completing an objective does not itself end
   the run: the victory trigger is defined but nothing fires it, so a completed dungeon
   simply continues.

## 4. Scale and units

| Concept | Value |
|---|---|
| One world tile | 0.5 metres |
| One voxel | 0.125 cubic metres |
| Blood volume | 0.07 litres per kilogram of body mass |
| Game clock | 10 game seconds per real second |
| One game day | 86,400 game seconds |
| Segment sizes | 8, 16, 32, 64, 128 or 256 tiles per edge (default 64) |
| Planets per system | 6, always |
| Planet radius | 1 to 10 segments (default range 2 to 4) |

## 5. Time model

The game is **fully real time**. There is no turn system and no fixed tick. Movement,
stamina, bleeding, door swing, corpse decay and death timers are all advanced by the real
frame delta multiplied by the game time multiplier.

There is no in place pause. Pressing Escape swaps to the Pause and Save screen, which stops
the world because the gameplay scene is no longer updating.

## 6. Content scope as it currently stands

| Area | Content present |
|---|---|
| Playable races | 3 (Elf, Human, Dwarf) |
| Classes | 2 (Wizard, Warrior) - cosmetic only, they select the portrait |
| Species defined | 6 (Human, Elf, Dwarf, Orc, Orc Boss, Orc Spider) |
| Species that actually spawn | 1 (Orc), plus 1 Orc Boss per dungeon objective |
| Materials | 56 seeded materials |
| Part definitions | 46 authored parts across structural, finishing, augment and container |
| Weapon archetypes | 16 named archetypes in the default catalogue |
| Processing recipes | 77 across five process types |
| Dungeon themes | 1 (Orc Lair) |
| Objective types | 1 (Kill Boss) |
| Reward types | 1 (refined metal on the boss corpse, only 4 of 13 drops are ingots) |
| Sound events | 10 events backed by 28 audio files |
| Music | None (a Music Volume slider exists but nothing plays) |

## 7. Systems that are declared but not active

These are called out per document, but the significant ones for planning are:

- **No blocking, parrying, dodging, stagger or combos.** Defence is armour and hit chance
  only, since the height geometry that should also matter is inert. The "Blocked!" message
  means zero damage got past armour.
- **No experience, levels or skills.** Character power is fixed at creation and grows only
  through equipment and materials.
- **No hunger, thirst, sleep or any survival need.**
- **No item value, price, gold or currency.**
- **No rarity tiers, affixes or enchantments on loot.** The effects engine is fully built
  but no effects are authored. Item variance comes from part combination, material, MQ and AQ.
- **No traps, chests, treasure rooms, furniture placement or props in dungeons.**
- **No fog of war, light radius or player side visibility system.** Vision is a monster AI
  concept only.
- **No screen shake, no minimap, no scrolling message log.**
- **No controller support and no key rebinding.**
- **The Forge screen is a navigable stub with no mechanics behind it.**
- **Weapon templates can never exist.** The assembly canvas Save control is permanently
  disabled, there are no built in templates, and loading a template does not put anything on
  the canvas. The Part Library screen is fully built but nothing ever opens it.
- **Container capacity is never consumed.** Storing an item does not raise a container's used
  volume or weight, so any bag holds an unlimited amount.
- **Multiplayer cannot currently establish a session.** It is a LAN lobby prototype that
  synchronises player positions only. Client side discovery is never started, so the game
  list never populates, and the host never broadcasts a start message, so joined players
  wait in the lobby forever while the host drops into a solo game.
- **Mining has no tool system.** Any weapon digs any material at the same rate. The three
  starting picks are a convention, not a requirement, and hardness affects only tool wear.
- **Monsters cannot use stairs.** Stair tiles are excluded from monster pathing, so
  retreating one level is a guaranteed escape from any fight, including the boss.
- **The monster budget curve never binds.** A typical orc costs 11 to 27 against a minimum
  budget of 500, so depth scaling of encounter size has no observable effect.
- **Encumbrance does not slow you down.** The movement penalty is calculated but never
  applied; carrying too much costs stamina only.
- **Material Quality and Assembly Quality are largely inert.** Both are authored 0-100 but
  every formula normalises them against 1-1000, so a perfect item receives a fraction of
  its intended bonus and Assembly Quality has no effect at all on joint strength.

## 8. Where the numbers live

Every quoted number in this specification is read out of the running game. Several data
hygiene issues affect the tables and should be resolved before balancing:

1. **The combat test harness does not match the shipping game.** The species and injury data
   files are loaded only by the harness, not by the main game. In the shipping game every
   severed limb therefore falls back to a 0.05 litres per second stump bleed instead of the
   authored 3.0 to 4.0, making limb loss roughly 60 to 80 times less lethal, aimed strike
   penalties do not exist, and orcs use generic eye injury rules. Identical inputs produce
   measurably different outcomes in the two environments, so balance numbers taken from the
   harness do not transfer until the data ships with the game. This is the most important
   item on this list.
2. **Two species data sources disagree.** Species are seeded in code and also present as
   JSON data, with different values for the same species. Whichever loads last wins. The
   data file orc has no shoulders, no toes and no nose, and its upper arm height drops from
   0.28-0.38 m to 0.085-0.11 m. The data file human's reference height changes from 2.6865
   to 2.039, which more than doubles derived body mass.
3. **Two material data sources disagree** on 45 individual property values across 8
   materials, most sharply on Gold Ore density (5800 against 19300 kilograms per cubic
   metre). Granite and Crushed Granite are also filed under different families in each set,
   and Mithril is Exotic in one and Refined Metal in the other.
4. **Wear layer data is missing from the shipped set.** Only Cloth carries an explicit wear
   layer, so every metal falls back to the light layer at slot cost 1. Plate costs the same
   slot as a shirt, and metal armour thickness scales to 0.17 instead of 1.00, cutting its
   protection to roughly a sixth of intent.
5. **Starting attributes are wildly imbalanced.** Rolled starting attributes are 1000-1020
   for Human, 100-120 for Elf and 2-6 for Dwarf. This is almost certainly leftover debug
   data.
6. **The default generation config contradicts itself.** Minimum room count is 48 against a
   cap of 44, minimum and maximum room size are both 7 so every room is identical, and the
   junction weights default to a total of 85 against an on screen rule demanding 100.

Each document repeats the issues relevant to it in its own Gaps section.
