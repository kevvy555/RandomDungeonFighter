# 28 - Combat Test Tool - Results Page

The Results page is the read only breakdown of one finished fight. It presents the same fight
six ways across six tabs: a summary, a round by round list, every wound, every weapon wear
step, every armour impact, and the complete report as raw text. It shows either the fight that
was just completed on the Run page or a report that was reopened from the Reports page.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | "Results" in the navigation pane | This page, showing the most recent completed fight or reopened report |
| Out | "Scenario" in the navigation pane | Scenario Page (26) |
| Out | "Run" in the navigation pane | Run Page (27) |
| Out | "Reports" in the navigation pane | Reports Page (29) |

The page is filled once, when it is opened. To see a different fight, or to see an updated
version of the same fight, the user has to leave the page and come back.

## 2. Layout

The page is padded 16 pixels and is filled entirely by a tab strip with six tabs, in this
order from left to right: "Overview", "Rounds", "Wounds", "Weapons", "Armour" and "Raw JSON".
The selected tab fills the rest of the page.

"Overview" is a single scrolling block of wrapped text. "Rounds", "Wounds", "Weapons" and
"Armour" are each a plain vertical list of one line entries. "Raw JSON" is a read only,
wrapping, multi line text box in a fixed width typeface.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Overview | Tab | Six lines of summary text | Filled when the page opens |
| Rounds | Tab | One line per round of the fight | Filled when the page opens |
| Wounds | Tab | One line per action that produced a wound | Filled when the page opens |
| Weapons | Tab | One line per action that wore a weapon | Filled when the page opens |
| Armour | Tab | One line per armour piece struck | Filled when the page opens |
| Raw JSON | Tab | The whole report as indented text | Read only; selectable and copyable |

### Overview fields

| Line | Content |
|---|---|
| Winner | Player, Monster, Draw, Ongoing or Cancelled |
| Termination | Why the fight ended: PlayerDied, MonsterDied, BothCombatantsDead, MaxRoundsReached, Cancelled or Unknown |
| Rounds and Actions | Total rounds executed, and total actions recorded including skipped ones |
| Hits, Misses and Severances | Actions that landed, actions that failed to land, and actions that severed a body part |
| Lethal events | Actions that killed or would have killed the defender |
| Sim time | Total simulated seconds, to one decimal place |

### Rounds tab fields

Each line reads, for example, "Round 3: 2 actions, 2.8-4.2s".

| Field | Meaning |
|---|---|
| Round number | The round this line describes |
| Action count | How many actions were recorded in that round |
| Time span | Simulated time at the start and at the end of the round, each to one decimal place |

### Wounds tab fields

Each line reads, for example, "Player hit Torso: Cut".

| Field | Meaning |
|---|---|
| Side | The attacking side that caused the wound |
| Body part | The body part that was wounded |
| Wound type | The type of wound applied |

### Weapons tab fields

Each line reads, for example, "R4 Monster: 98% -> 96%".

| Field | Meaning |
|---|---|
| R and the round number | The round in which the wear happened |
| Side | Which combatant's weapon wore |
| Condition before and after | Weapon condition either side of the action, as percentages |

### Armour tab fields

Each line reads, for example, "armour_helm_iron destroyed=False mat=mat_iron".

| Field | Meaning |
|---|---|
| Armour identifier | Which armour piece was struck |
| destroyed | True if the piece was destroyed by that impact |
| mat | The material identifier of the piece |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Switch view | Click a tab | Shows that tab's content; nothing is recalculated |
| Scroll a tab | Mouse wheel or drag | Moves through the overview text or the list |
| Read the raw report | Open the "Raw JSON" tab | Shows the whole report as text |
| Copy the raw report | Select text in "Raw JSON" and copy | Puts the text on the clipboard |
| Refresh after another run | Navigate away and back | The page is rebuilt from the newest completed fight |

## 5. Dynamic content and states

Everything on the page comes from a single completed report. That report is either the fight
completed on the Run page or a file reopened from the Reports page; whichever happened most
recently wins. The page reads it once, when it opens, and then never changes.

The five presentation tabs are all derived from the same underlying data, so they always agree
with one another and with the "Raw JSON" tab. The lists are built by walking every round and
every action in order, which means the entries in "Wounds", "Weapons" and "Armour" are in the
order they occurred, oldest first, and can contain many entries per round.

There is no loading indicator. For a long fight the raw text can run to thousands of lines and
the tab takes a moment to appear.

## 6. Validation, errors and empty states

There is nothing to type and nothing to validate.

If no fight has been completed and no report has been reopened, the Overview tab reads "No
completed run. Execute a simulation from Run page." The other five tabs are left completely
empty in that case, with no message at all.

An empty list within a completed fight is also shown as a blank tab. A fight in which nobody
was wounded shows an empty "Wounds" tab with no explanation.

## 7. Gaps and inconsistencies

- The page does not refresh itself. If a fight is completed on the Run page while the Results
  page is already open in the background, or a report is reopened, the user must navigate away
  and back to see it. There is no refresh command.
- Only the Overview tab shows the empty state message. The other five tabs are silently blank
  when there is nothing to show, which is indistinguishable from a fight in which nothing
  happened.
- All four list tabs are flat text lines, not tables. They cannot be sorted, filtered, searched
  or exported, and the columns cannot be resized or reordered.
- The Armour tab shows raw internal identifiers for both the armour piece and its material, and
  reports "destroyed=False" for the overwhelming majority of rows, which makes the destroyed
  rows hard to find.
- The Armour tab omits the body part protected, the durability lost and the body parts left
  exposed, all of which the report records.
- The Wounds tab omits the round number and the wound severity, so a wound cannot be traced
  back to an action.
- The Overview omits several values the report contains: the round and time at which each side
  died, the list of weapons that broke, the list of armour destroyed, and the starting and
  final state of both combatants.
- There is no way to jump from a line in any tab to the matching action on the Run page.
- The "Raw JSON" tab is named after the file format rather than after what it is, and there is
  no copy button; the text has to be selected by hand.
