# 00 - Shared Screen Framework

This document describes the conventions every Random Dungeon Fighter screen shares: the common
control set and how each control looks in each state, the colour palette, the font set, the
layout rules, how a screen is entered and left, how input is handled, and how modal windows and
overlays behave. The later screen documents assume these conventions and only call out where a
screen departs from them.

## 1. Screen model

The game shows exactly one screen at a time. Opening a new screen replaces the current one
completely; screens are not stacked and there is no shared frame, breadcrumb or persistent
navigation bar. The only things that layer on top of a screen are the modal windows and
overlays described in section 8.

Because a screen is replaced rather than suspended, leaving a screen and coming back rebuilds it
from scratch. Anything the player typed or adjusted that was not saved is lost. Gameplay state is
the exception: when the dungeon screen is left for the crafting or pause screens, the world and
player position are captured first and restored on return.

The window opens at 1920 x 1000 by default and is resizable. F11 toggles borderless fullscreen
from any screen. Screens lay out against the current window size rather than a fixed virtual
resolution, so panels and text stay the same pixel size and the amount of visible content grows
or shrinks with the window.

## 2. Fonts

All text uses the Cormorant bitmap font family in six prepared sizes. There is no runtime font
scaling for body text, so a size is chosen per role.

| Role | Font used |
|---|---|
| Screen title | Cormorant Bold 48 |
| Section heading inside a panel | Cormorant Regular 28 |
| Field label, list row, value readout, help text | Cormorant Regular 22 |
| Button text (menu screens) | Cormorant Regular 22 or 28 depending on screen |
| Default for any control not otherwise styled | Cormorant Regular 28 |

Two further sizes, Cormorant Bold 36 and Cormorant Bold 72, plus a decorative face called
FancyFont, are loaded but are not used by any of the screens documented here.

Screen titles and menu button text are drawn twice, once as a shadow and once as the main text.
The shadow is offset 3 pixels right and 3 pixels down. Smaller action buttons inside panels use a
2 pixel shadow offset. HUD text uses a 1 pixel shadow.

## 3. Colour palette

| Use | Colour (R,G,B) | Notes |
|---|---|---|
| Button text | 230, 215, 181 | Same colour in normal, hover and pressed states |
| Body text and select box text | 232, 230, 209 | The default readable off white |
| Section heading | Gold | Every panel heading and group title |
| Field label | Light grey | The name to the left of a slider or text field |
| Live value readout | Yellow | The number to the right of a slider |
| Valid / positive state | Light green | For example a junction total that sums correctly |
| Invalid state | Red | For example a junction total that does not sum to 100 |
| Selected list row | Yellow | Character roster |
| Current character row | Lime green | Character roster |
| Dead character row | Dark red | Character roster |
| Placeholder text in a select box | 160, 160, 160 | Shown until a choice is made |
| List highlight in an open dropdown | 200, 150, 50 at 150 alpha | Gold wash behind the hovered row |
| Menu button text shadow | Black | Menu screens |
| Panel background (HUD) | Black at 180 alpha | Also used at 140, 180 and 200 alpha on other panels |
| Status bar background | 40, 40, 40 at 200 alpha | Bar border is 80, 80, 80 |
| Modal dimmer | Black at 150 alpha | Behind a movable window |
| Tooltip background | 5, 10, 20 at 245 alpha | Near opaque dark blue |

## 4. Backgrounds and panels

Menu screens draw a full screen background image stretched to fill, with the UI laid out on top.
The main menu and the generation screen use the forge background; the character screen uses its
own artwork. Gameplay screens draw the world instead and have no background image.

Content is grouped into bordered panels. A panel is a nine slice frame with an ornate border and
generous internal padding, roughly 9 to 15 pixels on each side and a little more at the top so
that a heading bar can sit over the frame. Panels that need a title show a small darker bar
across the top of the frame with the title centred in gold.

Screen level padding is proportional to the window: the outer margin is 4 percent of the window
width clamped between 20 and 80 pixels, the gap between columns is 1 percent of the window width
clamped between 6 and 12 pixels, and vertical button spacing is 2 percent of the window height
clamped between 10 and 20 pixels.

## 5. The common control set

### 5.1 Button

The standard button is a nine slice ornate plate with the label centred over it. Buttons never
change size between states; only the artwork and the text position change.

| State | Appearance |
|---|---|
| Normal | Unpressed plate artwork, text in 230, 215, 181 |
| Hover | Hover plate artwork, text colour unchanged |
| Pressed | Pressed plate artwork, and the label plus its shadow shift down by 1 pixel |
| Disabled | Falls back to the normal plate artwork; there is no distinct disabled look |
| Checked | Uses the pressed plate; only used for toggle style buttons |

Buttons have a horizontal text padding of 24 pixels on menu screens and 8 pixels on dense
panels. If a maximum width is set the label is either wrapped or truncated with a trailing
"..." depending on how the button was configured.

### 5.2 Select box (dropdown)

A single line control showing the current choice, with the list opening beneath it. The closed
control uses a plain dark nine slice frame; a hover frame and a disabled frame are also defined.
Minimum size is 200 by 22 pixels, and the frame will not shrink below 100 by 30 pixels.

If a value that is too long to fit is selected, the visible text is truncated with a trailing
"...". Until a choice has been made the control can show placeholder text, which defaults to the
word "Select..." drawn in grey; screens that pre select a value never show the placeholder. In
the open list the row under the cursor and the selected row are both drawn with the hover frame.

### 5.3 Slider with fine adjust

Sliders on parameter screens are presented as a labelled row: the field name on the left in light
grey, the slider in the middle, and the current numeric value on the right in yellow. The value
readout updates live while dragging.

Most sliders also have a small "-" button on the left and a "+" button on the right, each 26 by
10 pixels, which step the value by exactly 1 and clamp at the ends of the range. All sliders on
the generation screen use a step of 1, so only whole numbers can be chosen. The step buttons are
plain flat rectangles with a dark blue grey normal state, a lighter hover state and a darker
pressed state.

### 5.4 Text field

A single line editable field with a dark fill, a light border and white text; the caret and
selection use gold. Fields are given an explicit character limit, commonly 40 characters for
names and 12 for the seed. There is no inline validation message: an invalid value is simply
ignored when the field is read.

### 5.5 Check box

A small square swatch with the label to its right. The unchecked swatch is a plain grey block and
the checked swatch is a green block, both 20 by 20 pixels where the screen defines them
explicitly. Check boxes are used both for independent options and, on the generation screen, for
a pair of mutually exclusive options where ticking one clears the other.

### 5.6 Panels, scroll areas and lists

Any panel whose content can outgrow its space is placed inside a vertical scroll area. Horizontal
scrolling is disabled everywhere. Scroll bars are shown permanently rather than fading out on
menu screens; in the game HUD they are thin 6 pixel bars, dark grey with a light grey knob.

Lists are built as stacks of full width rows rather than as a dedicated list control. A row is a
transparent button that shows a faint white wash on hover and while pressed, with the row text
left aligned. Row colour is used to carry state, as described in the palette table.

### 5.7 Status bar

Resource readouts in the game HUD use a horizontal bar 300 by 15 pixels by default, with a dark
fill behind, a coloured fill in front, a thin border, and the label drawn inside the bar at the
left with a drop shadow. A bar can be set to flash, in which case the fill pulses towards a
warning colour about five times a second. A fully empty bar that is flashing pulses across its
whole width.

### 5.8 Tooltips

Tooltips are rare. The only place they appear is the compact combat condition panel in the game,
where hovering a legend swatch immediately shows a small dark caption. Tooltips appear with no
delay and there is no tooltip anywhere else in the game, including on the parameter sliders.
There is a "Show Tooltips" toggle on the Settings screen but it is not wired to anything.

### 5.9 Tree

The layout inspector uses an indented tree. Expandable nodes show a small green square when
collapsed and an orange square when expanded. Rows are spaced 4 pixels apart. Group nodes are
gold or light blue depending on depth, leaf rows are light grey, and group nodes cannot be
selected.

## 6. Layout conventions

- A screen is titled at the top, centred, in the largest font.
- Working content sits in the middle, split into one to three columns of bordered panels. Column
  widths are proportional to the window, so a wide monitor gives more room to every column.
- Primary navigation sits in a single bar along the bottom. "Back" is always the leftmost item in
  that bar; the action that moves the player forward, such as "Start Game", is pushed to the far
  right.
- Inside a panel, rows read left to right as label, control, value.
- Buttons in the bottom bar have generous minimum widths, typically 200 pixels and up to 250 for
  the main forward action. Action buttons inside panels are smaller, typically 100 to 140 pixels
  wide and 40 to 45 pixels tall.
- The main menu is the exception to the column layout: it is a single centred stack of buttons,
  each 600 pixels wide and 50 pixels tall, with a 2 pixel gap between rows.

## 7. Input conventions

- The mouse is the primary input on all menu screens. Every menu action is a left click; there is
  no keyboard menu navigation, no focus ring, and no tab order. Controls do not show a focused
  state, only hover and pressed.
- The mouse cursor is always visible.
- Text fields accept typing when clicked.
- The mouse wheel scrolls a scroll area when the cursor is over it. On the generation screen the
  wheel additionally zooms the preview image, and in the game the wheel zooms the world view.
- Escape is not used on menu screens. The engine default of "Escape quits the game" is disabled.
  In the dungeon, Escape opens the pause and save screen.
- F11 toggles borderless fullscreen anywhere in the game. Note that F11 is also bound to a debug
  toggle inside the dungeon, so pressing it there does both things at once.
- Holding a button down repeats its action only where a screen explicitly implements it. The
  preview depth stepper on the generation screen is the only such control: it waits 0.35 seconds
  and then repeats about 17 times a second.

## 8. Modal windows and overlays

There are three overlay behaviours in the game.

**Movable window.** Used by the layout inspector. The screen behind is dimmed with a black wash
at 150 alpha, the window is centred at 70 percent of the screen width and 85 percent of the
height, and it can be dragged by its title bar and resized. It has a title in gold and a "Close"
button at the bottom right. It does not trap input: the screen behind still responds to clicks
that land outside the window.

**Blocking gameplay panel.** Used by the inventory panel and the pickup choice popup in the
dungeon. While one of these is open, world movement, combat, mining, world clicks and camera zoom
are all suppressed. Other HUD panels stay visible and keep updating.

**Non blocking HUD panel.** Used by everything else in the game HUD, including the objectives
list, the dungeon information panel, the walk tuning panel, the debug window and the limb
inspector. These are simply shown or hidden and never block play. Clicks that land on any HUD
element are consumed by the HUD and do not reach the world.

Timed overlays are drawn straight over the world rather than as panels. The dungeon completion
banner is the example: it reads "Dungeon Completed!", is drawn centred at triple size in lime
green with a black drop shadow, holds for 3 seconds and then fades out over the final 2 seconds
of its 5 second life.

## 9. Feedback conventions

- Success and failure are usually silent. Most refused actions, such as trying to create a
  character with an empty name or deleting the last remaining character, simply do nothing.
- Where feedback exists it is either a colour change on an existing label, a floating message
  that rises from the centre of the screen and lasts 1.2 seconds, or a full screen banner.
- Long operations are not covered by a progress control. Generating a preview swaps the preview
  caption to "Generating..." and then replaces it with the result, but the screen freezes while
  the work is done rather than showing an animated indicator.

## 10. Gaps and inconsistencies

- There is no disabled visual state. A disabled button reuses the normal artwork, so the player
  cannot tell that a control is unavailable.
- There is no focus state and no keyboard navigation on any menu screen, which makes the menus
  unusable without a mouse.
- The "Show Tooltips" setting on the Settings screen does nothing; tooltips exist on exactly one
  HUD panel and are always instant regardless of the setting.
- F11 is bound both to the global fullscreen toggle and to a dungeon debug toggle, so it fires
  both during play.
- Panel padding, heading placement and button sizing are set per screen rather than from a shared
  set of values, so the same visual element differs by a few pixels between screens.
- Refused actions are logged for developers but produce no on screen message, so the player gets
  no explanation for why nothing happened.
