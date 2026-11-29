# 13 - Part Authoring

Part Authoring is the part definition editor. It is where a part is created as a template for the whole game: given a name, a category, a width and height, a sprite, and a set of anchor points clicked directly onto a preview of the part. Parts saved here go straight into the shared part library, so they immediately become available in the Assembly Canvas part picker and the Part Library. The player reaches it from the Crafting Workshop Hub with "Build Parts". It edits definitions only; it does not fabricate a physical part, spend materials or produce a quality value.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | "Build Parts" on the Crafting Workshop Hub | Part Authoring, with the alphabetically first part in the library already selected and loaded into the editor. If the library is empty, a blank new part is created instead |
| Out | "Back" | Crafting Workshop Hub. Unsaved edits are discarded without warning |

## 2. Layout

Four columns across a very dark background, with 10 pixels of padding round the screen.

The first column is 200 pixels wide, headed "Parts", and holds a scrolling list of every part in the library sorted alphabetically by name. The second column is also 200 pixels wide, headed "Sprites", and holds a scrolling list of the sprite files available for the currently chosen category.

The third column is the editor and takes all the remaining width. It is a two column form, label on the left and control on the right, running top to bottom: "Name", "Category", "Width", "Height", "Sprite", then an "Anchor Placement" heading with a row of three buttons under it, then "Anchor X (0..1)" and "Anchor Y (0..1)" with an "Apply Anchor" button under them, and finally a row of four action buttons.

The fourth column is 480 pixels wide and is the interactive preview. It is a dark box with a grey 2 pixel border. The part is drawn centred inside it with 20 pixels of padding, scaled to fit while keeping the ratio of the width and height currently typed in the editor. Anchors are drawn on top as small 8 pixel squares.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "Parts" | Column heading | Fixed text | Static |
| Part list | Scrolling list | The shared part library | One row per part showing its display name, sorted alphabetically, case insensitive. Selecting a row loads that part into the editor and the preview |
| "Sprites" | Column heading | Fixed text | Static |
| Sprite list | Scrolling list | Sprite files on disk for the chosen category | First entry is always "(None)", followed by every sprite in the part image folder for the currently chosen category. Selecting one loads it and draws it in the preview |
| "Name" | Label and text field | Player typed | The part's display name. No length limit. Blank is allowed while editing |
| "Category" | Label and drop down | Fixed list | Options are "Structural", "Finishing", "Augment". A new part defaults to "Structural". Changing it reloads the sprite list from that category's image folder |
| "Width" | Label and text field | Player typed | Numeric. Defaults to "40" on a new part. Typing updates the preview shape immediately. Values must be greater than zero to take effect |
| "Height" | Label and text field | Player typed | Numeric. Defaults to "120" on a new part. Typing updates the preview shape immediately. Values must be greater than zero to take effect |
| "Sprite" | Label and drop down | Same list as the sprite column | Mirrors the sprite column selection. This dropdown's value is what gets saved |
| "Anchor Placement" | Section label | Fixed text | Static |
| "Place Major" | Button | Fixed text | Sets the placement mode so the next click on the preview creates a major anchor. This is the mode a fresh screen starts in |
| "Place Augment" | Button | Fixed text | Sets the placement mode so the next click on the preview creates an augment anchor |
| "Remove Anchor" | Button | Fixed text | Deletes the currently selected anchor and clears the selection |
| "Anchor X (0..1)" | Label and text field | Selected anchor | The anchor's horizontal position across the part, 0 at the left edge and 1 at the right. Defaults to "0.50". Updated automatically when an anchor is selected or placed |
| "Anchor Y (0..1)" | Label and text field | Selected anchor | The anchor's vertical position down the part, 0 at the top and 1 at the bottom. Defaults to "0.50". Updated automatically when an anchor is selected or placed |
| "Apply Anchor" | Button | Fixed text | Writes the two typed values back to the selected anchor, each clamped to the range 0 to 1 |
| "Save" | Button | Fixed text | Writes the part to the shared library and reselects it |
| "New" | Button | Fixed text | Starts a blank part in the editor without saving anything |
| "Delete" | Button | Fixed text | Removes the currently selected saved part from the library |
| "Back" | Button | Fixed text | Returns to the Crafting Workshop Hub |
| Preview box | Interactive panel | Working part | Draws the part's sprite stretched to the part's shape, or a plain grey rectangle with a white outline when no sprite is chosen. Clicking inside it places or selects anchors |
| Anchor markers | Drawing | Working part anchors | 8 by 8 pixel squares. Major anchors are amber, augment anchors are pale blue, and the selected anchor is orange |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Open a part for editing | Click a row in the "Parts" list | Loads its name, category, width, height, sprite and anchors into the editor and preview, and clears the anchor selection |
| Rename | Type in "Name" | Held in the editor until "Save" |
| Change category | Select in "Category" | The sprite list reloads with that category's images. The category is applied on "Save" |
| Resize | Type in "Width" or "Height" | The preview reshapes as you type, keeping the aspect ratio inside the preview box |
| Choose a sprite | Click a row in the "Sprites" list | The image loads and is drawn in the preview stretched to the part shape, and the "Sprite" dropdown updates to match |
| Clear the sprite | Choose "(None)" in the sprite list | The preview falls back to a grey placeholder rectangle |
| Choose the anchor type | Click "Place Major" or "Place Augment" | Sets which kind of anchor the next preview click creates. The mode stays set until changed |
| Place an anchor | Left click inside the part in the preview | Adds an anchor of the current type at that point, sets it as the selected anchor, and fills the X and Y fields with its position |
| Select an anchor | Left click within 10 pixels of an existing anchor | Selects it, turns it orange, and loads its position into the X and Y fields |
| Nudge an anchor by number | Type into "Anchor X (0..1)" and "Anchor Y (0..1)" then click "Apply Anchor" | Moves the selected anchor to the typed position, clamped to 0 to 1 |
| Delete an anchor | Click "Remove Anchor" with an anchor selected | Removes it from the working part |
| Save | Click "Save" | Writes the part to the library, rebuilds the parts list, and reselects the saved part |
| Start a new part | Click "New" | Loads a blank part named "New Part", category "Structural", width 40, height 120, no sprite and no anchors |
| Delete a part | Click "Delete" | Removes the selected saved part from the library and reloads the list. If the list becomes empty, a blank new part is loaded |
| Leave | Click "Back" | Returns to the Crafting Workshop Hub |

## 5. Dynamic content and states

The parts list is the shared library, so it shows both the parts shipped with the game and anything the player has authored, with no visual distinction between the two. Saving or deleting rewrites the library file immediately, and the change is visible everywhere else in the game that lists parts.

The sprite list is read from the game's image folder for the selected category at the moment the category changes or a part is loaded, so the options offered are always the images that actually exist for that category. If the folder is missing, only "(None)" is offered.

The preview is live. The part rectangle rescales as the width and height fields are typed, and anchors keep their relative positions because they are stored as a fraction of the part rather than in pixels. Anchors placed by clicking are given a snap radius of 20, whereas the parts shipped with the game use 30, so hand placed anchors have a slightly tighter snapping window on the Assembly Canvas.

Saving normalises the part. Anchor slot names are renumbered in order as "major_0", "major_1" and so on, and separately as "augment_0", "augment_1" and so on, so the stored names always match the order the anchors were placed. A brand new part is given an identifier derived from its name in lower case with every non alphanumeric character replaced by an underscore; an existing part keeps the identifier it already had, so renaming an existing part does not create a duplicate.

There is no loading state and no save confirmation. The screen never reports success.

## 6. Validation, errors and empty states

Validation happens silently at save time and nothing is ever shown to the player:

- A blank or whitespace name is saved as "Unnamed Part".
- A width or height that cannot be read as a number falls back to the value the part already had.
- A width or height that is zero or negative is saved as 1.
- A category that cannot be read falls back to "Structural".
- A sprite of "(None)" or blank is saved as no sprite.

"Apply Anchor" does nothing at all if no anchor is selected or if either field cannot be read as a number. "Remove Anchor" does nothing if no anchor is selected. "Delete" does nothing if the part in the editor has never been saved. None of these show a message.

The empty state is that the library cannot be empty for long: if there are no parts, the screen immediately loads a blank "New Part" into the editor, and deleting the last part does the same. The sprite list is never empty because "(None)" is always present. A part with no anchors previews as a plain rectangle with nothing on it.

## 7. Gaps and inconsistencies

- Saving an existing part silently strips most of its data. Only name, category, width, height, depth, anchors and sprite are written back. The allowed material categories, the assembly role, the damage type, the contact weight, the thickness, container capacity, wearable body parts and alternate sprites are all dropped. Opening a shipped part such as "Long Blade" and pressing "Save" without changing anything turns it into a part with no damage type, no weapon role and no material restrictions.
- The width and height fields have no units on screen, and their defaults do not match the rest of the game. Every part shipped with the game is measured in metres and is under two metres, but a new part defaults to 40 by 120. Because the Assembly Canvas charges width times height times 100 kilograms of material, a part authored with the defaults would cost 480,000 kilograms and can never be built.
- There is no depth field, so every new part is authored 1 metre deep, which is far outside the range of the shipped parts and directly affects mass and volume.
- Grip anchors cannot be authored. There are only "Place Major" and "Place Augment" buttons, yet grip anchors decide where a weapon is held and every shipped weapon frame has one. Any part authored on this screen therefore has no grip point.
- There is no way to author how many children an anchor accepts. Every hand placed anchor allows exactly one child and never multiple.
- Nothing on screen shows which placement mode is active. "Place Major" and "Place Augment" do not stay pressed or highlighted, so the only way to tell what a click will create is to place one and look at its colour.
- There is no confirmation on "Delete" and no undo, and "Back" discards edits without warning.
- Nothing confirms a save, and there is no indication that the part in the editor has unsaved changes.
- There is no list of the current part's anchors. They can only be selected by clicking them in the preview, so two anchors placed on top of each other are effectively unreachable.
- The sprite in the preview is stretched to the part's width and height rather than kept at its own aspect ratio, so the preview misrepresents how the part will look once it is drawn on the Assembly Canvas.
- This screen does not fabricate parts. There is no material choice, no quantity, no resulting Material Quality and no confirmation step; those all live on the Assembly Canvas, which fabricates a part as a side effect of adding it to the canvas. A player looking for "make me five iron blades" has nowhere to do it.
