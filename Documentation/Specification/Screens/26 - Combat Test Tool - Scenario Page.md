# 26 - Combat Test Tool - Scenario Page

The Scenario page is where a fight is defined before it is run. It sets up the player side,
the monster side and the simulation rules on one screen, and ends with "Begin simulation",
which hands the scenario to the Run page. It is the page the tool opens on, and the page a
designer returns to in order to change a value and run the same fight again.

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| In | Launching the tool | This page, with the default scenario loaded |
| In | "Scenario" in the navigation pane | This page, rebuilt from the current scenario |
| Out | "Run" in the navigation pane | Run Page (27) |
| Out | "Results" in the navigation pane | Results Page (28) |
| Out | "Reports" in the navigation pane | Reports Page (29) |

"Begin simulation" does not navigate. It prepares the fight and leaves the user on this page
with a status line telling them to switch to Run.

## 2. Layout

The whole page scrolls vertically as one unit and is padded 24 pixels all round. It is
divided into three equal width columns with a 16 pixel gap between them. The columns are, from
left to right, "Player", "Monster" and "Simulation", each headed by its name in the subtitle
style. Within a column, controls are stacked vertically with an 8 pixel gap, each carrying its
own header text above it.

The Player column runs: display name, species, the three attributes, weapon archetype, weapon
material, and finally a dimmed one line summary of what has been chosen.

The Monster column has the same shape without a name field and without an intelligence field:
species, two attributes, weapon archetype, weapon material, and a dimmed one line summary.

The Simulation column runs: scenario name, a multi line notes box, seed, max rounds, attack
mode, stop condition, inter-action delay, then a horizontal pair of buttons ("Save preset" and
"Load preset"), then the full width accent coloured "Begin simulation" button, and finally the
status line, which is drawn in green.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| Player | Heading | Fixed text "Player" | Static |
| Display name | Text box | Starts at "Test Fighter" from the loaded scenario | Free text, no length limit |
| Species (player) | Drop down | The species list: human, orc | Defaults to the first entry, human |
| Strength (player) | Number box | Default 10, minimum 1, maximum 100 | Typed or pasted; committed on Enter or when focus leaves |
| Dexterity (player) | Number box | Default 10, minimum 1, maximum 100 | As above |
| Intelligence (player) | Number box | Default 10, minimum 1, maximum 100 | As above |
| Weapon archetype (player) | Drop down | Short Sword, Long Sword, Axe, Mace | Defaults to the first entry, Short Sword |
| Weapon material (player) | Drop down | Every material identifier in the game definitions, sorted alphabetically | Defaults to the first entry in that sorted list |
| Player summary | Text | "Species: x, Weapon: y (z), Armour: Full plate preset" | Rebuilt when the page loads and when "Begin simulation" is pressed |
| Monster | Heading | Fixed text "Monster" | Static |
| Species (monster) | Drop down | The species list: human, orc | Defaults to the second entry, orc, falling back to the first if only one exists |
| Strength (monster) | Number box | Default 12, minimum 1, maximum 100 | As the player attributes |
| Dexterity (monster) | Number box | Default 10, minimum 1, maximum 100 | As the player attributes |
| Weapon archetype (monster) | Drop down | Short Sword, Long Sword, Axe, Mace | Defaults to Short Sword |
| Weapon material (monster) | Drop down | The same sorted material list | Defaults to the first entry |
| Monster summary | Text | "Species: x, Weapon: y (z), Armour: Leather suit preset" | Rebuilt at the same times as the player summary |
| Simulation | Heading | Fixed text "Simulation" | Static |
| Scenario name | Text box | Starts at "Default Duel" | Used for the preset file name and the report file name |
| Notes | Text box, multi line | Empty by default, 60 pixels tall, accepts line breaks | Free text, carried into the report |
| Seed | Number box | Default 42, no minimum and no maximum | Any whole number; the fight is reproducible for a given seed |
| Max rounds | Number box | Default 20, minimum 1, maximum 1000 | Upper bound on rounds |
| Attack mode | Drop down | PlayerOnly, MonsterOnly, Both | Defaults to Both |
| Stop condition | Drop down | MaxRounds, FirstDeath, BothDead, NoValidActions | Defaults to FirstDeath |
| Inter-action delay (sec) | Number box | Default 0, minimum 0, maximum 60 | Extra simulated seconds added after every action |
| Save preset | Button | Fixed label | Writes the current settings to a preset file named after the scenario name |
| Load preset | Button | Fixed label | Loads the last preset file in the presets folder |
| Begin simulation | Button, accent style | Fixed label | Stores the scenario, discards any previous run and prepares a fresh fight |
| Status line | Text, green | Empty until an action is taken | Shows the result of the last button press |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Edit any attribute | Type a number and press Enter or move focus | The value is accepted if within its range, otherwise the box returns to its previous value |
| Change a species, weapon or material | Pick from the drop down | The choice is used the next time "Begin simulation" is pressed; the summary line below does not change yet |
| Change attack mode | Pick PlayerOnly, MonsterOnly or Both | Decides which sides act each round |
| Change stop condition | Pick a stop condition | Decides when the fight is declared over |
| Prepare the fight | Click "Begin simulation" | The scenario is stored, any previous run and report are discarded, a fresh fight is set up, both summary lines refresh, and the status line reads "Scenario saved. Switch to Run to execute." |
| Save the setup | Click "Save preset" | The current settings are written to a preset file named after the scenario name, and the status line reads "Preset saved." |
| Restore a setup | Click "Load preset" | The last preset file is loaded and the page is refilled from it; the status line reads "Loaded preset: " followed by the preset name |
| Restore with no presets saved | Click "Load preset" with an empty presets folder | Nothing is loaded and the status line reads "No presets found." |
| Go and run the fight | Click "Run" in the navigation pane | Opens the Run page, which uses whatever was last prepared |

## 5. Dynamic content and states

Three of the drop down lists are filled when the page opens. The species list is fixed at
human and orc. The weapon archetype list is fixed at Short Sword, Long Sword, Axe and Mace.
The weapon material list is the only genuinely data driven list: it is read from the game
definitions and sorted alphabetically, so it grows whenever new materials are added to the
game. The attack mode and stop condition lists are the fixed sets shown above.

The rest of the page is filled from the scenario currently held by the tool. On first launch
that is the built in default duel: a human fighter named "Test Fighter" with 10 in each
attribute against an orc with 12 strength and 10 dexterity, both carrying an iron short sword,
seed 42, 20 rounds, both sides attacking, stopping at the first death, with no extra delay
between actions. Returning to the page later refills it from whatever was last prepared or
last loaded from a preset.

The two summary lines are the only computed text on the page. They restate the chosen species,
weapon archetype and weapon material, and state the fixed armour preset for that side: full
plate for the player and a leather suit for the monster.

There is no loading indicator. Reading the definitions and preparing a fight both happen while
the button is pressed, and the window is unresponsive for that moment.

## 6. Validation, errors and empty states

Every attribute box enforces its own range, so a value outside 1 to 100 cannot be committed;
the box reverts instead. Max rounds is held between 1 and 1000 and the inter-action delay
between 0 and 60 in the same way. Seed has no bounds at all.

Nothing else is validated. An empty scenario name, an empty display name and an empty notes
field are all accepted. Neither the player nor the monster can be left without a species,
weapon or material because each drop down starts with a selection and there is no empty entry.

The only empty state is the presets folder. Pressing "Load preset" with nothing saved leaves
the page unchanged and shows "No presets found." in the status line.

## 7. Gaps and inconsistencies

- The summary lines under Player and Monster do not update when a drop down is changed. They
  only refresh when the page opens and when "Begin simulation" is pressed, so between those
  moments they can describe a different setup from the one selected.
- "Load preset" always loads whichever preset file happens to be last in the folder. There is
  no list of presets, no picker and no way to choose one by name.
- "Save preset" silently overwrites any existing preset that has the same scenario name. There
  is no warning and no way to see what is already saved.
- Loading a preset does not restore the species, weapon archetype or weapon material drop
  downs. It restores the name, notes, seed, rounds, attack mode, stop condition, delay and
  attributes only, so a loaded preset can be run with the wrong equipment without any sign
  that this has happened.
- Armour cannot be configured. The player is always given the full plate preset and the monster
  the leather suit preset, and the only mention of this is in the summary lines.
- The monster has no display name field, no intelligence field and no tier selector; it is
  always a normal tier monster.
- The stop condition list is misleading. Whichever option is chosen, the fight also ends as
  soon as either side dies, so "MaxRounds", "BothDead" and "NoValidActions" behave the same as
  "FirstDeath" in practice.
- The attack mode and stop condition options are shown as internal names in mixed case, for
  example "PlayerOnly" and "NoValidActions", rather than readable labels.
- Species are shown as lower case identifiers, "human" and "orc", and materials as raw
  identifiers such as "mat_iron", rather than display names.
- The status line is always green, including for "No presets found.", which is a failure.
- The scenario carries a flag for exporting the report automatically when the fight ends, but
  there is no control for it on this page and it has no effect; reports must be exported by
  hand from the Run page.
- The number boxes have no increment buttons, so every value must be typed.
