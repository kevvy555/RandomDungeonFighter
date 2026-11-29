# 07 - Pickup Popup

The Pickup Popup is the small context menu that appears at the mouse when the player right clicks something on the floor that holds more than one thing worth taking. In practice this is a monster corpse: a corpse can be carrying a dungeon key, several loot chunks, and any number of worn armour pieces, and the popup lets the player choose which of those to take, one at a time or all at once. It is deliberately lightweight and transient: it opens under the cursor, and it closes the moment the cursor leaves it.

## 1. Entry and exit

| Direction | Trigger | Result |
| --- | --- | --- |
| Enter | Right click (without Shift) a corpse that is within looting range and holds two or more lootable entries | Popup opens anchored at the mouse position |
| Not entered | Right click a corpse holding exactly one lootable entry | That entry is taken immediately and no popup appears; only the result message is shown |
| Not entered | Right click a corpse with nothing left to loot | Nothing happens |
| Not entered | Right click a corpse that is too far away | No popup; the floating message "Too far to loot." appears |
| Not entered | Right click a single floor object (dropped item, resource chunk, severed limb) | It is picked up directly with no popup |
| Exit | Click a listed entry | That entry is taken. The popup rebuilds with the remaining entries, or closes if fewer than two remain |
| Exit | Click "Take All" | Every listed entry is taken in order, then the popup closes |
| Exit | Move the mouse off the popup | Popup closes immediately (after a five frame grace period following opening) |
| Exit | Press "I" | Opens the Inventory Panel over the top; the popup is left open behind it |

Shift plus right click is routed to the Inspect Overlay instead (see 06), so it never opens this popup.

## 2. Layout

The popup is a single dark panel, 280 pixels wide, filled with a near-black brown at roughly 94 percent opacity, with 8 pixels of padding on all sides. It has no border and no drop shadow. It is positioned with its top left corner at the mouse position, clamped so it can never run off the right or bottom edge of the screen.

Top to bottom the panel holds a title line at slightly reduced text size, left aligned, then a fixed height scrolling list 180 pixels tall and 264 pixels wide. Each row in the list is a full width, left aligned, transparent-backed button exactly 28 pixels high. The rows are the lootable entries in order, and the last row is always "Take All". If the entries do not fill the 180 pixels the list simply ends early; if they overflow, the list scrolls vertically and shows a permanent scroll bar.

Nothing else on the screen is dimmed. The dungeon remains fully visible around the popup, but movement, combat, mining, and world clicks are blocked while it is open.

## 3. Elements

| Element | Type | Content / source | Behaviour |
| --- | --- | --- | --- |
| Title | Label at 85 percent text size | The corpse's name; "Loot" when the corpse has no name | Static for the life of the popup |
| Key entry row | Clickable row, 28 pixels high | The key item's name, or "Dungeon Key" when the item has no name. No subtitle | Clicking takes the key |
| Loot chunk row | Clickable row, 28 pixels high | The chunk name, or "Resource 1", "Resource 2" and so on, followed by a bracketed subtitle of volume and mass, for example "Iron Ore (0.004 m3, 0.031 kg)". Volume and mass are shown to at most 3 decimals | Clicking takes the chunk into the character's material store |
| Worn armour row | Clickable row, 28 pixels high | The item's name, or "Armour" when it has no name. No subtitle | Clicking strips the piece off the corpse and puts it in the player's inventory |
| "Take All" | Clickable row, 28 pixels high, always the last row | Fixed text | Attempts to take every listed entry, then closes the popup |
| Result message | Floating text on the world, not part of the popup | Success or failure text from the take attempt | Appears at the horizontal centre of the screen, 35 percent down, and fades after 1.2 seconds |

## 4. User actions

| Action | Input | Result |
| --- | --- | --- |
| Open the menu | Right click a corpse in range with two or more entries | Popup opens at the cursor listing every entry plus "Take All" |
| Take one entry | Left click that row | The entry is taken and a result message is shown. The menu is then rebuilt: with two or more entries left it reopens in place; with exactly one left, that last entry is also taken automatically and the popup closes; with none left it just closes |
| Take everything | Left click "Take All" | Each entry is attempted in order, each producing its own result message, then the popup closes |
| Scroll the list | Mouse wheel over the list | Scrolls the entries vertically |
| Dismiss | Move the cursor off the popup panel | Popup closes without taking anything |

There is no dedicated close button and no keyboard control: entries cannot be selected with the arrow keys, confirmed with Enter, or cancelled with Escape.

## 5. Dynamic content and states

The entry list is built fresh from the corpse every time the popup opens or reopens, in a fixed order: the carried key first (if any), then loot chunks in storage order, then every worn item on every body part in body part order. Anything already taken disappears from the rebuilt list.

The title, the entry names, and the chunk subtitles are all data driven from the corpse and the item records; there is no hard coded content other than "Take All", "Loot", "Dungeon Key", "Armour", and the "Resource N" numbering.

Range is re-checked both when the menu is built and again on every individual take, so walking away while the popup is open causes the next take to fail rather than succeeding at a distance.

The popup deliberately survives a single take: after taking one of three entries, it reopens at the same screen position rather than at the cursor's new position, so the player can chain takes without re-clicking the corpse.

There is no loading state. Everything is resolved immediately on click.

## 6. Validation, errors and empty states

There is no empty state, because the popup is never shown with an empty list. If a corpse has nothing to loot, no popup appears and no message is given.

Every failure is reported as a short floating message over the world rather than inside the popup:

| Situation | Message |
| --- | --- |
| Player moved out of range | "Too far to loot." |
| Corpse no longer exists or is inactive | "Corpse is gone." or "Invalid corpse." |
| No character is loaded | "No character!" |
| The chosen key is no longer on the corpse | "Key is gone." |
| The chosen loot chunk is no longer on the corpse | "Resource is gone." |
| The chosen armour is no longer on the corpse | "Armour is gone." |
| The underlying item record is missing | "Invalid item." |
| No room in the character's material store | "No space!" |
| No room to carry, wear, or hold the item | "No space to carry" |
| Nowhere to wear a container | "No availible body part to wear item on." |
| The choice menu system failed to initialise | "Loot menu unavailable." |

Successful takes report "Picked up <name>!", "Looted <name>", "Found Key", or, for a loot chunk, the chunk name followed by its volume and mass.

Failures never remove the entry, so a blocked take leaves the row in place and the popup open.

## 7. Gaps and inconsistencies

- The popup closes as soon as the cursor leaves its bounds, with no click required. Any small mouse movement while reading the list dismisses it, and there is no way to pin it open.
- There is no Close or Cancel row and no keyboard dismissal, so the only way to leave without taking anything is to move the mouse away.
- "Take All" iterates the entry list captured when the popup was drawn. Each successful take reopens or closes the popup underneath the loop, and once the popup closes mid-loop the remaining takes are silently dropped, so "Take All" can leave items behind on a corpse without reporting anything.
- "Take All" produces one floating message per entry, all stacked at the same screen position, so on a corpse with several items the messages overwrite each other and are unreadable.
- The last remaining entry is taken automatically without asking, which means a player who clicks one of two items also receives the second one whether they wanted it or not.
- Only corpses ever open this popup. A tile with several separate objects dropped on it still resolves to a single topmost object on right click, so there is no way to choose between overlapping floor drops.
- Entry rows show no icon, weight, quality, or condition. A worn armour row shows only a name, so the player cannot tell a rusted helmet from a good one without taking it first.
- Worn armour rows have no subtitle while loot chunk rows do, so the list is visually inconsistent.
- The popup has no border or title separator, and the panel background is the only thing distinguishing it from the world behind it.
- The menu carries a built-in default title of "Take", but the corpse path always supplies its own title, so that default is never seen.
- The message "No availible body part to wear item on." contains a spelling error ("availible").
