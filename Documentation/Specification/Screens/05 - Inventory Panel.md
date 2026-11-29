# 05 - Inventory Panel

The Inventory Panel is the modal popup the player opens during dungeon play to review everything the character is carrying: raw material stacks, assembled items, severed body parts collected from the world, and items currently worn or held. It is the only place in gameplay where the player can equip, unequip, drop, or inspect what they own. While it is open the world is frozen for input: movement, combat swings, mining, world clicks, and emotes are all suppressed, so the panel doubles as a safe pause on inventory management.

## 1. Entry and exit

| Direction | Trigger | Result |
| --- | --- | --- |
| Enter | Press "I" during dungeon play | Panel becomes visible, data is refreshed from the character, selection is preserved from the previous time it was open |
| Exit | Press "I" again | Panel hides, any open inspect overlay is closed with it, gameplay input resumes |
| Exit | Press "Escape" | Does NOT close the panel. It leaves the dungeon entirely and opens the Pause and Save screen (see 08). Returning to the game rebuilds the dungeon with the panel closed |
| Side exit | Click "Inspect" | Opens the Inspect Overlay (see 06) on top of this panel. The panel stays open behind it |

There is no Close or Back button anywhere on the panel, and clicking the dimmed area outside the panel does nothing.

## 2. Layout

The whole screen is covered by a black dim layer at roughly 63 percent opacity, which also swallows mouse clicks so nothing behind the panel can be clicked. Centred on that dim layer is a fixed panel sized to 70 percent of screen width by 70 percent of screen height, drawn with the standard bordered frame and an inner padding of 16 pixels (24 pixels at the top).

The first row of the panel is the title "INVENTORY", centred, in gold.

Below the title the panel splits into two columns for the rest of its height. The left column takes 32 percent of the inner content width and is the summary panel; it scrolls vertically if its contents overflow. The right column takes the remaining 68 percent and is the list area.

The left summary column reads top to bottom: a square bordered preview box (128 by 128 pixel image with about 19 pixels of padding on each side, so a 174 pixel square in total) centred at the top; then the item name, left aligned; then the category line; then the equipped state line; then a vertical stack of attribute rows, each row being a small 14 by 14 coloured square, the attribute name on the left, and the value right aligned.

The right column reads top to bottom: a single row of four filter buttons ("Materials", "Items", "Body Parts", "Worn") aligned left; then the bordered list box which fills the remaining height; then a centred row of five action buttons ("Drop", "Drop All", "Equip", "Unequip", "Inspect").

Inside the list box, a 15 pixel high header row sits above a black separator line, and below it the rows, each exactly 30 pixels tall and separated by a 1 pixel light grey line. Columns are separated by 1 pixel vertical lines. The list scrolls vertically only; there is no horizontal scrolling.

## 3. Elements

| Element | Type | Content / source | Behaviour |
| --- | --- | --- | --- |
| "INVENTORY" | Title label | Fixed text, gold (255, 215, 0) | Static |
| Filter "Materials" | Toggle button, min width 110, min height 32 | Fixed text | Shows the material stack list. Active filter is drawn with a solid olive background (80, 70, 50) instead of the normal button frame. This is the default filter when the panel is first built |
| Filter "Items" | Toggle button, min width 90, min height 32 | Fixed text | Shows the carried item list |
| Filter "Body Parts" | Toggle button, min width 110, min height 32 | Fixed text | Shows severed body parts the character has picked up |
| Filter "Worn" | Toggle button, min width 90, min height 32 | Fixed text | Shows only items currently worn or held |
| Materials list | Sortable table, columns "Name" (min width 120), "Volume" (min width 72), "Weight" (min width 72) | One row per material the character carries, aggregated across all chunks of that material | Name is the material display name, or "Material xxxxxxxx..." if the definition is missing. Volume is total volume in cubic metres, Weight is total mass in kilogrammes, both to 3 significant digits. All three headers are clickable and sort |
| Items list | Sortable table, columns "Name" (min width 160), "Weight" (min width 80) | One row per item the character owns | Name is the item name, or "part name (material name)" if the item is unnamed, or "Item xxxxxxxx..." as a last resort. Equipped items get a suffix of the body locations in brackets, for example "Iron Sword (Hand 1)". Items inside a container get the container name in brackets instead, for example "Brass Key (Cloth Bag)". Only the "Name" header sorts; the "Weight" header is a plain label and does nothing when clicked |
| Worn list | Sortable table, same two columns as the Items list | Only items recorded as worn on a body part | Same naming rules as the Items list |
| Body Parts list | Sortable table, columns "Part Type" (min width 160), "Mass" (min width 80) | Severed limbs the character is carrying | Part Type is the raw part type name, for example "LowerArm". Mass is in kilogrammes to 3 significant digits. Both headers sort |
| Preview image | Image, 128 by 128, scaled to fit | Item assembly image, key image, material icon, or severed limb texture | Blank when nothing is selected or no art exists for the selection |
| Name label | Label | Selected row name | Reads "No item selected" in dim grey when there is no selection, otherwise the selected name in white |
| Category label | Label | One of "Item", "Worn Item", "Material", "Severed Body Part" | Blank when there is no selection |
| Equipped label | Label | "Equipped" in lime green, "Not Equipped" in dim grey, or "Not Equippable" for materials and body parts | Blank when there is no selection |
| Attribute rows (item selected) | Label rows | "Damage Potential" (1 decimal), "Attack Speed" (2 decimals), "Assembly Quality" (whole number), "Material Quality" (whole number), "Durability" (percent, no decimals), "Weight" (kilogrammes). A "Capacity" row is appended only for container items, showing "remaining / maximum" in litres | Any value that cannot be computed shows "N/A" |
| Attribute rows (material selected) | Label rows | "Durability", "Density", "Structural Strength", "Flexibility" (1 decimal each), "Magical Affinity", "Magical Conductivity" (2 decimals each), "Stability", "Inherent Essence" (1 decimal each), "Purity" (percent), "Instability", "Volume" (cubic metres), "Weight" (kilogrammes) | Values come from the material definition and the carried stack. "Instability" always shows "N/A" |
| Attribute rows (body part selected) | Label row | A single "Mass" row in kilogrammes | Always exactly one row |
| "Drop" | Button, min width 70, min height 26 | Fixed text | Drops the current selection onto the floor at the player's position |
| "Drop All" | Button, min width 90, min height 26 | Fixed text | Drops every row in the currently active filter, not just the selection |
| "Equip" | Button, min width 70, min height 26 | Fixed text | Equips the selected item |
| "Unequip" | Button, min width 70, min height 26 | Fixed text | Removes the selected item from the hand or body part it occupies |
| "Inspect" | Button, min width 70, min height 26 | Fixed text | Opens the Inspect Overlay for the selected item |

## 4. User actions

| Action | Input | Result |
| --- | --- | --- |
| Open or close the panel | "I" | Toggles the panel. Opening refreshes all four lists from the character |
| Change list | Click a filter button | Switches the visible list. If the current selection belongs to a different filter it is cleared and the summary resets to "No item selected" |
| Select a row | Left click a row | Highlights the row with the selection bar, fills the summary panel, updates which action buttons are enabled, and closes the Inspect Overlay if it was open |
| Sort a list | Left click a sortable column header | Sorts ascending on first click, descending on the next click of the same header, and resets to ascending when a different header is clicked. The selection is preserved |
| Scroll a list | Mouse wheel over the list | Scrolls vertically. World zoom is not affected while the panel is open |
| Drop selection | Click "Drop" | Item: unequips it if held or worn, removes it from the character and places it on the floor. Material: drops every chunk of that material, not a single chunk. Body part: drops the severed limb on the floor. In every case the character is saved, the selection is cleared, and all lists refresh |
| Drop everything in view | Click "Drop All" | Drops every entry in the active filter one by one, then saves, clears the selection, and refreshes |
| Equip | Click "Equip" | Armour with coverage data is worn on every body part it covers; anything else is placed in the main hand, unequipping whatever was there first. On success the character is saved and the lists refresh. On failure nothing changes and no message is shown |
| Unequip | Click "Unequip" | Removes the item from the main hand or strips it from every body part wearing it, then saves and refreshes |
| Inspect | Click "Inspect" | Opens the Inspect Overlay listing every part of the selected item |
| Leave to pause | "Escape" | Leaves gameplay for the Pause and Save screen; the panel does not close first |

## 5. Dynamic content and states

All four lists are rebuilt from the live character every time the panel is shown and after every drop, equip, or unequip. There is no loading spinner or progress state; refreshes are immediate and synchronous.

The material rows are aggregated summaries, so picking up three separate chunks of the same material produces one row whose Volume and Weight grow. Item and worn rows are per item instance.

Item names, material names, part names, and all attribute values are data driven and read from the definition data. If a definition is missing, the panel degrades to raw identifiers ("Material xxxxxxxx...", "Item xxxxxxxx...") rather than failing.

Row names change as the world state changes: equipping an item adds the body location in brackets, and moving an item into a bag replaces that with the container name in brackets. The "Capacity" attribute row only exists for items that actually have a compartment, so it appears and disappears depending on what is selected.

Preview art is resolved in a priority order: a key graphic for key items, then the baked assembly picture of the whole item, then the root part sprite. Materials use their icon from the material art set, and severed limbs use the texture generated when the limb was cut off. If none of these exist the preview box is simply empty.

Button enable states are recalculated on every selection change and every refresh:

- "Drop" is enabled whenever anything is selected.
- "Drop All" is enabled whenever the active filter has at least one row, even with nothing selected.
- "Equip" is enabled only for a selection in the Items list that is not already equipped. It is always disabled in the Worn list.
- "Unequip" is enabled only when the selected item is currently equipped.
- "Inspect" is enabled only for a selection in the Items or Worn list.

## 6. Validation, errors and empty states

An empty list shows the header row and separator with no rows underneath. There is no "nothing here" message, so an empty Materials, Items, Body Parts, or Worn list simply looks like an empty box.

With no selection the summary panel shows the placeholder "No item selected" in dim grey, an empty category line, an empty equipped line, no attribute rows, and an empty preview box.

If there is no current character at all, every list is emptied and the summary resets. Nothing is reported to the player.

Values that cannot be computed, usually because the definition data or derived stats are unavailable, are printed as "N/A" rather than zero.

The panel blocks all failures silently. A failed equip (for example armour with no valid uncovered body part), a failed unequip, or a drop that cannot find a drop target simply leaves the lists unchanged. There are no confirmation prompts, warnings, or error banners anywhere on this screen, including before dropping the entire contents of a filter.

## 7. Gaps and inconsistencies

- There is no equipment doll, no per slot layout, and no drag and drop anywhere. Equipment is managed entirely through the "Worn" filter plus the "Equip" and "Unequip" buttons, and rows are selected by clicking, never dragged.
- Containers and bags have no browsable structure. A bag's contents are not shown nested under the bag; the only clues are the container name in brackets on the contained item's row and the "Capacity" attribute row on the bag itself.
- Encumbrance is not displayed on this panel at all. The only carried weight readout is the "Encumbrance: current/max kg" bar on the gameplay HUD, which is not visible while this panel covers the screen.
- "Drop All" acts on the active filter rather than the selection, and there is no confirmation. One click can drop the character's entire material store or every carried item.
- "Drop" on a material row drops every chunk of that material. There is no way to drop a partial amount.
- The "Instability" attribute row for materials is permanently "N/A"; no value is ever supplied for it.
- The "Weight" column header on the Items and Worn lists looks like the other headers but is not sortable and does nothing when clicked. The Materials and Body Parts lists sort on every column.
- There is no close button and no click-outside-to-close. The panel can only be closed with "I".
- "Escape" is not intercepted while the panel is open, so it takes the player out of the dungeon to the pause screen instead of closing the panel.
- Body part rows show the raw enumeration name ("UpperArm", "LowerLeg") rather than readable text, and the Body Parts list has no species or source information.
- Failures are entirely silent. Equipping armour that has nowhere to go, or unequipping an item that is not equipped, produces no message and no visual change, which reads as an unresponsive button.
- The list component supports an optional search field, but no list in this panel enables it, so there is no way to filter a long material or item list by name.
