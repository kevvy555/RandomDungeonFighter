# 12 - Part Library

The Part Library is the browsing screen for every part definition the game knows about. It groups parts into three category tabs, lists each one with its physical size and anchor count, offers a preview panel, and lets the player pick a part to start a new build with. It was designed as the first step of "Create New Item": choose the part the weapon is built around, then land on the Assembly Canvas with that part already placed as the root. In the shipping build no menu route opens this screen, so a player never sees it.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | Intended to open from the Crafting Workshop Hub before the Assembly Canvas. No button currently does this, so the screen is unreachable in play | Part Library, opened on the "Structural" tab |
| Out | Clicking any part in the list | Assembly Canvas, with that part created as the root part of a new item, full durability, no instability, and no material assigned yet |
| Out | "Back" | Crafting Workshop Hub |

## 2. Layout

A single full screen panel on a dark blue-grey background with 20 pixels of padding all round. The title "Part Library - Select a Starting Part" runs across the top at two and a half times the base font size. Twenty pixels below it sits a left aligned row of three category tab buttons, each at least 200 by 60 pixels with 10 pixels between them: "Structural", "Finishing", "Augment". The active tab is drawn with an orange background; the other two use the normal button background.

Below the tabs, the rest of the screen is a two column content area. The left column is a 500 pixel wide scrolling list of parts in the active category. The right column is a 500 pixel wide preview panel with its own lighter background and 20 pixels of internal padding, holding a title line, four detail lines, and a 400 by 400 pixel visual box at the bottom.

A "Back" button at least 200 by 60 pixels sits on the bottom left, 20 pixels under the content area.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "Part Library - Select a Starting Part" | Title label | Fixed text | Static, font scale 2.5 |
| "Structural" | Tab button | Fixed text | Switches the list to structural parts. This is the tab shown on entry |
| "Finishing" | Tab button | Fixed text | Switches the list to finishing parts |
| "Augment" | Tab button | Fixed text | Switches the list to augment parts |
| Part list | Scrolling list | The shared part library, filtered to the active category | One entry per part, each 480 by 80 pixels with 5 pixels between entries. Entries appear in library order, which is the order the parts were defined or authored, not alphabetical |
| Part entry - name | Label | Part display name | Font scale 1.8, left aligned |
| Part entry - category badge | Label | Part category | Right aligned, light grey, font scale 1.3, written in square brackets, for example "[Structural]" |
| Part entry - info line | Label | Part dimensions and anchors | Light grey, font scale 1.3, reads "<width>x<height> m \| Anchors: <n>M / <n>A" with both dimensions to two decimals, where M is the count of major anchors and A the count of augment anchors |
| Preview title | Label | Selected part | Reads "Select a part to preview" until a part is chosen, then "Preview: <part name>". Font scale 2.0 |
| Preview category line | Label | Selected part | Blank until a part is chosen, then "Category: <category>" |
| Preview size line | Label | Selected part | Blank until a part is chosen, then "Size: <width> x <height> m" to two decimals |
| Preview major anchors line | Label | Selected part | Blank until a part is chosen, then "Major Anchors: <count>" |
| Preview augment anchors line | Label | Selected part | Blank until a part is chosen, then "Augment Anchors: <count>" |
| Preview visual box | Panel | None | A plain grey 400 by 400 pixel box. It never draws the part's sprite or shape |
| "Back" | Button | Fixed text | Returns to the Crafting Workshop Hub |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Change category | Click "Structural", "Finishing" or "Augment" | The clicked tab turns orange, the other two return to normal, and the list is rebuilt with that category's parts. The preview is not cleared |
| Scroll the list | Mouse wheel or drag the scroll bar over the list | Scrolls through the parts in the active category |
| Choose a part | Click a part entry | Fills in the preview lines and immediately leaves for the Assembly Canvas with that part as the root of a new item |
| Leave | Click "Back" | Returns to the Crafting Workshop Hub |

## 5. Dynamic content and states

The list is entirely data driven. It reads the same shared part library that the Part Authoring screen writes to, so any part the player authors appears here in its chosen category as soon as it is saved, with its authored name, width, height and anchors. Nothing is hardcoded into the screen except the three tab names.

The screen is built once and populated on entry with the structural category. Switching tabs rebuilds the list immediately; there is no loading state, no paging and no progressive loading, so a very large library produces a very long scroll.

Part entries highlight on hover, turning dark orange, and darker orange again while held.

## 6. Validation, errors and empty states

There is no validation on this screen. Every part in the library can be chosen, whatever the character carries and whatever the part is for.

If the active category contains no parts, the list area is simply empty: no message, no placeholder row, and the preview panel stays on "Select a part to preview". The scroll pane still renders, so an empty category is indistinguishable from a rendering failure.

## 7. Gaps and inconsistencies

- The screen is unreachable. Nothing in the Crafting Workshop Hub or anywhere else opens it, so the intended "pick a starting part first" flow does not exist in play; "Create New Item" always opens an empty Assembly Canvas instead.
- Selecting a part fills in the preview and navigates away in the same click, so the preview panel and its four detail lines can never actually be read. As built, the entire right column is dead space.
- The 400 by 400 pixel preview box is an empty grey rectangle. It never shows the part sprite, its outline, or its anchor positions, even though every part in the library has a sprite and anchor data.
- There is no search box, no sorting and no filtering beyond the three category tabs, and entries are listed in definition order. With the shipping library the structural tab alone holds over twenty entries, mixing weapon hafts, armour pieces and containers with no way to separate them.
- The category badge on each row always matches the active tab, so it carries no information.
- Choosing a part creates it with no material assigned and a Material Quality of zero, which the Assembly Canvas cannot correct because it has no way to assign a material to an existing part. A build started this way would begin with an unusable root part.
- The list shows major and augment anchors but never mentions grip anchors, which several structural parts have and which decide where a weapon is held.
