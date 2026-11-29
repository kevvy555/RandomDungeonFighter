# 21 - Control Testing Menu

The Control Testing Menu is a developer only hub for the two user interface control test
screens. It exists so that a designer or artist can look at the shared button and drop down
controls in isolation, at every size and state they are used at elsewhere in the game,
without having to reach a real gameplay screen first. It is reached from the main menu and
has no effect on a save game or on any run in progress.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | "Control Testing" on the main menu | This screen |
| In | "Back to UI Testing" on the Button Testing screen | This screen |
| In | "Back to Menu" on the Select Box Testing screen | This screen |
| Out | "Button Testing" | Button Testing screen (22) |
| Out | "SelectBox Testing" | Select Box Testing screen (23) |
| Out | "Back to Main Menu" | Main Menu (01) |

There is no keyboard or gamepad shortcut out of this screen. The only exits are the three
buttons.

## 2. Layout

The screen is a full screen black page. The title "Control Testing Menu" sits centred near
the top, drawn at one and a half times the normal button font size in the warm parchment
colour used across the menu screens. Below the title, a single centred column holds three
buttons stacked vertically in this order: "Button Testing", "SelectBox Testing", and
"Back to Main Menu". Every button is at least 400 pixels wide, so the column reads as one
even block of equal width buttons. All three use the same carved stone button art and drop
shadow as the main menu.

Padding is responsive: the outer margin scales with screen width between 40 and 100 pixels,
and the vertical gap between buttons scales with screen height between 10 and 20 pixels. The
arrangement itself does not change at any resolution; the buttons are always one per row and
always centred.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Title | Text | Fixed text "Control Testing Menu" | Static, centred, 1.5x scale |
| Button Testing | Button | Fixed label "Button Testing" | Opens the Button Testing screen |
| SelectBox Testing | Button | Fixed label "SelectBox Testing" | Opens the Select Box Testing screen |
| Back to Main Menu | Button | Fixed label "Back to Main Menu" | Returns to the Main Menu |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Open button test gallery | Click "Button Testing" | Switches immediately to the Button Testing screen |
| Open drop down test gallery | Click "SelectBox Testing" | Switches immediately to the Select Box Testing screen |
| Leave developer tools | Click "Back to Main Menu" | Returns to the Main Menu |
| Hover a button | Mouse over | Standard menu button hover art |
| Press a button | Mouse down | Standard menu button pressed art and shadow offset |

## 5. Dynamic content and states

Nothing on this screen is data driven. The three buttons are fixed and always enabled, and
no state carries between visits. The only runtime behaviour is layout: the outer padding and
the spacing between buttons are recalculated every frame from the current window size, so
resizing the window reflows the column immediately. There is no loading state; the screen
appears fully formed as soon as it is opened.

## 6. Validation, errors and empty states

There is nothing to validate and no list that can be empty. If the shared menu artwork fails
to load, the screen still builds and the buttons still work, but they are drawn without the
carved stone background. There are no on screen error messages of any kind; a failure to
build the screen leaves it blank rather than showing a message.

## 7. Gaps and inconsistencies

- The screen has no visual indication that it is a developer tool. It uses the same art and
  font treatment as the shipping menus, and it is reachable from the main menu in a normal
  build.
- The two destination screens use inconsistent return labels. Button Testing returns with
  "Back to UI Testing" and Select Box Testing returns with "Back to Menu", but both come back
  here, and this screen is called "Control Testing Menu". Three names for one screen.
- The label "SelectBox Testing" exposes an internal control name to the user rather than a
  plain description such as "Drop Down Testing".
- There is no Escape key or right click shortcut to go back, which is inconsistent with other
  menu screens in the game.
- Only two control types are covered. There is no equivalent test page for sliders, check
  boxes, text fields, scroll panes or list controls, all of which are used by the particle
  tester and the crafting screens.
