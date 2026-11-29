# 10 - Crafting Workshop Hub

The Crafting Workshop Hub is the single menu that fans out to every crafting activity: building an item on the assembly canvas, browsing saved templates, processing raw materials, authoring part definitions, and the forge. The player sees it after pressing the crafting key while exploring a dungeon. The dungeon run is snapshotted before the hub opens, so the player can craft and then drop straight back into the same dig site.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | Press `O` while in the dungeon game screen | Crafting Workshop Hub (the run is saved first) |
| In | "Back" from Assembly Canvas, Part Library, Template Browser, Material Processing, Part Authoring, or Forge | Crafting Workshop Hub |
| In | Finishing an item on the Assembly Canvas with "Create" | Crafting Workshop Hub (item is stored or equipped first) |
| In | "Load Template" on the Template Browser | Crafting Workshop Hub |
| Out | "Create New Item" | Assembly Canvas, opened with an empty canvas |
| Out | "Browse Templates" | Template Browser |
| Out | "Manage Materials" | Material Processing |
| Out | "Build Parts" | Part Authoring |
| Out | "Forge" | Forge |
| Out | "Back" | The dungeon game screen the player came from. If there is no active dungeon session, the Main Menu instead |

## 2. Layout

A single centred column on the standard forge background. The title "CRAFTING WORKSHOP" sits at the top with 50 pixels of padding above it, rendered at three times the base font size. Below it, with 30 pixels of separation, comes a stack of five identical wide buttons, each at least 600 pixels wide and 100 pixels tall, separated by 15 pixels: "Create New Item", "Browse Templates", "Manage Materials", "Build Parts", "Forge". Below the last button, separated by 30 pixels, is a block of static help text at one and a half times the base font size explaining what each button does. A "Back" button, 200 by 80 pixels, closes the column 30 pixels further down.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "CRAFTING WORKSHOP" | Title label | Fixed text | Static, font scale 3.0 |
| "Create New Item" | Button | Fixed text | Opens the Assembly Canvas with no starting part; the canvas begins empty |
| "Browse Templates" | Button | Fixed text | Opens the Template Browser |
| "Manage Materials" | Button | Fixed text | Opens Material Processing, passing the active character and any scrap objects currently lying in the dig site |
| "Build Parts" | Button | Fixed text | Opens Part Authoring |
| "Forge" | Button | Fixed text | Opens the Forge |
| Help text block | Label | Fixed text, font scale 1.5 | Reads: "CRAFTING SYSTEM" then one line per option - "Create New Item: Assemble items using parts", "Browse Templates: View and load saved item templates", "Manage Materials: Process raw materials, refine, and extract essence", "Build Parts: Create custom parts for items", "Forge: Smelt, enhance, and repair equipment" |
| "Back" | Button | Fixed text | Returns to the dungeon, or to the Main Menu if no session is active |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Open the hub | `O` in the dungeon | Monster state is written to the dig site, a save snapshot is taken, then the hub opens |
| Choose an activity | Left click one of the five activity buttons | The matching screen replaces the hub immediately; there is no confirmation and no loading step |
| Leave | Left click "Back" | Returns to the dungeon run that was snapshotted on entry |

## 5. Dynamic content and states

Nothing on this screen is data driven. The five options and the help text are fixed and always enabled, regardless of whether the player has any materials, parts, or templates. The only runtime state the screen carries is invisible to the player: the hub remembers whether it was opened from a dungeon run, and that decides where "Back" goes. All six destinations are built fresh each time a button is pressed, so no state carries over between visits.

## 6. Validation, errors and empty states

There is no validation on this screen. No button is ever greyed out and no message is ever shown. If the player has no materials at all, "Create New Item" still opens the Assembly Canvas, which will then show an empty material list. If no templates have been saved, "Browse Templates" still opens and shows its own empty state.

If "Back" is pressed when the hub believes it was opened from gameplay but the dungeon session has been discarded, the player is silently sent to the Main Menu with no message.

## 7. Gaps and inconsistencies

- There is no route from the hub to the Part Library. The Part Library exists and is fully built, but no button anywhere in the game opens it, so the "pick a starting part, then assemble" flow it was written for is unreachable. "Create New Item" always opens an empty canvas instead.
- The hub cannot be reached from the Main Menu. Crafting is only available while a dungeon run is loaded, so a player cannot craft between runs.
- The help text says "Browse Templates: View and load saved item templates", but nothing in the game can save a template (see the Assembly Canvas and Template Browser gaps), so that option always leads to an empty list.
- There is no indication of the character's carried materials, crafting skill, or anything else that would let a player decide which activity to pick before entering it.
- The screen has no keyboard or gamepad navigation; every option requires a mouse click, and `Escape` does nothing here.
