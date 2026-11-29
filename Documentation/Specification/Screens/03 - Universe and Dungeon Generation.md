# 03 - Universe and Dungeon Generation

This is the setup screen for a new single player run. It exposes the full parameter set that
shapes the universe the player is about to enter: how large the planets are, how many dungeons
each one holds, how rooms and corridors and doors and junctions are built, and how many monsters
are placed. The player can generate a preview of the result, inspect the generated layout in
detail, save and reload named presets, and then start the game. It is shown after "New Single
Player Game" on the main menu, and also after choosing a character in the multiplayer lobby. This
screen follows the conventions in "00 - Shared Screen Framework".

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| Entry | "New Single Player Game" on the main menu | Universe and Dungeon Generation |
| Entry | Starting generation from the Multiplayer Lobby | Universe and Dungeon Generation |
| Exit | "Back" | Main Menu |
| Exit | "Start Game" | Dungeon Game Screen, using the current parameter values |
| Exit | "Explore 3D" | Launches a separate 3D explorer application. This screen stays open behind it |

"Preview", "Inspect" and every parameter control stay on this screen. Escape does nothing.

## 2. Layout

The forge background fills the window. The title "UNIVERSE GENERATION" is centred across the top
in the largest font.

Beneath it the screen is split into three bordered columns. The left and middle columns each take
25 percent of the screen width; the preview column takes the remaining space, roughly half the
screen. The left and middle columns each scroll vertically and are far taller than the window, so
the player must scroll to reach their lower sections. The preview column does not scroll.

The left column, top to bottom, contains the groups "Presets", "Universe", "Dungeon Parameters",
"Level Allocation", "Segment Allocation" and "Multiple Dungeons".

The middle column, top to bottom, contains the groups "Monster Spawning", "Room Types",
"Corridors", "Doors", "Junctions", "Polygon Rooms" and "Spacing & Placement".

The right column is headed "Dungeon Preview" and contains, top to bottom: a controls row with the
planet dropdown and the depth stepper, a second row with the dungeon dropdown and "Reset View", a
one line information caption, a colour legend for the preview, and the preview image itself which
fills all remaining height.

Every group title is in gold. Every parameter row reads left to right as the label right aligned
in a 150 pixel column, the slider filling the middle, and the current value in yellow in a 50
pixel column on the right.

A button bar runs along the bottom of the screen: "Back", "Preview", "Inspect", "Explore 3D" and
then "Start Game" pushed to the far right.

## 3. Elements

### 3.1 Presets group (left column)

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "Presets" | Group title | Fixed text | Gold heading |
| Preset dropdown | Dropdown, 220 pixels wide | The saved preset list, or the single entry "(no presets)" when none are saved | Choosing a preset immediately loads all of its values into every control on the screen |
| "Delete" | Button, 100 by 30 pixels | Fixed label | Deletes the preset currently shown in the dropdown and rewrites the preset file |
| Preset name field | Text field, 220 pixels wide, 40 character limit | Starts as "New Preset" | Free text. Used as the name for "Add Preset" |
| "Add Preset" | Button, 130 by 30 pixels | Fixed label | Captures every current parameter value as a preset under the typed name. If a preset of that name already exists it is overwritten |
| "Update" | Button, 100 by 30 pixels | Fixed label | Overwrites the preset currently shown in the dropdown with the current parameter values, keeping its name |

### 3.2 Universe group (left column)

| Control | Default | Min | Max | Notes |
|---|---|---|---|---|
| "Segment Size:" | 64 | 8 | 256 | Steps through the fixed list 8, 16, 32, 64, 128, 256 only. Changing it recalculates the level and segment ranges below |
| "Min Planet Size:" | 2 | 1 | 10 | Changing it recalculates the level, segment and dungeon count ranges |
| "Max Planet Size:" | 4 | 1 | 10 | Changing it recalculates the level, segment and dungeon count ranges |
| "Galaxy:" | "Default Galaxy" | - | 40 characters | Free text |
| "Solar System:" | "Default System" | - | 40 characters | Free text |
| "Celestial Body:" | "Dungeon Planet" | - | 40 characters | Free text. Used as the base name for generated planets |
| "Dungeon:" | "The Dungeon" | - | 40 characters | Free text |

### 3.3 Dungeon Parameters group (left column)

| Control | Default | Min | Max |
|---|---|---|---|
| "Min Room Count:" | 1 | 1 | 1000 |
| "Room Count:" | 20 | 1 | 1000 |
| "Min Room Size:" | 8 | 1 | 1000 |
| "Max Room Size:" | 24 | 1 | 1000 |
| "Min Room Spacing:" | 10 | 1 | 1000 |
| "Max Room Spacing:" | 100 | 1 | 1000 |
| "Min Passage:" | 2 | 1 | 20 |
| "Max Passage:" | 6 | 1 | 20 |

### 3.4 Level Allocation group (left column)

Both sliders share a range that is recomputed from the largest planet size and the segment size.
With the default planet size of 4 and segment size of 64 the range is -224 to 288, and both
sliders start at the ends of that range.

| Control | Default | Min | Max |
|---|---|---|---|
| "Min Level (Z):" | -224 (the bottom of the range) | Recomputed, -224 by default | Recomputed, 288 by default |
| "Max Level (Z):" | 288 (the top of the range) | Recomputed, -224 by default | Recomputed, 288 by default |

### 3.5 Segment Allocation group (left column)

| Control | Type | Default | Min | Max |
|---|---|---|---|---|
| "All Segments" | Tick box | Ticked | - | - |
| "Random Segments" | Tick box | Unticked | - | - |
| "Min Segments:" | Slider | 1 | 1 | Recomputed, 729 by default |
| "Max Segments:" | Slider | 729 (the top of the range) | 1 | Recomputed, 729 by default |

"All Segments" and "Random Segments" are mutually exclusive: ticking either one unticks the other.
Both can be unticked at once.

### 3.6 Multiple Dungeons group (left column)

| Control | Default | Min | Max |
|---|---|---|---|
| "Min Dungeons:" | 1 | 1 | Recomputed, 1000 by default |
| "Max Dungeons:" | 1 | 1 | Recomputed, 1000 by default |
| "Min Levels/Dng:" | 2 | 1 | 100 |
| "Max Levels/Dng:" | 10 | 1 | 100 |
| "Min Lvl Gap:" | 1 | 1 | 50 |
| "Max Lvl Gap:" | 3 | 1 | 50 |

The dungeon count maximum is an estimate of how many separate dungeons fit in the allocated space.
It is recalculated whenever room counts, room sizes, spacings, passage widths, level allocation,
segment allocation or per-dungeon level counts change, and the current dungeon count values are
clamped into the new range.

### 3.7 Monster Spawning group (middle column)

| Control | Default | Min | Max |
|---|---|---|---|
| "Base Budget:" | 500 | 1 | 100000 |
| "Max/Room:" | 20 | 1 | 200 |
| "Max/Corridor:" | 5 | 1 | 50 |
| "Max/Level:" | 2000 | 1 | 2000 |

### 3.8 Room Types group (middle column)

| Control | Type | Default |
|---|---|---|
| "Circles" | Tick box | Ticked |
| "Squares" | Tick box | Ticked |
| "Rectangles" | Tick box | Ticked |
| "Polygons" | Tick box | Ticked |

### 3.9 Corridors group (middle column)

| Control | Default | Min | Max |
|---|---|---|---|
| "Min Corridor Len:" | 5 | 1 | 1000 |
| "Max Corridor Len:" | 50 | 1 | 1000 |
| "Min Corridor W:" | 2 | 1 | 20 |
| "Max Corridor W:" | 6 | 1 | 20 |

### 3.10 Doors group (middle column)

| Control | Default | Min | Max |
|---|---|---|---|
| "Min Doors/Corr:" | 0 | 0 | 100 |
| "Max Doors/Corr:" | 3 | 0 | 100 |
| "Min Doors/Room:" | 1 | 0 | 100 |
| "Max Doors/Room:" | 4 | 0 | 100 |
| "Min Door Width:" | 1 | 1 | 10 |
| "Max Door Width:" | 3 | 1 | 10 |
| "Door Spacing:" | 3 | 1 | 10 |
| "Locked Doors %:" | 15 | 0 | 100 |

"Swing Mode:" is a dropdown, 200 pixels wide, with exactly three entries: "Swing Both Ways",
"Swing One Way" and "Random". The default is "Random".

### 3.11 Junctions group (middle column)

| Control | Default | Min | Max |
|---|---|---|---|
| "Junction/Room %:" | 50 | 0 | 100 |
| "Cross %:" | 20 | 0 | 100 |
| "T-Junction %:" | 20 | 0 | 100 |
| "Right Turn %:" | 15 | 0 | 100 |
| "Left Turn %:" | 15 | 0 | 100 |
| "Dead End %:" | 15 | 0 | 100 |

The five type percentages sit under the grey caption "Junction Type % (must sum to 100)". Below
them is a running total label reading "Total: 85%" at the default values. The total is drawn in
light green when it equals exactly 100 and in red otherwise. At the default settings the total is
85, so the label starts red.

### 3.12 Polygon Rooms group (middle column)

| Control | Default | Min | Max |
|---|---|---|---|
| "Min Vertices:" | 5 | 3 | 32 |
| "Max Vertices:" | 12 | 3 | 32 |

### 3.13 Spacing & Placement group (middle column)

| Control | Default | Min | Max |
|---|---|---|---|
| "Structure Spacing:" | 2 | 0 | 100 |
| "Place Attempts:" | 20 | 1 | 100 |
| "Stair Chance %:" | 15 | 1 | 100 |

"Dungeon Seed:" is a text field 140 pixels wide with a 12 character limit, starting at "0". Next
to it is a "Regen" button, 80 by 30 pixels, which replaces the field contents with a fresh number
taken from the system clock.

### 3.14 Dungeon Preview panel (right column)

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "Dungeon Preview" | Group title | Fixed text | Gold heading |
| "Planet:" | Dropdown, 200 pixels wide | The generated planet names, or "(click Preview)" before any preview exists | Choosing a planet switches the preview to it, resets zoom and pan, and jumps to that planet's first dungeon level |
| "Down" | Button, 100 by 30 pixels | Fixed label | Moves the preview one depth slice down. Holding it repeats after 0.35 seconds at roughly 17 steps a second |
| "Up" | Button, 100 by 30 pixels | Fixed label | Moves the preview one depth slice up, with the same hold to repeat behaviour |
| Depth readout | Label, yellow | "Z: -" before any preview, then for example "Z: 12  (-224 to 288)" | Shows the current slice and the full available range |
| "Dungeon:" | Dropdown, 200 pixels wide | "(all)" plus one entry per dungeon on the current planet, named "Dungeon 0", "Dungeon 1" and so on | Choosing a dungeon jumps the preview to that dungeon's first level and flashes a red box around its surface entrance for 3 seconds. "(all)" clears the highlight |
| "Reset View" | Button, 120 by 30 pixels | Fixed label | Returns zoom to 1x, recentres the view and clears the entrance highlight |
| Information caption | Label, light grey, wrapping | "Click Preview to generate" before any preview | After generating it reads the planet name, radius, dungeon count, room count, level count, the number of dug tiles on the current slice, the number of stair tiles on the slice, the matching level number if the slice sits on one, and the zoom factor when it is not 1x |
| Colour legend | Row of 12 pixel colour swatches with captions, 7 per line | Fixed | "Rock", "Floor", "Shaft", "Stairs", "Room", "Corridor", "Door", "Cross", "T-Junc", "R-Turn", "L-Turn", "Dead End", "Stair Junc" |
| Preview image | Image, 256 by 256 pixel source scaled to fit | Generated cross section | Shows a single horizontal slice through the currently selected planet at the current depth. Areas outside the planet are black |

### 3.15 Button bar

| Element | Type | Behaviour |
|---|---|---|
| "Back" | Button, at least 200 pixels wide | Returns to the main menu, discarding any unsaved parameter changes |
| "Preview" | Button, at least 200 pixels wide | Generates every planet and all of its dungeons and fills the preview panel |
| "Inspect" | Button, at least 200 pixels wide | Opens the layout inspector window for the currently previewed planet |
| "Explore 3D" | Button, at least 200 pixels wide | Writes the current parameters out and launches a separate 3D explorer application |
| "Start Game" | Button, at least 250 pixels wide | Builds the world from the current parameters and enters the dungeon |

### 3.16 Layout inspector window

Opened by "Inspect". It is a draggable, resizable window titled "Dungeon Inspector" in gold,
sized at 70 percent of the screen width and 85 percent of the height and centred. The screen
behind it is dimmed. It contains a scrolling expandable tree and a "Close" button, 150 by 50
pixels, at the bottom right.

The tree is rooted at the planet, shown as its name and radius. Under it:

- "Summary", expanded by default, listing "Dungeons", "Levels", "Rooms", "Corridors", "Junctions",
  "Doors", "Surface Entries", "Allocated Segments" and "Total Voxels Dug", each with its count.
- One node per dungeon, headed "Dungeon 0  (Levels: 4, Rooms: 20)" or similar, containing
  sub-groups "Levels", "Rooms", "Corridors", "Junctions" and "Doors". Each sub-group is titled with
  its own count and lists one row per item with its coordinates and dimensions.
- "Surface Entries", listing the coordinates of each dungeon entrance and which dungeon it belongs
  to.

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Change a parameter | Drag a slider | The yellow value readout updates live and the setting is applied immediately |
| Nudge a parameter | Left click the "-" or "+" button at either end of a slider | The value moves by exactly 1 and stops at the end of the range |
| Toggle an option | Left click a tick box | The option toggles. "All Segments" and "Random Segments" also untick each other |
| Type a name or seed | Click a text field and type | The field accepts text up to its character limit |
| Reroll the seed | Left click "Regen" | The seed field is replaced with a fresh number from the system clock |
| Scroll a parameter column | Mouse wheel over the left or middle column | The column scrolls vertically |
| Generate the preview | Left click "Preview" | The caption changes to "Generating...", every planet and dungeon is generated, and the preview panel fills in. The screen is unresponsive while this runs |
| Change depth | Left click "Down" or "Up", or hold either | The preview moves one slice per press and repeats while held |
| Change planet | Choose from "Planet:" | The preview switches planet and resets zoom and pan |
| Focus a dungeon | Choose from "Dungeon:" | The preview jumps to that dungeon's first level and highlights its entrance in red for 3 seconds |
| Zoom the preview | Mouse wheel anywhere on the screen once a preview exists | Each notch multiplies the zoom by 1.15 or divides it by 1.15, clamped to a minimum of 0.25x and a maximum of 16x |
| Pan the preview | Hold the right mouse button and drag, anywhere on the screen once a preview exists | The preview slides with the cursor |
| Reset the view | Left click "Reset View" | Zoom returns to 1x and the view recentres |
| Inspect the layout | Left click "Inspect" | The "Dungeon Inspector" window opens over the screen |
| Expand a tree branch | Left click the green square next to a tree node | The branch expands and the square turns orange |
| Close the inspector | Left click "Close" | The window is removed |
| Save a preset | Type a name and left click "Add Preset" | The full parameter set is saved under that name and selected in the dropdown |
| Overwrite a preset | Choose a preset then left click "Update" | The preset keeps its name and takes the current parameter values |
| Load a preset | Choose an entry in the preset dropdown | Every control on the screen is set from the preset |
| Delete a preset | Choose a preset then left click "Delete" | The preset is removed with no confirmation |
| Start the run | Left click "Start Game" | The world is built and the dungeon screen opens |
| Abandon | Left click "Back" | Returns to the main menu. Unsaved parameter changes are lost |

## 5. Dynamic content and states

Four slider ranges are not fixed and are recomputed as the player works:

- "Min Level (Z)" and "Max Level (Z)" derive their range from the largest planet size and the
  segment size. Increasing either widens the range; the current values are clamped into it.
- "Min Segments" and "Max Segments" derive their maximum from the largest planet size, as the
  number of segments a sphere of that size can touch.
- "Min Dungeons" and "Max Dungeons" derive their maximum from an estimate of how many dungeons fit
  in the allocated space, capped at 1000.

When a range changes, the affected sliders are rebuilt and their yellow readouts refresh in place.

The "Total:" label under the junction percentages recolours live as the five percentages are
dragged.

The preview panel is empty until "Preview" is pressed. Both dropdowns show placeholder entries
until then, and "Inspect" does nothing. Generation runs on the main thread, so the whole screen
freezes for its duration; with large planet sizes and high room counts this can be a long pause
with no feedback beyond the caption reading "Generating...".

Presets are loaded from disk when the screen opens and saved back every time one is added, updated
or deleted. A preset stores every parameter on the screen including the four region names and the
dungeon seed.

## 6. Validation, errors and empty states

| Situation | Behaviour |
|---|---|
| No presets saved | The preset dropdown shows the single entry "(no presets)". "Delete" and "Update" do nothing |
| "Add Preset" with an empty or whitespace only name | The click is ignored with no message |
| Adding a preset whose name already exists | The existing preset is silently overwritten with no warning |
| Preset file cannot be read | The list is treated as empty and shows "(no presets)". No message is shown |
| Preset file cannot be written | The change stays in memory only. No message is shown |
| Junction percentages do not sum to 100 | The "Total:" label turns red. Nothing else is blocked; "Preview" and "Start Game" both still work |
| A "Min" value set above its matching "Max" | Allowed on every paired slider. No warning is shown and no correction is made |
| "Inspect" pressed before generating | Nothing happens at all |
| "Explore 3D" pressed when the 3D explorer is not built | Nothing visible happens. The failure is only reported to a developer console |
| Preview before generation | The preview image is solid black and the caption reads "Click Preview to generate" |
| Non numeric text in "Dungeon Seed:" | Silently ignored, and the previously accepted seed is kept |

## 7. Gaps and inconsistencies

- **The junction percentages start invalid.** The caption says "must sum to 100" but the defaults
  are 20, 20, 15, 15 and 15, which total 85, so the total label is red the moment the screen opens.
  Nothing prevents starting a game in this state, so the rule is stated but never enforced.
- **The preview does not correspond to the game that gets started.** "Preview" and "Start Game"
  each take a fresh seed from the system clock, so the layout the player just inspected is not the
  layout they get. There is no way to lock the preview and play it.
- The "Dungeon Seed:" field defaults to "0" and is carried into the run, but it does not control
  the preview, so its effect is invisible on this screen.
- Mouse wheel zoom and right button drag panning are active over the entire screen, not just the
  preview panel. Once a preview exists, scrolling the left or middle parameter column also zooms
  the preview.
- No paired slider enforces its partner. Minimums can exceed maximums for room count, room size,
  spacing, passage, corridor length and width, doors, levels, segments, dungeon count and polygon
  vertices, with no warning anywhere.
- All four "Room Types" tick boxes can be unticked at once, leaving no room shape available.
- Nothing on the screen explains what any parameter does. There are no tooltips, no help text and
  no units, and several labels are abbreviated to the point of being unreadable, such as
  "Min Levels/Dng", "Min Lvl Gap", "Min Doors/Corr", "Max Corridor W" and "Place Attempts".
- "Preview" blocks the whole application while it generates every planet and every dungeon, with
  no progress indication and no way to cancel.
- Preset "Delete" removes a preset immediately with no confirmation, and "Add Preset" silently
  overwrites an existing preset of the same name.
- The preview legend lists "Stairs" in white but the surface entrance markers are also drawn white
  and have no legend entry, so the two cannot be told apart.
- "Explore 3D" appears as an ordinary player facing button but depends on a separate developer
  build being present; when it is missing the button silently does nothing.
- The two parameter columns are much taller than the screen with no section navigation, so reaching
  "Spacing & Placement" or "Multiple Dungeons" needs a long scroll.
- "Min Room Count" and "Room Count" sit next to each other with no explanation of how they relate.
- The segment allocation tick boxes can both be off, which leaves the segment allocation mode
  undefined from the player's point of view.
- The title says "UNIVERSE GENERATION" while the screen is reached through "New Single Player
  Game" and the button bar ends in "Start Game", so the naming of the step is inconsistent.
