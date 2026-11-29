# 16 - Forge

The Forge is advertised on the Crafting Workshop hub as the place to "Smelt, enhance, and
repair equipment". In the shipping build it is a navigable stub: it draws a forge
background, three empty framed panels and a single button that returns to the workshop.
Nothing on the screen reads or writes game data, and no forging, enhancing or repairing can
be performed. It is documented here so that the intended slot in the crafting flow is
recorded and the missing content is explicit.

## 1. Entry and exit

| Direction | Trigger | Goes to |
|---|---|---|
| In | "Forge" on the Crafting Workshop hub (opened from the main menu) | Forge |
| In | "Forge" on the Crafting Workshop hub (opened during a dungeon run) | Forge |
| Out | "Back to Workshop" button | Back to the Crafting Workshop hub it was opened from |

There is no other exit and no keyboard shortcut.

## 2. Layout

The forge artwork fills the whole screen behind everything else, scaled to cover and
centred.

An eighty pixel margin is left on all four sides. Inside that margin, three framed panels
sit side by side across the upper area, each stretched to the full height of the content
area with a ten pixel gap around it. The left and right panels each take a quarter of the
available width and the centre panel takes half. All three panels are empty; they contain
nothing but a blank line of text used to hold the panel open.

Beneath the three panels, centred horizontally, is the single "Back to Workshop" button.

The layout recalculates itself whenever the window is resized, so the panel widths always
stay at a quarter, a half and a quarter, and the button is clamped so it never grows wider
than the content area.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Forge artwork | Full screen background image | Fixed art asset | Purely decorative. If the image fails to load the screen is drawn without it |
| Left panel | Empty framed panel | None | No content, no interaction. Takes 25 percent of the content width |
| Centre panel | Empty framed panel | None | No content, no interaction. Takes 50 percent of the content width |
| Right panel | Empty framed panel | None | No content, no interaction. Takes 25 percent of the content width |
| "Back to Workshop" | Button | Fixed | Returns to the Crafting Workshop hub |

There are no titles, no headings, no labels, no lists, no inputs and no read outs on this
screen. The three panels are placeholders showing where content would go.

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Leave the Forge | Click "Back to Workshop" | The Crafting Workshop hub reopens |
| Resize the window | Drag the window edge | The three panels and the button reflow to the new size. Nothing else changes |

No other input does anything on this screen. There are no hotkeys, no mouse actions on the
panels and no drag and drop.

## 5. Dynamic content and states

None. The screen has no data source, no loading state and no state that changes at runtime
other than the layout responding to the window size. It looks identical on every visit
regardless of the character, the inventory, the current dungeon run or any earlier crafting
activity.

If either the background artwork or the panel frame art fails to load, the screen falls back
to a plain dark panel fill and keeps working.

## 6. Validation, errors and empty states

There is nothing to validate. Nothing is blocked, no message is ever shown, and the three
panels are permanently in their empty state - that empty state is the only state.

## 7. Gaps and inconsistencies

- The whole screen is a stub. None of the behaviour promised on the Crafting Workshop hub
  ("Smelt, enhance, and repair equipment") exists here.
- Smelting is actually performed on the Material Processing screen, reached from the same
  hub through "Manage Materials". The hub description therefore points the player at the
  wrong screen for smelting.
- There is no equipment enhancement system and no repair system anywhere in the build, so
  two of the three advertised functions have no implementation to attach to this screen.
- The three panels are unlabelled, so a player cannot tell what they are supposed to become.
  A player who opens the Forge sees an empty screen with no explanation and one way out.
- The Forge is reachable from the crafting hub during a dungeon run, where it consumes the
  same navigation as a working screen but offers nothing, and it does not receive the
  current character or any item data.
