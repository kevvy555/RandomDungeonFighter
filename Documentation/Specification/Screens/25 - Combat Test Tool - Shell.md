# 25 - Combat Test Tool - Shell

The Combat Test Tool is a separate desktop application from the game. It exists so that a
designer can set up a single one against one melee fight, run it round by round or straight
through, read every action that occurred, and keep the resulting reports. The shell is the
window itself: a title bar, a navigation pane down the left with four entries, and a content
area that shows the selected page. The user sees the shell for the whole session, from launch
until the window is closed.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | Launching the Combat Test Tool application | The window opens on the Scenario page |
| Move | "Scenario" in the navigation pane | Scenario Page (26) |
| Move | "Run" in the navigation pane | Run Page (27) |
| Move | "Results" in the navigation pane | Results Page (28) |
| Move | "Reports" in the navigation pane | Reports Page (29) |
| Out | The window close button | The application exits |

The tool is not reachable from the game and does not launch the game. There is no File menu,
no exit command inside the window, and no confirmation on close.

## 2. Layout

The window is titled "RDF Combat Test Tool" and opens at 1400 by 900 pixels. It uses the
standard translucent Windows window background, and it can be resized, maximised and minimised
like any other desktop window.

The navigation pane runs down the left hand edge and is always expanded, showing an icon and a
label for each of the four entries, in this fixed order from top to bottom: "Scenario" with a
settings icon, "Run" with a play icon, "Results" with a list icon, and "Reports" with a
document icon. There is no back arrow above the list.

Everything to the right of the pane is the content area, filled entirely by whichever page is
selected. The shell adds no header, no toolbar and no status bar of its own; each page draws
its own padding and its own controls.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Window title | Title bar text | Fixed text "RDF Combat Test Tool" | Static |
| Navigation pane | Left navigation list | Four fixed entries | Always expanded; the current page is highlighted |
| Scenario | Navigation entry | Fixed label "Scenario", settings icon | Shows the Scenario page |
| Run | Navigation entry | Fixed label "Run", play icon | Shows the Run page |
| Results | Navigation entry | Fixed label "Results", list icon | Shows the Results page |
| Reports | Navigation entry | Fixed label "Reports", document icon | Shows the Reports page |
| Content area | Page host | The selected page | Replaced whenever a navigation entry is chosen |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Switch page | Click a navigation entry | The content area is replaced by that page, rebuilt from current data |
| Switch page by keyboard | Tab to the pane, then arrow keys and Enter | Same as clicking |
| Collapse or expand the pane | Click the pane toggle button | The pane narrows to icons only or returns to icons with labels |
| Resize the window | Drag an edge, or maximise | Pages reflow; the Scenario page keeps three columns at any width |
| Close the tool | Window close button | The application exits immediately, discarding the current scenario and any unexported run |

## 5. Dynamic content and states

The shell itself has no data. What carries between pages is one shared session: the scenario
currently configured, the simulation currently set up or in progress, and the report from the
most recent completed run or the most recently reopened file. That session lives for as long
as the window is open and is not written to disk unless the user saves a preset or exports a
report.

Every page is rebuilt from that session each time it is shown. Nothing on a page survives
leaving it, so a filter choice, a selected log row or a detail pane on the Run page is lost
when the user navigates away and comes back, even though the underlying simulation continues
unchanged.

The window always starts on the Scenario page with the default scenario loaded, and the
navigation pane always starts with "Scenario" highlighted.

## 6. Validation, errors and empty states

The shell performs no validation and shows no messages. All four pages are always reachable
and none is ever disabled, so it is possible to open Run before a scenario has been begun, or
Results before any fight has finished. Each page handles that itself with its own empty state
message.

## 7. Gaps and inconsistencies

- There is no visible indication anywhere in the shell of which scenario is loaded, whether a
  simulation is in progress, or whether the current run has been exported. The window title
  never changes.
- Closing the window discards an unexported run without warning.
- The navigation pane offers no confirmation or blocking, so it is possible to walk away from a
  half finished fight and lose the Run page's on screen state; the fight itself is preserved,
  but the log filter and the selected action are not.
- The application still contains an unused, completely blank starter page left over from the
  project template. It is not reachable from the navigation pane, but it is part of the
  application.
- There is no application menu, no keyboard shortcuts for the four pages, no settings, and no
  About or version display, so the tool version stamped into exported reports cannot be seen
  anywhere in the interface.
- The window opens at a fixed 1400 by 900 pixels every time; the size and position are not
  remembered between sessions.
