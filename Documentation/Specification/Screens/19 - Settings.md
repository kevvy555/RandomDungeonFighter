# 19 - Settings

Settings is a single flat options page covering audio, graphics and gameplay. It is opened
from the main menu only, and it is the only place in the game where volumes, window
resolution and full screen can be changed through the interface. The page is a plain black
screen with no background artwork.

## 1. Entry and exit

| Direction | Trigger | Goes to |
|---|---|---|
| In | "Settings" on the main menu | Settings |
| Out | "Back" button | Main menu. Changes already applied are kept; nothing is reverted |
| Out | "Apply" button | Stays on Settings. Applies the pending window resolution |

There is no in game pause route to this screen, and no keyboard shortcut in or out.

## 2. Layout

The screen is black. The word "Settings" is centred at the top at triple size.

Below it, a single two column list runs down the page. The left column holds the setting
captions at one and a half times normal size, each in a fixed 300 pixel wide cell; the right
column holds the control for that setting. Section headings sit on their own row in the left
column at double size.

The order down the page is: "Master Volume:", "Music Volume:", "Effects Volume:", "Mute
Audio:", then the "Graphics" heading, then "Full Screen:", "V-Sync:", "Resolution:", then
the "Gameplay" heading, then "Difficulty:" and "Show Tooltips:".

At the bottom of the screen, centred, are two buttons side by side: "Back" on the left and
"Apply" on the right. Both are 150 by 50 pixels.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "Settings" | Title text | Fixed | Static |
| "Master Volume:" | Slider | Range 0.0 to 1.0, step 0.1. Default 0.8, opens showing the saved value | Applies and saves as soon as the slider moves. Scales all other volumes |
| "Music Volume:" | Slider | Range 0.0 to 1.0, step 0.1. Default 0.7, opens showing the saved value | Saves as soon as the slider moves |
| "Effects Volume:" | Slider | Range 0.0 to 1.0, step 0.1. Default 0.8, opens showing the saved value | Applies and saves as soon as the slider moves |
| "Mute Audio:" | Checkbox | Default off, opens showing the saved value | Applies and saves as soon as it is clicked. Silences all audio regardless of the volume settings |
| "Graphics" | Section heading | Fixed | Static |
| "Full Screen:" | Checkbox | Default off, opens showing the current window state | Takes effect the instant it is clicked. Switches between a borderless window covering the whole display and the last windowed size, re-centred |
| "V-Sync:" | Checkbox | Fixed, always opens ticked | Has no effect |
| "Resolution:" | Dropdown | Eight fixed entries: "1280x720", "1366x768", "1600x900", "1920x1000", "1920x1080", "2560x1340", "2560x1440", "3840x2160". Default 1920x1000, opens showing the current window size | Selecting an entry only records the choice. Nothing changes until "Apply" is pressed |
| "Gameplay" | Section heading | Fixed | Static |
| "Difficulty:" | Dropdown | Four fixed entries: "Easy", "Normal", "Hard", "Hardcore". Always opens on "Normal" | Has no effect and is not saved |
| "Show Tooltips:" | Checkbox | Fixed, always opens ticked | Has no effect and is not saved |
| "Back" | Button | Fixed | Returns to the main menu |
| "Apply" | Button | Fixed | Resizes the window to the resolution chosen in the dropdown, re-centres it on the display, and saves the new size. Does nothing else |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Change master volume | Drag the "Master Volume:" slider | Volume takes effect for the next dungeon session and is written to the settings file immediately |
| Change music volume | Drag the "Music Volume:" slider | The value is written to the settings file immediately. Nothing is heard |
| Change effects volume | Drag the "Effects Volume:" slider | Volume takes effect for the next dungeon session and is written to the settings file immediately |
| Mute or unmute | Click "Mute Audio:" | The value is written to the settings file immediately and takes effect for the next dungeon session |
| Toggle full screen | Click "Full Screen:" | The window switches mode straight away. The choice is not written to the settings file |
| Pick a resolution | Choose an entry in "Resolution:" | The choice is remembered but the window does not change |
| Apply a resolution | Click "Apply" | The window resizes to the chosen size, is centred on the display, and the size is saved. If the game is currently in full screen the resize is deferred and only the saved value changes |
| Leave | Click "Back" | The main menu opens. Everything already applied stays applied |
| Toggle full screen from anywhere | Press F11 | Switches borderless full screen on or off. This works everywhere in the game, not just on this screen, and the checkbox here does not update if it is done elsewhere |

## 5. Dynamic content and states

The screen is populated from the live settings when it opens: the three volume sliders, the
mute checkbox, the full screen checkbox and the resolution dropdown all show the values
currently in force. There is no loading state; the values are known before the page is
drawn.

The resolution dropdown tries to match the current window size against the eight fixed
entries. If the window is at a size that is not in the list, the dropdown falls back to
showing the raw current size as its label while the list itself still only offers the eight
fixed options.

Everything except the resolution is applied the moment it is changed. Only the resolution is
deferred behind "Apply".

Volume and mute changes are written to the settings file as soon as they are made, but the
running audio system only picks them up when a dungeon session next starts, so a change made
here is not audible from the menus.

## 6. Validation, errors and empty states

There is no validation on this page. Every control is a slider clamped to its own range, a
checkbox, or a dropdown with a fixed list, so no invalid value can be entered and no error
message exists.

There are no empty states: all four lists and both sections always have content.

If the settings file cannot be read at startup, the whole game falls back to the built in
defaults - master 0.8, music 0.7, effects 0.8, mute off, window 1920 by 1000 - and this
screen shows those. A saved window size smaller than 640 by 360 is treated as invalid and
replaced by 1920 by 1000. Failure to save is silent.

## 7. Gaps and inconsistencies

- "V-Sync:", "Difficulty:" and "Show Tooltips:" are decorative. None of them is wired to
  anything, none is saved, and all three reset to their fixed starting values every time the
  screen is opened.
- "Music Volume:" is saved but there is no music playback in the build, so the slider is
  inaudible.
- Volume and mute changes do not affect audio already playing or audio in the menus; they
  only take hold when the next dungeon session starts.
- The full screen checkbox applies immediately but is never saved, so the game always starts
  windowed regardless of how it was left.
- F11 toggles full screen globally without updating this checkbox, so the checkbox can be
  out of step with the actual window state as soon as the page is open.
- "Apply" only ever applies the resolution, although its position next to "Back" implies it
  commits the whole page. Everything else has already been applied by then.
- Pressing "Apply" while in full screen silently changes nothing on screen; only the stored
  windowed size changes.
- "Back" does not cancel. There is no way to undo a change made on this page other than
  changing it back by hand.
- There is no audio section heading, so the four audio settings sit under the page title with
  no grouping while graphics and gameplay both have headings.
- The page is not reachable from inside a dungeon run, so a player cannot change volume or
  resolution without leaving the game to the main menu.
- There are no key binding, control, accessibility or display settings of any kind, and the
  resolution list is a fixed set of eight sizes with no support for the display's actual
  resolutions.
