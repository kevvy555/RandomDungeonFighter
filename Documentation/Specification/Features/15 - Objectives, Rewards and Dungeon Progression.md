# Objectives, Rewards and Dungeon Progression

Once a dungeon's geometry exists, a second pass turns it into a playable scenario: rooms are given purposes, a difficulty rating is calculated, a boss is designated, and an objective is written for the player. This document covers themes, room roles, the objective system, difficulty, the material rewards a boss drops, and how a character progresses from one dungeon to the next.

## 1. Dungeon themes

Every dungeon carries a theme that names it and dictates what lives inside it.

| Theme | Dungeon name format | Inhabitants |
| --- | --- | --- |
| Orc Lair | "Orc Lair N", where N is the dungeon number starting at 1 | Orcs, with an orc boss |

Orc Lair is the only theme that exists. There is no second theme, no theme selection setting, and no variation in naming beyond the numeric suffix.

## 2. Room roles

After a dungeon's rooms are carved, each one is assigned a role. Roles are gameplay labels; they do not change the shape or size of the room.

| Role | Count per dungeon | Assignment rule |
| --- | --- | --- |
| Boss | Exactly 1 | A randomly chosen room on the deepest level that has any rooms |
| Normal | Every other room | Default |

If the deepest level happens to contain no rooms, the search walks upward level by level until it finds one that does. If somehow no level has rooms, the boss room falls back to any room in the dungeon.

Three further roles are defined as concepts but are never assigned: Treasure, Monster and Puzzle. In the shipped game there are only boss rooms and ordinary rooms.

The boss room is excluded from ordinary monster population, so the boss is not buried under a crowd of regular orcs when the player arrives.

## 3. The objective system

### 3.1 Objective types

| Objective type | Goal | Completion condition |
| --- | --- | --- |
| Kill Boss | Defeat the named boss of the dungeon | The boss monster dies |

Kill Boss is the only objective type. There are no fetch, escape, survive, or clear-all objectives.

### 3.2 Objective states

| State | Meaning | Entered when |
| --- | --- | --- |
| Not started | The dungeon exists but the player has not entered it | Dungeon generation |
| In progress | The objective is live and shown on the heads-up display | The player enters that dungeon |
| Completed | The boss is dead | The linked boss monster dies |

State transitions are one-way and guarded. Completion can only fire once, and only from the In progress state, so a boss that somehow dies before the player enters the dungeon does not complete anything. There is no failure state and no way for an objective to revert.

### 3.3 Objective text

| Stage | Text shown |
| --- | --- |
| Before the boss has spawned | "Kill the boss in Orc Lair N" |
| After the boss has spawned | "Kill BOSSNAME in Orc Lair N" |

The boss is not created at generation time. It is spawned the first time the player reaches the level that contains the boss room, and the objective text is rewritten with the boss's name at that moment. Until then the player only knows there is a boss, not who it is.

### 3.4 Completion feedback

| Feedback | Value |
| --- | --- |
| On-screen message | "Dungeon Completed!" centred on screen |
| Total display duration | 5 game seconds |
| Fade | Begins with 2 seconds remaining and fades to fully transparent |
| Permanent record | A completion entry is written to the character |

The completion entry stores:

| Field | Content |
| --- | --- |
| Dungeon name | For example "Orc Lair 1" |
| Completion timestamp | Coordinated Universal Time |
| Difficulty | 1 to 10 |
| Boss name | The generated three-part orc name |
| Boss strength | The sum of the boss's Strength, Dexterity and Intelligence |

## 4. The boss

The boss is a distinct species with its own body plan and statistics, not a scaled-up regular orc.

| Property | Value | Regular orc for comparison |
| --- | --- | --- |
| Height | 4.125 to 4.75 metres | 1.7 to 2.2 metres |
| Base health | 240 | 80 |
| Base damage | 30.0 | 15.0 |
| Attack cooldown | 1.0 seconds | 1.2 seconds |
| Attack range | 2.25 tiles (1.125 metres) | 1.8 tiles |
| Vision range | 50 tiles (25 metres) | 40 tiles |
| Vision arc | 140 degrees | 120 degrees |
| Movement speed | 2.0 tiles per second (1.0 metres per second) | 2.5 tiles per second |
| Base stamina | 250 | Regular orc value differs |
| Stamina regeneration | 4.0 per second | - |
| Health regeneration | 1.0 per second | - |
| Base stat range | 4 to 14 | 2 to 7 |
| Stat gain per level of depth | 0.7 | 0.7 |
| Meat yield on death | 4 | 1 |
| Maximum per level | 1 | 15 |

Each of Strength, Dexterity and Intelligence is rolled independently within the depth-adjusted range. Depth adjustment adds 0.7 per level index to both ends of the range, truncated to a whole number.

| Boss room level | Stat range |
| --- | --- |
| 0 | 4 to 14 |
| 2 | 5 to 15 |
| 5 | 7 to 17 |
| 10 | 11 to 21 |
| 20 | 18 to 28 |

The boss is slower than a regular orc, which is the primary counterplay: the boss hits roughly twice as hard, has three times the health and outranges the player, but can be kited.

### 4.1 Boss names

Boss names have three parts, drawn from a first name list, a middle name list and a last name list, for example "Grak Mog Skullrender". Names are guaranteed unique within a session; if 500 attempts fail to produce an unused combination, a numeric suffix is appended.

## 5. Difficulty rating

Difficulty is a single number from 1 to 10 derived from how deep the dungeon goes.

| Step | Rule |
| --- | --- |
| Base | Level count divided by 2, rounded down |
| Variation | A random whole number from -1 to +2 inclusive |
| Clamp | 1 to 10 |

Resulting ranges:

| Level count | Base | Possible difficulty |
| --- | --- | --- |
| 1 | 0 | 1 to 2 |
| 2 | 1 | 1 to 3 |
| 4 | 2 | 1 to 4 |
| 6 | 3 | 2 to 5 |
| 10 | 5 | 4 to 7 |
| 16 | 8 | 7 to 10 |
| 20 or more | 10 or more | 10 |

Difficulty affects exactly one thing: the size of the reward. It does not change monster counts, monster stats, door materials, lock rates, or anything else. Those scale with depth level independently of the difficulty number.

## 6. Rewards

Killing the boss generates refined metal and places it on the boss's corpse. The player collects it by looting or destroying the corpse.

| Rule | Value |
| --- | --- |
| Number of distinct materials | Random 1 to 3 |
| Material selection | The eligible list is shuffled and the first entries are taken, so no material appears twice |
| Mass per material | Difficulty x 1.5 x a random multiplier from 0.5 to 1.5, with a floor of 1.0 kg |
| Purity | Random 0.90 to 1.00 |
| Yield | 1.00 |
| Physical form | A cube whose edge length is the cube root of mass divided by material density |
| Placement | Added to the boss corpse at the moment of death |
| Collection | Spills onto the floor when the corpse is destroyed |

### 6.1 Mass by difficulty

| Difficulty | Minimum mass per stack | Average mass per stack | Maximum mass per stack | Maximum total across 3 stacks |
| --- | --- | --- | --- | --- |
| 1 | 1.00 kg | 1.50 kg | 2.25 kg | 6.75 kg |
| 2 | 1.50 kg | 3.00 kg | 4.50 kg | 13.50 kg |
| 3 | 2.25 kg | 4.50 kg | 6.75 kg | 20.25 kg |
| 4 | 3.00 kg | 6.00 kg | 9.00 kg | 27.00 kg |
| 5 | 3.75 kg | 7.50 kg | 11.25 kg | 33.75 kg |
| 6 | 4.50 kg | 9.00 kg | 13.50 kg | 40.50 kg |
| 7 | 5.25 kg | 10.50 kg | 15.75 kg | 47.25 kg |
| 8 | 6.00 kg | 12.00 kg | 18.00 kg | 54.00 kg |
| 9 | 6.75 kg | 13.50 kg | 20.25 kg | 60.75 kg |
| 10 | 7.50 kg | 15.00 kg | 22.50 kg | 67.50 kg |

The 1.0 kg floor only ever bites at difficulty 1, where the raw roll can fall as low as 0.75 kg.

### 6.2 Eligible materials

Every material classified as refined metal is eligible, with equal probability. There are 13 of them.

| Material | Density (kg per cubic metre) | Cube edge for 5 kg | Structural strength | Notable property |
| --- | --- | --- | --- | --- |
| Iron | 7800 | 8.5 cm | 0.70 | Baseline |
| Iron Ingot | 7800 | 8.5 cm | 0.75 | Baseline |
| Refined Iron Ingot | 7850 | 8.5 cm | 0.82 | Higher stability |
| Pure Iron | 7900 | 8.5 cm | 0.90 | Highest iron durability |
| Steel | 7900 | 8.5 cm | 0.90 | Strong and durable |
| Blacksteel | 8200 | 8.4 cm | 0.92 | Strongest available |
| Bronze | 8700 | 8.2 cm | 0.65 | Mid tier |
| Copper | 8900 | 8.2 cm | 0.50 | High magical conductivity |
| Copper Ingot | 8900 | 8.2 cm | 0.50 | High magical conductivity |
| Tin | 7300 | 8.7 cm | 0.35 | Weakest |
| Silver | 10500 | 7.7 cm | 0.45 | High magical affinity and conductivity |
| Gold Ingot | 19300 | 6.3 cm | 0.25 | Highest essence except platinum |
| Platinum | 21450 | 6.1 cm | 0.55 | Highest inherent essence at 30 |

Because selection is uniform, there is a 4 in 13 chance per stack of drawing an iron variant and a 1 in 13 chance of platinum. Difficulty changes how much metal drops, never which metal drops.

## 7. Progression

### 7.1 Within a dungeon

Progress is vertical. Each level has exactly one staircase down, so the route is a single chain from the surface entrance to the boss level. Depth drives the escalation:

| What scales with depth | How |
| --- | --- |
| Monster statistics | Plus 0.7 per level to both ends of the roll range |
| Door materials | Iron becomes available at level 3, stone at level 6 |
| Level geometry | Cross-sections grow towards the planet centre, allowing larger levels |
| Rock and ore | Deeper bands yield gold and obsidian; the surface bands only yield gravel, clay, coal and copper |

Nothing gates the descent. There is no key, level requirement or objective that must be completed before taking the stairs down.

### 7.2 Between dungeons

| Property | Behaviour |
| --- | --- |
| Dungeons per planet | Between the minimum and maximum dungeon count, default 1 |
| Planets per solar system | 6, each with its own dungeons |
| Order | Free. Any dungeon can be entered at any time |
| Gating | None. Completing one dungeon does not unlock another |
| Objective activation | The objective of a dungeon becomes active the moment the player enters that dungeon |
| Simultaneous objectives | Multiple dungeons can be in progress at once |
| Record keeping | Every completion is appended to the character record |
| Persistence | Objective state, boss name, boss strength and completion status all survive saving and loading |

The only mechanical carry-over between dungeons is the character themselves: their stats, their equipment, and the refined metal they have hauled out.

## Gaps and inconsistencies

- **One theme, one objective type, one boss species.** Orc Lair, Kill Boss and the orc boss are the entirety of the content layer. The theme, objective type and room role systems are all built to hold more but hold exactly one entry each.
- **Three room roles are never assigned.** Treasure, Monster and Puzzle exist as room roles but nothing ever sets them, so no room in the game is ever anything other than Boss or Normal. There is no treasure room content at all.
- **The reward is described as ingots but is not.** Rewards are drawn from every material tagged as refined metal, and only 4 of the 13 are actually ingots. The other 9 are raw refined metals such as Iron, Steel, Copper, Bronze, Silver, Platinum, Blacksteel, Tin and Pure Iron. The player can therefore be rewarded with both "Iron" and "Iron Ingot" from the same kill, which are near-identical materials with different names.
- **The reward is described as firing on dungeon completion but fires on boss death.** The material is created at the instant the boss dies and is attached to the corpse, so the player must find and break the corpse to actually receive it. A player who kills the boss and immediately leaves sees the completion message but collects nothing.
- **Difficulty is decorative outside of rewards.** Nothing in the dungeon is harder because its difficulty rating is high. Two dungeons of identical depth can differ by 3 difficulty points purely from the random variation, and the only consequence is up to three times as much metal.
- **The stated difficulty variation range is wrong.** The rule is written as a random value from -1 to 2, but the actual roll produces -1, 0, 1 or 2, which is a plus 2 upper bound rather than plus 1. The written and actual behaviour differ by one.
- **Difficulty ignores everything except level count.** Monster budget, planet radius, absolute depth, monster density and lock rate all have no effect on the rating.
- **Difficulty saturates early.** Any dungeon of 20 or more levels is difficulty 10, and the setup screen allows up to 100 levels, so 80 percent of the available depth range is indistinguishable in reward terms.
- **The boss cannot follow the player.** Monsters cannot use stairs, so the boss is permanently confined to its own level. A player who takes damage can always retreat one level and heal with no pursuit.
- **The completion record is write-only.** Dungeon completions are stored on the character and persisted, but nothing reads them back. There is no unlock, no score, no summary screen and no difficulty progression built on top of them.
- **Boss strength is a raw stat sum.** The recorded strength metric adds Strength, Dexterity and Intelligence together, which is not a measure the player ever sees anywhere else in the game.
- **There is no failure path.** An objective can never fail, expire or reset, so a dungeon left half-finished simply stays In progress forever.
