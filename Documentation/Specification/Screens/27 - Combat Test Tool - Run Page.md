# 27 - Combat Test Tool - Run Page

The Run page executes the fight that was prepared on the Scenario page. It offers one round at
a time or the whole fight in one go, shows every action as a line in a live log with a detail
pane underneath, keeps a running status block for each combatant on the right, and can write
the finished fight out as a report file. It is the page a designer watches while checking
whether a weapon, an attribute spread or an armour setup behaves as intended.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | "Run" in the navigation pane | This page, showing the current fight if one has been prepared |
| Out | "Scenario" in the navigation pane | Scenario Page (26) |
| Out | "Results" in the navigation pane | Results Page (28) |
| Out | "Reports" in the navigation pane | Reports Page (29) |

Leaving the page does not stop or discard the fight. Coming back rebuilds the log from the
same fight, but the outcome filter returns to "All" and the detail pane is empty again.

## 2. Layout

The page is padded 16 pixels and has three horizontal bands.

Across the top is a command bar with four commands, left to right: "Run one round" with a
forward icon, "Run full fight" with a play icon, "Stop" with a cancel icon, and "Export
report" with a save icon.

The middle band is split into two columns. The left column is twice the width of the right and
holds the log: the heading "Live combat log", the "Filter by outcome" drop down stretched to
the full column width, the list of action lines, and beneath it the detail pane for the
selected line, which is limited to 200 pixels tall and wraps.

The right column holds two status blocks stacked vertically, each a heading followed by a
multi line text block: "Player status" then "Monster status".

The bottom band is a single full width status strip that wraps if it runs long.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Run one round | Command bar button | Fixed label | Executes exactly one round and refreshes the page |
| Run full fight | Command bar button | Fixed label | Runs the fight to its end without stopping |
| Stop | Command bar button | Fixed label | Cancels the fight and marks it complete |
| Export report | Command bar button | Fixed label | Writes the finished fight to a report file |
| Live combat log | Heading | Fixed text | Static |
| Filter by outcome | Drop down | "All" followed by every outcome type | Defaults to "All"; filters the list below |
| Action list | List | One line per action, see the columns below | Selecting a line fills the detail pane |
| Detail pane | Text, up to 200 pixels tall | Five lines describing the selected action | Rewritten when a line is selected |
| Player status | Heading | Fixed text | Static |
| Player status block | Text | Six lines describing the player, see below | Refreshed after every round |
| Monster status | Heading | Fixed text | Static |
| Monster status block | Text | The same six lines for the monster | Refreshed after every round |
| Status strip | Text | Progress and state of the fight, see below | Refreshed after every round and after an export |

### Outcome filter options

"All", then: NoTargetInRange, LineOfSightBlocked, PreRollMiss, StrikeResolvedNoContact,
LandedNoDamage, Damaged, Severed, Killed, WeaponBroken.

### Fields in each action line

Each line reads, for example, "R3.2 Player->Monster Damaged dmg=4.7".

| Field | Meaning |
|---|---|
| R and the round number | Which round the action belongs to |
| The number after the dot | The order of the action within that round, 1 for the first side to act |
| The name before the arrow | The attacking side, Player or Monster |
| The name after the arrow | The defending side |
| The word after that | The outcome type, one of the nine outcomes listed above |
| dmg= | Damage after armour, to one decimal place; blank when the action did not land |

### Fields in the detail pane

| Line | Content |
|---|---|
| Outcome | The outcome type of the selected action |
| Skip | Why the action was skipped, for example "Actor is dead", "No attack source" or "Weapon broken or unusable"; blank for a real attack |
| Hit part | The body part that was struck |
| Wound | The wound severity produced |
| Weapon wear | Weapon condition before and after the action, as two percentages |

### Fields in each status block

| Line | Content |
|---|---|
| Name | The combatant's display name |
| Blood and Bleed | Blood remaining as a percentage, and the total bleed rate in litres per second to two decimal places |
| Stamina | Current and maximum stamina, both rounded to whole numbers |
| Weapon | The weapon name and its condition as a percentage |
| Armour | Every worn armour piece with its average condition as a percentage, or "None" |
| Alive | True or False |

### Fields in the status strip

"Round 3 | Actions 6 | Time 4.2s | State Running | " and then the termination reason.

| Field | Meaning |
|---|---|
| Round | Rounds executed so far |
| Actions | Total actions recorded so far, including skipped ones |
| Time | Simulated seconds elapsed, to one decimal place |
| State | NotStarted, Running, Completed or Cancelled |
| Termination reason | Blank while running; then PlayerDied, MonsterDied, BothCombatantsDead, MaxRoundsReached or Cancelled |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Step the fight | Click "Run one round" | One round is executed, new lines appear in the log, both status blocks and the strip refresh |
| Run the whole fight | Click "Run full fight" | The command greys out while the fight runs, then the full log, statuses and strip appear |
| Stop early | Click "Stop" | The fight is cancelled and marked complete, and the strip shows the state Cancelled |
| Filter the log | Pick an outcome from "Filter by outcome" | The list is rebuilt showing only actions of that outcome, or all of them for "All" |
| Inspect an action | Click a line in the list | The detail pane below fills with the five lines for that action |
| Save the fight | Click "Export report" | A report file is written into the tool's reports folder and the strip reads "Report exported: " followed by the full path |
| Read the results | Click "Results" in the navigation pane | Opens the Results page for the completed fight |

## 5. Dynamic content and states

Everything on this page comes from the fight prepared on the Scenario page. The log is rebuilt
from scratch on every refresh by taking every action of every round in order and applying the
current filter, so the list is always complete and always in order.

Both status blocks are recalculated from the live combatants each time the page refreshes, so
blood, bleeding, stamina, weapon condition and armour condition can all be watched degrading
round by round.

While "Run full fight" is executing, the fight runs in the background and the command itself is
disabled so it cannot be started twice. The rest of the page and the navigation pane stay
usable during that time. The page also listens for updates from the fight, so a long run
refreshes as it progresses rather than only at the end.

If no fight has been prepared, the whole page is inert apart from the strip, which reads "No
active simulation. Configure a scenario first." Pressing "Run one round" or "Run full fight"
in that condition prepares a fight from the current scenario first, so the tool can be driven
from this page alone.

## 6. Validation, errors and empty states

There is nothing to type on this page, so there is nothing to validate.

The empty state is the strip message "No active simulation. Configure a scenario first.", with
an empty log, an empty detail pane and empty status blocks.

Pressing "Export report" when no fight exists does nothing at all and shows no message.

## 7. Gaps and inconsistencies

- Pressing "Stop" while "Run full fight" is in progress leaves the background run trying to
  continue a fight that has already been marked complete, which ends the run in an error rather
  than a clean stop.
- Pressing "Run one round" after the fight has already finished also fails rather than being
  ignored or reported. Neither command is disabled once the fight is over, so there is nothing
  on screen to indicate that pressing them is unsafe.
- The detail pane is not cleared when the filter changes or when a new round is run, so it can
  keep describing an action that is no longer visible in the list.
- The log is a flat list of text lines rather than a table with sortable columns, and it does
  not scroll to the newest action automatically, so a long fight has to be scrolled by hand.
- Actions that did not land still print "dmg=" with nothing after it.
- The detail pane always shows all five lines even when four of them are blank, which is the
  case for every miss and every skipped action.
- The status blocks do not list wounds by body part, active death timers or the cause of death,
  even though the fight tracks all three and the report contains them.
- "Export report" gives no feedback other than a path in the strip, and it never warns before
  writing. There is no way to choose the file name or the folder.
- There is no round counter target, progress bar or estimate during "Run full fight", so a long
  fight looks like the tool has stopped responding.
- The outcome names in the filter are internal names such as "StrikeResolvedNoContact" rather
  than readable labels.
