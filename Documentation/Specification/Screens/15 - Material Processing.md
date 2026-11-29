# 15 - Material Processing

The Material Processing screen is where the player turns raw mined material into refined
material, waste and byproducts, or extracts essence from it. The player picks a material
stack out of the character inventory, moves an amount of it into a processing queue,
chooses a process type, sets the heat (or force) and magic infusion levels, and runs the
process. The screen shows the resulting outputs and the full property sheet of whatever is
selected. It is reached from the Crafting Workshop hub, both from the main menu and from
inside a dungeon run.

## 1. Entry and exit

| Direction | Trigger | Goes to |
|---|---|---|
| In | "Manage Materials" on the Crafting Workshop hub (opened from the main menu) | Material Processing |
| In | "Manage Materials" on the Crafting Workshop hub (opened from the pause or crafting hotkey during a dungeon run) | Material Processing, with any active scrap objects in the current dungeon offered for reprocessing |
| Out | "Back" button on the bottom bar | Back to the Crafting Workshop hub it was opened from. The inventory is consolidated and saved to the character first |

There is no other exit. There is no keyboard shortcut to leave the screen.

## 2. Layout

A single title, "Material Processing", sits centred at the top in the largest font.

Below it the screen is split into three vertical columns. The left column takes 35 percent
of the width, the centre column 20 percent and the right column 45 percent. Each panel has
a bordered frame with a small gold caption bar overlapping its top edge.

The left column is stacked top to bottom: the "Inventory" panel, then the "Processing
Queue" panel, and, only when the player entered from a dungeon run that has scrap lying
about, a third "Scrap" panel. The Inventory panel holds a "Filter:" field with a
"Search..." placeholder, a sortable table of material stacks, and a row of six quantity
buttons underneath. The Processing Queue panel holds a table only. The Scrap panel holds a
table, a green yield preview line and a "Reprocess Scrap" button.

The centre column is captioned "Input". From the top it holds a large picture of the
selected material with its name underneath, then the "Select Process" heading with a
process dropdown and four read only recipe lines, then the "Adjust Process Settings"
heading with the heat slider, the "Magic Infusion" label and its slider, the current heat
readout, three risk lines, the "Begin Processing" button, a "Process All" checkbox and a
red error line.

The right column has a row of three equally sized picture panels along the top, captioned
"Primary Output", "Waste" and "Byproduct" before anything has been processed. Below them,
filling the rest of the column, is the "State" panel: a large picture on the left, four
identity lines on the right, then a "Properties" block and a "Magic" block of numbers.
When an extraction process produces essence, this panel is replaced by an essence graphic,
the amount extracted and a decorative subtitle line.

A bar runs along the bottom of the screen with the "Back" button on the left and the
character essence total on the right, reading "Essence: 0.0". A yellow developer text line
sits in the top right corner reading "DEBUG: Main, Inventory, Queue, Selected, Controls,
Output, Resources".

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "Material Processing" | Title text | Fixed | Static |
| "Inventory" | Panel caption | Fixed | Static |
| "Filter:" with "Search..." field | Text field | Player typed | Filters the inventory table to stacks whose material name contains the typed text, case insensitive. Applies on every keystroke |
| Inventory table | Sortable table | The character's stored material chunks, merged into stacks that share material, state, purity, tier, tags and yield | Columns are "Name", "Tier", "Purity", "Volume", "Weight", "Essence" and "Est.Yield". Every column header is a button that sorts by that column, clicking again reverses the order. Clicking a row selects the stack, loads its available recipes and fills the State panel. "Est.Yield" text is coloured green for High, amber for Medium and red otherwise |
| "+1", "+10", "+100", "+1K", "+10K" | Buttons | Fixed | Move that many kilograms of the selected material from the inventory into the processing queue, splitting a stack if the amount is smaller than the stack. If the player asks for more than exists, everything available is moved |
| "Clear" | Button | Fixed | Returns everything in the processing queue to the inventory |
| "Processing Queue" | Panel caption | Fixed | Static |
| Processing queue table | Table | Material moved out of the inventory | Columns are "Name", "Tier", "Volume", "Weight". Rows can be clicked but selection has no effect. No filter field |
| "Scrap" | Panel caption | Fixed | Only present when the screen was opened from a dungeon run that contains active scrap objects |
| Scrap table | Table | Active scrap objects in the current dungeon that have a material and a mass above zero | Columns are "Material", "Mass(kg)" and "Yield". Selecting a row writes a green preview line reading "Yields <mass> of <material>" |
| "Reprocess Scrap" | Button | Fixed | Converts the selected scrap into a material stack at 90 percent of the scrap mass, with purity fixed at 85 percent and yield fixed at 1.0, adds it to the inventory, removes the scrap from the world and saves the character |
| Selected material picture | Picture panel with caption | The icon of the selected material | Clicking it re-fills the State panel with the selected material |
| "Select Process" | Section heading | Fixed | Static |
| Process type dropdown | Dropdown | The process types that have a recipe for the selected material. Possible values are "Mechanical", "Thermal", "Purification", "Stabilisation" and "Extraction" | Changing it loads the matching recipe for the selected material and refreshes every recipe line. Shows the single entry "No recipes available" when the selected material has no recipes |
| Heat or force range line | Text | Recipe driven | Reads "Heat: <min>C - <max>C" for a heat based recipe, or "Force Required: <value>N" for a mechanical recipe. Blank if the recipe declares neither. Starts as "Heat: 600C - 1200C" |
| Optimal heat line | Text | Recipe driven | Reads "Optimal Heat: <value>C". Blank for mechanical recipes. Starts as "Optimal Heat: --" and becomes "Optimal Heat: 800C" for the startup recipe |
| Needed state line | Text | Recipe driven | Reads "Needed State: <state>", for example "Needed State: Granular". Starts as "Needed State: --" |
| Minimum tier line | Text | Recipe driven | Reads "Minimum Tier Required: <number>". Starts as "Minimum Tier Required: --" |
| "Adjust Process Settings" | Section heading | Fixed | Static |
| Heat slider | Slider | Player set | Range 0 to 1500 in steps of 10. Drives the heat, or the force in newtons for a mechanical recipe. Default 800 for the recipe loaded at startup, and the optimal heat of whichever recipe is loaded afterwards |
| "Magic Infusion" | Label | Fixed | Static |
| Magic slider | Slider | Player set | Range 0 to 100 in steps of 1. Default 0. The value is also the essence cost of the run |
| Heat readout | Text | Slider driven | Reads "<value>C", or "<value>N" for a mechanical recipe. Starts as "800C" |
| Destabilisation line | Text, orange | Magic slider driven | Reads "Destabilisation: <percent>". Starts as "Destabilisation: 0%" |
| Catastrophic line | Text, red | Magic slider driven | Reads "Catastrophic: <percent>". Starts as "Catastrophic: 0%" |
| Potential modifiers line | Text | Magic slider driven | Reads "Potential Modifiers: <number>". Starts as "Potential Modifiers: 0" |
| "Begin Processing" | Button | Fixed | Runs the process. See User actions |
| "Process All" | Checkbox | Player set | Default off. When off, only the first queue entry is processed. When on, the whole queue is processed into one combined output |
| Combine error line | Text, red | Validation | Blank normally. See Validation |
| "Primary Output", "Waste", "Byproduct" | Picture panels with captions | Result of the last run | Before anything is processed they show their fixed captions and no picture. After a run each shows the output material name and icon, or the caption "None" when that output slot is empty. Clicking one fills the State panel with that output. A failed run writes the outcome text in red on the Primary Output panel |
| "State" | Panel caption | Fixed | Static |
| State identity lines | Text | Selected or clicked material | "Name: <material>", "Tier: <number>", "Volume: <volume>   Weight: <mass>" and the material state on its own line. All start as "--" |
| "Properties" block | Text lines | Selected material | "Flexibility:", "Purity:", "Stability:", "Density:", "Strength:", "Durability:", all starting as "--" |
| "Magic" block | Text lines | Selected material | "Essence:", "Magic Affinity:", "Magic Conductivity:", all starting as "--" |
| Essence extraction display | Overlay inside the State panel | Result of an extraction | Replaces the whole State panel content with an essence graphic, a large blue line reading "<amount> Essence Extracted" and a decorative subtitle line |
| "Back" | Button | Fixed | Consolidates and saves the inventory, then leaves |
| Essence total | Text, purple | Character essence | Reads "Essence: <amount>" to one decimal place. Updates after any run that spends or produces essence |
| Debug line | Text, yellow | Developer toggles | Always visible in the top right corner. Lists which layout regions are flagged for debug drawing |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Filter the inventory | Type in the "Search..." field | The table redraws showing only matching material names |
| Sort the inventory | Click any inventory column header | Rows sort by that column ascending, clicking the same header again reverses the direction |
| Select a material | Click an inventory row | The material becomes the selected input, its picture and name appear in the centre column, its full property sheet appears in the State panel, the process dropdown reloads with the process types available for it, and the first available recipe is loaded with its optimal heat |
| Queue material | Click "+1", "+10", "+100", "+1K" or "+10K" | That many kilograms move from inventory to the processing queue |
| Empty the queue | Click "Clear" | Every queued stack goes back to the inventory |
| Change process type | Pick an entry in the process dropdown | The matching recipe loads, the heat slider jumps to that recipe's optimal heat and all four recipe lines update |
| Set heat or force | Drag the heat slider | The readout updates immediately |
| Set magic infusion | Drag the magic slider | The three risk lines update immediately. The value is the essence that will be spent |
| Choose combined output | Tick or clear "Process All" | Ticking makes the run consume the whole queue at once. Clearing it makes the run consume only the first queue entry. Either change clears the error line |
| Run the process | Click "Begin Processing" | If nothing blocks it, the process runs. The three output panels update, the State panel shows the primary output or the essence display, the consumed entries leave the queue, any produced material is added to the inventory, essence is spent for magic infusion and gained from extraction, and the character is saved |
| Inspect an output | Click the "Primary Output", "Waste" or "Byproduct" picture | The State panel fills with that output's property sheet |
| Reprocess scrap | Select a scrap row, click "Reprocess Scrap" | The scrap becomes material at 90 percent of its mass and disappears from the dungeon |
| Leave | Click "Back" | Inventory is consolidated, saved to the character, and the Crafting Workshop hub reopens |

## 5. Dynamic content and states

The inventory is built from the current character's stored material chunks. Stacks with the
same material, state, purity, tier, tags and yield are merged into a single row, both when
the screen opens and after every run. There is no loading spinner - the screen is built
after the data is read, so the tables are correct from the first frame.

The process type dropdown is entirely data driven: it lists only the process types that
have a recipe for the currently selected material, and the four recipe lines below it are
read straight from that recipe. Materials with no recipe leave the dropdown showing a
single "No recipes available" entry.

Risk figures react live to the magic slider using the recipe's own magic parameters where
it defines them, otherwise the shared defaults.

The Scrap panel only exists when the screen was opened from a dungeon run that contains
active scrap. It is not created at all otherwise, so the left column has two panels rather
than three.

The State panel has two mutually exclusive modes. Normally it shows the property sheet.
After an extraction process that produces energy it switches to the essence display and
stays there until another material or output is clicked.

The output pictures keep the results of the last run until the next one; they are not
cleared when the queue or the selection changes.

## 6. Validation, errors and empty states

Pressing "Begin Processing" is blocked, with nothing happening on screen, when the
processing queue is empty or when no recipe is loaded. Both cases are only reported to the
developer log, not to the player.

Pressing "Begin Processing" with "Process All" ticked and more than one different material
in the queue is blocked and the red line reads "Error: Can only combine like materials."

Pressing "Begin Processing" with the magic slider above zero and less character essence
than the slider value is blocked and the red line reads "Not Enough Essence".

A run that fails still counts as a run: the outcome text is written in red across the
Primary Output panel. The possible texts are "SUCCESS", "DESTABILISED", "CATASTROPHIC
FAILURE", "FAILED (Input Preserved)", "FAILED (Input Ruined)" and "UNKNOWN OUTCOME". Only
the failure texts are drawn on the panel.

An empty inventory shows an empty table with headers only. There is no "no materials"
message. The same is true of the processing queue and the scrap table. A filter that
matches nothing also just leaves an empty table.

Output slots that a recipe does not produce show the caption "None" with no picture.

## 7. Gaps and inconsistencies

- The yellow debug line in the top right corner is always on screen. It is developer text
  and should not be visible to a player.
- Function keys F1 to F9 toggle developer debug regions while the screen is open. They are
  undocumented on screen and the toggles currently have no visible effect because the debug
  tinting is disabled, so pressing them only changes the yellow debug line.
- At startup the heat readout says "800C" but the heat slider knob sits at 0. The slider is
  only moved into position when a material is selected, so the readout and the control
  disagree until the player clicks an inventory row.
- The screen opens with a hardcoded example recipe for smelting iron ore loaded, which is
  why the recipe lines read "Heat: 600C - 1200C", "Optimal Heat: 800C" and "Needed State:
  Granular" before the player has selected anything.
- The queue table lets the player click a row and highlights it, but nothing uses that
  selection. Individual entries cannot be removed; the only option is "Clear", which empties
  the whole queue.
- The two blocked cases with no on screen message (empty queue, no recipe) leave the player
  with a button that appears to do nothing.
- There is no prediction display. The screen computes an expected yield, quality grade and
  magic risk tier before a run but never shows any of it, so the player cannot see the
  likely result before committing.
- The "Est.Yield" column colours anything that is neither High nor Medium in red, including
  a missing grade, so an unknown grade looks like a bad grade.
- The essence display subtitle uses non ASCII decorative characters around the words
  "Essence Energy" which do not exist in the bitmap font and render as missing glyphs.
- Purity of reprocessed scrap is fixed at 85 percent and yield at 1.0 regardless of the
  source object, so scrap quality is not carried through.
- The screen has no undo. Material moved to the queue and then processed is gone even if the
  outcome was a ruinous failure.
