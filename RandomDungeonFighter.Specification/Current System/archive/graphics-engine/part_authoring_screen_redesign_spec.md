# Part Authoring Screen Redesign Specification

## 1. Purpose

Redesign the existing **Part Authoring** screen into the new structured layout while preserving the current working logic for part loading, part saving, preview rendering, anchor placement, anchor editing, and anchor deletion.

The redesigned screen must support this exact user flow:

1. User clicks **+ New Part**.
2. Screen enters new-part mode.
3. User enters:
   - Name
   - Category
   - Width
   - Height
   - Sprite
4. Sprite dropdown contents are driven by the selected category.
5. User places Major and Augment anchors on the preview.
6. User optionally selects anchors either from the preview or the anchor list to edit or delete them.
7. User clicks **Save Part**.
8. New part is validated and saved.
9. Existing parts can be selected from the parts list and edited.
10. Existing parts can be deleted.

This redesign is a layout and UX restructure, not a rewrite of the entire feature. Reuse current data structures and existing working behaviors wherever possible.

---

## 2. Existing Functionality to Preserve

The following existing behaviors must continue to work after the redesign:

- load parts from existing storage
- save parts to existing storage
- delete existing parts
- load part name
- load part category
- load part width
- load part height
- load part sprite
- render the sprite in the preview
- place Major anchors
- place Augment anchors
- select an existing anchor
- update selected anchor X and Y
- delete selected anchor
- save anchors with the part
- load anchors when editing an existing part
- back navigation

Do not replace working business logic unless required for compatibility with the new layout.

---

## 3. Existing Screen Elements That Must Be Removed

Remove these from the current screen:

- the separate left-side **Sprites** list panel
- any sprite path shown directly on the screen
- the bottom-row **New** button
- any use of **New Part** as an item in the actual parts list
- the current floating free-form layout of labels and fields
- any duplicate Back button outside the header
- any duplicate selected-anchor editor on the right side

---

## 4. New Layout Structure

The new screen is split into four main areas:

1. **Header**
2. **Left panel: Parts**
3. **Center upper panel: Part Details**
4. **Center lower panel: Anchor Setup**
5. **Right upper panel: Preview**
6. **Right lower panel: Anchor List**

There is only one Back button, in the header.

---

## 5. Design Resolution

All positions and sizes below are based on a fixed reference resolution of:

- **2560 x 1280**

Use these exact coordinates as the base design coordinates.

Top-left screen origin is:

- `0,0`

---

## 6. Global Spacing Rules

Use these layout constants:

- outer left margin: `32`
- outer right margin: `32`
- outer top margin: `24`
- outer bottom margin: `32`
- gap between major columns: `24`
- gap between stacked panels in a column: `24`
- standard internal panel padding: `32`
- title strip height: `56`

---

## 7. Header Layout

### Header container
- Position: `X=32, Y=24`
- Size: `W=2496, H=80`

### Screen title
- Control type: label
- Text: **PART AUTHORING**
- Position: `X=860, Y=36`
- Size: `W=840, H=48`
- Alignment: centered

### Back button
- Control type: button
- Text: **Back**
- Position: `X=2304, Y=32`
- Size: `W=192, H=64`

### Header behavior
- Back button returns to the previous screen.
- If there are unsaved changes, show confirmation:
  - **You have unsaved changes. Leave without saving?**
- If confirmed, leave screen.
- If cancelled, remain on screen.

---

## 8. Left Panel: Parts

### Panel container
- Position: `X=32, Y=128`
- Size: `W=380, H=1120`

### Panel title strip
- Position: `X=32, Y=128`
- Size: `W=380, H=56`
- Text: **PARTS**

### + New Part button
- Position: `X=56, Y=208`
- Size: `W=332, H=64`
- Text: **+ New Part**

### Search label
- Position: `X=56, Y=296`
- Size: `W=120, H=32`
- Text: **Search**

### Search input
- Position: `X=56, Y=336`
- Size: `W=332, H=56`
- Placeholder text: **Search**

### Parts label
- Position: `X=56, Y=416`
- Size: `W=120, H=32`
- Text: **Parts**

### Parts list
- Position: `X=56, Y=456`
- Size: `W=332, H=640`

### Footer helper text
- Position: `X=56, Y=1120`
- Size: `W=332, H=40`
- Text: **Click a part to edit**

---

## 9. Center Top Panel: Part Details

### Panel container
- Position: `X=436, Y=128`
- Size: `W=1160, H=420`

### Panel title strip
- Position: `X=436, Y=128`
- Size: `W=1160, H=56`
- Text: **PART DETAILS**

### Name label
- Position: `X=468, Y=212`
- Size: `W=140, H=32`
- Text: **Name**

### Name input
- Position: `X=640, Y=200`
- Size: `W=920, H=56`

### Category label
- Position: `X=468, Y=292`
- Size: `W=140, H=32`
- Text: **Category**

### Category dropdown
- Position: `X=640, Y=280`
- Size: `W=360, H=56`

### Category dropdown exact items
In this exact order:
- **Structural**
- **Finishing**
- **Augment**

### Width label
- Position: `X=468, Y=372`
- Size: `W=140, H=32`
- Text: **Width**

### Width input
- Position: `X=640, Y=360`
- Size: `W=160, H=56`

### Height label
- Position: `X=840, Y=372`
- Size: `W=140, H=32`
- Text: **Height**

### Height input
- Position: `X=1000, Y=360`
- Size: `W=160, H=56`

### Sprite label
- Position: `X=468, Y=452`
- Size: `W=140, H=32`
- Text: **Sprite**

### Sprite dropdown
- Position: `X=640, Y=440`
- Size: `W=520, H=56`

### Sprite dropdown behavior
- show only sprite display names
- do not show paths
- content is rebuilt based on selected category
- selected item resolves internally to the actual sprite asset/path already used by the system

---

## 10. Center Bottom Panel: Anchor Setup

### Panel container
- Position: `X=436, Y=572`
- Size: `W=1160, H=580`

### Panel title strip
- Position: `X=436, Y=572`
- Size: `W=1160, H=56`
- Text: **ANCHOR SETUP**

### Place Major button
- Position: `X=468, Y=652`
- Size: `W=220, H=56`
- Text: **Place Major**

### Place Augment button
- Position: `X=708, Y=652`
- Size: `W=240, H=56`
- Text: **Place Augment**

### Select Anchor button
- Position: `X=968, Y=652`
- Size: `W=220, H=56`
- Text: **Select Anchor**

### Remove Anchor button
- Position: `X=1208, Y=652`
- Size: `W=220, H=56`
- Text: **Remove Anchor**

### Selected Anchor section label
- Position: `X=468, Y=748`
- Size: `W=240, H=32`
- Text: **Selected Anchor**

### Type label
- Position: `X=468, Y=808`
- Size: `W=80, H=32`
- Text: **Type**

### Type dropdown
- Position: `X=580, Y=796`
- Size: `W=240, H=56`

### Type dropdown exact items
- **Major**
- **Augment**

### X label
- Position: `X=468, Y=888`
- Size: `W=32, H=32`
- Text: **X**

### X input
- Position: `X=520, Y=876`
- Size: `W=160, H=56`

### Y label
- Position: `X=720, Y=888`
- Size: `W=32, H=32`
- Text: **Y**

### Y input
- Position: `X=772, Y=876`
- Size: `W=160, H=56`

### Update Selected Anchor button
- Position: `X=468, Y=956`
- Size: `W=360, H=56`
- Text: **Update Selected Anchor**

### Save Part button
- Position: `X=468, Y=1060`
- Size: `W=300, H=72`
- Text: **Save Part**

### Delete Part button
- Position: `X=792, Y=1060`
- Size: `W=300, H=72`
- Text: **Delete Part**

### Delete Part visibility rule
- visible only when editing an existing saved part
- hidden when in new unsaved part mode

---

## 11. Right Top Panel: Preview

### Panel container
- Position: `X=1620, Y=128`
- Size: `W=908, H=792`

### Panel title strip
- Position: `X=1620, Y=128`
- Size: `W=908, H=56`
- Text: **PREVIEW**

### Preview drawing area
- Position: `X=1652, Y=208`
- Size: `W=844, H=680`

### Preview behavior
- render currently selected sprite centered inside the drawing area
- preserve aspect ratio
- scale uniformly to fit
- draw anchors on top of the sprite
- markers must remain correctly aligned after scaling
- background style should remain visually consistent with the existing screen

---

## 12. Right Bottom Panel: Anchor List

### Panel container
- Position: `X=1620, Y=944`
- Size: `W=908, H=304`

### Panel title strip
- Position: `X=1620, Y=944`
- Size: `W=908, H=56`
- Text: **ANCHOR LIST**

### Anchor list box
- Position: `X=1652, Y=1024`
- Size: `W=844, H=192`

### Optional legend text
- Position: `X=1652, Y=1220`
- Size: `W=844, H=24`
- Text: **Major = Yellow   Augment = Blue**

---

## 13. Exact Visible Control Text

These must match exactly:

- **PART AUTHORING**
- **Back**
- **PARTS**
- **+ New Part**
- **Search**
- **Parts**
- **Click a part to edit**
- **PART DETAILS**
- **Name**
- **Category**
- **Width**
- **Height**
- **Sprite**
- **ANCHOR SETUP**
- **Place Major**
- **Place Augment**
- **Select Anchor**
- **Remove Anchor**
- **Selected Anchor**
- **Type**
- **X**
- **Y**
- **Update Selected Anchor**
- **Save Part**
- **Delete Part**
- **PREVIEW**
- **ANCHOR LIST**
- **Major = Yellow   Augment = Blue**

---

## 14. Part List Rules

### Data source
Use the existing stored parts collection.

### Sorting
Always sort parts alphabetically by part name.

### Search behavior
- live filter as user types
- case-insensitive
- substring match
- search applies only to display, not storage

### Selection behavior
Clicking a part row:
- selects the part
- loads the part into the editor
- highlights the selected row

### New Part must not appear in list
The parts list must contain only real saved parts.

---

## 15. New Part Flow

When the user clicks **+ New Part**:

1. If the current editor has unsaved changes, show:
   - **You have unsaved changes. Discard them and create a new part?**
2. If cancelled, do nothing.
3. If confirmed or no unsaved changes exist:
   - clear current editor fields
   - clear selected part from the list
   - enter new-part mode
   - hide **Delete Part**
   - initialize category to **Structural**
   - initialize sprite dropdown from Structural sprites
   - set name empty
   - set width empty
   - set height empty
   - set sprite unselected
   - clear anchors
   - clear selected anchor
   - clear preview until sprite is chosen

---

## 16. Edit Existing Part Flow

When the user clicks an existing part from the parts list:

1. If unsaved changes exist, show:
   - **You have unsaved changes. Discard them and load another part?**
2. If cancelled, remain on current part.
3. If confirmed or no unsaved changes exist:
   - load selected part
   - populate Name
   - populate Category
   - rebuild sprite dropdown for that category
   - select the correct sprite
   - populate Width
   - populate Height
   - load anchors
   - render sprite preview
   - render anchor markers
   - populate anchor list
   - show **Delete Part**

---

## 17. Category Change Behavior

When the category changes:

1. mark screen dirty
2. rebuild the Sprite dropdown from the selected category
3. clear current sprite selection
4. clear all anchors
5. clear selected anchor
6. clear anchor list
7. clear preview until a new sprite is chosen

This is required behavior and not optional.

---

## 18. Sprite Dropdown Behavior

The sprite dropdown is driven entirely by the current category.

### Structural selected
Show only Structural sprites.

### Finishing selected
Show only Finishing sprites.

### Augment selected
Show only Augment sprites.

### Display rule
Show only sprite names, not paths.

Example:
- visible: `Axe Head`
- internal value: `Images/Items/Parts/Finishing/AxeHead`

### Sprite change behavior
When a new sprite is selected:
1. mark screen dirty
2. update internal sprite reference
3. refresh preview
4. keep current anchors if category has not changed

---

## 19. Width and Height Rules

Width and Height are integer-only fields.

### Input rule
- allow only numeric integer input
- no decimals
- no negative values
- no zero

### Save validation rule
- Width must be an integer greater than 0
- Height must be an integer greater than 0

---

## 20. Name Rules

### Required
Name is required.

### Unique
Part names must be unique across all parts.

### Validation
- trim leading/trailing whitespace
- name cannot be empty
- duplicate name is not allowed

### Duplicate validation behavior
If saving a new part or renaming an existing part to a name already used by another part, block save and show:
- **A part with this name already exists.**

Uniqueness check must be case-insensitive.

---

## 21. Anchor System Rules

### Anchor types
Two anchor types exist:
- Major
- Augment

### Coordinate storage
Store anchor X and Y as normalized values between `0.000` and `1.000`.

### Coordinate basis
Anchor coordinates are relative to the sprite image bounds, not the whole preview panel.

This means:
- `X=0` = left edge of the rendered sprite
- `X=1` = right edge of the rendered sprite
- `Y=0` = top edge of the rendered sprite
- `Y=1` = bottom edge of the rendered sprite

### Marker colors
- Major = yellow
- Augment = blue

### Selected anchor visual state
Selected anchor must be visually highlighted more strongly than unselected anchors.

---

## 22. Anchor Placement and Editing Flow

### Place Major button
When clicked:
1. set active tool mode to `PlaceMajor`
2. visually highlight the button as active
3. next click in preview creates a Major anchor at clicked normalized position
4. new anchor becomes selected
5. selected-anchor editor is populated
6. anchor is added to Anchor List
7. mark screen dirty

### Place Augment button
Same behavior, but creates an Augment anchor.

### Select Anchor button
When clicked:
1. set active tool mode to `SelectAnchor`
2. visually highlight the button as active
3. clicking an anchor in preview selects it
4. clicking an anchor row in Anchor List selects it
5. selected anchor populates:
   - Type
   - X
   - Y

### Remove Anchor button
This uses the existing behavior already in place.

Required behavior:
1. user selects an anchor first
2. selected anchor is highlighted
3. user clicks **Remove Anchor**
4. selected anchor is deleted
5. preview updates
6. anchor list updates
7. selected-anchor editor clears
8. mark screen dirty

### Update Selected Anchor button
When clicked:
1. ensure an anchor is selected
2. validate X and Y inputs are numeric
3. clamp values to `0.000` to `1.000`
4. update selected anchor
5. reposition marker in preview
6. update anchor list row text
7. mark screen dirty

### Type dropdown in selected anchor editor
Changing this from Major to Augment or vice versa must:
1. update the selected anchor type
2. update marker color immediately
3. update the anchor list entry text
4. mark screen dirty

---

## 23. Anchor List Behavior

### Contents
List every anchor for the currently loaded part.

### Row format
Each row must use this format:
- `Major (0.462, 0.829)`
- `Augment (0.250, 0.125)`

### Precision
Display coordinates rounded to 3 decimal places.

### Click behavior
Clicking an anchor list row:
1. selects that anchor
2. highlights the row
3. highlights the corresponding preview marker
4. populates selected-anchor editor

This is required.

---

## 24. Save Part Behavior

When **Save Part** is clicked:

1. Validate Name
2. Validate Name uniqueness
3. Validate Category selected
4. Validate Width
5. Validate Height
6. Validate Sprite selected
7. If validation fails, do not save
8. If validation passes:
   - if in new-part mode: create a new part
   - if editing an existing part: update the existing part
9. Persist using the existing save mechanism
10. Refresh the parts list
11. Sort parts list alphabetically
12. Select the saved part in the list
13. Exit new-part mode if applicable
14. Show **Delete Part**
15. clear dirty state

---

## 25. Delete Part Behavior

When **Delete Part** is clicked:

1. This button is visible only when editing an existing saved part.
2. Show confirmation:
   - **Delete this part?**
3. If cancelled, do nothing.
4. If confirmed:
   - delete the part using existing delete logic
   - refresh the parts list
   - re-sort alphabetically
   - clear editor
   - clear preview
   - clear anchor list
   - clear selected anchor
   - enter new-part mode with defaults:
     - Category = Structural
     - Name empty
     - Width empty
     - Height empty
     - Sprite unselected
     - Anchors none
   - hide **Delete Part**
   - clear dirty state

---

## 26. Dirty State Tracking

The screen must track unsaved changes.

Dirty state becomes true when any of the following change:
- Name
- Category
- Width
- Height
- Sprite
- anchor added
- anchor removed
- anchor type changed
- anchor X changed
- anchor Y changed

Dirty state becomes false when:
- part is successfully saved
- user confirms discard and loads another part
- user confirms discard and creates a new part
- user confirms discard and leaves screen

---

## 27. Validation Messages

Use these exact messages:

### Leaving screen with unsaved changes
- **You have unsaved changes. Leave without saving?**

### Creating new part with unsaved changes
- **You have unsaved changes. Discard them and create a new part?**

### Loading another part with unsaved changes
- **You have unsaved changes. Discard them and load another part?**

### Empty name
- **Name is required.**

### Duplicate name
- **A part with this name already exists.**

### Invalid width
- **Width must be a whole number greater than 0.**

### Invalid height
- **Height must be a whole number greater than 0.**

### Missing sprite
- **Sprite must be selected.**

### Missing selected anchor when trying to update
- **No anchor is selected.**

### Delete confirmation
- **Delete this part?**

---

## 28. Recommended Internal Control Names

Use these control names in code for clarity:

- `lblScreenTitle`
- `btnBack`
- `panelParts`
- `btnNewPart`
- `lblSearch`
- `txtSearch`
- `lblParts`
- `lstParts`
- `lblPartsHint`
- `panelPartDetails`
- `lblName`
- `txtName`
- `lblCategory`
- `cmbCategory`
- `lblWidth`
- `txtWidth`
- `lblHeight`
- `txtHeight`
- `lblSprite`
- `cmbSprite`
- `panelAnchorSetup`
- `btnPlaceMajor`
- `btnPlaceAugment`
- `btnSelectAnchor`
- `btnRemoveAnchor`
- `lblSelectedAnchor`
- `lblAnchorType`
- `cmbAnchorType`
- `lblAnchorX`
- `txtAnchorX`
- `lblAnchorY`
- `txtAnchorY`
- `btnUpdateSelectedAnchor`
- `btnSavePart`
- `btnDeletePart`
- `panelPreview`
- `previewCanvas`
- `panelAnchorList`
- `lstAnchors`
- `lblAnchorLegend`

---

## 29. Implementation Notes for Reuse

Reuse existing systems wherever possible for:
- part persistence
- sprite asset lookup
- preview rendering
- normalized anchor coordinate calculations
- delete selected anchor functionality
- current UI skin, fonts, and button art

Only add adapter logic where needed for:
- category-driven sprite dropdown
- search
- alphabetical sorting
- clickable anchor list
- dirty state tracking
- unique-name validation

---

## 30. Final Required Behavior Summary

The finished screen must behave like this:

- user creates a part from **+ New Part**
- category defaults to **Structural**
- sprite list is driven by category
- sprite dropdown shows names only
- width and height are integer-only
- part names are unique
- parts list is alphabetical
- Delete Part is hidden for unsaved new parts
- only one Back button exists, in the header
- changing category clears sprite and anchors
- anchor list is clickable
- selected anchor can be updated or deleted
- save creates or updates a part using existing storage logic
