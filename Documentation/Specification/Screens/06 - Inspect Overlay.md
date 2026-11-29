# 06 - Inspect Overlay

The Inspect Overlay is the read-only detail window that breaks an object down into its constituent parts and prints every recorded property of each one. It is shared by two entry points: the "Inspect" button in the Inventory Panel, and Shift plus right click on something lying on the dungeon floor. It answers "what exactly is this made of and what condition is it in" for items, severed body parts, mineable resource chunks, and the loot still attached to a corpse. It never changes anything: nothing is picked up, equipped, or consumed by inspecting.

## 1. Entry and exit

| Direction | Trigger | Result |
| --- | --- | --- |
| Enter | Click "Inspect" in the Inventory Panel with an item selected in the "Items" or "Worn" list | Opens over the Inventory Panel with the title "INSPECT ITEM PARTS" |
| Enter | Shift plus right click a dropped item on the floor | Opens with the title "INSPECT ITEM PARTS" |
| Enter | Shift plus right click a severed body part on the floor | Opens with the title "INSPECT BODY PART" |
| Enter | Shift plus right click a resource chunk on the floor | Opens with the title "INSPECT RESOURCE" |
| Enter | Shift plus right click a corpse that still holds loot | Opens with the title "INSPECT CORPSE LOOT" |
| Exit | Click "Close" | Overlay hides, whatever was underneath (the Inventory Panel or the dungeon) becomes interactive again |
| Exit | Select a different row in the Inventory Panel, or close the Inventory Panel with "I" | Overlay closes automatically |

Shift plus right click is ignored when the cursor is over the HUD, and it produces nothing at all when the click does not land on an inspectable object.

## 2. Layout

The overlay covers the whole screen with a black dim layer at roughly 59 percent opacity, which blocks clicks to anything behind it. Centred on that layer is a single bordered box with 16 pixels of internal padding. The box is capped at 85 percent of screen width and 85 percent of screen height.

The box reads top to bottom in three bands. The top band is the title, centred, in gold, and it changes with what is being inspected. The middle band is a vertically scrolling body that occupies the remaining height, with a minimum height of half the screen height or 420 pixels, whichever is smaller. The bottom band is a footer with a single "Close" button pushed to the right hand edge.

Inside the scrolling body the content is a sequence of sections. Each section starts with its own heading in gold, left aligned, followed by that section's lines. Every line is a two-column row: the field name on the left in muted grey, the value on the right in white. Lines are spaced 2 pixels apart, sections are separated by 12 pixels.

## 3. Elements

| Element | Type | Content / source | Behaviour |
| --- | --- | --- | --- |
| Title | Label, gold, centred | One of "INSPECT ITEM PARTS", "INSPECT BODY PART", "INSPECT RESOURCE", "INSPECT CORPSE LOOT" | Set each time the overlay is opened, based on what was inspected |
| Body | Scrolling area | Sections built from the inspected object | Vertical scroll bars fade in and out; content is rebuilt from scratch on every open |
| Section heading | Label, gold | Part name, body part display name, resource name, corpse name, or a prefixed loot heading | Static text per section |
| Field row | Label pair | Field name plus value | Static text; nothing on a row is clickable |
| "Close" | Button, minimum width 100, minimum height 150 | Fixed text | Hides the overlay |

### Item breakdown fields

An item produces one section per part it is assembled from, ordered by internal part identifier. The section heading is the part's display name, falling back to the part identifier, and then to "N/A". Each section prints exactly these nine lines in this order:

| Field | Value shown |
| --- | --- |
| Material | Material display name; the raw material identifier if the definition has no name; "N/A" if there is no material at all |
| AQ | Assembly quality as a whole number |
| MQ | Material quality as a whole number |
| Durability | Current durability as a percentage with no decimals, for example "83 %" |
| Mass | Mass in kilogrammes to 3 significant digits |
| Dimensions (m) | Width, height and depth in metres, each to 3 decimals, formatted "0.045 x 0.900 x 0.012" |
| Part category | The part's category name from its definition, or "N/A" when the definition is unavailable |
| Effects | Comma separated list of effect display names attached to the part definition, or "None" when there are none, or "N/A" when definitions are unavailable |
| Instability | Current instability value |

An item with no parts at all produces a single section headed "Item" with one line: "Parts" with the value "None".

### Body part fields

A severed body part on the floor produces one section, headed with its display name (or "Severed <part type>" when it has none), with these seven lines:

| Field | Value shown |
| --- | --- |
| Display name | The body part's display name |
| Part type | The part type, for example "Head", "LowerArm" |
| Species | The species identifier the part came from, or "N/A" |
| Material | Material display name, raw identifier, or "N/A" |
| Mass | Mass in kilogrammes to 3 significant digits |
| Lifecycle | The physical lifecycle state of the object, for example how far it has decayed |
| Scrap | "Yes" or "No" |

### Resource chunk fields

A resource chunk produces up to two sections. The first is headed with the chunk name, or "Resource" when it has none, and lists:

| Field | Value shown |
| --- | --- |
| Name | The chunk name, or "Resource" |
| Material | Material display name, raw identifier, or "N/A" |
| Volume | Volume in cubic metres to 3 significant digits |
| Mass | Mass in kilogrammes to 3 significant digits |
| Dimensions (m) | Width, height and depth in metres, each to 3 decimals |
| Purity | Percentage with no decimals |
| Yield | Percentage with no decimals |

When the material definition can be found, a second section headed "Material properties" is added:

| Field | Value shown |
| --- | --- |
| Durability | 1 decimal |
| Density | 1 decimal |
| Structural strength | 1 decimal |
| Flexibility | 1 decimal |
| Magical affinity | 2 decimals |
| Magical conductivity | 2 decimals |
| Stability | 1 decimal |
| Inherent essence | 1 decimal |

### Corpse loot fields

A corpse produces a stack of sections. The first is headed with the corpse name (falling back to its species identifier, then to "Corpse") and lists:

| Field | Value shown |
| --- | --- |
| Species | Species identifier, or "N/A" |
| Depth level | The dungeon depth the corpse belongs to, as a whole number |

After that:

- If the corpse carries a key, the key is broken down exactly like an item, but every section heading is prefixed with "Key - ". If the key item record cannot be found, a single section headed "Key" is shown with one line, "Item id", holding the raw identifier.
- Every item still worn on the corpse is broken down exactly like an item, with each section heading prefixed with "Worn - ".
- Every loose loot chunk on the corpse gets its own section, headed with the chunk name or "Loot 1", "Loot 2" and so on, listing "Material", "Volume" (cubic metres), "Mass" (kilogrammes) and "Purity" (percentage, no decimals).

## 4. User actions

| Action | Input | Result |
| --- | --- | --- |
| Inspect a carried item | Select a row in the Inventory Panel "Items" or "Worn" list, then click "Inspect" | Opens the overlay with that item's part breakdown |
| Inspect something on the floor | Hold Shift and right click the object | Opens the overlay for the topmost inspectable object under the cursor. Nothing is picked up |
| Scroll the detail | Mouse wheel over the body | Scrolls the section list vertically |
| Close | Click "Close" | Hides the overlay |
| Close indirectly | Pick a different inventory row, or close the Inventory Panel | Overlay closes with it |

## 5. Dynamic content and states

The overlay has no fixed content of its own beyond the title and the "Close" button. Its body is discarded and rebuilt every time it is opened, so it is always a snapshot of the object at the moment of inspection; it does not live update while it is on screen.

The number of sections is driven entirely by the inspected object. A one-piece item shows one section, a multi-part weapon shows one section per component, and a well equipped corpse can show a dozen or more sections (corpse header, key parts, one per worn armour piece part, and one per loot chunk).

Every field name is fixed, but every value is data driven from definitions and instance state. Missing definitions never blank the screen: they degrade to raw identifiers, to "None", or to "N/A".

The overlay is only shown when the content builder succeeds. A floor object that resolves to nothing inspectable, a corpse with no loot left, or an inactive object silently produces no overlay, so the Shift plus right click appears to do nothing.

There is no loading state; content is assembled immediately.

## 6. Validation, errors and empty states

- An item with no parts shows the single "Item" section with "Parts: None" rather than an empty box.
- A part with no effects shows "Effects: None". A part inspected without definition data shows "Effects: N/A", "Part category: N/A", and falls back to raw identifiers for name and material.
- A corpse whose loot has already been taken is not inspectable at all, and no overlay appears.
- Nothing on this screen can fail or be rejected: it is read only, so there are no validation messages, no confirmations, and no error text of any kind.

## 7. Gaps and inconsistencies

- Living creatures cannot be inspected here. Shift plus right click only resolves dropped items, severed body parts, resource chunks, and corpses, so there is no way to inspect a monster that is still alive or to inspect the player character. The body part and wound readout for the player exists in a separate always-on HUD panel toggled with "B", not in this overlay.
- Corpse inspection lists worn gear and loot but shows no wound, injury, or cause of death information, so a corpse cannot be examined for what killed it.
- The "Close" button has a minimum height of 150 pixels against a minimum width of 100 pixels, so it renders as an oversized vertical block in the footer rather than a normal button.
- The overlay cannot be dismissed with the keyboard. "Escape" is not handled here and instead leaves the dungeon for the Pause and Save screen while the overlay is still open.
- Clicking the dimmed background does not close the overlay.
- Field labels are inconsistent between the item view and the resource view for the same concepts: the item view uses "AQ" and "MQ" while the Inventory Panel calls the same values "Assembly Quality" and "Material Quality", and the resource view uses sentence case ("Structural strength") where the Inventory Panel uses title case ("Structural Strength").
- "AQ", "MQ", "Instability", and "Lifecycle" are printed as raw values with no units, no scale, and no explanation of what a good or bad number looks like.
- Item sections are ordered by internal part identifier, which is effectively random from the player's point of view. The root part is not shown first and is not marked as the root.
- Item inspection shows no whole-item totals: there is no combined mass, damage potential, or attack speed, so the player must return to the Inventory Panel summary for those.
