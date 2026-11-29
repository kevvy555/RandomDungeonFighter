# 11 - Assembly Canvas

The Assembly Canvas is where a weapon is actually built. The player drops parts onto a free form 2D workspace, drags them until their anchor points snap together, rotates them into shape, watches a long live readout of the resulting item's mass, quality, magic and structural stress, then names the item and creates it. It opens from the Crafting Workshop Hub with an empty canvas, and it is the only screen in the game that turns loose parts and raw materials into a finished item.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | "Create New Item" on the Crafting Workshop Hub | Assembly Canvas with an empty canvas and no starting part |
| In | Selecting a part on the Part Library | Assembly Canvas with that part as the root part, placed at the canvas origin (this route is currently unreachable, see Gaps) |
| Out | "Back" | Crafting Workshop Hub. Nothing is saved; all placed parts and any material already spent on them are lost |
| Out | "Create" with a valid item and a name | The item is placed in the active character's inventory, the character is saved, and the player is returned to the Crafting Workshop Hub |

## 2. Layout

The screen is divided into three fixed columns with a 10 pixel margin at the screen edges and an 8 pixel gap between columns. All three run from 10 pixels below the top of the screen to 10 pixels above the bottom. The left column takes 25 percent of the usable width, the canvas takes 37.5 percent, and the summary panel takes the remaining 37.5 percent.

The left column is the tool panel, on a dark opaque background. Top to bottom it holds a row of three equal width buttons ("Save", "Create", "Back", each 46 pixels tall), a divider, the "Item Name:" label with its text field and a red error line, a divider, the status line, a divider, the "Show Anchor Points" checkbox, a divider, and finally the "Add Part:" row with its category dropdown. When a category is chosen, the part picker unfolds below the dropdown and fills the rest of the column: the "Part:" dropdown, a preview block with an 80 by 80 pixel image on the left and the part's details on the right, the "Material:" label, a scrollable and sortable material table with its own filter box, a red error line, and an "Add Part" button 50 pixels tall.

The middle column is the canvas itself: a dark workspace with a grey 2 pixel border, a faint 50 pixel grid, and a faint yellow crosshair 10 pixels in each direction marking the canvas origin. Parts, their anchor dots and the snap highlight are drawn here. Everything is clipped to the column, so parts dragged out of view disappear rather than overlapping the panels.

The right column is the "Item Summary" panel on the same dark background, wrapped in a vertical scroll pane. It is a title followed by eight collapsible sections, each headed by a full width yellow header button 60 pixels tall. Inside a section, every line is a two column row: the field name in light grey on the left, the value in white on the right, each taking half the panel width.

## 3. Elements

### Left tool panel

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "Save" | Button | Fixed text | Permanently disabled. Does nothing (see Gaps) |
| "Create" | Button | Fixed text | Disabled until the item passes graph validation. Enabled state is re-evaluated after every part added, deleted or snapped. Finalizes and hands the item to the character |
| "Back" | Button | Fixed text | Abandons the build and returns to the hub |
| "Item Name:" | Label | Fixed text | Static |
| Item name field | Text field | Player typed | Maximum 64 characters. No default text. Required before "Create" will finalize |
| Name error line | Label (red) | Validation output | Blank until "Create" is pressed with a blank name, then reads "Name is required." Cleared on the next successful finalize attempt |
| Status line | Label | Runtime messages | Starts as "Ready to build!". Replaced by the most recent selection, drag, snap, zoom, add, delete or failure message. Never scrolls or keeps history |
| "Show Anchor Points" | Checkbox | Fixed text | Checked by default. Unchecking hides all anchor dots, all connection highlights and the snap preview highlight |
| "Add Part:" | Label | Fixed text | Static |
| Category dropdown | Drop down | Fixed list | Options are "(Select Category)", "Structural", "Finishing", "Augment". Defaults to "(Select Category)". Shows up to 6 entries at once. Choosing a category opens the part picker for it; returning to "(Select Category)" closes the picker |
| "Part:" | Label | Fixed text | Only present while the picker is open |
| Part dropdown | Drop down | Part library, filtered to the chosen category | First entry is always "(Select Part)", followed by every part in that category by display name. Shows up to 8 entries at once |
| Part preview image | Image | The part's default sprite | 80 by 80 pixels. Hidden when the part has no sprite or the sprite fails to load |
| Part preview details | Label | Selected part | Reads "No part selected" until a part is chosen, then five lines: the part name, "Category: <category>", "Size: <width>x<height> m" to two decimals, "Anchors: <count>", "Material Cost: <cost>" to one decimal. Material cost is width times height times 100, with a floor of 1.0, and is in kilograms |
| "Material:" | Label | Fixed text | Static |
| Material filter | Text field | Player typed | Labelled "Filter:" with placeholder "Search...". Matches on material name, case insensitive |
| Material table | Sortable table | The character's carried materials | Columns "Name", "Volume", "Weight", "MQ". Only materials with mass above zero are listed, and only those whose category is allowed for the selected part. Clicking a column header sorts by it; clicking the same header again reverses the order. Clicking a row selects that material |
| Part picker error line | Label (red) | Validation output | Blank until "Add Part" is pressed without both a part and a material, then reads "Part and Material must be selected." Cleared when either selection changes |
| "Add Part" | Button | Fixed text | Spends the material, fabricates the part, and drops it on the canvas unconnected |

### Canvas

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Grid | Background | Fixed | Lines every 50 pixels. Purely decorative; it scrolls with panning but does not scale with zoom and parts do not snap to it |
| Origin crosshair | Background | Fixed | Faint yellow cross 10 pixels in each direction marking canvas position 0,0 |
| Part sprite | Drawing | Placed parts | Drawn at the part's canvas position, rotated by its rotation, sized by its definition width and height times the current zoom, with a floor of 12 pixels in each direction so tiny parts stay clickable |
| Selection highlight | Drawing | Selected part | Translucent yellow rectangle 8 pixels larger than the part, rotated with it |
| Anchor dot | Drawing | Part definition anchors | A filled circle with a dark outline at each anchor. Major anchors are amber, augment and grip anchors are pale blue. 10 pixels across, 12 pixels on the selected part, scaled by zoom |
| Connection highlight | Drawing | Existing connections | A translucent green halo 4 pixels larger drawn around any anchor that currently holds a child part. This is the only on screen confirmation that two parts are joined |
| Snap preview | Drawing | Live snap candidate | A pulsing cyan circle 10 pixels across drawn on the target anchor while a dragged part is within snapping range |

### Item Summary panel

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "Item Summary" | Title label | Fixed text | Static |
| Section headers | Buttons | Fixed text | Eight yellow headers: "General Info", "Magic", "Attributes", "Quality", "Weight", "Encumbrance", "Design Analysis", "Activity Log". Clicking one collapses or expands that section. All start expanded |
| "General Info" rows | Value rows | Derived from the item | "Parts", "State", "Max Tolerance", "Complexity", "Instability Risk" |
| "Magic" rows | Value rows | Derived from the item | "Current Energy", "Max Energy", "Instability Level" (percent), "Magic Dep. Joints", "Magic Dependent" (Yes or No), "Passive Drain/Min", "Magical Affinity", "Conductivity", "Inherent Essence" |
| "Attributes" rows | Value rows | Averaged across parts and derived from the item | "Durability", "Density", "Str. Strength", "Flexibility", "Damage Potential", "Attack Speed", "Est. Drain/Hit", "Est. Passive Drain" |
| "Quality" rows | Value rows | Averaged across parts | "Assembly Quality", "Material Quality", "Instability", "Stability" |
| "Weight" rows | Value rows | Derived from the item | "Total Mass", "Center of Mass" shown as an x and y pair, "Rot. Inertia", "Handling Demand" |
| "Encumbrance" rows | Value rows | The character carrying this item | "Carried Mass", "Encumbrance" (percent), "Movement Speed" (percent), "Stamina Regen" (percent), "Lifeforce Regen" (percent) |
| "Design Analysis" rows | Value rows | Structural analysis | "Gravity Stress", "Design Load", "Stress Headroom", "Stress Rating", "Reinf. Cost/Hit", "Instab. Rating", "Instab. Headroom" |
| "Activity Log" | Wrapped label | Event history | The 10 most recent entries, oldest first. Entries are written for fabrication events, "[Snapped] <part> -> <target>", "[Deleted] <part> (materials refunded)", "[Finalized] "<name>" (<n> parts)" and "[Finalize Failed] <reasons>" |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Choose a part category | Select in the category dropdown | The part picker unfolds for that category. If the category has no parts, the picker closes again and the status reads "No <category> parts available!" |
| Preview a part | Select in the part dropdown | The preview image and detail lines update, and the material table is refiltered to the material categories that part accepts |
| Filter materials | Type in the material filter | The material table narrows to matching names as you type |
| Sort materials | Click a column header | Sorts by that column ascending; a second click reverses it |
| Select a material | Click a material row | The row becomes the selected material for the next "Add Part" |
| Add a part | "Add Part" | Deducts the material cost from the character, fabricates the part, places it on the canvas unconnected, selects it, and closes the picker. Status reads "Added <part> - drag to snap" |
| Select a part | Left click a part on the canvas | Selects the part and everything connected to it. Status reads "Selected: <part> (+<n> connected)" |
| Deselect | Left click empty canvas | Clears the selection and resets the status to "Ready to build!" |
| Move a part | Left click and drag a part | Moves the part and its whole connected group. Status reads "Dragging: <part>", or "Snap to <target>" while a snap candidate is in range |
| Connect parts | Release the drag while a snap candidate is highlighted | Attaches the dragged part to the highlighted anchor. Status reads "Snapped to <target>" and an entry is added to the activity log |
| Place without connecting | Release the drag with no snap candidate | The part stays where it was dropped. Status reads "Placed: <part>" |
| Rotate left | Hold `R` with a part selected | Rotates the selected part 1 degree counter clockwise per frame, and swings every connected part around the selected part's origin. Status reads "<part> rotation: <deg> deg" |
| Rotate right | Hold `T` with a part selected | The same, clockwise |
| Delete a part | `Delete` with a part selected | Removes the part, refunds its material to the character, and reselects the root part. Status reads "Deleted <part>" |
| Pan the canvas | Right click and drag over the canvas | Moves the view. The origin crosshair and grid move with it |
| Zoom | Scroll wheel over the canvas | Zooms towards the cursor in steps of 0.1, from a minimum of 0.25 to a maximum of 4.0 (25 percent to 400 percent). Status reads "Zoom: <n>%" |
| Collapse a summary section | Click a yellow section header | Hides or shows that section's rows. The choice persists while the screen is open |
| Name the item | Type in the item name field | Up to 64 characters |
| Finish the item | "Create" | Validates and finalizes, then puts the item in the character's inventory and returns to the hub |
| Abandon | "Back" | Returns to the hub, losing the build |

## 5. Dynamic content and states

Everything except the fixed labels is data driven. The category dropdown is fixed at three entries, but the part dropdown is built from the shared part library, so any part authored on the Part Authoring screen appears here immediately with its name, size, anchor count and sprite. The material table is built from the character's carried material stacks, and it is filtered twice: once to exclude anything with zero mass, and again to the material categories the selected part definition allows. Selecting a different part therefore changes which materials are offered, and clearing the part selection widens the list again.

Adding a part costs material. The cost is the part's default width times its default height times 100, with a floor of 1 kilogram, taken from the selected material stack. The fabricated part takes its Material Quality from the material stack's MQ, and its Assembly Quality from the character's crafting skill clamped to 0-100. Loose parts are laid out automatically rather than dropped under the cursor: the first part lands at canvas position 100,100, and each later part is placed on a ring around the origin, 60 degrees further round for each existing part, starting 150 units out and stepping 50 units further out every six parts.

Snapping is proximity based and depends on the dragged part's category. Structural and finishing parts look for major anchors; augment parts look for augment anchors. While dragging, the game searches for anchors within 50 canvas units of the cursor, considers up to 10 candidates, and highlights the best one. Releasing over a highlighted anchor attempts the attachment through the same rules that guard a finished item, so an attachment can still be refused at that moment.

The summary panel recalculates after every add, delete, snap, rotation and section toggle. It does not recalculate while a part is merely being dragged loose, so mass and centre of mass only settle after the drag ends. Two values are colour coded: "State" is yellow for Draft, green for Finalized, orange for Invalid and red for Broken; "Stress Rating" is red for "FAIL", orange for "High", yellow for "Moderate" and green otherwise; "Instab. Rating" is red for "COLLAPSE", orange for "CRITICAL", yellow for "Elevated" and green otherwise.

There is no loading state. The screen is built once on entry and never shows a spinner or a progress message.

## 6. Validation, errors and empty states

An empty canvas is the normal starting state: no parts, the status line reading "Ready to build!", every summary row showing "-", and "Create" disabled. The activity log is blank until the first event.

Blocked actions and their messages:

- "Add Part" with no part or no material selected shows "Part and Material must be selected." in red under the material table.
- Adding a part the character cannot afford shows "Insufficient material (need <required>, have <available>)" in the status line and nothing is placed.
- If the material is deducted but comes back short, the status line reads "Failed to deduct material".
- If fabrication itself is refused, the reason is shown in the status line and the material is refunded. Typical reasons are that the material's category is not allowed for that part, or that the part definition could not be found.
- Deleting the root part is refused with "Cannot delete root part".
- Releasing a drag on an anchor that the rules refuse shows "Cannot snap: <reasons>" and the part stays loose.
- "Create" with a blank or whitespace name shows "Name is required." under the name field and nothing else happens.
- "Create" on an item already marked Invalid or Broken shows "Cannot finalize: item is <state>" in the status line.
- "Create" that fails validation shows "Cannot finalize: <reasons>" in the status line and adds a "[Finalize Failed]" entry to the activity log.

If the chosen category contains no parts at all, the picker closes immediately and the status reads "No <category> parts available!". If the character carries no materials, the material table is drawn with headers and no rows; there is no explicit "no materials" message.

## 7. Gaps and inconsistencies

- The "Save" button is created disabled and is never enabled or wired to anything. There is no way to save the current build as a template, which is why the Template Browser can never show a template.
- The three canvas keyboard controls (`Delete`, `R`, `T`) are never shown on screen. There is no on screen hint, tooltip or help panel, so a player has no way to discover deletion or rotation.
- Rotation is applied once per frame while the key is held, so the rotation speed depends on the frame rate rather than on elapsed time.
- The grid is drawn at a fixed 50 pixel spacing regardless of zoom, so at 400 percent zoom it no longer corresponds to any world measurement, and parts never snap to it. Calling it a grid is misleading; the only snapping in the screen is anchor to anchor.
- There is no undo, and "Back" discards the build without a confirmation prompt, including any material already spent on placed parts. That material is not refunded.
- Deleting a part that has children detaches everything below it in one action, but only the deleted part's material is refunded; the removed children are lost with no message.
- Connections have no visible line or joint drawn between the two parts. The only feedback that a joint exists is a green halo on the parent anchor, and that halo disappears entirely if "Show Anchor Points" is unchecked.
- The material refund on delete converts Material Quality directly into purity by dividing by 100, while fabrication takes MQ from the material stack, so repeatedly adding and deleting a part can drift the quality of the player's material stock.
- Grip anchors are drawn in the same pale blue as augment anchors and are never a valid snap target, so they read as connection points that silently do nothing.
- The zoom level and the current pan position are only ever reported through the transient status line; there is no persistent readout and no "reset view" control.
- Loose parts are placed on a fixed spiral rather than where the player clicked, so with many parts on the canvas a newly added part can appear off screen and the player has to pan to find it.
- A successful "Create" gives no confirmation. The screen closes and the item appears in the character's inventory with no summary of what was made. If the inventory refuses the item, for example because it is full, the player is still returned to the hub with no message and the item is lost.
- The part picker only offers the three part categories. Container and armour parts exist in the library under the structural category and will appear in that list even though the screen is presented as a weapon builder.
