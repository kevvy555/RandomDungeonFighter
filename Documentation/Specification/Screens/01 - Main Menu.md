# 01 - Main Menu

The main menu is the first screen shown when the game starts and the screen the player returns to
from almost every other part of the game. It is a single vertical list of options over the forge
background artwork, and it is the only route to starting a game, managing characters, changing
settings and quitting. There is no splash screen, logo or title text in front of it; the menu
buttons are the entire screen.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| Entry | Game launch, after services and saved settings load | Main Menu |
| Entry | "Back" from the Character Creation and Selection screen | Main Menu |
| Entry | "Cancel" from the Universe and Dungeon Generation screen | Main Menu |
| Entry | "Cancel" from the Multiplayer Lobby | Main Menu |
| Entry | "Back" from Settings, Control Testing or Graphics Tester | Main Menu |
| Entry | "Cancel" from Arena Setup | Main Menu |
| Entry | "Quit to Lobby" from the pause and save screen during play | Main Menu |
| Exit | "Continue" | Dungeon Game Screen, restored from the saved game |
| Exit | "New Single Player Game" | Universe and Dungeon Generation screen |
| Exit | "New Multiplayer Game" | Multiplayer Lobby |
| Exit | "Create/Select Character" | Character Creation and Selection screen |
| Exit | "Settings" | Settings screen |
| Exit | "Control Testing" | Control Testing screen |
| Exit | "Graphics tester" | Particle and graphics test screen |
| Exit | "Arena" | Arena Setup screen |
| Exit | "Quit" | Application closes immediately, with no confirmation prompt |

## 2. Layout

The forge background image fills the window and is scaled to cover it, so it crops rather than
letterboxes when the window aspect changes.

The menu itself is a single column of buttons, horizontally centred and anchored to the top of the
screen with 150 pixels of clear space above the first button. The column is wrapped in a container
with 40 pixels of internal padding on all sides. Every button is the same size, 600 pixels wide and
fixed at 50 pixels tall, with 24 pixels of horizontal padding inside the button around the label
and a 2 pixel gap between rows. Button labels are centred and use the smallest menu font with a
black drop shadow offset 3 pixels right and 3 pixels down.

Buttons appear in a fixed order from top to bottom. Two of them are conditional and are simply
absent when their condition is not met, which shortens the column rather than leaving a gap:

1. "Continue" (only when a saved game exists)
2. "New Single Player Game"
3. "New Multiplayer Game"
4. "Create/Select Character"
5. "Settings"
6. "Control Testing"
7. "Graphics tester"
8. "Arena" (only when the arena mode is available in the build)
9. "Quit"

There is no version number, no build stamp, no credits entry and no music or audio control on this
screen.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Background | Full screen image | Forge artwork | Static, scaled to fill and centred |
| "Continue" | Button | Fixed label | Shown only when a save game is present on disk. Loads the save and goes straight into the dungeon |
| "New Single Player Game" | Button | Fixed label | Opens the Universe and Dungeon Generation screen for the currently selected character |
| "New Multiplayer Game" | Button | Fixed label | Opens the Multiplayer Lobby |
| "Create/Select Character" | Button | Fixed label | Opens the Character Creation and Selection screen |
| "Settings" | Button | Fixed label | Opens the Settings screen for resolution, fullscreen and audio |
| "Control Testing" | Button | Fixed label | Opens a developer screen offering button and select box test pages |
| "Graphics tester" | Button | Fixed label | Opens a particle and graphics test screen |
| "Arena" | Button | Fixed label | Shown only when arena mode is available. Opens the Arena Setup screen |
| "Quit" | Button | Fixed label | Closes the application |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Highlight an option | Move the mouse over a button | The button switches to its hover artwork |
| Choose an option | Left click a button | The button shows its pressed artwork with the label nudged 1 pixel down, and the linked screen opens |
| Resume a saved game | Left click "Continue" | The most recent save is loaded and the Dungeon Game Screen opens with the saved world and character |
| Start a new run | Left click "New Single Player Game" | The generation screen opens. If no character has been selected the game creates a new blank character identity for the run |
| Leave the game | Left click "Quit" | The application exits at once |
| Toggle fullscreen | F11 | Switches between windowed and borderless fullscreen. The menu relays out to the new window size |

There is no keyboard navigation on this screen. Escape does nothing here.

## 5. Dynamic content and states

The only dynamic parts of this screen are the two conditional buttons.

"Continue" is decided when the menu is built, by checking whether a saved game exists on disk. It
covers both the current split save format and the older single file format. If either is present,
the button is added at the top of the list; otherwise the list starts at "New Single Player Game".
The check happens each time the menu is shown, so saving during play and then quitting to the menu
will make the button appear.

"Arena" is decided by whether the build has arena mode wired up. In the current build it is always
available, so the button is always present.

Nothing else on this screen reflects game state. The menu does not show the current character's
name, the current save's play time, or any progress information.

## 6. Validation, errors and empty states

There is nothing to validate on this screen, and no option is ever blocked or greyed out.

"Continue" can still fail after being clicked. If the save files are present but cannot be read,
the click does nothing at all: no message is shown, no error dialog appears, and the player is left
looking at the main menu with no indication that anything was attempted.

"New Single Player Game" never fails. If no character is currently selected the game proceeds
anyway with a fresh, unnamed character identity rather than pushing the player to the character
screen first.

## 7. Gaps and inconsistencies

- A failed "Continue" is completely silent. The player gets no error message and no explanation, so
  a corrupt or partial save looks identical to a dead button.
- "Quit" exits immediately with no "are you sure" confirmation and no prompt to save, so an
  accidental click on the bottom button loses unsaved progress.
- Two developer tools, "Control Testing" and "Graphics tester", sit in the player facing menu
  between "Settings" and "Quit". They are not gated behind a debug flag.
- The button label capitalisation is inconsistent. "Graphics tester" uses sentence case while every
  other label uses title case.
- Starting a single player game without first selecting a character silently invents a character
  rather than telling the player to create one, which means a player can begin a run with no
  character sheet behind it.
- There is no branding on the screen at all: no game title, no version number and no credits, which
  makes the first screen of the game look unfinished.
- Button widths are fixed at 600 pixels rather than scaling with the window, so on a small window
  the column can be wider than is comfortable and on a large window it sits as a narrow strip.
