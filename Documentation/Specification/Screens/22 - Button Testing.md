# 22 - Button Testing

Button Testing is a developer only gallery that shows the shared menu button in twenty four
different configurations at once, two per row, each with a one line description of what makes
it different. It exists so that font sizes, fixed sizes, padding, shadow treatment and the
disabled and checked states can be compared side by side, and so that layout problems such as
clipped labels or uneven row heights are visible immediately. Layout debug outlines are drawn
on top of everything on this screen.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | "Button Testing" on the Control Testing Menu | This screen |
| Out | "Back to UI Testing" at the bottom of the screen | Control Testing Menu (21) |

This is the only exit. There is no Escape shortcut and no direct route back to the main menu.

## 2. Layout

The screen is a full screen black page. At the top, centred, is the title "Button Test
Variations" at 1.2 times the normal size. Below it a scrolling area fills the rest of the
screen and holds the gallery. The gallery is two columns wide, with the light blue headers
"Column 1" and "Column 2" above it, each column at least 300 pixels wide.

Inside the scroll area the content alternates: a row containing two test buttons, then a row
containing the two matching grey description labels at 0.8 scale, then a 10 pixel gap, and so
on for twelve pairs. At the very bottom, outside the scroll area and centred, is the
"Back to UI Testing" button.

Every table and every cell on this screen is drawn with debug outlines on top of the artwork:
magenta for table boundaries and yellow for individual cell boundaries. This is deliberate,
so that the effect of each sizing option on the cell around the button is visible.

The outer margin scales with screen width between 20 and 60 pixels, and the padding around
the back button scales with screen height between 10 and 20 pixels.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Title | Text | Fixed text "Button Test Variations" | Static, centred |
| Column headers | Text | Fixed text "Column 1" and "Column 2" | Static, light blue |
| Scroll area | Scrolling panel | Holds all twelve test rows | Vertical scrolling when the rows exceed the screen |
| Test button (x24) | Button | Fixed label per test, see the table below | Clicking latches the button into its checked state and does nothing else |
| Description label (x24) | Text | Fixed one line description under each button | Static, grey, 0.8 scale |
| Debug outlines | Overlay | Generated from the layout itself | Magenta table borders, yellow cell borders, always on |
| Back to UI Testing | Button | Fixed label | Returns to the Control Testing Menu |

### The twenty four test buttons

Rows are listed top to bottom. Font sizes run from 0 (smallest) to 5 (a decorative face);
the shared shadow is dark brown at a 3 by 3 pixel offset unless stated otherwise.

| Row | Column 1 label | Column 1 description | What it demonstrates | Column 2 label | Column 2 description | What it demonstrates |
|---|---|---|---|---|---|---|
| 1 | Standard | Default sizing | Baseline button, size follows the label | Wide Fixed | Fixed width 300px | Cell forced to 300 pixels wide |
| 2 | Small Font | Smallest font | Font 0 with a 1 by 1 pixel shadow | Large Font | Largest font | Font 4 with a 5 by 5 pixel shadow |
| 3 | Fill Width | Fills cell width | Button stretched to the full cell width | Expand | Expands in cell | Cell takes all spare space, button stays centred |
| 4 | Tall | Fixed height 80px | Cell height forced to 80 pixels | Short | Fixed height 40px | Cell height forced to 40 pixels |
| 5 | This is a very long button label for testing | Long text, small font | Overlong label at the smallest font, no wrapping | Another long label example | Long text, fixed width | Long label inside a 250 pixel cell |
| 6 | Heavy Padding | Large cell padding | 20 pixels vertical and 30 pixels horizontal cell padding | Minimal Padding | Minimal cell padding | 2 pixel cell padding |
| 7 | Large Shadow | Large shadow offset | Shadow offset raised to 5 by 5 pixels | Red Shadow | Alternate shadow color | Shadow drawn in dark red instead of dark brown |
| 8 | Disabled Button | Disabled state | Greyed out, does not respond to clicks | Checked Button | Checked state | Starts already latched in the checked state |
| 9 | Wide & Tall | Fixed width & height | Cell forced to 350 by 70 pixels | Small | Small fixed size | Cell forced to 100 by 30 pixels at the smallest font |
| 10 | Fill Both | Fills width & height | Button stretched on both axes | Grow | Grows in cell | Cell expands and the button fills it |
| 11 | Fancy Font | Fancy/decorative font | The decorative face at its natural width | Fancy Wide | Fancy font, fixed width | The decorative face inside a 300 pixel cell |
| 12 | Left Aligned | Left-aligned in cell | Button pinned left inside a 250 pixel cell | Right Aligned | Right-aligned in cell | Button pinned right inside a 250 pixel cell |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Scroll the gallery | Mouse wheel or drag inside the scroll area | Moves through the twelve rows |
| Click any test button | Left click | The button latches into its checked art and stays latched; nothing else happens |
| Click "Disabled Button" | Left click | Nothing; the button ignores input by design |
| Hover any test button | Mouse over | Hover art, except on the disabled button |
| Press any test button | Mouse down | The label shifts by 1 pixel down and right while held |
| Return | Click "Back to UI Testing" | Returns to the Control Testing Menu |

## 5. Dynamic content and states

The gallery is fixed. The twenty four cases, their labels and their descriptions are all
authored in the screen itself and never change between runs, and nothing here reads game
data. The only per session variation is which fonts are available: each case asks for a
specific font size, and if fewer fonts than expected are loaded the request is clamped to the
largest available one, which can make two cases that are meant to differ look identical.

The checked state of each button persists only while the screen is open. Leaving and
returning rebuilds the gallery with "Checked Button" latched and everything else unlatched.
Outer padding is recalculated every frame from the window size, so resizing reflows the
gallery immediately.

## 6. Validation, errors and empty states

There is no input to validate and no list that can be empty. If the screen fails to build,
nothing is shown and no message is displayed; the failure is only visible as a blank screen.
The disabled test button is the only element that intentionally refuses input.

## 7. Gaps and inconsistencies

- Every test button is non functional. Clicking one only toggles its own checked art, which
  means the checked state is reachable on all twenty three enabled buttons and not just on the
  one labelled "Checked Button".
- The return button is labelled "Back to UI Testing" but the screen it returns to is titled
  "Control Testing Menu".
- The debug outlines cannot be turned off from the screen. There is no toggle, so the gallery
  can never be viewed as a player would see the buttons.
- The column headers read "Column 1" and "Column 2" and carry no meaning. The two columns are
  simply a pair of variations, not two categories.
- The descriptions are written in layout engineering terms ("Fills cell width", "Grows in
  cell") rather than in terms a designer or artist would use.
- The very long label case does not wrap or truncate, so the button simply grows past a
  sensible width. There is no test case for a label that must be truncated with an ellipsis.
- There is no test case for the hover or pressed state in isolation, and none for a button
  that is both disabled and checked.
