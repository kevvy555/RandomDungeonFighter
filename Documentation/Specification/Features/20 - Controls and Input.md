# Controls and Input

The game is played with keyboard and mouse. The keyboard drives movement, world interaction and a large set of debug and diagnostic toggles; the mouse drives attacking, mining, picking up items, camera zoom, and all menu and crafting interaction. Only the main gameplay screen has a defined key map. Every other screen is either mouse-only or polls a small number of keys of its own.

Shared conventions used below: one tile = 0.5 metres, one voxel = 0.125 cubic metres, the game clock runs at 10 game seconds per real second, MQ = Material Quality (0-100), AQ = Assembly Quality (0-100). Key names use the physical US-layout key: "=" is the key that carries plus, "-" is the key that carries underscore, and "[" and "]" are the bracket keys.

---

## 1. Input contexts

There is only one true key map in the game. Everything else has ad hoc handling.

| Context | Keyboard | Mouse |
| --- | --- | --- |
| Gameplay (free roam, surface, underground) | Full key map, about 55 bindings | Full: attack, mine, pick up, inspect, select, zoom |
| Inventory popup | None of its own; only the toggle key closes it | Left click only, plus wheel scrolling in lists |
| Crafting and processing screen | 9 debug keys (F1 to F9) | Left click on interface widgets only |
| Assembly canvas | 3 keys (Delete, R, T) | Left click select and drag, right click pan, wheel zoom |
| Part authoring | None | Left click to place or select an anchor |
| Main menu, character creation, settings, save screen, hub screens | None | Left click only |
| Game over screen | Enter or Escape returns to the menu | Left click on the button |
| Planet generation preview | None | Right click drag to pan, wheel to zoom |
| Global (any screen) | F11 toggles borderless fullscreen | None |

The gameplay key map is shared across free roam, planet surface and underground. Several keys change meaning depending on which of the three the player is in; those differences are called out in the table below.

---

## 2. Gameplay key bindings

### 2.1 Movement

| Key | Action | Style | Notes |
| --- | --- | --- | --- |
| W | Walk forward | Held | Along the facing direction |
| S | Walk backward | Held | Same speed as forward |
| A | Turn left | Held | 4.0 radians per second |
| D | Turn right | Held | 4.0 radians per second, left wins if both held |
| Q | Sidestep left | Held | |
| E | Sidestep right | Held | |
| Left Shift | Run | Held | 3.0x speed, ignored when stamina is Spent |
| Space | Jump | Press | Requires a movement key held and stamina above Spent |

There is no separate walk toggle and no auto-run. All movement is relative to the character's facing, not to the screen.

### 2.2 Vertical movement and travel

The T and F keys mean four different things depending on the current mode.

| Mode | T does | F does |
| --- | --- | --- |
| Free roam | Go up one dungeon level | Go down one dungeon level |
| Planet surface | Raise altitude while held, at the current walk speed per second | Descend into the ground and switch to underground mode |
| Underground | Take stairs up one level, or exit to the surface if there are no stairs | Take stairs down one level |
| Space | Thrust up while held | Thrust down while held |

On the planet surface only:

| Key | Action |
| --- | --- |
| R | Cycle to the next dungeon entrance |
| G | Cycle to the previous dungeon entrance |

### 2.3 Interface and world

| Key | Action | Notes |
| --- | --- | --- |
| I | Open or close the inventory | The only way to close the inventory |
| B | Open or close the compact combat condition panel | Blocked while any modal interface is open |
| 0 | Open or close the walk tuning panel | |
| O | Open the crafting screen | Saves the world snapshot first |
| Escape | Open the save and quit screen | Saves the world snapshot first. Does not close the inventory |
| = | Increase base walk speed by 2.0, up to 40.0 | Debug tuning, works even with a modal open |
| X | Decrease base walk speed by 2.0, down to 2.0 | Debug tuning, works even with a modal open |

### 2.4 Emotes and swing selection

| Key | Action | Blocked by open modal |
| --- | --- | --- |
| Z | Head nod | Yes |
| 3 | Left leg kick | Yes |
| 4 | Right leg kick | Yes |
| 5 | Cycle the selected swing type | No |

### 2.5 Render toggles

| Key | Action |
| --- | --- |
| 1 | Toggle contour rendering |
| 2 | Toggle the contour mask |
| 7 | Toggle the distance field |
| 8 | Toggle the floor layer |
| 6 | Toggle exterior walls |
| - | Toggle interior walls |

### 2.6 Debug and diagnostics

| Key | Action | Cycles or toggles |
| --- | --- | --- |
| F1 | Master debug toggle for all component overlays | Applies a master state |
| F2 | Cycle environment debug drawing | Cycle |
| F3 | Cycle creature debug drawing | Cycle |
| F4 | Cycle blood debug drawing | Cycle |
| F5 | Cycle corpse debug drawing | Cycle |
| F6 | Cycle collision debug drawing | Cycle |
| F7 | Cycle line-of-sight debug drawing | Cycle |
| F8 | Cycle combat debug drawing | Cycle |
| F9 | Toggle tile coordinate labels | Toggle |
| F10 | Toggle head and torso visibility on the inspected body | Toggle |
| F11 | Toggle collision diagnostics | Toggle (also toggles fullscreen, see conflicts) |
| F12 | Toggle the debug panel | Toggle |
| 9 | Toggle mining raycast debug drawing | Toggle |
| Delete | Toggle the limb inspector panel | Toggle |

### 2.7 Debug camera (underground only)

| Key | Action | Style | Rate |
| --- | --- | --- | --- |
| Y | Raise the debug slice one level | Press | 1 level per press |
| G | Lower the debug slice one level | Press | 1 level per press |
| U | Pan the debug camera up | Held | 15.0 units per second |
| J | Pan the debug camera down | Held | 15.0 units per second |
| N | Pan the debug camera left | Held | 15.0 units per second |
| K | Pan the debug camera right | Held | 15.0 units per second |
| R | Reset the debug camera | Press | Only when the camera has been panned |

### 2.8 Limb inspector

These keys only respond while the limb inspector panel is showing and no modal is open. They act on the currently selected body part type.

| Key | Action |
| --- | --- |
| Up arrow | Pitch up one step |
| Down arrow | Pitch down one step |
| Left arrow | Rotate left one step |
| Right arrow | Rotate right one step |
| Right Shift | Roll left one step |
| Page Down | Roll right one step |
| Page Up | Toggle visibility of the selected part |
| Insert | Reset offsets on the selected part |
| Backspace | Reset all limb offsets |

### 2.9 Weapon hold tilt

| Key | Action | Step |
| --- | --- | --- |
| [ | Tilt the held weapon anticlockwise | 5 degrees per press |
| ] | Tilt the held weapon clockwise | 5 degrees per press |

Unlike the rest of the limb inspector keys these work whenever no modal is open, whether the inspector panel is showing or not.

### 2.10 Declared but inert gameplay bindings

| Key | Bound to | Why nothing happens |
| --- | --- | --- |
| A | Strafe-free "move left" | The movement system only reads forward, backward and the two sidestep inputs, so this half of the binding is discarded and A only turns |
| D | Strafe-free "move right" | Same as above |
| Home | Menu up | No screen reads menu navigation |
| End | Menu down | No screen reads menu navigation |
| Enter | Confirm | No screen reads confirm during gameplay |
| Space | Confirm (second binding) | Only the jump binding fires |

Menu left and menu right are defined as concepts but have no key assigned at all.

---

## 3. Mouse in gameplay

### 3.1 Buttons

| Input | Context | Result |
| --- | --- | --- |
| Left click (new press) | Free roam | Start a melee swing |
| Left button held | Underground or surface, mining swing selected | Repeat mining swings on a timer |
| Left button held | Underground or surface, combat swing selected | Start a melee swing |
| Left click (new press) | Planet surface, over a marked entrance tile | Select that entrance and show its information; clicking elsewhere clears the selection |
| Right click (new press) | Underground, on a door | Open or interact with the door, and suppress mining for 0.25 seconds so the same click does not swing through it |
| Right click (new press) | Anywhere with a pickup target under the cursor | Pick up the topmost object under the cursor |
| Shift plus right click | Anywhere | Inspect the object under the cursor instead of picking it up |
| Middle click | Anywhere | Nothing. The middle button is not read anywhere in the game |

Every mouse interaction is suppressed while the cursor is over the interface, and all world interaction is suppressed entirely while a modal panel is open.

### 3.2 Aiming

There is no mouse look and no free aim. The character faces where the turn keys point it, and melee and mining swings are resolved from the character's facing and the weapon's swept shape, not from the cursor. The cursor selects a hover tile by converting its screen position into world tiles; that hover tile is used for surface mining and entrance selection only. The hover tile is accepted out to one segment beyond the current one in each direction so the player can dig into a neighbouring segment.

### 3.3 Wheel

| Context | Effect | Numbers |
| --- | --- | --- |
| Gameplay world | Zoom the camera by changing the tile size | 4.0 pixels per notch, clamped to 1.2 minimum and 200.0 maximum |
| Over the compact combat panel | Zoom is suppressed so the panel can scroll instead | |
| Any modal open | Zoom is suppressed | |
| Scrolling lists | Vertical scroll only, horizontal scrolling is disabled | About 6 pixels per notch against a 30 pixel row height, with inverted (natural) direction |

### 3.4 Mining click timing

| Value | Number |
| --- | --- |
| Cooldown applied after a door interaction | 0.25 seconds |
| Cooldown applied when swinging with no valid tool | 0.25 seconds |
| Default swing interval | 0.15 seconds |
| Actual swing interval | Derived per swing from the weapon, grip style, hand count and the injury attack speed multiplier |

Releasing the left button resets the mining cooldown to zero, so tapping is as fast as the animation allows and holding settles into the computed interval.

---

## 4. Modifier keys

| Modifier | Where it does something |
| --- | --- |
| Shift (left or right) | Held with right click, routes the click to inspect instead of pick up. Left Shift alone is the run key. Right Shift alone is the limb inspector roll-left key |
| Control | Only inside text fields, for copy, cut, paste, select all and word-jump cursor movement |
| Alt | Nothing anywhere |

Shift is the only modifier the game itself understands. There is no shift-to-walk, no control-click stack splitting, no alt-fire.

---

## 5. Non-gameplay screens

### 5.1 Inventory

| Input | Result |
| --- | --- |
| I | Open or close |
| Left click a row | Select that item |
| Left click a column header | Sort by that column |
| Left click a filter tab | Switch between Materials, Items, Body Parts and Worn |
| Left click an action button | Drop, Drop All, Equip, Unequip, Inspect |
| Wheel | Scroll the list vertically |
| Right click, double click, drag | Nothing |
| Escape | Does not close the inventory; it opens the save screen behind it |

There is no drag and drop anywhere in the inventory, no quick-move, no stack splitting, and no equipment slot targeting by drag. All item movement is by selecting a row and pressing a button.

The item inspection overlay closes only through its own Close button. The multi-item pickup chooser is mouse-only and closes when the cursor leaves its bounds, after a five frame grace period; it is 280 pixels wide at most, with 28 pixel rows and a 180 pixel maximum list height.

### 5.2 Crafting and processing screen

| Key | Result |
| --- | --- |
| F1 | Toggle the main layout debug section |
| F2 | Toggle the inventory table debug section |
| F3 | Toggle the processing queue debug section |
| F4 | Toggle the selected material debug section |
| F5 | Toggle the centre panel debug section |
| F6 | Toggle the output panel debug section |
| F7 | Toggle the resource bar debug section |
| F8 | Toggle every debug section at once |
| F9 | Refresh the debug overlay text |

Everything else on this screen is left click on widgets. There is no Escape, no Enter, no wheel handling and no drag.

### 5.3 Assembly canvas

| Input | Result | Numbers |
| --- | --- | --- |
| Delete | Delete the selected part and refund its material. Refuses the root part | |
| R | Rotate the selected part anticlockwise while held. Suppressed during a drag | 1.0 degree per frame |
| T | Rotate the selected part clockwise while held. Suppressed during a drag | 1.0 degree per frame |
| Left press on a part | Select it and immediately start dragging it together with everything connected to it | No drag threshold |
| Left drag | Move the group and preview the nearest snap | Snap search radius 50.0 canvas units, up to 10 candidates |
| Left release | Attach at the previewed snap, or leave the part free | |
| Left press on empty canvas | Deselect | |
| Right press and drag | Pan the canvas | |
| Wheel inside the canvas | Zoom toward the cursor | Step 0.1 added per notch, clamped 0.25 to 4.0, starting at 1.0 |
| Escape, Enter | Nothing | |

Click hit-testing uses a minimum half-extent of 6 pixels so very small parts remain clickable. New parts are placed on a ring: first part at 100 units offset, then a base distance of 150 units, a ring step of 50 units and 60 degrees between placement angles. Snapping is always on; there is no modifier to disable it and no grid snap.

### 5.4 Part authoring

Left click inside the preview area places a new anchor at the clicked position, or selects an existing anchor if one is under the cursor. Positions are normalised to the range 0 to 1. Anchors cannot be dragged; once placed they are edited by typing coordinates into the X and Y fields and pressing Apply. Default field values are width 40, height 120, anchor X 0.50 and anchor Y 0.50. There is no keyboard handling, no zoom and no pan.

### 5.5 Menus

The main menu, character creation and selection, settings, save screen, arena setup, crafting hub, part library, forge, template browser and multiplayer lobby are all mouse-only. Enter does not submit and Escape does not go back on any of them. The character name is typed into a standard text field, pre-filled with a generated name when creating.

The only exception is the game over screen, where Enter or Escape returns to the main menu, alongside a Return to Menu button.

The planet generation preview supports right click drag to pan (with a movement threshold of 0.01 pixels) and wheel to zoom by a multiplicative factor of 1.15 per notch, clamped between 0.25 and 16.0. Its level up and down buttons repeat while held, after an initial 0.35 second delay, at one step every 0.06 seconds.

### 5.6 Text fields

Text fields use standard editing behaviour: arrow keys to move the cursor (with Control for word jump), Home and End, Backspace and Delete, Control plus C, X, V and A for copy, cut, paste and select all, Shift plus Insert and Shift plus Delete as alternate paste and cut, and Tab or Shift plus Tab to move focus. Double click selects a word and triple click selects the line, within a 0.2 second click interval. Key repeat begins after 0.2 seconds and the cursor blinks every 0.5 seconds. Enter does not submit.

---

## 6. Rebinding and controller support

| Feature | Status |
| --- | --- |
| Key rebinding interface | Does not exist |
| Saved or loaded key bindings | Does not exist; bindings are fixed at build time |
| Controls section in settings | Does not exist |
| Gamepad or controller support | Does not exist; no controller input of any kind is read |
| Mouse sensitivity or inversion options | Do not exist |
| Mouse look | Does not exist |

Mouse coordinates are corrected for display scaling: when the window client size and the render viewport differ, cursor positions are rescaled and clamped into viewport space so that interface hit-testing stays aligned on high-DPI displays. The correction is skipped when the two sizes are within 0.05 percent of each other.

---

## 7. Conflicts and overlaps

| Keys | Conflict |
| --- | --- |
| F11 | Toggles borderless fullscreen globally and toggles collision diagnostics in gameplay. Both fire on the same press |
| R | Cycles the next dungeon entrance on the surface and resets the debug camera underground. Underground, the reset consumes the press and blocks the stair-up action for that frame |
| G | Cycles the previous dungeon entrance on the surface and lowers the debug slice underground |
| A and D | Bound to both a movement direction and a turn direction. Only the turn half is read |
| Space | Bound to both jump and confirm. Only jump is read |
| Escape | Opens the save screen even when the inventory is open, so it navigates away instead of closing the popup |
| Any letter key while typing | Text fields do not block the raw key polling, so typing an inventory filter fires the gameplay hotkeys and typing an item name on the assembly canvas rotates or deletes parts |

---

## 8. Complete gameplay key list

| Key | Action |
| --- | --- |
| W | Forward |
| S | Backward |
| A | Turn left |
| D | Turn right |
| Q | Sidestep left |
| E | Sidestep right |
| Left Shift | Run (and inspect modifier with right click) |
| Space | Jump |
| T | Up one level / raise altitude / stairs up / space thrust up |
| F | Down one level / enter underground / stairs down / space thrust down |
| R | Next entrance (surface) / reset debug camera (underground) |
| G | Previous entrance (surface) / debug slice down (underground) |
| Y | Debug slice up (underground) |
| U, J, N, K | Debug camera up, down, left, right (underground) |
| I | Inventory |
| B | Combat condition panel |
| O | Crafting screen |
| Escape | Save and quit screen |
| Z | Head nod |
| X | Base walk speed down 2.0 |
| = | Base walk speed up 2.0 |
| 0 | Walk tuning panel |
| 1 | Contours |
| 2 | Contour mask |
| 3 | Left leg kick |
| 4 | Right leg kick |
| 5 | Cycle swing type |
| 6 | Exterior walls |
| 7 | Distance field |
| 8 | Floor |
| 9 | Mining raycast debug |
| - | Interior walls |
| [ | Weapon tilt anticlockwise 5 degrees |
| ] | Weapon tilt clockwise 5 degrees |
| F1 to F8 | Debug overlay master and cycles |
| F9 | Tile coordinates |
| F10 | Head and torso visibility |
| F11 | Collision diagnostics and fullscreen |
| F12 | Debug panel |
| Delete | Limb inspector panel |
| Arrow keys | Limb pitch and rotation |
| Right Shift | Limb roll left |
| Page Down | Limb roll right |
| Page Up | Limb visibility |
| Insert | Reset selected limb |
| Backspace | Reset all limbs |
| Home, End, Enter | Bound but inert |

---

## Gaps and inconsistencies

- **There is no rebinding and no controller support.** Bindings are fixed at build time with no interface, no settings entry and nothing saved to disk. The settings screen has no controls section at all.
- **Text fields do not capture the keyboard.** Gameplay and crafting screens read the raw keyboard regardless of which widget has focus, so typing into any text field also triggers hotkeys. Typing an item name on the assembly canvas containing "r" or "t" rotates the selected part, and pressing Delete while editing deletes it. Typing into the inventory name filter fires the inventory, crafting and panel toggles. This is the most damaging input problem in the game.
- **F11 is bound twice** and always does both things: it toggles borderless fullscreen and collision diagnostics on the same press.
- **R and G are each bound to two gameplay actions.** The surface and underground meanings never coexist, so the practical effect is limited, but underground the debug camera reset silently swallows the stair-up press on the same frame.
- **Escape does not close anything.** It opens the save screen from gameplay, and there is no key that dismisses the save screen, the settings screen, the crafting screen, the assembly canvas, the item inspection overlay or the character screens. Escape is one-way everywhere except the game over screen.
- **The inventory can only be closed with the same key that opened it.** There is no close button on the popup shell and no cancel key.
- **A and D carry a dead binding.** Both are declared as strafe-free lateral movement as well as turning, but the movement system never reads the lateral half, so half of each binding is inert.
- **Menu navigation is declared but unreachable.** Menu up, menu down, confirm and cancel are all defined; menu up and menu down are bound to Home and End, confirm to Enter and Space, and no screen ever reads any of them. Menu left and menu right have no key at all.
- **Two key maps exist that are never used.** The crafting screen and the assembly canvas each have a declared map providing Enter as confirm and Escape as cancel, and neither is connected, so both keys do nothing on those screens.
- **The crafting screen's F1 to F7 toggles have no visible effect.** They flip internal debug flags but the code that would tint the corresponding panels is disabled, so only the F9 text overlay reflects the state.
- **Right click is universally inert in the interface.** Every button supports a right click event and nothing subscribes to it, so right clicking a list row, an equipment slot or a menu button does nothing.
- **There is no drag and drop anywhere except the assembly canvas.** Inventory management is entirely select-then-press-a-button.
- **The assembly canvas has no drag threshold**, so a click that moves by one pixel drags the part and its whole connected sub-assembly out of position.
- **Assembly canvas rotation is per frame, not per second**, so how fast a part rotates depends on the frame rate. At 60 frames per second holding the key gives 60 degrees per second.
- **Two incompatible zoom models are in use.** The assembly canvas adds a flat 0.1 per notch between 0.25 and 4.0, which makes a notch worth 40 percent of the current zoom at the low end and 2.5 percent at the high end. The planet preview multiplies by 1.15 per notch between 0.25 and 16.0. The gameplay camera uses a third model, a flat 4 pixel tile size step between 1.2 and 200.
- **List scrolling is both inverted and very slow.** Lists inherit natural (inverted) wheel direction and move about 6 pixels per notch against 30 pixel rows, so a notch advances less than a fifth of a row.
- **Middle mouse and the extra mouse buttons are never read** in any screen.
- **A debug console opens on the tilde key** in debug builds through the underlying framework. It is not configured by the game and is not documented anywhere in the interface.
- **The game over screen duplicates its own key check** rather than using the shared rule that was written for it, so the shared rule is dead.
- **Debug keys are not gated behind a debug mode.** The full set of overlay cycles, camera panning, limb manipulation and walk speed tuning is live for any player at any time, and the walk speed keys in particular are a direct cheat that works even while a modal panel is open.
