# Save, Load and Settings

This document describes what the game remembers, when it remembers it, how a saved game is recovered, and every option a player can change. Saving is deliberately manual and there is exactly one world slot, so the rules below matter to the player. Settings are stored per player alongside their characters and items, not per world, so they survive every run.

## 1. What is saved

A save is not a single blob. It is four separate stores that are written at different moments.

| Store | Scope | Written when |
| --- | --- | --- |
| Item store | Global, shared by all characters | Any explicit save, and after an arena fight |
| Character roster | Global, one record per character | Any explicit save, on campaign death, and after an arena fight |
| Crafting definitions | Global | Any explicit save |
| World and session state | One world at a time | Any explicit save |

### 1.1 Session state

| Saved | Detail |
| --- | --- |
| Character identity | Which roster character this world belongs to |
| Run configuration | The full generation configuration used to build the world, stored verbatim |
| Total elapsed game time | In game seconds |
| Planet size range | Minimum and maximum radius used at generation |
| Spatial grid | Master seed, segment size in tiles, and the whole region tree (galaxy, solar system, bodies) with each region's name, type, derived seed, bounding box and sphere shape |
| Player position | Segment X, Y, Z plus the local offset inside that segment |
| Traversal state | Surface, underground and space flags, current vertical slice, sphere angles (wrapped and unwrapped), surface altitude, surface collision radius, the full dig-entry snapshot (angles, segment, centre tile, depth sign, inward tiles dug, vertical slice), surface fractional offsets, and space position and velocity |
| Dungeon scenarios | Per dungeon: body, index, name, theme, difficulty, objective type, objective state, target room, target monster, display text, completion flag, boss spawned flag, boss name, boss strength, and the role of every room |

### 1.2 World state

Stored once per celestial body:

| Saved | Detail |
| --- | --- |
| Excavation geometry | Every dug voxel |
| Structures and metadata | Placed structural data and per-voxel metadata |
| Material profile | The body's material composition |
| Living monsters | Full instance state |
| Dead monsters and corpses | Full instance state including decay stage |
| Dropped items | Position and item reference |
| Doors | State, and the per-level door configuration |
| Resource chunks | Mined and dropped material lumps |
| Placed objects | Including severed limbs that landed |
| Partial voxel damage | Half-mined tiles keep their remaining durability |
| Dungeon layout | Levels, rooms, corridors, junctions, doors, surface entries, dungeon summaries, allocated segments, and the total voxels dug |

### 1.3 Character state

Each character record carries its own body: body parts, wounds, blood volume, worn items per body part, active organ death timers (including whether each timer was paused), the dead flag, attributes, and the list of completed dungeon records.

### 1.4 What is not saved

| Not saved | Consequence |
| --- | --- |
| Blood pools, blood drips and hit bursts | All gore effects vanish on load |
| Floating combat text | Lost |
| In-flight severed limbs | Only limbs that have already landed are kept, as placed objects |
| Particle emitters | Rebuilt from creature state on load |
| Camera position and zoom level | Reset to the default tile size |
| HUD toggles and debug overlays | Reset |
| Debug log contents | Lost |
| The Dungeon Generation screen's chosen values | Lost, though the run configuration itself is kept |
| Arena fights | Arena runs never write world state; only the character and items are saved |
| Combat logs | Exported as separate files, never reloaded |

## 2. Save slots

There is exactly one world slot. Saving overwrites the previous world. There is no slot picker, no naming, no timestamps shown to the player, and no way to keep two worlds at once.

The character roster is separate from the world slot and holds as many characters as the player creates. Starting a new game with a different character overwrites the single world slot but leaves every character intact.

## 3. Autosave versus manual save

| Event | Saves | What |
| --- | --- | --- |
| Pause screen, "Save Game" | Yes | Everything (items, character, definitions, world) |
| Campaign death | Yes | Character only |
| Arena fight resolved as victory or defeat | Yes | Character, then a full item flush |
| Arena fight abandoned | No | Nothing |
| Quitting from the Pause screen | No | Nothing |
| Back to Lobby from the Dungeon | No | Nothing |
| Closing the window | No | Nothing |
| Entering or leaving a dungeon | No | Nothing |
| Changing floors, mining, crafting, looting | No | Nothing |

There is no periodic autosave and no save-on-exit. All world progress since the last manual save is lost when the player quits.

### 3.1 Save order and failure isolation

A save runs in a fixed order so that references stay valid:

| Order | Step | On failure |
| --- | --- | --- |
| 1 | Flush all items to disk | Recorded as an error, the save continues |
| 2 | Write the current character | Recorded as an error, the save continues |
| 3 | Write crafting definitions if any are loaded | Recorded as an error, the save continues |
| 4 | Write the world and session state | Recorded as an error, the save continues |

The save reports success only if all four steps produced no errors. The Pause screen shows "Game Saved!" in green (RGB 50, 205, 50) or "Save Failed!" in red (RGB 255, 80, 80) at 3x font scale, 30 pixels below the button column.

### 3.2 Crash safety

World and session data are written to temporary files first, then moved into place, and only then is a small pointer record written that names the two files, records a new generation identifier, the creation time, and the exact byte length of each file. Because the pointer is written last, a crash part-way through a save can never make a half-written world look like the current one.

## 4. The Continue flow

"Continue" appears on the Main Menu when either a modern two-file save or an older single-file save is present. Pressing it resolves in this order:

| Order | Attempt | Outcome |
| --- | --- | --- |
| 1 | Load the two-file save and verify it against the pointer record | Success: load the world, restore the elapsed game time, enter the Dungeon |
| 2 | If the pointer record is missing or does not match, but both world files exist, load the pair anyway | Success: load with a warning logged |
| 3 | If no two-file save exists at all, load the older single-file save | Success: load the world and restore elapsed game time |
| 4 | Nothing loadable | Nothing happens; the player stays on the Main Menu |

Verification compares the recorded byte lengths of both files against what is actually on disk. If they disagree the pointer is treated as invalid.

Once a two-file save is written, any older single-file save is renamed out of the way so it cannot be picked up again.

## 5. Versioning and migration

| Property | Status |
| --- | --- |
| Version number in the save | None |
| Schema hash or compatibility check | None |
| Migration between formats | Only the one-file to two-file transition, and only in the read direction |
| Behaviour when the format changes | Fields that no longer exist are ignored; new fields deserialise to their type default |

The one automated repair is window size: if the stored window width or height is below 640 x 360, both are reset to 1920 x 1000.

## 6. Load failure handling

| Failure | What the player sees |
| --- | --- |
| No save at all | The Continue button is not shown |
| Pointer record invalid but both world files present | The game loads anyway |
| One of the two world files missing | Continue does nothing; the player stays on the Main Menu |
| Both world files unreadable | Continue does nothing |
| Corrupt content inside a world file | The load throws and is swallowed; the player stays on the Main Menu with no message |
| Settings file missing | A fresh settings record is written with all defaults |
| Settings file corrupt | Defaults are used |
| Item or character file missing | Treated as an empty collection |

There is no error dialog, no "save corrupted" message and no backup restore offered at any point.

## 7. Settings

Settings are stored once per player, next to that player's characters and items. They are read at launch and written when changed. They are not part of a world save, so they carry across every run and every character.

### 7.1 Audio

| Setting | Type | Range | Default | Effect |
| --- | --- | --- | --- | --- |
| Master Volume | Decimal | 0.0 to 1.0, slider steps of 0.1 | 0.8 | Multiplies every sound |
| Music Volume | Decimal | 0.0 to 1.0, slider steps of 0.1 | 0.7 | No effect; no music is played |
| Effects Volume | Decimal | 0.0 to 1.0, slider steps of 0.1 | 0.8 | Multiplies all sound effects, on top of Master |
| Mute Audio | On or off | - | Off | Silences all output regardless of the volume values |

The final volume of any sound effect is its own distance-based volume multiplied by Master multiplied by Effects. Anything at or below 0.001 is not played at all.

### 7.2 Graphics and display

| Setting | Type | Range | Default | Effect |
| --- | --- | --- | --- | --- |
| Full Screen | On or off | - | On | Borderless fullscreen when on |
| Resolution | Choice | 1280x720, 1366x768, 1600x900, 1920x1000, 1920x1080, 2560x1340, 2560x1440, 3840x2160 | 1920x1000 | Windowed client size; applied only when Apply is pressed, and ignored while fullscreen |
| Window Width | Whole number | 640 or more | 1920 | Remembers the last windowed width |
| Window Height | Whole number | 360 or more | 1000 | Remembers the last windowed height |
| V-Sync | On or off | - | On | Shown in the menu but not connected to anything |

### 7.3 Gameplay

| Setting | Type | Range | Default | Effect |
| --- | --- | --- | --- | --- |
| Dungeon Tile Size | Whole number | 1.2 to 200 in play, stored value 40 | 40 | Starting zoom, in pixels per tile |
| Dungeon Zoom Multiplier | Decimal | Unbounded | 1.35 | Scales the tile size used for the dungeon view |
| Dungeon Scroll Margin | Whole number, pixels | Unbounded | 480 | Distance from the screen edge at which the camera starts following |
| Player Speed Per Second | Decimal | Unbounded | 0.35 | Base movement rate |
| Game Time Multiplier | Decimal | Unbounded | 10.0 | Game seconds elapsed per real second |
| Scrap Cleanup | Decimal, game seconds | Unbounded | 86 400 | How long dropped scrap survives before it is removed |
| Corpses Can Rot | On or off | - | Off | Master switch for corpse decay |
| Fresh to Rotten | Decimal, game days | Unbounded | 3.0 | Time from death to the Rotten stage |
| Rotten to Skeleton | Decimal, game days | Unbounded | 60.0 | Time from Rotten to Skeleton |
| Environment Affects Decay | On or off | - | Off | Reserved; no effect |
| Difficulty | Choice | Easy, Normal, Hard, Hardcore | Normal | Shown in the menu but not connected to anything |
| Show Tooltips | On or off | - | On | Shown in the menu but not connected to anything |

### 7.4 Debug

Debug options are not in the Settings screen. They are toggled live from the in-game HUD and are never persisted.

| Toggle | Default | Effect |
| --- | --- | --- |
| Info log messages | On | Shows information lines in the debug log panel (50 lines) |
| Warning log messages | Off | Shows warnings |
| Error log messages | Off | Shows errors |
| Cell Debug | Off, and forced off in arena mode | Draws per-tile durability numbers |
| Debug view layer | -1 (off) | Renders a single chosen depth layer in isolation, changed with Layer Up and Layer Down |
| Walk tuning: reference speed | 9.0 | Slider from 1 to 20 in steps of 0.1; the walk speed the walk cycle was authored for |
| Walk tuning: stride amplitude | 0.12 | Slider from 0 to 1 in steps of 0.01 |
| Walk tuning: bob amplitude | 0.018 | Slider from 0 to 1 in steps of 0.01 |
| Debug camera | Off | Free camera at 15 tiles per second |

## Gaps and inconsistencies

- Two different settings records exist. The one used by the game has audio, window, time, corpse and scrap fields; the one in the persistence layer has only tile size, fullscreen, player speed, scroll margin and zoom multiplier. A round-trip through the smaller record silently drops every audio and time setting.
- Music Volume is a fully wired slider that is saved, loaded and clamped, but no music track is ever played. Changing it does nothing.
- V-Sync, Difficulty and Show Tooltips are drawn in the Settings screen with hard-coded values (on, Normal, on). They have no backing setting, are not saved, and changing them does nothing.
- The Settings screen has no Apply behaviour for anything except resolution. Volume and fullscreen changes take effect immediately, which is inconsistent with the presence of an Apply button.
- The fullscreen default in the stored settings is on, but the Settings screen defaults its fullscreen checkbox to off when no value is supplied.
- There is no save versioning of any kind, so a future change to the world format will silently produce a partially empty world rather than refusing to load.
- A load failure produces no player-visible message at all. Pressing Continue on a corrupt save simply does nothing.
- Scrap cleanup is documented as one game-day at a 1x multiplier, but the shipped multiplier is 10x, so the effective lifetime is one tenth of what the comment implies.
- Corpse rotting is off by default, so the Fresh to Rotten and Rotten to Skeleton values never apply in a default game.
- Environment Affects Decay is declared and saved but has no implementation.
- Blood pools, drips and bursts are never saved, so a heavily fought room looks clean after a reload even though the corpses and severed limbs are still there.
- There is only one world slot and no confirmation prompt, so saving in a new run permanently destroys the previous run's world.
