# 09 - Game Over

The Game Over screen is the death screen for a campaign run. It appears the moment the player character dies in the dungeon, whether from a monster's killing blow or from bleeding out between fights. Before it is shown, the character is written to disk in its dead state and then unloaded, so the run is over and cannot be continued from this screen. Its only purpose is to state that the player has died and send them back to the main menu.

## 1. Entry and exit

| Direction | Trigger | Result |
| --- | --- | --- |
| Enter | The player character dies during dungeon play (killed by a monster, or bleeding out from open wounds) | The character is saved, the current character is unloaded, and this screen replaces the dungeon |
| Not entered | The player character dies during an arena fight | The arena result overlay is shown over the fight instead, offering "Fight Again", "Back to Setup" and "Main Menu". This screen is not used |
| Exit | Click "Return to Menu" | Returns to the main menu (title screen) |
| Exit | Press "Enter" | Returns to the main menu |
| Exit | Press "Escape" | Returns to the main menu |

There is no way to continue, retry, or reload from this screen.

## 2. Layout

The screen is a single centred column on a very dark red background (a near-black red), with no world, no HUD, and no background art.

Top to bottom: the heading "YOU DIED" in dark red with a heavy offset shadow, then 40 pixels of space; the line "Your journey has ended..." in grey with a lighter shadow, then 60 pixels of space; then a single button, "Return to Menu", 300 pixels wide and 60 pixels tall.

The whole block is vertically and horizontally centred on the screen.

## 3. Elements

| Element | Type | Content / source | Behaviour |
| --- | --- | --- | --- |
| "YOU DIED" | Heading label, dark red with a dark red shadow offset by 3 pixels | Fixed text | Static. Only drawn if the large display font loaded successfully |
| "Your journey has ended..." | Message label, grey with a dark shadow offset by 2 pixels | Fixed text | Static. Only drawn if the secondary font loaded successfully |
| "Return to Menu" | Button, 300 by 60 pixels | Fixed text | Returns to the main menu |
| Background | Full screen fill, very dark red (20, 0, 0) | Fixed | Static |

## 4. User actions

| Action | Input | Result |
| --- | --- | --- |
| Return to the title screen | Click "Return to Menu" | Main menu is shown |
| Return to the title screen | Press "Enter" | Main menu is shown |
| Return to the title screen | Press "Escape" | Main menu is shown |

Any other key does nothing. The screen cannot be dismissed by clicking the background.

## 5. Dynamic content and states

There is no dynamic content at all. Every piece of text on the screen is fixed, and nothing about the character or the run is read or displayed.

The only variability is font availability: the "YOU DIED" heading and the "Your journey has ended..." line are each drawn only when their font loaded. If a font failed to load, that line is simply absent and the remaining elements move up to fill the space.

By the time the screen is displayed the character has already been saved in its dead state and unloaded, so nothing on the screen is waiting on a load or a save.

## 6. Validation, errors and empty states

Nothing on this screen can be validated, blocked, or fail, and there are no empty states. No error is ever displayed here, including when the save that runs immediately before the screen appears fails: that failure is silent and the player is not told their final state was not written.

## 7. Gaps and inconsistencies

- The screen reports nothing about the run. There is no cause of death, no killer, no depth reached, no time survived, no kill count, no gold or loot summary, and no character name. "Your journey has ended..." is the entirety of the feedback.
- The only option offered is "Return to Menu". There is no retry, no new run with the same settings, no load last save, and no quit to desktop.
- The character is saved dead and then unloaded, but the save game itself remains on disk, so the main menu can still show "Continue" after a death. What that continues into is not defined by this screen.
- The three exits are functionally identical, so "Escape", "Enter", and the button all do the same thing. There is no way to review anything before leaving.
- Both text lines are conditional on font loading. If the large font is missing, the screen loses its "YOU DIED" heading entirely and shows only the grey subtitle and the button, which is a very weak death screen.
- The screen has no transition, sound cue, or delay. It replaces the dungeon on the same frame the death is detected, which can cut off death animations and combat feedback.
- Death during an arena fight uses a completely different presentation (an overlay with an outcome word and a hits and duration line), so the game has two unrelated death presentations with no shared language.
