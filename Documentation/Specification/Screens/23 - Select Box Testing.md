# 23 - Select Box Testing

Select Box Testing is a developer only gallery of the shared drop down control. It shows
thirteen independent drop downs, each with a title, a one line description and its own item
list, covering the empty case, the three placeholder behaviours, short and long item lists,
and five different control sizes. It exists so that placeholder text, text truncation, list
scrolling and control sizing can be checked in one place before the same control is used on
the crafting, processing and setup screens.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | "SelectBox Testing" on the Control Testing Menu | This screen |
| Out | "Back to Menu" at the bottom of the scrolling list | Control Testing Menu (21) |

This is the only exit. There is no Escape shortcut. The return button is the last item in the
scrolling list, so the user has to scroll to the bottom to leave.

## 2. Layout

The screen is a full screen black page. The title "SelectBox Testing" is centred at the top
at one and a half times normal size. Everything below it is a single vertically scrolling
column; horizontal scrolling is disabled.

Each of the thirteen tests occupies the same repeating block, left aligned: a title line,
then a description line indented slightly, then the drop down itself indented further inside
a padded wrapper, then a 20 pixel gap before the next test. The tests always appear in the
order listed below. After the last test, the "Back to Menu" button sits centred at the bottom
of the same scrolling column, at least 300 pixels wide.

Each closed drop down is a nine slice framed box showing either the current selection or the
placeholder text. Opening one drops its item list below the control, over the top of the
tests underneath.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Title | Text | Fixed text "SelectBox Testing" | Static, centred, 1.5x scale |
| Scrolling column | Scrolling panel | Holds all thirteen tests and the return button | Vertical scrolling only |
| Test title (x13) | Text | Fixed title per test | Static |
| Test description (x13) | Text | Fixed description per test | Static |
| Drop down (x13) | Drop down | Fixed item list per test, see the table below | Opens a selectable list on click |
| Back to Menu | Button | Fixed label | Returns to the Control Testing Menu |

### The thirteen drop downs

The default control size is 200 by 22 pixels unless a size is stated. Text that does not fit
the closed control is truncated with a trailing "...".

| Order | Title | Description | Items | Shown when the screen opens |
|---|---|---|---|---|
| 1 | Empty SelectBox | No items | None | "Select..." in grey; opening it shows an empty list |
| 2 | Default Placeholder | Shows 'Select...' until user picks an item | Copper, Iron, Steel, Gold, Platinum | "Select..." in grey |
| 3 | Custom Placeholder | Custom text and color | Sword, Shield, Bow, Staff | "Choose weapon..." in warm gold |
| 4 | No Placeholder | Auto-selects first item (classic behavior) | Fire, Water, Earth, Air | "Fire" |
| 5 | Few Items | 5 items, default size | Copper, Iron, Steel, Gold, Platinum | "Iron" |
| 6 | Many Items (Scrollable) | 30 items, scroll at 200px | Material #1 to Material #30 | "Material #1" |
| 7 | Narrow Control | Fixed width 80px | Yes, No, Maybe | "Maybe", control 80 by 44 pixels |
| 8 | Wide Control | Default width (fits content) | Process Type A, Process Type B, Process Type C | "Process Type A", control at the default 200 by 22 pixels |
| 9 | Custom Padding | 16px horiz, 12px vert padding | Light, Medium, Heavy, Ultra Heavy | "Medium", control 200 by 50 pixels |
| 10 | Fixed Height (52px) | Taller control | Quality 1 to Quality 5 | "Quality 3", control 150 by 52 pixels |
| 11 | Small Control | Compact sizing | A, B, C, D | "B", control 60 by 32 pixels |
| 12 | Numeric Tier Selector | 10 numeric tiers | 0 to 9 | "0" |
| 13 | Long Text Items | Long text handling | "This is a very long material name that should wrap", "Another extremely long option here", "Short", "Yet another very long selection option" | "Short" |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Scroll the gallery | Mouse wheel or drag | Moves through the thirteen tests down to the return button |
| Open a drop down | Click the closed control | The item list opens below the control |
| Pick an item | Click an item in the open list | The list closes and the control shows the chosen item; any placeholder is replaced permanently for that control |
| Dismiss a drop down | Click away from the open list | The list closes with the previous value intact |
| Open the empty drop down | Click test 1 | An empty list opens; there is nothing to pick |
| Return | Click "Back to Menu" | Returns to the Control Testing Menu |

## 5. Dynamic content and states

All thirteen item lists are authored in the screen and never change between runs. Nothing
here reads material, item or species data from the game.

The one piece of real state is per control: whether the user has picked something yet. A
control that has never been touched and has a placeholder enabled draws its placeholder text
in the placeholder colour, even if an item is technically current. Once an item is picked, the
control switches to the normal text colour and never shows the placeholder again while the
screen is open. Tests 5 to 13 are set up as though a selection had already been made, so they
show a value rather than a placeholder from the start. Leaving and returning to the screen
resets every control to its initial state.

Long values are truncated to fit the closed control and given a trailing "...". The item list
of test 6 is the only one long enough to need its own scrolling.

## 6. Validation, errors and empty states

There is nothing to validate. The empty state is a deliberate test case: test 1 has no items,
shows the "Select..." placeholder and opens an empty list rather than blocking the click or
showing a message.

If any one of the thirteen tests fails to build, the screen replaces that test with a red
line reading "ERROR: " followed by the failure text, and the remaining tests still appear. If
the whole screen fails to build, nothing is shown and no message is displayed.

## 7. Gaps and inconsistencies

- Test 9 is titled "Custom Padding" and described as "16px horiz, 12px vert padding", but no
  padding is applied. The control is simply resized to 200 by 50 pixels, so the description
  does not match what is shown.
- Test 8 is titled "Wide Control" and described as "Default width (fits content)", but it is
  the default 200 pixel width and does not adapt to the width of its items. It is
  indistinguishable in size from tests 2, 3, 5, 6 and 12.
- Test 6 is described as scrolling "at 200px", which is a control implementation detail rather
  than something the user can verify from the screen.
- Test 13 is titled "Long Text Items" and its first item says the name "should wrap", but the
  control never wraps. Long values are truncated with an ellipsis instead.
- No test covers a disabled drop down, a drop down whose items change while the screen is
  open, or a drop down inside a narrow parent that would force truncation of a short value.
- The return button is inside the scrolling list, so it is off screen until the user scrolls
  to the bottom. Every other menu screen keeps its back button in a fixed position.
- The return label "Back to Menu" does not name the screen it returns to, and differs from the
  "Back to UI Testing" label used by the Button Testing screen for the same destination.
