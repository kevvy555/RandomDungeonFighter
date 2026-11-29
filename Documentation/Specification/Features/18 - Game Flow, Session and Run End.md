# Game Flow, Session and Run End

This document describes how a player moves through the game from launching the executable to playing, dying or winning, and returning to the menu. It covers the screen graph, the two run modes, the three traversal modes, the ordered start-up sequence that builds a world, the game clock, pausing, the run-end rules, and what survives between runs. All numbers are the values the game currently uses.

## 1. Screen flow graph

### 1.1 Screens

The game recognises twelve named screens. Not all of them are reachable from every other screen.

| Screen | Purpose | Reached from |
| --- | --- | --- |
| Main Menu | Root hub, shown on launch | Launch, and from almost every "back" action |
| Character Selection | Create, edit, delete and pick the current character | Main Menu |
| Multiplayer Lobby | Host or join a networked session | Main Menu |
| Dungeon Generation | World and dungeon seed and size setup before play | Main Menu (New Single Player), Character Selection |
| Dungeon | The playable world | Dungeon Generation, Continue |
| Crafting Hub | Root of the crafting screens | Main Menu, Dungeon |
| Part Library | Browse authored parts | Crafting Hub |
| Assembly Canvas | Build items from parts | Crafting Hub |
| Template Browser | Browse item templates | Crafting Hub |
| Part Authoring | Author a new part | Crafting Hub |
| Forge | Smelting and refining | Crafting Hub |
| Settings | Audio, graphics and gameplay options | Main Menu |

Three further screens exist as playable states but are not part of the named screen list: the Arena Setup screen, the Game Over screen, and the Pause / Save screen.

### 1.2 Main Menu entries

The Main Menu always shows the following buttons, in this order. "Continue" is only shown when a save exists.

| Order | Button | Condition | Result |
| --- | --- | --- | --- |
| 1 | Continue | A save bundle or a legacy save file exists | Loads the saved world and jumps straight into the Dungeon |
| 2 | New Single Player Game | Always | Dungeon Generation |
| 3 | New Multiplayer Game | Always | Multiplayer Lobby |
| 4 | Create/Select Character | Always | Character Selection |
| 5 | Settings | Always | Settings |
| 6 | Control Testing | Always | Control test harness |
| 7 | Graphics tester | Always | Particle and graphics test harness |
| 8 | Arena | Always | Arena Setup |
| 9 | Quit | Always | Exits the application |

### 1.3 Transitions

| From | Action | To | Notes |
| --- | --- | --- | --- |
| Launch | - | Main Menu | Settings are loaded from disk first |
| Main Menu | New Single Player | Dungeon Generation | Only proceeds if a current character is set; the return screen is remembered as Main Menu |
| Character Selection | Start | Dungeon Generation | Return screen remembered as Character Selection |
| Dungeon Generation | Generate / Start | Dungeon | The chosen character is remembered for the whole run |
| Dungeon Generation | Back | Main Menu or Character Selection | Whichever screen was recorded on entry |
| Dungeon | Escape | Pause / Save | Gameplay screen stays loaded conceptually but is replaced |
| Pause / Save | Back to Game | Dungeon | Re-enters with the same character |
| Pause / Save | Quit | Main Menu | No automatic save |
| Dungeon | Open Crafting | Crafting Hub | Returns to the Dungeon with the same character |
| Dungeon | Back to Lobby | Dungeon Generation | If no character was recorded, falls back to the recorded return screen |
| Dungeon | Player death (campaign) | Game Over | See section 6 |
| Game Over | Return to Menu, Enter or Escape | Main Menu | |
| Crafting Hub | Back | Main Menu | |
| Part Library, Assembly Canvas, Template Browser, Part Authoring, Forge | Back | Crafting Hub | |
| Settings | Back | Main Menu | |
| Arena Setup | Start Fight | Dungeon (arena mode) | |
| Dungeon (arena) | Fight ends | Result overlay on top of the Dungeon | See section 6.2 |

## 2. Run modes

A run is either a Campaign run or an Arena run. The mode is fixed when the session is created and never changes during play.

| Property | Campaign | Arena |
| --- | --- | --- |
| Entered from | New Single Player, Continue | Arena screen on the Main Menu |
| World | Full generated solar system with dungeons | Same world generator, used as a fight box |
| Character | A roster character, permanently affected | A roster character, restored after the fight |
| Victory condition | Complete a dungeon objective | Kill every spawned monster |
| Defeat behaviour | Game Over screen, character marked dead | Result overlay, character saved and kept |
| Abandon | Back to Lobby | "Quit Fight" button |
| Combat logging | Off | On, exported as a JSON file when the fight ends |
| Debug cell overlay | Player controlled | Forced off on entry |

In Arena mode the bottom-right button row is rebuilt: "Back to Lobby" is relabelled "Back to Setup" (180 x 40 pixels) and a "Quit Fight" button (180 x 40 pixels, 12 pixel left gap before the Back button) is inserted to its left.

## 3. Traversal modes

Within a single run the player is always in exactly one of three traversal modes. Switching is driven by player position and player action, not by a menu.

| Mode | What it means | HUD "Mode" label |
| --- | --- | --- |
| Space | The player is outside any celestial body | "Space" |
| Surface | The player is walking on the curved outer shell of a celestial body | "Surface" |
| Underground | The player is inside a body, in the excavated dungeon volume | Body name |

### 3.1 Surface to underground

| Rule | Value |
| --- | --- |
| Entry requires surface mode | Yes |
| Entry requires an existing excavation on the body | Yes, the body must have at least 1 dug tile |
| Collision radius used at the moment of entry | 0.5 tiles |
| Collision radius used once inside a tunnel | 0.35 tiles |
| Tiles dug inward on the first entry step | 1 |

On entry the game records the exact surface angles (theta and phi, both wrapped and unwrapped), the segment the player stood on, the centre tile coordinates, the depth sign and the vertical slice. This snapshot is what makes the return trip land the player back where they started.

If the player has not chosen a specific surface entrance, the game picks the nearest recorded surface entry point on that body.

### 3.2 Underground to surface

Leaving underground recovers the spherical angles from the player's current world position and the entry snapshot, then places the player back on the shell.

| Rule | Value |
| --- | --- |
| Angular step used to convert tiles to angle | 1 / (segment size in tiles x sphere radius) |
| Re-entry distance guard | 0.3 (prevents immediately falling back into the hole) |

### 3.3 Space and altitude

In space the player can change vertical position freely. Both surface altitude and space Z are adjusted in tiles per input step; there is no hard floor or ceiling other than the body surfaces themselves.

## 4. Game start pipeline

Starting a new game runs a fixed thirteen-step sequence. Steps run in order and each depends on the previous ones. From the player's point of view this is the loading period between pressing Start and seeing the world.

| Step | What happens | Player-visible effect |
| --- | --- | --- |
| 1 | All persisted items are loaded | Crafted gear and stored materials become available |
| 2 | The chosen character is loaded and made current | The player's body, stats and equipment exist |
| 3 | The spatial grid is created from the run seed and segment size | The world's addressing scheme exists |
| 4 | Celestial body shapes are built from the seed, the body name, and the minimum and maximum planet sizes | The set of planets is fixed |
| 5 | Galaxy, solar system and one region per celestial body are created, each with a derived seed | Named places exist and are deterministic per seed |
| 6 | Content providers are registered: rock for celestial bodies (walkable), empty space for the galaxy | Determines what raw terrain each region produces |
| 7 | The origin segment is activated | The starting chunk exists |
| 8 | Every spherical body is run through the dungeon generator, producing its excavation state | Dungeons exist inside every planet |
| 9 | Dungeon scenarios (objectives, bosses) are built for every body that produced at least one dungeon | Objectives exist |
| 10 | The neighbouring segments around the spawn segment are preloaded | No stutter on the first steps |
| 11 | The spawn segment content is loaded | Terrain, tilemap and layers are ready |
| 12 | The player is placed at the centre of the origin segment, at local height 0 | Spawn position is the exact middle of the first segment (segment size / 2 + 0.5 on both axes) |
| 13 | The session is assembled from the run mode, the map, the tile layers, the excavation states and the scenarios | Play begins |

## 5. The game clock

### 5.1 Rate and units

| Property | Value |
| --- | --- |
| Default time multiplier | 10.0 game seconds per real second |
| One game day | 86 400 game seconds |
| One game month | 30 game days |
| One tile | 0.5 metres |
| Real seconds per game day at default rate | 8 640 (2 hours 24 minutes) |

The clock only advances while the Dungeon screen is running. Menus, crafting, the Pause screen and the Game Over screen do not advance it. The clock's accumulated total is saved and restored with the run.

### 5.2 What the clock drives

| System | Dependency on the clock |
| --- | --- |
| Corpse decay | Fresh to Rotten after 3 game days, Rotten to Skeleton after a further 60 game days. Disabled by default (corpses do not rot unless enabled) |
| Scrap cleanup | Scrap objects are removed 86 400 game seconds after creation |
| Organ death timers | Countdowns from destroyed vital organs tick in game seconds |
| Dungeon completion records | Completion day is recorded as total game seconds divided by 86 400 |

### 5.3 Pausing

There are two separate ideas of pause and only one of them is wired up.

| Pause type | Status |
| --- | --- |
| Screen pause | Opening the Pause / Save screen replaces the Dungeon screen, so the clock, monsters, particles and bleeding all stop advancing |
| Clock pause flag | A pause flag exists on the clock and stops the clock when set, but nothing in the game ever sets it |
| Organ timer pause | Individual death timers can be paused and resumed and this state is saved, but no gameplay path pauses them |

## 6. Run end

A run ends on one of four triggers. Each run mode answers each trigger differently.

### 6.1 Triggers

| Trigger | Meaning |
| --- | --- |
| Player Defeated | The player character's health reached zero, or bleeding killed them |
| All Monsters Defeated | Every spawned monster is dead |
| Fight Abandoned | The player pressed Quit Fight |
| Objective Complete | A dungeon objective finished |

### 6.2 Campaign responses

| Trigger | Intercepts normal flow | Saves character | Shows result overlay | Goes to Game Over | Result text |
| --- | --- | --- | --- | --- | --- |
| Player Defeated | Yes | Yes | No | Yes | - |
| All Monsters Defeated | No | No | No | No | - |
| Fight Abandoned | No | No | No | No | - |
| Objective Complete | No | No | No | No | - |

On campaign death the character is written to disk in its dead state, cleared as the current character, and the Game Over screen is shown. The Game Over screen uses a very dark red background (RGB 20, 0, 0), a "YOU DIED" heading in dark red with an 80/0/0 shadow offset 3 pixels, the subtitle "Your journey has ended...", 40 pixels of padding under the heading and 60 pixels under the subtitle, and a single 300 x 60 pixel "Return to Menu" button. Pressing Enter or Escape does the same thing as the button.

This is permadeath: the dead character stays in the roster, is drawn in dark red with a "[DEAD]" tag in the character list, and cannot be set as the current character again.

### 6.3 Arena responses

| Trigger | Intercepts normal flow | Saves character | Shows result overlay | Goes to Game Over | Result text |
| --- | --- | --- | --- | --- | --- |
| Player Defeated | Yes | Yes | Yes | No | DEFEAT |
| All Monsters Defeated | Yes | Yes | Yes | No | VICTORY |
| Fight Abandoned | Yes | No | Yes | No | ABANDONED |
| Objective Complete | No | No | No | No | - |

Arena victory is only checked when at least one monster was spawned. A solo test fight with zero monsters never auto-wins.

The arena result overlay is a full-screen black panel at 180 of 255 alpha, with:

| Element | Value |
| --- | --- |
| Result label | The outcome text at 2x font scale; gold for VICTORY, light grey for ABANDONED, orange-red otherwise |
| Statistics line | Hit count and fight duration in seconds to one decimal place, separated by a vertical bar, light grey, 8 pixels below the result |
| Button row | 20 pixels below the statistics line |
| Fight Again | 250 pixels minimum width, 20 pixel right gap |
| Back to Setup | 250 pixels minimum width, 20 pixel right gap |
| Main Menu | 200 pixels minimum width |

When the overlay appears the combat log stops and is exported to a JSON file named from the arena seed.

### 6.4 Objective completion

Completing a dungeon objective does not end the run. It shows a centred "Dungeon Completed!" banner at 3x scale for 5 seconds, fully opaque for the first 3 seconds and fading linearly over the last 2 seconds, and writes a completion record onto the character containing the dungeon name, the completion timestamp, the difficulty (1 to 10), the boss name and the boss strength (the sum of Strength, Dexterity and Intelligence).

Objective rows in the underground objectives panel display one of four states: "Not Started", "In Progress", "Completed", "Unknown".

## 7. Returning to the menu

| Path | Saves first | Where the character ends up |
| --- | --- | --- |
| Pause screen, Save Game then Quit | Yes, explicit | Preserved with all progress |
| Pause screen, Quit without saving | No | Reverts to the last saved state |
| Dungeon, Back to Lobby | No | Reverts to the last saved state |
| Campaign death | Yes, automatic | Preserved as dead |
| Arena defeat or victory | Yes, automatic (character plus item flush) | Preserved and still selectable |
| Arena abandon | No | Reverts to the last saved state |

## 8. What persists between runs

| Data | Persists | Notes |
| --- | --- | --- |
| Character roster | Yes | Includes dead characters |
| Character stats, injuries, blood, equipment | Yes, per character | Saved on explicit save and on run end |
| Item instances and materials | Yes, global | Flushed to disk before the character is written |
| Crafting definitions | Yes, global | Re-seeded if the stored copy looks stale |
| Completed dungeon records | Yes, per character | Name, date, difficulty, boss name, boss strength |
| World excavation, monsters, corpses, dropped items, doors | Yes, one world at a time | Overwritten by the next save |
| Total elapsed game time | Yes | Restored on load |
| Settings | Yes, global | See document 19 |
| Arena results and combat logs | Exported as files only | Not shown in-game after the overlay closes |
| Dungeon Generation screen choices | No | Re-entered each run |

## Gaps and inconsistencies

- The clock's pause flag is implemented and tested but never set by gameplay. There is no way to freeze time without leaving the Dungeon screen.
- Organ death timers can be paused and resumed and the paused state is saved, but no gameplay path ever pauses them.
- The Objective Complete trigger exists and both run-end rule sets handle it, but nothing ever fires it as a run-end trigger. Objective completion is handled entirely by the banner and record-keeping path instead, so the run-end rules for that trigger are unreachable.
- There is a routine that revives a character after a training fight (clears the dead flag and clamps health to at least 1) that is only referenced by its unit test. The arena path saves the character as-is instead, so an arena defeat leaves the character dead in the roster despite the arena being described as non-permanent.
- The named screen list has no entry for the Arena Setup screen, the Game Over screen or the Pause / Save screen, so those three are outside the tracked screen state.
- "Back to Lobby" from the Dungeon returns to the Dungeon Generation screen, not to a lobby. The label does not match the destination.
- The multiplayer lobby is reachable from the Main Menu but there is no transition defined from it into a running session.
- The clock only advances inside the Dungeon screen because it is ticked by the combat system. If the combat system is not built for a scene, that scene silently gets a fresh zeroed clock instead of the shared one.
- Corpse rotting is off by default, so the 3 game day and 60 game day decay thresholds never trigger in a default game.
- Scrap cleanup is documented as "one game-day at multiplier 1x" but the default multiplier is 10, so scrap actually disappears after 8 640 real seconds of dungeon time, not 86 400.
