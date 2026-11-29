# 18 - Arena Result Overlay

The Arena Result Overlay is the end card of an arena fight. It darkens the arena, states
the outcome in one word, gives a two number summary of the fight, and offers three ways
out. It appears automatically the moment the fight resolves - the player is defeated, every
monster is dead, or the player abandons the fight - and it is the only screen that reports
the result of an arena test.

## 1. Entry and exit

| Direction | Trigger | Goes to |
|---|---|---|
| In | The player character dies during an arena fight | Overlay showing "DEFEAT" |
| In | Every monster in the arena is dead, when the fight started with at least one monster | Overlay showing "VICTORY" |
| In | "Quit Fight" on the arena heads up display | Overlay showing "ABANDONED" |
| Out | "Fight Again" | Arena Setup, rebuilt from scratch |
| Out | "Back to Setup" | Arena Setup, rebuilt from scratch |
| Out | "Main Menu" | Main menu |

The overlay cannot be dismissed. There is no close button, no escape key and no click
outside to cancel; the only ways off the screen are the three buttons.

## 2. Layout

The overlay covers the whole screen with a dark translucent wash, so the arena, the
combatants and the heads up display stay visible but dimmed underneath.

Everything on the overlay is centred as a single stack in the middle of the screen. From
top to bottom: the outcome word in large text at double the normal size, a small grey
statistics line eight pixels below it, and then, twenty pixels lower, a horizontal row of
three buttons: "Fight Again", "Back to Setup" and "Main Menu", in that order left to right.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Outcome word | Large text, double scale | One of "VICTORY", "DEFEAT" or "ABANDONED" | Coloured gold for "VICTORY", light grey for "ABANDONED" and orange red for "DEFEAT". Static once shown |
| Statistics line | Small grey text | Recorded during the fight | Reads "Hits: <count>  \|  Duration: <seconds>s" where the count is the number of logged combat hits and the duration is the fight length in seconds to one decimal place. Static once shown |
| "Fight Again" | Button | Fixed | Returns to Arena Setup |
| "Back to Setup" | Button | Fixed | Returns to Arena Setup |
| "Main Menu" | Button | Fixed | Returns to the main menu |
| Dim wash | Full screen background | Fixed | Purely visual. Does not block the arena from continuing to run underneath |

There are no per combatant statistics, no damage breakdown, no wound list, no timeline and
no link to the exported log on the overlay itself.

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Set up another fight | Click "Fight Again" | Arena Setup opens, rebuilt from defaults with a new random seed |
| Return to configuration | Click "Back to Setup" | Arena Setup opens, rebuilt from defaults with a new random seed. Identical to "Fight Again" |
| Leave the arena | Click "Main Menu" | The main menu opens |

No keyboard input is handled by the overlay. Mouse input aimed at the arena underneath still
reaches the game, because the overlay only draws over the top.

## 5. Dynamic content and states

The overlay is built once, at the instant the fight resolves, and nothing on it updates
afterwards. The hit count and the duration are frozen at the moment the combat recorder is
stopped.

Three things happen behind the overlay when it opens:

- The combat recorder stops.
- A combat log for the fight, including the arena configuration and the outcome word, is
  written to a file on disk named after the arena seed. Failure to write is logged but never
  shown on screen.
- On a victory or a defeat the roster character is saved back to storage, so injuries and
  equipment changes from the fight persist. On an abandoned fight the character is not saved.

The three buttons are only created when the interface art loaded successfully. If it did not,
the overlay shows the outcome word and the statistics line with no buttons at all.

## 6. Validation, errors and empty states

There is nothing to validate and nothing can be blocked.

If the combat recorder never started, the statistics line still renders and reads "Hits: 0
| Duration: 0.0s".

A fight started with a monster count of zero never produces a victory, because the victory
check only runs when the arena began with at least one monster. In that case the only
possible outcomes are "DEFEAT" and "ABANDONED".

Failure to export the combat log is silent from the player's point of view.

## 7. Gaps and inconsistencies

- "Fight Again" and "Back to Setup" are two labels for exactly the same action. Neither
  re-runs the fight; both return to Arena Setup. A player pressing "Fight Again" expecting an
  immediate rematch instead gets the configuration screen.
- Because Arena Setup is rebuilt from defaults with a new random seed on return, no fight can
  be repeated and no configuration survives the overlay. Every setting the player chose is
  lost as soon as they press any of the first two buttons.
- The fight is not paused. The arena keeps simulating underneath the overlay, so monsters can
  continue to move and act while the result is displayed.
- The heads up display button behind the overlay is labelled "Back to Setup" but actually
  returns to the main menu, so the same label on the overlay and on the heads up display do
  two different things.
- The statistics are extremely thin for a combat test screen: a raw hit count and a duration,
  with no damage totals, no per combatant breakdown and no wound or death detail. The
  detailed data is written to a log file, but the overlay does not say that a file was
  written, name it, or offer any way to open it.
- The overlay has no separate outcome text for a fight that ended some other way; the outcome
  word defaults to empty, so an unexpected end condition would show a blank result line.
- If the interface art fails to load the player is left with an undismissable overlay and no
  buttons, and must close the game.
