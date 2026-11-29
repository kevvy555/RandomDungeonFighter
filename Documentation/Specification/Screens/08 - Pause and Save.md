# 08 - Pause and Save

The Pause and Save screen is what the player sees when they press Escape during dungeon play. It is a full screen menu rather than an overlay: the dungeon is torn down and the player is taken to a separate screen, so the world is completely hidden while it is open. It offers exactly three choices - write the game to disk, go back to where they were, or abandon the session and return to the title screen. It is also the only place in gameplay where a manual save can be triggered.

## 1. Entry and exit

| Direction | Trigger | Result |
| --- | --- | --- |
| Enter | Press "Escape" during dungeon play | Live monster state is written into the current dungeon state, an in-memory snapshot of the session is taken, then this screen replaces the dungeon |
| Exit | Click "Back to Game" | The dungeon is rebuilt from the current session and the player resumes where they left off, with the same character, position, depth, and world state |
| Exit | Click "Quit" | Returns to the main menu (title screen) immediately, with no confirmation and no save |
| Not an exit | Click "Save Game" | Stays on this screen and shows a result message underneath the buttons |

The snapshot taken on entry is held in memory only. It keeps "Back to Game" faithful, but it is not the same thing as saving to disk.

## 2. Layout

The screen is a single centred column on the standard menu background. Nothing from the dungeon is visible behind it.

From top to bottom: the title "GAME PAUSED" in gold, centred, with 40 pixels of space beneath it; then three stacked buttons, each centred, each a minimum of 300 pixels wide, with 7.5 pixels of padding around each button and 15 pixels of extra space between rows; then, 30 pixels below the last button, a single centred notification line that starts hidden.

The button order top to bottom is "Save Game", "Back to Game", "Quit".

The notification line is rendered at three times the normal label size, so when it appears it is the largest text on the screen after the title.

## 3. Elements

| Element | Type | Content / source | Behaviour |
| --- | --- | --- | --- |
| "GAME PAUSED" | Title label, gold (255, 215, 0) | Fixed text | Static |
| "Save Game" | Button, minimum width 300 | Fixed text | Writes the current items, the current character, and the current session and world state to disk, then reveals the notification line with the result |
| "Back to Game" | Button, minimum width 300 | Fixed text | Rebuilds and returns to the dungeon scene for the current character |
| "Quit" | Button, minimum width 300 | Fixed text | Returns to the main menu |
| Notification line | Label at 3x text scale, hidden until a save is attempted | "Game Saved!" in green (50, 205, 50) on success, "Save Failed!" in red (255, 80, 80) on failure | Once shown it stays visible for as long as the screen is open. Repeated saves overwrite the text and colour |

## 4. User actions

| Action | Input | Result |
| --- | --- | --- |
| Pause | "Escape" during play | Opens this screen |
| Save | Click "Save Game" | Saves items first, then the character, then the session and world. Shows "Game Saved!" if every step succeeded, or "Save Failed!" if any step failed or threw. Nothing is stated about what failed |
| Resume | Click "Back to Game" | Returns to the dungeon at the state it was in when Escape was pressed |
| Quit to menu | Click "Quit" | Leaves for the main menu. Any progress since the last successful save is lost |

There are no keyboard shortcuts on this screen. "Escape" does nothing here, so pausing and unpausing cannot be done with the same key.

## 5. Dynamic content and states

The screen is entirely static apart from the notification line. Nothing about the character, the run, or the world is displayed, and no data is loaded when the screen opens.

The save operation is asynchronous but has no in-progress state: the buttons are not disabled, no spinner appears, and the notification only updates once the save has finished. Repeated clicks on "Save Game" can therefore start overlapping saves.

Saving always writes to the same single save. There is no slot list, no slot naming, no timestamp, and no overwrite prompt, so each save silently replaces the previous one.

The presence of a save only affects the main menu, where a "Continue" button appears when a save exists and is hidden when it does not.

## 6. Validation, errors and empty states

There is nothing to validate on this screen and no empty state, since the three buttons are always present and always enabled.

Save failure is reported as the single message "Save Failed!" in red. The player is not told which stage failed (item store, character store, or session and world bundle), whether the previous save is still intact, or whether retrying is worthwhile.

"Quit" performs no check for unsaved progress and shows no confirmation, so it is possible to lose an entire run with one click.

## 7. Gaps and inconsistencies

- There are no save slots. The screen offers a single save that silently overwrites the previous one, with no list, no naming, no timestamps, and no way to keep more than one game.
- There is no Load option here. Loading is only possible from the main menu "Continue" button, so recovering from a mistake requires quitting the run first.
- There is no "Quit to Desktop" option. Leaving the game requires quitting to the main menu and then using "Quit" there.
- "Quit" is ambiguously labelled and gives no confirmation. It returns to the main menu rather than exiting the game, and it does not save first, so unsaved progress is discarded without warning.
- "Escape" does not close this screen. Pressing the key that opened it does nothing, which breaks the usual expectation that Escape toggles pause.
- The notification line never clears. Once "Game Saved!" is shown it remains on screen indefinitely, so a stale success message can sit above a later failed action until the screen is left.
- "Save Game" is not disabled while a save is running, so it can be pressed repeatedly and start concurrent saves.
- The screen reports nothing about the run: no character name, no depth, no elapsed time, no last save time. The player cannot tell from this screen whether they have saved recently.
- The pause is implemented by replacing the dungeon scene rather than overlaying it, so the world is fully hidden and returning rebuilds the scene from a snapshot. Anything not covered by that snapshot, such as an inventory panel the player left open, is not restored.
