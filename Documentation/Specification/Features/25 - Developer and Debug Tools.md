# 25 - Developer and Debug Tools

Random Dungeon Fighter ships with its development tooling switched on. Every debug overlay,
inspector, tuning panel and test screen described here is reachable from a normal build with no
special launch flag, no console command and no unlock. This document lists what each tool
visualises, every key that drives it, the numbers behind the tuning controls, and where the
tooling is inconsistent with itself.

## 1. Debug render modes

Seven visual components can each be set independently to one of three render modes. Pressing the
component's key advances it one step through the cycle.

Cycle order: **Full Graphics, then Debug, then Invisible, then back to Full Graphics.**

| Component | Key | Default mode | What Full Graphics shows | What Debug shows | What Invisible shows |
|---|---|---|---|---|---|
| Environment | F2 | Full Graphics | Textured rooms, corridors, walls and floors | Flat coloured tiles, plus the structure hover outline, the structure info panel and the tile legend when underground | Same as Debug for the tile grid; the textured path is skipped |
| Creatures | F3 | Full Graphics | Player and monsters with full sprites and limbs | Player and monsters as flat debug shapes | Player and monsters not drawn, and the limb inspector is suppressed |
| Blood | F4 | Full Graphics | Blood pools, splatter and drip particles | Same as Full Graphics | No blood at all |
| Corpses | F5 | Full Graphics | Corpse sprites | Corpse sprites in debug shape form | Corpses not drawn |
| Collision | F6 | Invisible | Collision outlines for player, monsters, corpses and doors, plus weapon collision boxes | Same as Full Graphics | No collision overlay |
| Line of sight | F7 | Invisible | A ray from every living monster to the player | Same as Full Graphics | No rays |
| Combat debug | F8 | Invisible | Per creature combat labels | Same as Full Graphics | No labels |

For the last three components only two states are meaningful: visible or not. Setting them to
Debug rather than Full Graphics has no additional effect.

### 1.1 What the collision overlay draws

| Element | Colour (R,G,B,A) | Line thickness |
|---|---|---|
| Player torso outline | 0, 255, 0, 140 | 2 px |
| Living monster torso outline | 255, 40, 40, 120 | 2 px |
| Corpse torso outline | 180, 180, 180, 100 | 2 px |
| Door panel rectangle | 60, 120, 255, 90 | Filled |
| Door swing direction line | 60, 120, 255, 200 | 2 px |

Door panels are drawn at one quarter of a tile thick and as wide as the door. Player weapon
collision boxes are drawn in teal and armed monster weapon boxes in orange.

### 1.2 What the line of sight overlay draws

One line per living monster on the player's level, drawn from the monster to the player.

| Condition | Line colour | Extra |
|---|---|---|
| Monster can see the player | 0, 255, 0, 100 | A green circle of radius 4 px, 2 px thick, 8 segments, at the monster |
| Line of sight blocked | 255, 0, 0, 60 | None |

Lines are 1 px thick. The overlay only draws while underground.

### 1.3 What the combat debug overlay draws

| Subject | Text drawn | Colour | Placement |
|---|---|---|---|
| Living monster | Its current AI behaviour state | Cyan | Above the monster, at 0.75 body heights up |
| Corpse | "Stack:{n}", the corpse stacking height | Yellow | Below the corpse, at 0.1 body heights down |

Both are drawn with a black one pixel drop shadow and a text scale of body size multiplied by
0.015, floored at 0.3.

## 2. On and off debug toggles

| Toggle | Key | Default | Effect |
|---|---|---|---|
| Master debug toggle | F1 | - | Resets the seven components, see below |
| Tile coordinates | F9 | Off | Draws the segment label and per tile coordinates over the map |
| Debug panel | F12 | Off | Shows the debug window and the debug status rows |
| Collision diagnostics | F11 | Off | Adds extra diagnostic detail to the collision overlay; has no effect unless the collision component is visible |
| Mining raycast debug | D9 | Off | Draws mining ray traces, contacts and weapon hitboxes, and appends mining detail to the on screen weapon line. Only draws while underground |
| Limb inspector panel | Delete | Off | Shows or hides the limb inspector panel |
| Head and torso visibility | F10 | Both visible | Hides both head and torso if either is visible; shows both if both are hidden |
| Walk tuning panel | 0 (number row) | Off | Shows or hides the walk animation tuning panel |

The master toggle works as follows: if all seven components are currently set to Full Graphics it
sets all seven to Debug. Otherwise it resets Environment, Creatures, Blood and Corpses to Full
Graphics and sets Collision, Line of sight and Combat debug to Invisible.

## 3. Rendering technique toggles

Six lower level rendering switches on the number row. These are not part of the three state
component system; each is simply on or off.

| Toggle | Key | Default |
|---|---|---|
| Contours | 1 | Off |
| Contour mask | 2 | Off |
| Distance field | 7 | Off |
| Floor | 8 | On |
| Interior walls | Minus | Off |
| Exterior walls | 6 | On |

A seventh switch, **Show player**, exists and defaults to on, but has no key bound to it.

## 4. Full debug key reference

Every key that exists for developer or debug purposes on the dungeon screen.

| Key | Action |
|---|---|
| F1 | Master debug toggle |
| F2 | Cycle environment render mode |
| F3 | Cycle creature render mode |
| F4 | Cycle blood render mode |
| F5 | Cycle corpse render mode |
| F6 | Cycle collision render mode |
| F7 | Cycle line of sight render mode |
| F8 | Cycle combat debug render mode |
| F9 | Toggle tile coordinates |
| F10 | Toggle head and torso visibility |
| F11 | Toggle collision diagnostics, and also toggles borderless fullscreen |
| F12 | Toggle debug panel |
| 0 | Toggle walk tuning panel |
| 9 | Toggle mining raycast debug |
| 5 | Cycle player swing |
| 3 | Left leg kick |
| 4 | Right leg kick |
| Z | Head nod |
| T | Move up one Z level |
| F | Move down one Z level, or enter a hole on the surface |
| Plus | Increase movement speed |
| X | Decrease movement speed |
| Delete | Toggle limb inspector panel |
| Up arrow | Limb inspector: pitch up |
| Down arrow | Limb inspector: pitch down |
| Left arrow | Limb inspector: rotate left |
| Right arrow | Limb inspector: rotate right |
| Page Down | Limb inspector: roll right |
| Right Shift | Limb inspector: roll left |
| Page Up | Limb inspector: toggle visibility of the selected part |
| Insert | Limb inspector: reset the selected part |
| Backspace | Limb inspector: reset every part |
| Open bracket | Rotate weapon hold left |
| Close bracket | Rotate weapon hold right |
| Y | Underground: raise the debug Z slice by 1 |
| G | Underground: lower the debug Z slice by 1; on the surface it cycles to the previous entrance |
| U | Underground: pan the debug camera up |
| J | Underground: pan the debug camera down |
| N | Underground: pan the debug camera left |
| K | Underground: pan the debug camera right |
| R | Underground: reset the debug camera when it is offset; otherwise exit upward. On the surface it cycles to the next entrance |

The debug camera pans at **15 tiles per second** while the key is held. Debug Z slice steps are
whole levels. The weapon hold tilt keys rotate the held weapon by **5 degrees** per press, the same
step size the limb inspector uses.

## 5. The debug panel

The debug panel is toggled with F12 and appears as two pieces: a set of extra status rows added
to the right hand status column, and a floating debug window on the right of the screen. The
debug window occupies **20 percent of the screen width** and full height, drawn on a black
backdrop at 78 percent opacity, with 8 px padding.

### 5.1 Debug status rows

| Section | Row | Value shown | Colour |
|---|---|---|---|
| Map / Debug | Map Info | Map width by height, then current tile size in pixels to the nearest whole pixel | Yellow |
| Rendering | F2 - Contours | On or off | Default |
| Rendering | F3 - Mask | On or off | Default |
| Rendering | F4 - DistField | On or off | Default |
| Layers | F5 - Floor | On or off | Default |
| Layers | F6 - IntWalls | On or off | Default |
| Layers | F7 - ExtWalls | On or off | Default |
| Layers | F8 - Player | On or off | Default |
| Layers | Debug Layer | "L" followed by the layer being viewed | Light grey |
| Layers | R/F - Z Slice | Mode dependent, see below | Cyan |
| Layers | Segment | Current segment address as (x, y, z) | Light blue |
| Layers | Nearest Body | Nearest celestial body name and distance to one decimal, or "None" | Light coral |

The Z slice row changes meaning by movement mode:

| Mode | Z slice row contents |
|---|---|
| Space | "Space" then the absolute position to one decimal, then speed to two decimals |
| Surface | Latitude and longitude to one decimal, plus altitude to one decimal when above 0.01 |
| Underground or cross section | The Z slice to two decimals, or "N/A", with a " [DBG:+n]" or " [DBG:-n]" suffix when the debug Z offset is not zero |

Below those rows a "Controls" section prints eleven fixed hint lines:

| Hint line as printed |
|---|
| D0 - Toggle walk tuning panel |
| D5 - Cycle swing (mining/combat) |
| Click to dig/attack |
| R/F - Move up/down |
| F (surface) - Enter hole |
| R (underground) - Exit |
| F10 - Toggle graphics |
| F11 - Collision diag (needs F6 collision on) |
| F12 - Toggle debug |
| D9 (arena) - Toggle particle probe |
| Esc - Pause (Quit returns to lobby) |

Two further rows sit in the always visible part of the status column rather than the debug
section: **Mode** and **Dug**. Mode reads "Space", "Surface", "Cross-Section", or "Underground"
followed by "[GFX]" when the environment is in Full Graphics and "[DBG]" otherwise. Dug reads the
number of tiles dug this session, or "-" outside a dig context.

### 5.2 Debug window controls

| Control | Effect |
|---|---|
| Copy | Copies the entire debug log as text to the system clipboard, then logs the result |
| Info checkbox | Shows or hides informational log lines. Default off |
| Warn checkbox | Shows or hides warning log lines. Default off |
| Error checkbox | Shows or hides error log lines. Default off |
| Layer Up | Moves the viewed layer one step up, clamped at 0 |
| Layer Down | Moves the viewed layer one step down, clamped at the last layer |
| Cell Debug checkbox | Draws per tile layer index and durability numbers over the map. Default off |
| Layer info text | A multi line readout of the current layer state |
| Log list | Up to **50** log lines |

Layer Up and Layer Down initialise the viewed layer to the player's own layer the first time they
are used. Closing the panel with F12 resets the viewed layer back to "follow the player".

Cell debug labels are drawn at 0.9 text scale with two lines per tile: the layer index and the
tile durability rounded to a whole number.

| Cell debug tile state | Text colour |
|---|---|
| Map layer, tile is a wall | Yellow |
| Map layer, tile is open | Lime green |
| Not a map layer | Orange red |

### 5.3 The debug log

The log is a single in-memory list that every part of the game can append to. It is not written
to disk and it is not size limited.

| Property | Value |
|---|---|
| Severity levels | Information, Warning, Error |
| Line format | "[HH:mm:ss] {Severity}: {Message}" |
| Exception suffix | " \| {ExceptionType}: {ExceptionMessage}" when an exception is attached |
| Timestamp | Local time, to the second |
| Retention | Everything since the game started; nothing is discarded |
| Visible lines | The most recent 50 that pass the severity filters, oldest at the top |
| Output destination | On screen only, plus the clipboard via Copy |

| Severity | Line colour in the panel |
|---|---|
| Information | Light grey |
| Warning | Khaki |
| Error | Orange red |

All three severity filters default to off, so the log list is empty until the user ticks at least
one of them.

Typical entries a designer will see include arena combat log export paths and failures, debug
layer view changes, and clipboard copy results.

## 6. The limb inspector

The limb inspector lets a designer rotate, pitch, roll and hide individual body parts on the
player, live, on top of whatever animation is playing. It is intended for checking sprite
attachment points, limb pivots and armour fit.

The panel is toggled with Delete. It only functions while creatures are being drawn; setting the
creature render component to Invisible suppresses it.

### 6.1 Panel layout

The panel is anchored top left on a black backdrop at 70 percent opacity with 6 px padding. It
has a cyan header reading "Limb inspector", a light grey hint line, and three columns.

| Column | Header colour | Purpose |
|---|---|---|
| Sel | Yellow | Exclusive selection. Only one part type can be selected at a time |
| Vis | Light green | Visibility. Checked means visible. Default checked |
| P / Y / R | Light steel blue | Live pitch, yaw and roll readout in whole degrees |

A **Reset All Visible** button at the bottom clears every hidden part and re-checks every
visibility box. The button is 28 px minimum height.

The readout is light steel blue and reads "P=0 Y=0 R=0" when a part has no offset, and light
yellow with the averaged values when it does. When a part type has left and right instances the
readout shows the average across both.

### 6.2 Part list

Twenty four part types are listed, in this order:

| # | Part | # | Part |
|---|---|---|---|
| 1 | Head | 13 | Nose |
| 2 | Torso | 14 | Eye |
| 3 | Shoulder | 15 | Tail |
| 4 | Upper arm | 16 | Wing |
| 5 | Lower arm | 17 | Antenna |
| 6 | Hand | 18 | Mandible |
| 7 | Finger | 19 | Brain |
| 8 | Upper leg | 20 | Heart |
| 9 | Lower leg | 21 | Lung |
| 10 | Foot | 22 | Liver |
| 11 | Toe | 23 | Kidney |
| 12 | Ear | 24 | Stomach |

Entries 19 to 24 are organs. Organs appear in the list and their visibility can be toggled, but
they cannot be rotated, pitched or rolled: the rotation keys ignore any selection that resolves
to an organ.

### 6.3 Adjustment rules

| Property | Value |
|---|---|
| Step size | 5 degrees per key press, on every axis |
| Applies to | Every instance of the selected part type, both sides at once |
| Applies on top of | The resolved animation pose for the frame |
| Parts the animation does not drive | Still adjustable; a zero pose is assumed |
| Reset selected | Removes offsets for the selected part type only |
| Reset all | Clears every offset |
| Persistence | None. Offsets are lost when the screen is left |

Hidden parts are hidden for **all creatures**, player and monsters alike, not just for the player.

## 7. The walk tuning panel

Toggled with the 0 key, this panel appears bottom centre, 24 px from the screen edge, on a black
backdrop at 55 percent opacity, with a gold "Walk Tuning" heading. It tunes the walking animation
live and globally.

| Slider | Default | Minimum | Maximum | Step | Display format |
|---|---|---|---|---|---|
| RefSpeed (walk speed the walk clip is authored for, in tiles per second) | 9.0 | 1 | 20 | 0.1 | One decimal |
| StrideAmp (fractional speed surge and slowdown within each stride) | 0.12 | 0 | 1 | 0.01 | Two decimals |
| BobAmp (fractional vertical body bob) | 0.018 | 0 | 1 | 0.01 | Two decimals |

Changes apply immediately to every creature and are not saved. The bob amplitude default of 0.018
cannot be restored once the slider is moved, because the slider steps in units of 0.01 and the
nearest reachable values are 0.01 and 0.02.

## 8. Wound application cheats

The combat condition panel, toggled with B, includes a per body part detail view. When a body
part is selected the panel shows three red buttons, each 100 px wide, that apply a synthetic
slashing blow to that exact body part on the player character. This is the closest thing the game
has to a cheat: it is damage on demand rather than protection.

| Button | Raw damage | Strike intensity | Weapon surface hardness | Weapon mass | Weapon contact volume |
|---|---|---|---|---|---|
| Cut | Part mass multiplied by 0.2 | Part mass multiplied by 0.25 | 2.0 | 0.9 | 0.00002 |
| Wound | Part mass multiplied by 0.7 | Part mass multiplied by 0.75 | 2.6 | 1.2 | 0.00002 |
| Severe | 100 flat | Part mass multiplied by 20.0 | 4.0 | 2.0 | 0.00001 |

Part mass is floored at 0.01 for the calculation. All three use the slashing weapon type and force
the hit location, so the blow always lands exactly where the designer clicked. The buttons do
nothing when the character is dead, inactive, or has no body parts.

There is **no god mode, no invulnerability, no infinite health, no free items, no instant kill,
no teleport and no noclip.** The debug camera can pan away from the player and the debug layer
view can look at other levels, but neither moves the player. A noclip flag exists in a separate
third person prototype in the repository, not in Random Dungeon Fighter itself.

## 9. Control and user interface testing screens

The main menu has a **Control Testing** entry which opens a small menu with three buttons:
Button Testing, SelectBox Testing, and Back to Main Menu.

### 9.1 Button testing

A scrollable two column grid of 24 button variations, each with a description caption underneath.
Table and cell debug borders are switched on for this screen: table borders are drawn magenta
(255, 0, 255, 150) and cell borders yellow (255, 255, 0, 100). Screen padding scales with window
width between 20 px and 60 px.

| Row | Left variation | Right variation |
|---|---|---|
| 1 | Default sizing | Fixed width 300 px |
| 2 | Smallest font | Largest font |
| 3 | Fills cell width | Expands in cell |
| 4 | Fixed height 80 px | Fixed height 40 px |
| 5 | Long text, small font | Long text, fixed width 250 px |
| 6 | Large cell padding (20 vertical, 30 horizontal) | Minimal cell padding (2) |
| 7 | Large shadow offset (5, 5) | Alternate red shadow colour (80, 20, 20) |
| 8 | Disabled state | Checked state |
| 9 | Fixed 350 by 70 | Small fixed 100 by 30 |
| 10 | Fills width and height | Grows in cell |
| 11 | Decorative font | Decorative font, fixed width 300 px |
| 12 | Left aligned, width 250 px | Right aligned, width 250 px |

Standard shadow offset is (3, 3), small is (1, 1) and large is (5, 5). The default shadow colour
is (46, 30, 3), the alternate red shadow colour is (80, 20, 20), and the button text colour is
(230, 215, 181). Six font sizes are available, indexed 0 for the smallest to 5 for the decorative
face. Standard cell padding is 5 px, the two columns are headed "Column 1" and "Column 2" at a
minimum width of 300 px each, descriptions render at 0.8 text scale in grey (180, 180, 180), and
the exit button reads "Back to UI Testing".

### 9.2 Select box testing

Thirteen select box variations, each with a title and a description. Any variation that throws
renders an inline error label instead of crashing the screen.

| Variation | What it tests |
|---|---|
| Empty SelectBox | No items at all |
| Default Placeholder | Shows "Select..." until the user picks an item |
| Custom Placeholder | Custom placeholder text and colour |
| No Placeholder | Auto-selects the first item |
| Few Items | 5 items at default size |
| Many Items | 30 items, scrolling starts at 200 px |
| Narrow Control | Fixed width 80 px |
| Wide Control | Default width, fits content |
| Custom Padding | 16 px horizontal, 12 px vertical |
| Fixed Height | 52 px tall |
| Small Control | Compact sizing |
| Numeric Tier Selector | 10 numeric tiers |
| Long Text Items | Long text handling |

## 10. The particle tester

The main menu has a **Graphics tester** entry which opens a live particle emitter workbench on a
white background: a scrollable control column on the left, a preview area on the right with a demo
floor strip for collision testing, and a readout in the top right corner showing frames per second,
the live particle count and the particle cap.

| Layout value | Value |
|---|---|
| Control column width | 40 percent of the screen width, never less than 320 px |
| Emitter start position | Horizontally centred in the preview area, 48 percent of the way down the screen |
| Demo floor strip | 40 px above the bottom of the screen, 92 percent of the screen wide, 48 px thick |
| Frames per second smoothing | Blended 8 percent toward the instant value each frame |

A warning line reads "Changing Emitter type or blend may look chaotic until Reset." A **Reset
particles** button clears the live particles and reapplies every setting, rebuilding the emitter
only when the blend preset or particle sprite has changed. **Back to main menu** exits; there is
no Escape shortcut.

### 10.1 Selectors

Four drop-down selectors sit at the top of the control column:

| Selector | Options | Default |
|---|---|---|
| Recipe preset | Blood drip, Hit burst, Radial ring | Blood drip |
| Emitter type | Gravity, Radial | Gravity |
| Blend preset | Alpha, Additive, Multiply, Opaque | Alpha |
| Particle sprite | Pixel, Soft circle, Blood | Pixel |

Four tick boxes control the remaining on and off behaviour:

| Tick box | Default | Effect |
|---|---|---|
| Infinite emitter duration | On | Ignores the duration slider and emits forever |
| Simulate in world space | On | Particles stay where they were born instead of following the emitter |
| Same finish preset as start | Off | Forces the finish colour preset to match the start colour preset |
| Collision enabled | Off | Turns on collision against the demo floor strip |

Start and finish colour are picked from a grid of ten preset buttons each, laid out three per row.
The starting preset index is Red for both.

The ten colour presets:

| Name | R, G, B |
|---|---|
| Red | 220, 30, 30 |
| Green | 40, 180, 60 |
| Blue | 50, 90, 220 |
| Yellow | 230, 220, 50 |
| Magenta | 200, 60, 200 |
| Cyan | 50, 200, 210 |
| Orange | 230, 130, 40 |
| Purple | 140, 70, 200 |
| Black | 20, 20, 20 |
| Gray | 160, 160, 170 |

Picking a colour preset replaces the red, green and blue channels and keeps the current alpha.

The four blend presets:

| Preset | Source factor | Destination factor |
|---|---|---|
| Alpha | Source alpha | Inverse source alpha |
| Additive | Source alpha | One |
| Multiply | Destination colour | Zero |
| Opaque | One | Zero |

### 10.2 Emitter and motion sliders

| Slider | Minimum | Maximum | Step | Default |
|---|---|---|---|---|
| Emitter visual scale | 0.05 | 4 | 0.02 | 1 |
| Emitter offset X | -400 | 400 | 1 | 0 |
| Emitter offset Y | -400 | 400 | 1 | 0 |
| Emission rate | 0 | 400 | 1 | 25 |
| Duration sec | 0.02 | 10 | 0.02 | 1 |
| Max particles | 10 | 500 | 1 | 80 |
| Spawn spread X | 0 | 120 | 0.5 | 6 |
| Spawn spread Y | 0 | 120 | 0.5 | 6 |
| Speed | 0 | 400 | 1 | 40 |
| Speed variance | 0 | 200 | 1 | 12 |
| Particle lifespan | 0.05 | 5 | 0.01 | 0.8 |
| Lifespan variance | 0 | 2 | 0.01 | 0.15 |
| Angle deg | -180 | 180 | 1 | 90 |
| Angle variance deg | 0 | 180 | 1 | 20 |
| Gravity X | -500 | 500 | 1 | 0 |
| Gravity Y | -500 | 500 | 1 | 15 |
| Radial accel | -800 | 800 | 2 | 0 |
| Radial accel var | 0 | 400 | 1 | 0 |
| Tangential accel | -800 | 800 | 2 | 0 |
| Tangential accel var | 0 | 400 | 1 | 0 |

Duration is ignored while the infinite duration switch is on, which is the default.

### 10.3 Size, rotation and colour variance sliders

| Slider | Minimum | Maximum | Step | Default |
|---|---|---|---|---|
| Base start particle size | 0.2 | 40 | 0.1 | 2.5 |
| Base start size variance | 0 | 20 | 0.05 | 1 |
| Base finish particle size | 0.2 | 40 | 0.1 | 4 |
| Base finish size variance | 0 | 20 | 0.05 | 1.2 |
| Rotation start deg | -720 | 720 | 1 | 0 |
| Rotation start var deg | 0 | 360 | 1 | 0 |
| Rotation end deg | -720 | 720 | 1 | 360 |
| Rotation end var deg | 0 | 360 | 1 | 0 |
| Start colour var R, G, B | 0 | 80 | 1 | 25, 15, 15 |
| Start colour var A | 0 | 120 | 1 | 35 |
| Finish colour var R, G, B | 0 | 80 | 1 | 12, 8, 8 |
| Finish colour var A | 0 | 120 | 1 | 15 |

The four base size values are multiplied by the emitter visual scale when applied, with the scale
clamped between 0.05 and 8. Spawn spread is not scaled.

Default start colour is (200, 40, 40, 200) and default finish colour is (200, 40, 40, 0).

### 10.4 Radial sliders

These only apply, and only appear, when the emitter type is Radial.

| Slider | Minimum | Maximum | Step | Default |
|---|---|---|---|---|
| Radial max radius | 0 | 400 | 1 | 100 |
| Radial max radius var | 0 | 120 | 1 | 0 |
| Radial min radius | 0 | 400 | 1 | 10 |
| Radial min radius var | 0 | 120 | 1 | 0 |
| Rotate per second deg | -1440 | 1440 | 1 | 180 |
| Rotate per second var deg | 0 | 720 | 1 | 0 |

### 10.5 Collision sliders

Collision is off by default and is tested against a demo floor strip placed 40 px above the bottom
of the preview area.

| Slider | Minimum | Maximum | Step | Default | Clamped to |
|---|---|---|---|---|---|
| Collision radius scale | 0.1 | 3 | 0.02 | 0.8 | 0.05 to 4 |
| Elasticity | 0 | 1 | 0.02 | 0.55 | 0 to 1 |
| Friction | 0 | 1 | 0.02 | 0.45 | 0 to 1 |
| Lifetime loss on hit | 0 | 1 | 0.02 | 0 | 0 to 1 |
| Min kill speed sq | 0 | 2500 | 1 | 25 | Not clamped |
| Collision gravity X | -800 | 800 | 2 | 0 | Not clamped |
| Collision gravity Y | -800 | 800 | 2 | 180 | Not clamped |
| Collision layer mask | -1 | 255 | 1 | All layers | Not clamped |

### 10.6 Recipes

The three built-in recipes mirror in-game effects so a designer can start from something the game
actually uses.

| Setting | Blood drip | Hit burst | Radial ring |
|---|---|---|---|
| Emitter type | Gravity | Gravity | Radial |
| Infinite duration | Yes | No | Yes |
| Duration | 1 (ignored) | 0.05 | 1 (ignored) |
| Max particles | 40 | 50 | 120 |
| Emission rate | 9.6 | 800 | 35 |
| Speed | 18 | 60 | 0 |
| Speed variance | 4.5 | 30 | 0 |
| Angle | 90 degrees | 0 degrees | 0 degrees |
| Angle variance | 30 degrees | 180 degrees | 0 degrees |
| Gravity X, Y | 0, 10 | 0, 30 | 0, 0 |
| Lifespan | 0.6 | 0.45 | 2 |
| Lifespan variance | 0.15 | 0.12 | 0.3 |
| Spawn spread | 6 by 6 | 3 by 3 | 2 by 2 |
| Start size | 1.8 | 2.4 | 6 |
| Start size variance | 0.6 | 1.0 | 1 |
| Finish size | 3.0 | 4.2 | 2 |
| Finish size variance | 0.8 | 1.2 | 0.5 |
| Start colour | 255, 0, 0, 180 | 255, 0, 0, 220 | 100, 200, 255, 220 |
| Finish colour | 255, 0, 0, 0 | 225, 0, 0, 0 | 100, 200, 255, 0 |
| Start colour variance | 15, 8, 8, 40 | 20, 10, 10, 30 | 20, 20, 20, 40 |
| Finish colour variance | 8, 4, 4, 15 | 10, 5, 5, 20 | 10, 10, 10, 20 |
| Rotation start | 0 degrees, variance 0 | 0 degrees, variance 0 | 0 degrees, variance 180 |
| Rotation end | 0 degrees, variance 0 | 0 degrees, variance 0 | 360 degrees, variance 60 |
| Radial max radius | 100, variance 0 | 100 | 80, variance 15 |
| Radial min radius | 10, variance 0 | 10 | 25, variance 5 |
| Rotate per second | 360 degrees | 360 degrees | 120 degrees, variance 30 |
| Colour preset index | Red for both | Red for both | Cyan for both |
| Blend | Alpha | Alpha | Additive |
| Simulate in world space | Yes | Yes | No |

The Blood drip recipe is the mid intensity wound drip effect at an intensity factor of 1.2 applied
to a base emission rate of 8, a base speed of 15, a start size of 1.5 and a finish size of 2.5.
The Hit burst recipe is a medium cut hit: 20 base particles multiplied by a boost factor clamped
between 0.5 and 2 (2 in this case, giving 40), with 10 particles of headroom capped at 100, fired
over 0.05 seconds. Its resulting emission rate of 800 per second is twice the maximum the emission
rate slider can express, so the slider snaps back to 400 as soon as it is touched.

The radial values in the Blood drip and Hit burst recipes are inert because both are Gravity
emitters; they are set only so that switching to Radial afterwards produces a sane ring.

### 10.7 Import and export

| Action | Behaviour |
|---|---|
| Export JSON | Serialises the current settings, writes them into the on screen text box, and copies them to the system clipboard |
| Import JSON | Reads the text box; if the box is empty, falls back to the clipboard; applies the settings, refreshes every selector and rebuilds the emitter |

The text box is 120 px tall and as wide as the control column minus 24 px. Import failures are
written to the debug log and leave the current settings untouched. There is no file save or load;
the clipboard is the only transport.

## 11. Automation test scaffolding

There is effectively none. The solution contains an automation project and an automation test
project, but both are unmodified project templates that were created and never filled in.

| Project | Contents |
|---|---|
| Automation | A single stock browser automation test that navigates to an external documentation website and checks its page title |
| Automation tests | A single stub test that asserts success and verifies nothing |

Neither is referenced by the game, neither drives the game, and there is no launch flag, command
line switch or in-game hook that starts them. No game screenshots, replay recording, scripted
input playback or headless run harness exists.

Actual automated coverage lives in the ordinary unit and integration test projects:

| Test project | Test files | Individual tests |
|---|---|---|
| Core game engine tests | 212 | 877 |
| Graphics engine tests | 140 | 806 |
| Core game engine integration tests | 53 | 477 |
| Data access tests | 15 | 31 |
| Combat test tool tests | 1 | 1 |
| Common tests | 1 | 1 (empty template stub) |
| Automation tests | 1 | 1 (empty template stub) |

That is 2,194 automated checks across 423 files. None of them drive the rendered game; they
exercise rules, data and policy in isolation.

The headless combat simulation described in document 23 is the only facility in the project that
can run a real gameplay system repeatably without a human at the keyboard, and it has to be driven
by hand from its own desktop application.

## Gaps and inconsistencies

### Key binding conflicts

| Keys | Conflict |
|---|---|
| F11 | Bound to both collision diagnostics and borderless fullscreen. Both fire on the same press, so toggling the diagnostic overlay also resizes the window |
| G | Bound to both the underground debug Z slice down and the surface "previous entrance" cycle. They are separated by movement mode rather than by binding, so the same key does two unrelated things |
| R | Bound to both the underground debug camera reset and the surface "next entrance" cycle, resolved by whether the debug camera is currently offset |

### The debug panel describes the wrong keys

Every rendering and layer row in the debug status panel is labelled with a key that does not
perform that action. The labels were written for an earlier binding layout and never updated.

| Panel label | What that key actually does now | What actually performs the labelled action |
|---|---|---|
| F2 - Contours | Cycles the environment render mode | 1 |
| F3 - Mask | Cycles the creature render mode | 2 |
| F4 - DistField | Cycles the blood render mode | 7 |
| F5 - Floor | Cycles the corpse render mode | 8 |
| F6 - IntWalls | Cycles the collision render mode | Minus |
| F7 - ExtWalls | Cycles the line of sight render mode | 6 |
| F8 - Player | Cycles the combat debug render mode | Nothing; no key is bound |
| F10 - Toggle graphics | Toggles head and torso visibility | F1, roughly |
| F11 - Collision diag (needs F6 collision on) | Correct in effect | F11, but the same press also toggles fullscreen, and F6 is labelled "IntWalls" two rows above |
| D9 (arena) - Toggle particle probe | Toggles mining raycast debug, which has nothing to do with particles and is not arena specific | Nothing; there is no particle probe toggle anywhere in the game |
| R/F - Move up/down | Vertical movement is actually T for up and F for down. R is the next entrance cycle and the debug camera reset. The same wrong "R/F" label is also used as the header for the Z slice readout |

A designer reading the panel and pressing the keys it names will change entirely different things
from what the panel says. This is the single most misleading piece of tooling in the build.

### Dead or unreachable behaviour

- **The master toggle's "everything to debug" branch can never fire from a fresh screen.** It only
  triggers when all seven components are in Full Graphics, but collision, line of sight and combat
  debug all start in Invisible, so the first press always takes the reset branch. Reaching the
  other branch requires manually cycling three overlays to Full Graphics first.
- **Show player has no key.** The switch exists, defaults to on, and is displayed in the debug
  panel, but nothing can change it at runtime.
- **The Debug and Full Graphics modes are identical for collision, line of sight and combat
  debug.** Those three components read as "not invisible" only, so their three state cycle wastes
  a press on every loop.
- **The particle probe named in the debug panel does not exist.** No key, tick box or command
  anywhere in the game turns on a particle probe. The hint line is left over from a removed
  feature.

### Behavioural surprises

- **Hiding a part in the limb inspector hides it on every creature.** The panel presents itself as
  a player limb tool, but the hidden set is shared with monster rendering, so unchecking Head
  removes every monster's head as well.
- **Head and torso visibility is toggled together by a single key** with an asymmetric rule: the
  key hides both if either is currently visible, and shows both only when both are hidden. There
  is no way to hide only the torso with the keyboard.
- **Organs are listed in the limb inspector but cannot be rotated.** Selecting an organ and
  pressing an arrow key does nothing, with no feedback explaining why.
- **All three debug log severity filters default to off**, so the first time a user opens the debug
  panel the log appears broken.
- **The debug log is never written to disk and is never trimmed.** A long session accumulates every
  line in memory with no cap, and the only way to keep a log is to press Copy before quitting.
- **Line of sight rays and mining raycast debug only draw while underground.** Turning them on
  elsewhere appears to do nothing.
- **Collision diagnostics silently do nothing unless the collision overlay is visible.** The debug
  panel does at least warn about this, though it names the wrong key for the prerequisite.
- **Walk tuning changes are global and unsaved.** They affect every creature immediately and are
  lost on leaving the screen, with no readout of the original values to restore.
- **Limb inspector offsets are not saved either**, so a pose worked out over several minutes cannot
  be exported, only read off the P / Y / R column and re-entered by hand.

### Particle tester issues

- Changing the emitter type or the blend preset while particles are alive produces visual
  artefacts until Reset is pressed. The screen warns about this rather than handling it.
- There is no file save or load. Exported settings live only in the clipboard and the on screen
  text box, so a designer who copies something else loses the emitter definition.
- The collision layer mask slider runs from -1 to 255 in whole steps, which exposes a raw bitmask
  as a linear slider. There is no way to pick individual layers.
- Min kill speed squared is presented as a squared value from 0 to 2500, so the meaningful control
  range is compressed at the low end.
- The recipes mirror in-game effects by copying their numbers rather than reading them, so a change
  to the real blood or hit burst effects will silently desynchronise the tester presets.
- The Hit burst recipe sets an emission rate of 800 per second, which is double the emission rate
  slider maximum of 400. Loading the recipe works, but the value cannot be seen or restored once
  the slider is touched.
- The Blood drip and Hit burst recipes both write radial radius and rotation values that a Gravity
  emitter ignores, so the radial section shows numbers that are doing nothing.
- The screen opens claiming the Red colour preset is selected for both start and finish, but the
  live start colour is (200, 40, 40) and the Red preset is (220, 30, 30). The displayed preset and
  the actual colour do not agree until a preset button is pressed.
- The Reset button does not force a full emitter rebuild, which is exactly what the warning line
  tells the user it is for after an emitter type change.
