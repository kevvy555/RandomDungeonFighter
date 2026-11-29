# 04 - Dungeon Game Screen

This is the main gameplay screen and the hub the player spends almost all of their time on. It
shows the world view, the character and weapon status HUD, dungeon objectives, and the prompts
needed to move between the planet surface and the dungeons beneath it. The player arrives here
from "Start Game" on the generation screen or from "Continue" on the main menu, and everything
else in the game is reached from here. Overlay panels such as the inventory, the item inspector,
the pickup chooser and the pause and save screen are documented separately; this document only
notes how they are opened. Shared control conventions are described in "00 - Shared Screen
Framework".

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| Entry | "Start Game" on the generation screen | Dungeon Game Screen, on the planet surface |
| Entry | "Continue" on the main menu | Dungeon Game Screen, restored to the saved position and view mode |
| Entry | "Fight" from the Arena Setup screen | Dungeon Game Screen in arena mode |
| Entry | "Back" from the crafting hub | Dungeon Game Screen, restored to where the player left |
| Entry | "Back" from the pause and save screen | Dungeon Game Screen, restored to where the player left |
| Exit | Escape | Pause and save screen. World state is captured first |
| Exit | O | Crafting hub. World state is captured first |
| Exit | "Back to Lobby" (arena mode only) | Main Menu |

There is no exit button on the screen during a normal run. Escape is the only way out, and it
leads to the pause and save screen where "Quit to Lobby" returns to the main menu.

## 2. Layout

The whole window is the world view. The camera follows the player, who stays near the centre of
the screen, and everything else is drawn as panels floating over the world.

Across the top centre, a single line of light cyan text with a black shadow sits 20 pixels down
from the top edge, reading "Weapon: <name>  Swing: <mode>".

Directly below it, also top centre, sits either the dungeon information panel (on the surface,
once a dungeon has been selected) or the objectives panel (underground), each on a translucent
black background with 20 to 24 pixels of clearance from the top edge.

Down the right hand side, 20 pixels in from the top right corner, is the main status column. It
holds the character status panel and, on the surface, the "Dungeons" browser beneath it.

The bottom centre holds the walk tuning panel when it is switched on. The centre of the screen
holds the "Return to surface?" prompt when the player is standing on a dungeon entrance. In arena
mode a "Back to Lobby" button sits in the bottom right corner.

When the debug window is switched on it occupies a strip down the right hand edge, 20 percent of
the screen width and full height, and a block of extra debug rows is inserted into the status
panel above it.

## 3. Elements

### 3.1 World view

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| World | Full screen render | The generated planet and dungeons | Drawn differently per view mode, see section 5 |
| Player character | Sprite built from body parts | The current character | Always near the centre. Faces the direction of travel. Plays walk, swing, kick and nod animations |
| Monsters | Sprites built from body parts | Spawned per room and corridor when underground | Move, attack and can be dismembered |
| Doors | Sprites | Generated door placements | Show open and closed states |
| Dropped items and limbs | Sprites on the floor | Combat and mining results | Can be picked up |
| Hover outline | Outline around the tile under the cursor | The tile under the mouse | Only drawn underground, and only while the world is in debug colour mode rather than full graphics |
| Structure information panel | Small text panel | The room, corridor or junction under the cursor | Only drawn underground |
| Tile legend | Small colour key | Fixed | Only drawn underground while the world is in debug colour mode |
| Floating messages | Rising text | Damage numbers, mining results, refusal messages | Spawn from just above the centre of the screen and fade after 1.2 seconds |

### 3.2 Weapon and swing readout

Always visible, top centre. It reads "Weapon: " followed by the name of the item in the main hand,
or "Unarmed" when nothing is held, then "Swing: " followed by the current swing mode. The swing
mode is one of exactly five values: "Angled (mining)", "Overhead (mining)", "Side (combat)",
"Forward (combat)" and "Whirl (combat)". "Angled (mining)" is the mode at the start of a run.
When the mining ray debug view is on, the text "  MiningRays: ON" plus a technical summary is
appended to the same line.

### 3.3 Character status panel (top right, always visible)

| Row | Type | Content |
|---|---|---|
| "Mode" | Label and value | "Surface", "Space", "Cross-Section", or "Underground" followed by "[GFX]" in full graphics mode or "[DBG]" in debug colour mode |
| "Dug" | Label and value | The running count of tiles mined out on the current planet, or "-" |
| "Character" | Section heading | Fixed |
| Stamina bar | Status bar, 300 by 30 pixels | "Stamina: 84/100". Green when fresh, yellow green when winded, orange when fatigued, red and flashing when spent |
| Lifeforce bar | Status bar, 300 by 30 pixels | "Lifeforce: 55/100". Cornflower blue, and flashes when below 25 percent |
| Encumbrance bar | Status bar, 300 by 30 pixels | "Encumbrance: 12.4/50 kg". Grey. Maximum carry mass is strength multiplied by 5 |
| Essence bar | Status bar, 300 by 30 pixels | "Essence: 3.0". Purple. Scaled against maximum lifeforce |
| "Weapon" | Section heading | Fixed |
| Weapon condition name | Label | A condition word for the equipped weapon, or "Broken" when it cannot be used, or "No weapon equipped", or "No character" |
| Overall condition bar | Status bar, 300 by 15 pixels | "Overall: 82%". Light green above 75 percent, yellow above 50, orange above 25, orange red below, red and flashing when broken |
| Per part bars | One 250 by 12 pixel bar per weapon part, each with the part name above it | Unlabelled bars using the same colour bands, flashing red when that part is destroyed |
| "Attributes" | Section heading | Fixed |
| "Strength" | Label and value | Whole number |
| "Dexterity" | Label and value | Whole number |
| "Intelligence" | Label and value | Whole number |
| "Crafting" | Label and value | One decimal place |
| "Speed" | Label and value | The current movement speed in tiles per second, one decimal place. Starts at 6.0 |
| "Toughness" | Label and value | Whole number |
| "Health" | Label and value | "72/100" |

### 3.4 Dungeon information panel (surface only)

Hidden until the player clicks a dungeon entrance on the ground or picks a dungeon from the
browser. Then it appears top centre with:

| Element | Content |
|---|---|
| Dungeon name | The generated name, in gold |
| Theme line | "Theme: " followed by the theme name, light grey |
| Difficulty line | "Difficulty: " followed by a number, light grey |
| Objective line | "Objective: " followed by the objective text, light blue |
| Status line | "Status: " followed by "Not Started", "In Progress" or "Completed". White, or lime green when completed |
| "Enter Dungeon" | Button, 160 by 36 pixels. Takes the player underground into that dungeon |

### 3.5 Dungeons browser (surface only)

A panel headed "Dungeons" in gold, sitting under the status panel on the right. It lists one
button per dungeon entrance found on the planet, labelled with the dungeon's generated name, or
"Dungeon 0" style text when no name is available. The list scrolls vertically with a thin scroll
bar. Clicking a button teleports the player to that dungeon's surface entrance and opens its
information panel.

### 3.6 Objectives panel (underground only)

Appears top centre once the player has entered at least one dungeon. It is headed "Objectives" in
gold, then one entry per dungeon entered this session. Each entry is two lines: the dungeon name
and objective text on the first, and the state, "Not Started", "In Progress" or "Completed",
indented on the second. The state is white until completed, then lime green.

### 3.7 Return to surface prompt (underground only)

Appears in the centre of the screen whenever the player is standing on a dungeon entrance tile.
It shows the gold text "Return to surface?" above a "Leave Dungeon" button 200 by 40 pixels.

### 3.8 Walk tuning panel (hidden by default)

Toggled with the 0 key. Bottom centre, headed "Walk Tuning" in gold, with three sliders. Each row
is the name on the left, the slider in the middle, and the value in yellow on the right.

| Control | Default | Min | Max | Step |
|---|---|---|---|---|
| "RefSpeed" | 9.0 | 1 | 20 | 0.1 |
| "StrideAmp" | 0.12 | 0 | 1 | 0.01 |
| "BobAmp" | 0.02 | 0 | 1 | 0.01 |

### 3.9 Debug window and debug status rows (hidden by default)

Toggled with F12. The window is a strip down the right edge at 20 percent of the screen width,
containing a "Copy" button, three tick boxes "Info", "Warn" and "Error" that filter the log, a
"Layer Up" and a "Layer Down" button, a "Cell Debug" tick box, a layer information readout, and a
scrolling log of up to 50 lines. Errors are shown in orange red, warnings in khaki and everything
else in light grey.

Switching the debug window on also inserts an extra block into the status panel:

- "Map / Debug" heading, with a "Map Info" row showing the map size and current tile size.
- "Rendering" heading, with rows "F2 - Contours", "F3 - Mask" and "F4 - DistField", each showing
  "ON" in light green or "OFF" in grey.
- "Layers" heading, with rows "F5 - Floor", "F6 - IntWalls", "F7 - ExtWalls" and "F8 - Player" in
  the same on and off form, plus "Debug Layer", "R/F - Z Slice", "Segment" and "Nearest Body".
- "Controls" heading, followed by a fixed list of hint lines: "D0 - Toggle walk tuning panel",
  "D5 - Cycle swing (mining/combat)", "Click to dig/attack", "R/F - Move up/down",
  "F (surface) - Enter hole", "R (underground) - Exit", "F10 - Toggle graphics",
  "F11 - Collision diag (needs F6 collision on)", "F12 - Toggle debug",
  "D9 (arena) - Toggle particle probe" and "Esc - Pause (Quit returns to lobby)".

### 3.10 Completion banner

When a dungeon objective is completed, "Dungeon Completed!" is drawn across the centre of the
screen at triple size in lime green with a black shadow. It holds for 3 seconds and then fades out
over the final 2 seconds.

### 3.11 Arena mode only

A "Back to Lobby" button, 180 by 40 pixels, sits in the bottom right corner. It returns to the
main menu.

## 4. User actions

### 4.1 Movement and view

| Action | Input | Result |
|---|---|---|
| Walk forward | W | Moves the player forward. On the surface this rolls the planet under the player |
| Walk back | S | Moves the player backward |
| Turn left | A | Rotates the player left |
| Turn right | D | Rotates the player right |
| Strafe left | Q | Sidesteps left |
| Strafe right | E | Sidesteps right |
| Run | Hold Left Shift | Moves faster and drains stamina faster |
| Jump | Space | Performs a jump |
| Gain altitude / climb | T | On the surface, raises altitude; climbing far enough leaves the planet and enters free flight in space. Underground, takes the stairs up, or exits to the surface when standing on an entrance. In space, accelerates upward |
| Descend / enter | F | On the surface, enters the ground at the current position. Underground, takes the stairs down. In space, accelerates downward |
| Next surface entrance | R | On the surface, moves to the next dungeon entrance |
| Previous surface entrance | G | On the surface, moves to the previous dungeon entrance |
| Zoom | Mouse wheel | Changes tile size by 4 pixels per notch, from a minimum of 1.2 to a maximum of 200 pixels. Starts at 72 |
| Speed up | Plus / equals key | Increases movement speed by 2 tiles per second, up to a maximum of 40 |
| Speed down | X | Decreases movement speed by 2 tiles per second, down to a minimum of 2 |

### 4.2 Combat, mining and interaction

| Action | Input | Result |
|---|---|---|
| Swing | Hold left mouse button | Performs the currently selected swing. In a mining mode it digs the tile under the cursor; in a combat mode it attacks |
| Change swing | 5 | Cycles through the five swing modes in order: "Angled (mining)", "Overhead (mining)", "Side (combat)", "Forward (combat)", "Whirl (combat)" |
| Open or close a door | Right click a door | Toggles the door. A short dig cooldown is applied so the same click does not also swing |
| Pick up an item | Right click an item on the floor | Picks it up. When several items overlap, the pickup chooser opens |
| Inspect an item on the floor | Hold Shift and right click | Opens the item part inspector for that item |
| Select a dungeon entrance | Left click an entrance tile on the surface | Opens the dungeon information panel for that dungeon |
| Enter a dungeon | Click "Enter Dungeon" | Moves the player underground into that dungeon |
| Teleport to a dungeon | Click a name in the "Dungeons" browser | Moves the player to that dungeon's surface entrance |
| Leave a dungeon | Click "Leave Dungeon" on the entrance tile | Returns the player to the surface |
| Kick left | 3 | Plays a left leg kick |
| Kick right | 4 | Plays a right leg kick |
| Nod | Z | Plays a head nod |
| Tilt the weapon grip | Open square bracket and close square bracket | Rotates the held weapon by 5 degrees per press |

### 4.3 Panels and screens

| Action | Input | Result |
|---|---|---|
| Inventory | I | Opens or closes the inventory panel. While open, all world interaction is blocked |
| Combat condition panel | B | Opens or closes the compact combat condition panel. Cannot be opened while the inventory or the pickup chooser is open |
| Walk tuning panel | 0 | Shows or hides the walk tuning sliders |
| Crafting | O | Saves the current world state and opens the crafting hub |
| Pause and save | Escape | Saves the current world state and opens the pause and save screen |

### 4.4 Debug and rendering controls

| Action | Input | Result |
|---|---|---|
| Toggle the debug window | F12 | Shows or hides the debug log window and the extra status rows |
| Master debug toggle | F1 | Switches every debug render component at once |
| Cycle environment rendering | F2 | Steps the world view between full graphics, debug colours and hidden |
| Cycle creature rendering | F3 | Steps creature drawing through the same options |
| Cycle blood rendering | F4 | Steps blood effects through the same options |
| Cycle corpse rendering | F5 | Steps corpses through the same options |
| Cycle collision rendering | F6 | Steps collision shapes through the same options |
| Cycle line of sight rendering | F7 | Steps line of sight through the same options |
| Cycle combat debug rendering | F8 | Steps combat debug drawing through the same options |
| Tile coordinates | F9 | Shows or hides segment labels and per tile coordinates |
| Head and torso visibility | F10 | Hides or shows the head and torso in the limb inspector |
| Collision diagnostics | F11 | Shows or hides collision diagnostics. Also toggles borderless fullscreen, because that key is shared |
| Contours | 1 | Shows or hides contour lines |
| Contour mask | 2 | Shows or hides the contour mask |
| Distance field | 7 | Shows or hides the distance field view |
| Floor layer | 8 | Shows or hides the floor layer |
| Exterior walls | 6 | Shows or hides exterior walls |
| Interior walls | Minus key | Shows or hides interior walls |
| Mining ray debug | 9 | Shows or hides the mining raycast overlay |
| Limb inspector | Delete | Shows or hides the limb inspector panel |
| Debug camera up, down, left, right | U, J, N, K | Moves the debug camera while underground |
| Debug view depth | Y and G | Moves the debug view one slice up or down while underground |
| Reset the debug camera | R | Recentres the debug camera when it has been moved |
| Limb pitch | Up and Down arrows | Adjusts the pitch of the selected limb |
| Limb rotation | Left and Right arrows | Adjusts the rotation of the selected limb |
| Limb roll | Right Shift and Page Down | Adjusts the roll of the selected limb |
| Limb visibility | Page Up | Hides or shows the selected limb |
| Reset the selected limb | Insert | Clears offsets for the selected limb |
| Reset all limbs | Backspace | Clears every limb offset |

## 5. Dynamic content and states

The screen has four view modes and the world view, the HUD panels and the meaning of several keys
all change with the mode. The "Mode" row of the status panel always states which one is active.

**Surface.** The starting mode of a new run. The player is placed at the north pole of the first
planet and the sphere rolls under them as they walk, so the player stays at the centre of the
screen. Dungeon entrances are marked on the ground and can be clicked. The "Dungeons" browser and,
once a dungeon is selected, the dungeon information panel are visible. The objectives panel and the
return prompt are hidden. Position is reported as latitude, longitude and altitude.

**Underground.** Entered by pressing F on an entrance, clicking "Enter Dungeon", or picking a
dungeon and entering it. The view becomes a horizontal cross section of the rock at the current
depth. Monsters spawn and update, doors are drawn and can be opened, mining works, and the
objectives panel is shown. The "Dungeons" browser and the dungeon information panel are hidden.
Position is reported as a depth slice.

**Space.** Entered by climbing on the surface until the player leaves the planet. The player drifts
in free flight and can accelerate with T and F. Re-entry to a planet surface happens automatically
when the player falls back into one. No dungeon panels are shown.

**Cross-Section.** A fallback view used when the session has no sphere to stand on. T and F step
between depth layers directly. No dungeon panels are shown.

Other runtime behaviour:

- Every status bar and attribute readout refreshes every frame from the live character.
- The weapon section rebuilds its per part bars whenever the equipped weapon changes, so the panel
  grows and shrinks with the number of parts on the weapon.
- Encumbrance is recomputed each frame from everything the character carries, including material
  stacks, and it feeds directly into stamina drain.
- The world view style is data driven by the render toggles rather than the game state, so the same
  dungeon can be shown as finished artwork or as flat debug colours.
- The tile hover outline, the structure information panel and the tile legend are only present
  underground, and two of the three only in debug colour mode.
- Opening the inventory or the pickup chooser suspends movement, combat, mining, world clicks and
  zoom. Every other panel leaves play running.
- Clicks that land on any HUD panel are absorbed by the HUD and never reach the world.
- Leaving for the crafting hub or the pause screen captures the world, monsters and player position
  first, so returning restores the same state.

## 6. Validation, errors and empty states

| Situation | Behaviour |
|---|---|
| No weapon equipped | The weapon section reads "No weapon equipped" and the overall bar reads "Overall: -" with no fill |
| Weapon broken beyond use | The name reads "Broken", the overall bar reads "Overall: 0%" and flashes red |
| An individual weapon part destroyed | That part's bar empties and flashes red |
| Stamina exhausted | The stamina bar turns red and flashes, and melee damage is reduced |
| Lifeforce below 25 percent | The lifeforce bar flashes |
| No character loaded | Every bar shows a dash and the weapon section reads "No character" |
| No dungeon entered yet, underground | The objectives panel is hidden entirely |
| No dungeon entrances on the planet | The "Dungeons" browser is shown but empty |
| No dungeon selected on the surface | The dungeon information panel is hidden |
| Swinging with nothing usable in hand | A floating message appears, rate limited so it does not repeat every frame |
| Stairs pressed where there are none | Nothing happens and no message is shown |
| Session missing when the screen opens | The game fails to start the scene at all |

## 7. Gaps and inconsistencies

- **The on screen control hints are wrong.** The "Controls" list and the "Rendering" and "Layers"
  rows in the debug panel name keys that are not the keys actually bound. The panel says
  "F2 - Contours", "F3 - Mask", "F4 - DistField", "F5 - Floor", "F6 - IntWalls", "F7 - ExtWalls"
  and "F8 - Player", but contours are on 1, the mask on 2, the distance field on 7, the floor on 8,
  interior walls on the minus key and exterior walls on 6, and F2 to F8 are debug component cycles
  instead. The hints also say "R/F - Move up/down", "F (surface) - Enter hole" and
  "R (underground) - Exit" when vertical movement is on T and F, and R is the surface entrance
  cycle. "F10 - Toggle graphics" actually toggles head and torso visibility, and
  "D9 (arena) - Toggle particle probe" actually toggles the mining ray overlay.
- F11 is bound to both the global fullscreen toggle and the collision diagnostics toggle, so it
  fires both at once during play.
- R is bound to three different things at once: cycling to the next surface entrance, resetting the
  debug camera, and, indirectly, blocking the stairs-up action on the frame the debug camera reset
  consumes it.
- G is bound both to the previous surface entrance and to moving the debug view slice down.
- Developer controls are not gated behind a debug flag. Nine render toggles, a limb posing rig, a
  debug camera, a speed cheat and a walk animation tuning panel are all live on the number row and
  function keys during normal play, and several of them can leave the world in an unreadable state
  with no obvious way back other than pressing the same key again.
- There is no on screen key list for the player. The only control reference is inside the debug
  panel, and it is inaccurate.
- There is no minimap, compass or depth indicator outside the debug rows, so underground navigation
  has no orientation aid at all.
- There is no health bar. Health is shown only as a text row in the attributes list, while stamina,
  lifeforce, encumbrance and essence all get full bars.
- The tile hover outline and the tile legend only appear in debug colour mode, so in normal play
  there is no indication of which tile the cursor will act on.
- Nothing on screen explains the difference between the five swing modes, or that some of them mine
  and some of them fight; the readout gives only the mode name.
- The walk tuning sliders change global animation settings for every creature and are not saved, so
  they silently reset on the next run.
- The debug window "Copy" button writes to the clipboard with no confirmation on screen.
- There is no visible exit from the screen. A new player has no indication that Escape is the way
  out or that O opens crafting.
- Speed adjustment on the plus and X keys is a straightforward movement cheat sitting on ordinary
  keys next to gameplay controls.
