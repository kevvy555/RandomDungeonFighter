# 23 - Arena and Combat Testing

Random Dungeon Fighter ships with two separate combat testing facilities. The first is the
in-game **arena**, a stripped down single-room fight launched from the main menu that runs the
real game loop with real rendering. The second is a standalone **combat test tool**, a desktop
application that runs a headless, round-by-round one-versus-one melee duel with no rendering,
no movement and no AI, and writes a detailed machine-readable report of every blow. This
document describes both, every configurable value, the report contents, and how a designer uses
them to balance combat.

## 1. The two testing facilities compared

| Aspect | In-game arena | Combat test tool |
|---|---|---|
| Where it runs | Inside the game, from the main menu | Separate desktop application |
| Rendering | Full game rendering and HUD | None |
| Player control | Player drives the fight with keyboard and mouse | No player input during the fight |
| Combatants | 1 player plus 0 to 100 monsters | Exactly 1 player and 1 monster |
| Movement | Full movement, facing, collision | None; combatants are pinned in place |
| Monster AI | Full AI, perception, pathing | None; the monster swings on a fixed schedule |
| Time | Real time, frame driven | Simulated seconds, advanced per action |
| Output | Fight log (list of hits) | Full structured report (rounds, actions, snapshots, summary) |
| Repeatability | Depends on player skill and timing | Fully repeatable from the seed |

The arena is for feeling out a fight. The combat test tool is for measuring one.

## 2. In-game arena mode

### 2.1 Entering the arena

The main menu shows an **Arena** button. It is only present when there is at least one saved
character. Selecting it opens the Arena Setup screen. Arena Setup has three columns: player
configuration on the left, monster configuration in the middle, and fight settings on the right.

A fight cannot be launched without a selected roster character. The roster dropdown is filtered
to characters whose species matches the currently selected player species, so changing the
player species empties the dropdown until a matching character exists. Arena Setup can create a
new roster character from the current player settings; the character is given an automatically
generated training name and the Warrior class, and starts with no crafting materials.

Leaving the arena is possible at any time through **Quit Fight** (records the fight as abandoned)
or **Back to Setup**.

### 2.2 Fight settings

| Setting | Default | Range | Notes |
|---|---|---|---|
| Seed | Random 0 to 99999, rolled when the screen opens | 0 to 99999 | Drives room generation, monster generation and armour generation |
| Seed Mode | Reuse | Reuse, Increment | Reuse repeats the identical fight; Increment is intended to add 1 per fight |
| Room Size | 20 | 10 to 60 | Square room, size in tiles |

The arena world is generated as a single square room. The generator is locked to one room, one
dungeon, one level, square shapes only, no circles, rectangles or polygons, corridor length
fixed at 10 tiles, corridor width fixed at 1 tile, all junction chances at 0 percent, dead end
chance 100 percent, 1 to 4 doors per room, door width 1 tile, minimum door spacing 3 tiles,
15 percent of doors locked. Player movement speed in the arena is 5 tiles per second.

Monster population in the generated room is driven entirely by the monster count: the spawn
budget is 100000 when the count is above zero and 0 when it is zero, with the count also used as
the per room cap and the per level cap. Corridor monsters are capped at 0.

### 2.3 Player setup

| Setting | Default | Range |
|---|---|---|
| Species | human | human, elf, dwarf, orc, orc_boss, orc_spider |
| Strength | 10 | 1 to 2000 |
| Dexterity | 10 | 1 to 100 |
| Blood Volume | 0 (meaning use the species default) | 0 to 200 |
| Stamina | 100 | 10 to 1000 |
| Weapon archetype | Short Sword | Every entry in the default weapon catalogue |
| Weapon material | mat_iron | mat_iron, mat_steel, mat_bronze, mat_mithril, mat_blacksteel, mat_platinum |

### 2.4 Monster setup

| Setting | Default | Range |
|---|---|---|
| Species | orc | human, elf, dwarf, orc, orc_boss, orc_spider |
| Tier | Normal | Normal, Boss |
| Speed | 3 | 1 to 20 tiles per second |
| Count | 3 | 0 to 100 |
| Strength | 10 | 1 to 100 |
| Dexterity | 10 | 1 to 100 |
| Blood Volume | 0 (species default) | 0 to 200 |
| Stamina | 100 | 10 to 1000 |
| HP Regen | 1 | 0 to 20 |
| Weapon mode | Random | Random, Specific |
| Weapon archetype | Short Sword | Every entry in the default weapon catalogue |
| Weapon material | mat_iron | mat_iron, mat_steel, mat_bronze, mat_mithril, mat_blacksteel, mat_platinum |

A monster count of 0 is a valid solo test: the fight never auto-completes with a victory, so the
designer can hit dummies, test movement, or inspect the room.

### 2.5 Armour setup policy

Both the player and the monster get an identical armour grid. Each row is a body part, each
column is one of three layers. Layers are always applied innermost first in the order
Cloth, Leather, Metal, so a part with all three checked wears three stacked garments.

| Row | Body part | Split left/right |
|---|---|---|
| 1 | Torso | No |
| 2 | Head | No |
| 3 | Hand | Yes |
| 4 | Finger | Yes |
| 5 | Upper Arm | Yes |
| 6 | Lower Arm | Yes |
| 7 | Upper Leg | Yes |
| 8 | Lower Leg | Yes |
| 9 | Foot | Yes |

Rows marked "split" produce two independent entries, side 0 and side 1, so each limb can be
armoured separately. Rows that are not split apply to the single part.

Default selection on opening Arena Setup is **Metal on Torso and Metal on Head only**, for both
the player and the monster. Every other cell starts unchecked.

Three shared material selectors decide what each layer tier is made of. They apply to every body
part at once.

| Layer selector | Default | Available materials |
|---|---|---|
| Cloth | mat_cloth | mat_cloth |
| Leather | mat_leather | mat_leather |
| Metal | mat_iron | mat_iron, mat_steel, mat_bronze, mat_mithril, mat_blacksteel, mat_platinum |

A body part with no layer checked is left bare. If no part anywhere has a layer checked, the
combatant is generated with no armour at all rather than with empty armour items.

Five named armour arrangements exist as reusable presets. They are used by the headless tool and
are available as the starting point for authored content:

| Preset | Torso | Head | Upper arm | Lower arm | Upper leg | Lower leg | Foot |
|---|---|---|---|---|---|---|---|
| None | - | - | - | - | - | - | - |
| Full Plate | Cloth + Leather + Metal | Metal | Leather | Leather | Metal | - | Leather |
| Leather Suit | Cloth + Leather | - | Cloth | Cloth | Cloth + Leather | - | Cloth |
| Cloth Only | Cloth | - | Cloth | Cloth | Cloth | - | Cloth |
| Starter Clothing | Cloth | - | Cloth | Cloth | Cloth | Cloth | Cloth + Leather |

Note that Full Plate, Leather Suit and Cloth Only leave the lower legs completely bare, and only
Full Plate covers the head. None of the five presets covers hands or fingers.

### 2.6 Fight outcomes

The arena checks for an end condition every frame. It ends in one of three ways.

| Trigger | Outcome code | Overlay colour | Character saved | Goes to game over |
|---|---|---|---|---|
| Player dies or drops to zero health | DEFEAT | Orange red | Yes | No |
| Every monster is dead (only when the monster count is above zero) | VICTORY | Gold | Yes | No |
| Quit Fight pressed | ABANDONED | Light grey | No | No |

The arena never routes to the normal game over screen. Instead a centred overlay appears over a
black 70 percent opacity backdrop showing the outcome word at double font scale, a stats line
reading total hits and fight duration in seconds to one decimal, and three buttons: **Fight
Again**, **Back to Setup** and **Main Menu**. The character is saved and item storage flushed to
disk in the background on a defeat or a victory.

While in arena mode the HUD replaces the normal Back button with **Back to Setup** and adds a
**Quit Fight** button to its left. Cell debug overlays are forced off when the fight starts so
the arena view is clean.

### 2.7 Arena fight log

Every arena fight records each resolved hit and writes a JSON file when the result overlay
appears.

| Property | Value |
|---|---|
| Folder | Local application data, under RDF/ArenaLogs |
| File name | arena_{seed}_{yyyyMMdd_HHmmss}.json |
| Top level fields | The full fight configuration, the outcome code, fight duration in seconds, total hit count, and the list of hits |

Each recorded hit carries the fields below. Numeric damage and bleed values are rounded to four
decimal places.

| Field | Meaning |
|---|---|
| Timestamp | Seconds since the fight started |
| Attacker id and name | Who swung |
| Defender id and name | Who was hit |
| Damage after armour | Damage that reached the body |
| Wound severity | Resulting wound grade |
| Penetration depth | How deep the blow reached |
| Is lethal | Whether this blow was fatal |
| Bleed rate change | Change in bleeding, litres per second |
| Hit body part type and name | Where it landed; the organ name is used when an organ was struck |
| Organs hit | List of organs damaged |
| Injury effects | Affected stat, multiplier, special effect, source part, triggering severity |
| Armour parts destroyed | One line per destroyed armour part naming part, item and material |
| Death timers started | Organ name and remaining game seconds |

The fight duration is wall clock time measured by a stopwatch, not game time, so pausing the
game or dropping frames changes it.

## 3. The headless combat simulation

The combat test tool runs a duel that has no world, no movement, and no AI. Two combatants are
created at fixed positions facing each other and take turns swinging.

### 3.1 Fixed arena layout

| Value | Setting |
|---|---|
| Player position | 0.0, 0.0 |
| Player facing | 0 radians (0 degrees) |
| Monster position | 0.0, -1.2 |
| Monster facing | pi radians (180 degrees) |
| Separation | 1.2 tiles (0.6 metres) |
| Depth level | 0 |
| Dungeon index | 0 |
| Weapon reach used for every swing | 5.0 tiles |

Every attack uses the forward swing shape at neutral height aim and neutral posture. The reach
value is fixed and does not vary by weapon, so weapon length never causes a whiff in the headless
simulation.

### 3.2 How a round runs

A round contains at most two actions, always resolved in this order:

1. The player action, if the attack mode includes the player.
2. The monster action, if the attack mode includes the monster.

An action is either a resolved swing or a recorded **skip**. A combatant skips when any of the
following is true, and the reason is recorded verbatim:

| Condition | Recorded reason |
|---|---|
| Dead, or blood loss has passed the lethal threshold | Actor is dead |
| No item in the main hand | No attack source |
| Main hand item is broken or otherwise not usable for melee | Weapon broken or unusable |

Skips still consume an action slot and still advance the clock by the inter-action delay. A skip
is recorded with the outcome type "no target in range".

If the player action ends the fight, the monster action for that round is not taken and the round
is marked terminated. Otherwise the round is marked continued.

### 3.3 Time advancement

Simulated time only moves when an action resolves. There is no per-frame tick.

| Rule | Value |
|---|---|
| Base swing length | 0.25 s profile duration times a 1.45 forward multiplier, giving 0.3625 s |
| Actual swing length | Base swing length divided by the weapon attack speed factor, with the factor floored at 0.1 |
| Minimum swing length | 0.35 s |
| Swing length when attack duration is disabled | Exactly the minimum swing length, 0.35 s |
| Inter-action delay | Added after every action including skips |

Each time advance ticks bleeding and organ death timers for both combatants by the same number of
seconds. Nothing else is simulated: stamina does not regenerate, wounds do not heal, and there is
no movement or repositioning.

### 3.4 Termination conditions

After each action the simulation checks for an end, in this order:

1. Both combatants dead - stops with reason **BothCombatantsDead**.
2. The chosen stop condition, if it is met.
3. Player dead - stops with reason **PlayerDied**.
4. Monster dead - stops with reason **MonsterDied**.
5. Current round has reached the maximum round count - stops with reason **MaxRoundsReached**.

| Reason string | Meaning |
|---|---|
| PlayerDied | The player is dead or has passed lethal blood loss |
| MonsterDied | The monster is dead or has passed lethal blood loss |
| BothCombatantsDead | Both are dead after the same action |
| MaxRoundsReached | The round limit was hit with both alive |
| Cancelled | The operator pressed Stop |
| Unknown | The run had not terminated when the report was built |

The winner is derived separately from the final combatant states rather than from the reason:

| Final state | Winner value |
|---|---|
| Player alive, monster not alive | Player |
| Monster alive, player not alive | Monster |
| Neither alive | Draw |
| Both alive | Ongoing |
| Reason is Cancelled | Cancelled |

### 3.5 Determinism and seeding

A single seed drives everything. From one seed value the tool derives:

| Consumer | Derivation from the scenario seed |
|---|---|
| Combat resolution randomness | The seed directly |
| Monster generation and naming | The seed combined with a fixed mixing value |
| Procedural item generation | The seed directly |
| Armour layer generation | The blueprint armour seed when it is non-zero, otherwise the scenario seed |
| Melee service randomness | The seed directly |

Re-running the same scenario with the same seed reproduces the fight exactly. Changing only the
seed keeps the configuration and re-rolls every random decision, which is the intended way to
gather a sample of outcomes for the same matchup.

The whole service stack is rebuilt from scratch each time a simulation is begun, so no state
leaks between runs.

## 4. The scenario model

A scenario is the complete definition of a headless duel. Every field, its default and its range:

### 4.1 Scenario level fields

| Field | Default | Range or values | Editable in the tool |
|---|---|---|---|
| Name | "Untitled Scenario"; the built-in default scenario is named "Default Duel" | Free text | Yes |
| Notes | Empty | Free text, multi line | Yes |
| Seed | 42 | Any whole number | Yes |
| Max rounds | 20 | 1 to 1000 | Yes |
| Attack mode | Both | Player Only, Monster Only, Both | Yes |
| Stop condition | First Death | Max Rounds, First Death, Both Dead, No Valid Actions | Yes |
| Use attack duration | On | On, Off | No |
| Minimum attack duration | 0.35 seconds | Any positive number | No |
| Inter-action delay | 0.0 seconds | 0 to 60 seconds | Yes |
| Export report on completion | On | On, Off | No |

### 4.2 Player fields

| Field | Default | Range or values | Editable in the tool |
|---|---|---|---|
| Display name | "Test Fighter" | Free text | Yes |
| Species | human | human, orc | Yes |
| Strength | 10 in the tool | 1 to 100 | Yes |
| Dexterity | 10 in the tool | 1 to 100 | Yes |
| Intelligence | 10 in the tool | 1 to 100 | Yes |
| Weapon source | Catalogue | Fixed | No |
| Weapon archetype | Short Sword | Short Sword, Long Sword, Axe, Mace | Yes |
| Weapon material | mat_iron | Every material in the definition set, sorted alphabetically | Yes |
| Armour | Full Plate preset | Fixed | No |

### 4.3 Monster fields

| Field | Default | Range or values | Editable in the tool |
|---|---|---|---|
| Species | orc | human, orc | Yes |
| Tier | Normal | Fixed at Normal | No |
| Strength | 12 | 1 to 100 | Yes |
| Dexterity | 10 | 1 to 100 | Yes |
| Weapon source | Catalogue | Fixed | No |
| Weapon archetype | Short Sword | Short Sword, Long Sword, Axe, Mace | Yes |
| Weapon material | mat_iron | Every material in the definition set, sorted alphabetically | Yes |
| Armour | Leather Suit preset | Fixed | No |
| Simulation tier | Full | Forced | No |
| Starting state | Alive and already activated | Forced | No |

### 4.4 Values forced when a scenario is loaded

Regardless of what is stored in a scenario, the following are overwritten before the fight starts:

| Field | Forced value |
|---|---|
| Player species when blank | human |
| Monster species when blank | orc |
| Positions and facing | The fixed arena layout in section 3.1 |
| Depth level and dungeon index | 0 and 0 |
| Armour mode | Layered arena armour whenever any armour layer is enabled |
| Armour seed when 0 | The scenario seed |
| Weapon source when set to procedural | Changed to catalogue |
| Monster simulation tier | Full |
| Monster state | Alive, already activated |

## 5. Scenario presets

Presets are saved scenarios, independent of fight reports.

| Property | Value |
|---|---|
| Folder | Local application data, under RDF/CombatTestTool/Presets |
| File format | JSON, indented, camel case field names |
| File name | The scenario name lowercased with every non alphanumeric character replaced by an underscore, then ".json" |
| Fallback file name | "scenario.json" when the name is blank |
| Stored fields | Preset name, the UTC save timestamp, and the complete scenario |

Saving a preset with a name that slugs to an existing file overwrites it without warning. There
is no delete action for presets in the tool.

There is one built-in scenario, the **Default Duel**, which is what the tool starts with: seed 42,
20 rounds, both sides attacking, stop on first death, a human "Test Fighter" with an iron short
sword in full plate against a Normal tier orc with strength 12 and dexterity 10 carrying an iron
short sword in a leather suit.

## 6. The report

Every completed run can produce one report. Reports are written as indented JSON with camel case
field names and enumerations written as camel case text.

| Property | Value |
|---|---|
| Folder | Local application data, under RDF/CombatTestTool/Reports |
| File name | {slugged scenario name}_{seed}_{yyyyMMdd_HHmmss}.json |
| Schema version | 1.0 |
| Tool version | 1.0.0 |

### 6.1 Report header

| Field | Contents |
|---|---|
| Schema version | Always "1.0" |
| Tool version | Always "1.0.0" |
| Generated at | UTC timestamp of report creation |
| Scenario | The full scenario, copied verbatim |
| Initial combatants | Two snapshots taken before round 1 |
| Final combatants | Two snapshots taken when the report is built |
| Rounds | The complete round list |
| Summary | The aggregate block described in 6.6 |

### 6.2 Combatant snapshot

Snapshots are taken four times per action (attacker before and after, defender before and after)
plus once at the start and once at the end of the run.

| Field | Contents |
|---|---|
| Side | Player or Monster |
| Display name | Character or monster name |
| Species | Species identifier |
| Strength, Dexterity, Intelligence | Current attribute values |
| Stamina current and maximum | Current and cap |
| Blood ratio | Fraction of blood remaining, 0 to 1 |
| Total bleed rate | Sum of every body part bleed rate, litres per second |
| Is alive | False when dead or when the blood ratio has reached 0 |
| Death cause | Recorded cause of death, absent while alive |
| Weapon summary | Weapon name, or "Unarmed" when nothing is held |
| Weapon condition | Root part durability, 0 to 1 |
| Armour summary | Comma separated list of worn armour with average condition as a percentage, or "None" |
| Wound summary by part | One entry per wounded or severed part, keyed by part type and side index, valued with the wound grade or "Severed" |
| Active death timers | One entry per running organ timer, formatted as organ name and remaining seconds to one decimal |

Undamaged parts are omitted from the wound summary, so an empty wound summary means an untouched
body.

### 6.3 Round record

| Field | Contents |
|---|---|
| Round number | 1 based |
| Simulation time at start | Seconds |
| Simulation time at end | Seconds |
| Continuation state | "Continued" or "Terminated" |
| Actions | Ordered list of action records |

### 6.4 Action record

| Field | Contents |
|---|---|
| Round number | The owning round |
| Action order | 1 for the first action of the round, 2 for the second |
| Actor role | Player or Monster |
| Defender role | Player or Monster |
| Action start time | Simulated seconds |
| Action end time | Simulated seconds |
| Outcome type | The melee strike outcome, see 6.5 |
| Skip reason | Present only when the action was skipped |
| Hit outcome | Present only when the swing produced a resolved outcome |
| Weapon wear | Present whenever the actor held a weapon before swinging |
| Armour impacts | One entry per armour part destroyed by the blow |
| Wound event | Present when the blow landed on a body part |
| Actor before and after | Snapshots |
| Defender before and after | Snapshots |

### 6.5 Outcome, hit, wear, armour and wound blocks

Outcome types recorded per action, and how the summary counts them:

| Outcome type | Counted as hit | Counted as miss |
|---|---|---|
| Damaged | Yes | No |
| Severed | Yes | No |
| Killed | Yes | No |
| Landed no damage | Yes | No |
| Pre-roll miss | No | Yes |
| Strike resolved, no contact | No | Yes |
| No target in range | No | Yes |
| Line of sight blocked | No | Yes |
| Weapon broken | No | No |

Hit outcome block:

| Field | Contents |
|---|---|
| Raw damage | Damage before armour |
| Damage after armour | Damage that reached the body |
| Wound severity | Resulting wound grade |
| Penetration depth | Depth category reached |
| Bleed rate change | Change in litres per second |
| Is lethal | Whether the blow was fatal |
| Hit body part | Part type struck |
| Organs hit | List of organ part types |
| Injury effects | Affected stat, multiplier, special effect, source part, triggering severity |
| Death timers started | Organ name and remaining game seconds |
| Severed | Whether the blow removed the part |

Weapon wear block:

| Field | Contents |
|---|---|
| Condition before | Root part durability before the swing, 0 to 1 |
| Condition after | Root part durability after the swing, 0 to 1 |
| Wear applied | Whether the swing applied wear at all |
| Root spent | Whether wear consumed the last of the root part |
| Became unusable | Whether the weapon can no longer be swung |

Armour impact block, one entry per destroyed armour part:

| Field | Contents |
|---|---|
| Armour item id | Which worn item |
| Armour part id | Which part of that item broke |
| Protected body part | Not populated |
| Material id | Material of the broken part |
| Durability before, loss, after | Not populated |
| Destroyed | Always true, since only destruction events are recorded |
| Exposed body parts | Body parts left uncovered by the break |

Wound event block:

| Field | Contents |
|---|---|
| Body part | Part type struck |
| Applied wound type | The wound grade the blow produced |
| Previous severity | Not populated |
| New severity | The part's wound grade after the blow, or the severed state |
| Severed | True when the part was removed |
| Bleed rate after | Active bleeding on that part, litres per second |

### 6.6 Summary metrics

| Metric | Definition |
|---|---|
| Termination reason | The reason string from section 3.4 |
| Winner state | Player, Monster, Draw, Ongoing or Cancelled |
| Player death round and time | Round number and action end time of the last action where the player stopped being alive |
| Monster death round and time | Same for the monster |
| Total rounds | Number of round records, including a partial final round |
| Total actions | Number of action records across all rounds, including skips |
| Total hits | Actions with a hit outcome type, see 6.5 |
| Total misses | Actions with a miss outcome type, see 6.5 |
| Total severances | Actions whose outcome was Severed or whose hit outcome flagged a severance |
| Total lethal events | Actions whose hit outcome was flagged lethal or whose outcome was Killed |
| Total simulated time | Final simulated clock value in seconds |
| Weapon break summary | One de-duplicated line per weapon break, formatted "{side} weapon broke in round {n}" |
| Armour destruction summary | One de-duplicated line per destroyed armour item |

### 6.7 Working with reports

The tool has four screens. Scenario configures and starts a run. Run steps or completes the
fight, filters the live action log by outcome type, and shows a live status line reading round,
action count, simulated time to one decimal, state and termination reason. Results shows the
summary, a per round action count, the wound list, the weapon condition transitions and the
armour destruction list, plus the complete raw JSON. Reports lists every saved report file
newest first, filters by file name substring, reopens a report into the Results screen, and
deletes files permanently with no confirmation.

Live status readouts per combatant show blood as a whole percentage, bleed to two decimals in
litres per second, stamina rounded to whole numbers, weapon condition as a whole percentage, the
armour list, and the alive flag.

The tool window opens at 1400 by 900 and starts on the Scenario screen.

## 7. How a designer balances combat with these tools

The recommended loop:

1. **Isolate the variable.** Build a scenario that changes exactly one thing from a known
   baseline: one material, one archetype, one attribute, or one armour layer.
2. **Fix the seed and confirm repeatability.** Run the same scenario twice on the same seed and
   confirm the reports are identical. Any difference means something outside the seed is leaking.
3. **Sample across seeds.** Re-run the scenario across a spread of seeds, keeping every other
   field constant. Ten to twenty seeds is enough to see whether an outcome is a coin flip or a
   foregone conclusion.
4. **Read the summary first.** Winner, total rounds, total simulated time, hit count and miss
   count give the shape of the fight in one glance. A fight that ends in two rounds is either
   over-tuned damage or under-tuned armour.
5. **Drill into the action list when the summary looks wrong.** The raw damage versus damage
   after armour pair on each hit isolates whether a problem is in weapon output or in armour
   mitigation. The penetration depth and organ list explain why a fight that looked survivable
   ended instantly.
6. **Watch the wear numbers.** Weapon condition before and after each swing shows how many blows
   a weapon of a given material survives. The armour destruction summary shows which layers are
   free damage sponges and which never break.
7. **Use the attack mode to separate offence from defence.** Player Only measures how long the
   monster survives the player's output with no retaliation. Monster Only measures the reverse.
   Both measures the exchange.
8. **Take it into the in-game arena last.** The headless tool cannot tell you whether a fight
   feels good, only whether the numbers are right. Once the numbers are right, run the same
   matchup in the arena to check pacing, reach and readability with real movement.

Useful things to hold constant while sweeping:

| Sweeping | Hold constant |
|---|---|
| Weapon material | Archetype, both armour sets, both attribute sets, attack mode |
| Armour layers | Both weapons, both attribute sets, seed spread |
| Strength | Everything else, and use Player Only to read raw output |
| Species | Weapons and armour, so the difference is body plan and organ layout |

## Gaps and inconsistencies

### Arena setup values that never reach the fight

The Arena Setup screen writes a complete fight configuration, but almost none of the monster
section is actually used when the fight starts. The room is generated from the seed, the room
size and the monster count only. Monster species, tier, speed, strength, dexterity, blood volume,
stamina, HP regen, weapon mode, weapon archetype, weapon material and the entire monster armour
grid are stored in the configuration, written into the fight log, and then ignored by the spawner,
which generates monsters through the normal dungeon population rules instead. A designer who
tunes the monster column and expects to fight what they configured will fight something else.

The same applies to the entire player column. The roster character enters the fight with whatever
gear it already had; the arena player species, strength, dexterity, blood volume, stamina, weapon
archetype, weapon material and armour grid are not applied to the roster character. The only
part of the player column that has an effect is the species filter on the roster dropdown, and
the "create character" action, which does use the settings.

**Monster HP Regen** appears as a slider from 0 to 20 with a default of 1, but it is not part of
the fight configuration at all and is discarded the moment the fight launches.

### Seed Mode does nothing

Seed Mode offers Reuse and Increment, and the increment rule (add 1) exists, but nothing ever
calls it. **Fight Again** and **Back to Setup** run exactly the same code path: both return to
Arena Setup, which re-rolls a fresh random seed between 0 and 99999 when it opens. So the seed is
neither reused nor incremented; it is randomised. Reuse mode cannot currently be used to replay a
fight.

### Stop condition is effectively always "first death"

The four stop conditions are offered in the tool, but the termination check falls through to an
unconditional "player dead, stop" and "monster dead, stop" after the stop condition switch. That
means:

| Stop condition | Actual behaviour |
|---|---|
| First Death | Works as described |
| Both Dead | Behaves as First Death; the run cannot continue past the first death |
| Max Rounds | Behaves as First Death; the round limit only applies if nobody dies |
| No Valid Actions | Never handled anywhere; behaves as First Death |

A designer cannot currently run a fight past the first fatality, and cannot stop a run because
both sides ran out of usable weapons.

### Report fields that are declared but never filled

| Field | Status |
|---|---|
| Armour impact: protected body part | Always empty. The armour destruction summary line therefore always reads "destroyed on " with nothing after it |
| Armour impact: durability before, durability loss, durability after | Always 0 |
| Wound event: previous severity | Always empty, so wound progression cannot be read from a single action |

Because the armour impact list only records destruction events, non-destructive armour damage is
invisible in the report. There is no way to see that a plate absorbed a blow without breaking.

### Other simulation limitations

- **Weapon reach is fixed at 5 tiles for every swing.** Weapon length has no effect on whether a
  blow connects in the headless simulation, so reach cannot be balanced with this tool.
- **Combatant separation is fixed at 1.2 tiles.** Range bands cannot be tested.
- **Every swing is the forward attack at neutral height and neutral posture.** Side swings,
  whirls, height aiming and posture modifiers are never exercised.
- **The "weapon broken" outcome counts as neither a hit nor a miss**, so hits plus misses does not
  equal total actions whenever a weapon breaks mid fight.
- **Skips are counted in total actions and as misses**, which deflates the apparent hit rate in
  runs where one side is disarmed or dead.
- **Stamina never regenerates and wounds never heal** during a headless run, because only bleeding
  and organ death timers are ticked.
- **The export on completion flag is stored in every scenario and defaults to on, but is never
  read.** Reports are only ever written when the operator presses Export.

### Combat test tool limitations

- The species list is hard coded to **human and orc only**, even though the game has six species
  and the in-game arena offers all six.
- The weapon archetype list is hard coded to **four entries** (Short Sword, Long Sword, Axe, Mace)
  while the in-game arena offers the full weapon catalogue.
- Player armour is hard wired to the Full Plate preset and monster armour to the Leather Suit
  preset. The armour grid exists in the shared rules but the tool has no armour user interface at
  all, so armour cannot be varied without hand editing a preset file.
- Monster tier is hard wired to Normal, so boss tier cannot be tested headlessly.
- Minimum attack duration (0.35 s) and the use-attack-duration switch are not exposed, so the only
  timing control is the inter-action delay.
- **Load preset always loads the last file in the folder listing** rather than offering a choice,
  so a designer with several presets cannot pick between them from inside the tool.
- Presets are written with enumerations stored as **numbers**, while reports are written with
  enumerations stored as **text**. Hand editing a preset therefore requires knowing the numeric
  order of each list.
- Deleting a report is immediate and unconfirmed.
- Reopening a report from the Reports screen loads it into memory but does not navigate to the
  Results screen, so nothing appears to happen until the operator switches screens manually.

### Data inconsistencies

- The default scenario gives the monster strength **12** while the in-game arena defaults monster
  strength to **10**. Two different baselines exist for the same matchup.
- The stock fight configuration defaults the monster count to **3**, but the headless simulation is
  strictly one versus one, so the two tools are not measuring the same encounter shape.
- Blood volume of **0** means "use the species default" in the arena, but the field is presented as
  a slider starting at 0 with no indication that 0 is a sentinel rather than a value.
- Fight duration in the arena log is real elapsed wall clock time, whereas total simulated time in
  a headless report is derived from swing lengths. The two numbers are not comparable.
