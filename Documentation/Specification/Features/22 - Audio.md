# Audio

This document lists every sound the game can make, what makes it happen, which files it can pick from, how loud it plays, how it fades with distance, and how the volume controls combine. The audio set is small and deliberate: ten events, twenty-eight sound files, no music, no ambience, and no reverb or occlusion.

## 1. Sound events

There are exactly ten sound events. Each event owns a small set of interchangeable recordings and the game picks one at random every time the event fires.

| Event | Trigger | Positional | Variants |
| --- | --- | --- | --- |
| Door Open | The player interacts with a closed or opening door | Yes, at the door centre | 2 |
| Door Close | The player interacts with an open door | Yes, at the door centre | 2 |
| Player Swing | The player starts any melee or mining swing | No, always centred | 3 |
| Player Damage | A monster's strike lands on the player and deals damage, severs a part, or kills | Yes, at the impact point | 3 |
| Player Footstep | The player has moved 0.55 tiles since the last step, or the walk clip fires a footstep event | No, always centred | 3 |
| Monster Swing | A monster begins an attack, or a monster's swing clip reaches its impact event | Yes, at the monster | 3 |
| Monster Damage | The player's strike lands on a monster and deals damage, severs a part, or kills | Yes, at the impact point | 3 |
| Monster Footstep | A monster has moved 0.55 tiles since its last step, or its walk clip fires a footstep event | Yes, at the monster | 3 |
| Weapon Hit | Any strike that makes contact, including a blocked hit that deals no damage, a door being struck, and a mining swing that removes material | Mostly yes; the mining path plays it centred | 3 |
| Weapon Miss | Any strike that makes no contact, and a mining swing that removes nothing | Mostly yes; the mining path plays it centred | 3 |

### 1.1 Trigger detail

| Situation | Sounds played, in order |
| --- | --- |
| Player attacks and pre-roll misses | Weapon Miss |
| Player attacks and the strike resolves with no contact | Weapon Miss |
| Player attacks and the strike lands but deals no damage | Weapon Hit |
| Player attacks and damages, severs, or kills | Weapon Hit, then Monster Damage |
| Player attack is blocked by line of sight, has no target in range, or the weapon is broken | Nothing |
| Monster attacks and misses | Weapon Miss |
| Monster attack lands but deals no damage | Weapon Hit |
| Monster attack damages, severs, or kills the player | Weapon Hit, then Player Damage |
| Player swing animation starts | Player Swing |
| Player swing animation reaches impact | Weapon Hit |
| Monster swing animation reaches impact | Monster Swing |
| Mining swing starts | Player Swing |
| Mining swing removes no material | Player Swing, then Weapon Miss |
| Mining swing removes material | Player Swing, then Weapon Hit |
| Door interacted with while closed or opening | Door Open |
| Door interacted with while open | Door Close |
| Door struck by a weapon | Weapon Hit |
| Player walks | Player Footstep |
| Monster walks | Monster Footstep |

Note that a landed player attack plays Weapon Hit twice within a single swing: once from the animation impact event and once from the combat resolution. The group cooldown described in section 4 usually suppresses the second one.

## 2. Audio files

All twenty-eight files are used and each belongs to exactly one event.

| File | Event |
| --- | --- |
| 05_door_open_1.wav | Door Open |
| 05_door_open_2.wav | Door Open |
| 06_door_close_1.wav | Door Close |
| 06_door_close_2.wav | Door Close |
| 07_human_atk_sword_1.wav | Player Swing |
| 07_human_atk_sword_2.wav | Player Swing |
| 07_human_atk_sword_3.wav | Player Swing |
| 11_human_damage_1.wav | Player Damage |
| 11_human_damage_2.wav | Player Damage |
| 11_human_damage_3.wav | Player Damage |
| 16_human_walk_stone_1.wav | Player Footstep |
| 16_human_walk_stone_2.wav | Player Footstep |
| 16_human_walk_stone_3.wav | Player Footstep |
| 17_orc_atk_sword_1.wav | Monster Swing |
| 17_orc_atk_sword_2.wav | Monster Swing |
| 17_orc_atk_sword_3.wav | Monster Swing |
| 21_orc_damage_1.wav | Monster Damage |
| 21_orc_damage_2.wav | Monster Damage |
| 21_orc_damage_3.wav | Monster Damage |
| 25_orc_walk_stone_1.wav | Monster Footstep |
| 25_orc_walk_stone_2.wav | Monster Footstep |
| 25_orc_walk_stone_3.wav | Monster Footstep |
| 26_sword_hit_1.wav | Weapon Hit |
| 26_sword_hit_2.wav | Weapon Hit |
| 26_sword_hit_3.wav | Weapon Hit |
| 27_sword_miss_1.wav | Weapon Miss |
| 27_sword_miss_2.wav | Weapon Miss |
| 27_sword_miss_3.wav | Weapon Miss |

| Summary | Count |
| --- | --- |
| Total files | 28 |
| Events with 2 variants | 2 (Door Open, Door Close) |
| Events with 3 variants | 8 (all others) |
| Unused files | 0 |

## 3. Variant selection

| Rule | Behaviour |
| --- | --- |
| Selection | Uniform random across the loaded variants for that event |
| Repeat prevention | None; the same file can play twice in a row |
| Probability of a repeat | 50 percent for a 2-variant event, 33.3 percent for a 3-variant event |
| Pitch variation | None; every sound plays at its recorded pitch |
| Missing files | Skipped at load with a warning; the event uses whichever variants did load |
| All variants missing | The event is silently ignored for the rest of the session |

Because footsteps are the most frequent event and only have three variants, the audible repetition rate on footsteps is high by design.

## 4. Volume, panning and distance

### 4.1 Non-positional sounds

Sounds played without a position use a distance volume of 1.0 and a pan of 0.0 (dead centre). Player Swing and Player Footstep always use this path, as do Weapon Hit and Weapon Miss when they come from the mining system.

### 4.2 Positional sounds

Positional sounds are compared against the listener, which is placed at the player's absolute world position and updated once per frame.

| Rule | Value |
| --- | --- |
| Maximum audible distance | 12 tiles (6 metres) |
| Falloff shape | Linear |
| Volume at distance d | 1 minus (d divided by 12) |
| Volume at 0 tiles | 1.00 |
| Volume at 3 tiles | 0.75 |
| Volume at 6 tiles | 0.50 |
| Volume at 9 tiles | 0.25 |
| Volume at 12 tiles or more | Not played at all |
| Pan | Horizontal offset divided by 6 tiles, clamped to -1 (full left) and +1 (full right) |
| Pan at 6 tiles to the right or more | +1.0 |
| Pan at 6 tiles to the left or more | -1.0 |

Only the horizontal axis affects panning. Vertical offset affects volume but not stereo placement. Depth level and dungeon index are not considered, so a sound made on a different floor within 12 tiles horizontally is still heard at full attenuated volume.

### 4.3 Distance culling

Anything at or beyond 12 tiles is discarded before any mixing happens. Additionally, any sound whose final combined volume falls to 0.001 or below is discarded. With the default volume settings (0.8 master and 0.8 effects, giving a 0.64 ceiling) that second threshold is reached at roughly 11.98 tiles, so in practice the 12 tile cutoff is what matters.

### 4.4 Group cooldown

Each event has its own cooldown so rapid repeats do not stack into a wall of noise.

| Rule | Value |
| --- | --- |
| Cooldown per event | 0.08 s |
| Scope | Per event, not per source |
| Behaviour during cooldown | The request is dropped entirely, not queued |
| Maximum rate per event | 12.5 plays per second |

Because the cooldown is per event rather than per source, two monsters swinging within 0.08 s of each other produce only one Monster Swing sound.

## 5. Mixer

There are three volume controls and one mute switch. There is no separate ambience, voice or interface category.

| Category | Default | Range | What it scales |
| --- | --- | --- | --- |
| Master | 0.8 | 0.0 to 1.0 | Everything |
| Effects | 0.8 | 0.0 to 1.0 | All ten sound events |
| Music | 0.7 | 0.0 to 1.0 | Nothing |
| Mute | Off | On or off | Silences all output regardless of the values above |

The final volume of a sound is:

distance volume x Master x Effects

| Example | Distance volume | Master | Effects | Final |
| --- | --- | --- | --- | --- |
| Own footstep, default settings | 1.00 | 0.8 | 0.8 | 0.640 |
| Monster swing 6 tiles away, default settings | 0.50 | 0.8 | 0.8 | 0.320 |
| Monster swing 6 tiles away, master at 0.5 | 0.50 | 0.5 | 0.8 | 0.200 |
| Anything with effects at 0 | Any | Any | 0.0 | 0.000, not played |

Volume sliders move in steps of 0.1, giving eleven positions each. All four values are stored per player and reloaded on the next launch.

Changing a volume in the Settings screen writes the new value immediately. The running sound system reads those values when a gameplay scene is created, so a volume change made from the main menu takes effect the next time the player enters the dungeon.

## 6. Music

| Property | Status |
| --- | --- |
| Music Volume slider | Present in the Settings screen |
| Value saved and reloaded | Yes |
| Default value | 0.7 |
| Range and step | 0.0 to 1.0 in steps of 0.1 |
| Music tracks shipped | None |
| Music playback system | None |
| Effect of moving the slider | None |

There is currently no music of any kind: no menu theme, no exploration loop, no combat track, and no stingers for death or victory. The slider is a placeholder that is fully wired through settings but has nothing on the other end.

## Gaps and inconsistencies

- Music Volume is saved, loaded, clamped and exposed as a slider, but no audio is routed through it and no music files exist. The control does nothing.
- A landing player attack triggers Weapon Hit twice: once from the swing animation's impact event and once from the combat resolution. The 0.08 s group cooldown normally hides this, but a slow swing whose animation impact and combat resolution fall more than 0.08 s apart will double up.
- Player Swing, Player Footstep and the mining variants of Weapon Hit and Weapon Miss are played without a position even though the player has a known world position. They will not pan or attenuate, which is inaudible for the player's own actions but inconsistent with the rest of the system.
- Distance culling ignores depth level and dungeon index. A monster on a different floor 5 tiles away horizontally is heard as though it were in the same room.
- The group cooldown is keyed only by event, so simultaneous actions by different creatures silently collapse into a single sound. A group of four monsters attacking together sounds identical to one monster attacking.
- Monster sounds are all orc recordings regardless of species. There is no per-species audio mapping, so every creature grunts, walks and attacks like an orc.
- There is no sound for a great many events that have visual feedback: severing a limb, a creature dying, a weapon breaking or shattering, picking up an item, dropping resources, destroying a corpse, destroying a door, completing an objective, saving the game, player death, or any menu interaction.
- Footstep material is fixed to stone. There is a stone-specific file naming convention but no other surface set, so walking on any terrain plays stone footsteps.
- The sound system is created fresh for each gameplay scene, so a volume or mute change applied from the main menu does not reach an already running gameplay scene.
- There is no pitch randomisation and no repeat suppression, so the three-variant events repeat noticeably during sustained combat or walking.
