# 02 - Character Creation and Selection

This screen is where the player manages the character roster: reviewing the characters they have
already made, creating a new one, renaming or re-specifying an existing one, choosing which
character is the active one for the next run, and deleting characters they no longer want. It is
reached from the main menu and is the only place characters are created. The screen follows the
shared conventions in "00 - Shared Screen Framework".

## 1. Entry and exit

| Direction | Trigger | Destination |
|---|---|---|
| Entry | "Create/Select Character" on the main menu | Character Creation and Selection |
| Exit | "Back" | Main Menu |

There is no other way off this screen. Escape does nothing, and there is no direct route from here
into a game; the player must go back to the main menu and start a run from there.

## 2. Layout

The character creation background artwork fills the window.

The screen title "CHARACTER CREATION & SELECTION" sits centred across the top in the largest font.

Below the title the screen splits into two bordered panels side by side, each with a small titled
header bar sitting over the top edge of its frame, with the title text in gold.

The left panel is headed "YOUR CHARACTERS" and is at least 350 pixels wide. It contains a
scrollable list of the saved characters, top aligned and left aligned, filling most of the panel.
Under the list is a row of buttons for acting on the highlighted character.

The right panel is headed "CHARACTER DETAILS" and takes all the remaining width. It is stacked
vertically:

1. A form of labelled rows, each with the label right aligned and the control to its right:
   "Name:" with a text field, "Race:" with a dropdown, "Class:" with a dropdown, and then the
   "Start with Materials" tick box on its own row aligned with the controls.
2. A bordered preview box at least 200 pixels wide and 300 pixels tall showing the character
   artwork, scaled to fit inside the box.
3. A row of action buttons under the preview.

A single "Back" button sits at the bottom left of the screen, 200 pixels wide and 60 pixels tall.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "CHARACTER CREATION & SELECTION" | Title label | Fixed text | Static |
| "YOUR CHARACTERS" | Panel header | Fixed text | Static, gold |
| Character list | Scrolling list of rows | The saved character roster | Each row reads "> Name (Race Class)". A dead character has " [DEAD]" appended. Clicking a row selects it and loads it into the details form |
| Row colour | Row text colour | Selection and roster state | White normally, yellow when it is the highlighted row, lime green when it is the current active character, dark red when the character is dead. Dead overrides the others |
| "No characters yet" | Label | Shown when the roster is empty | Grey text in place of the list |
| "Set Current" | Button | Fixed label | Marks the highlighted character as the active character for the next run. Only present when an existing character is highlighted and that character is not dead. 140 by 40 pixels |
| "Delete" | Button | Fixed label | Deletes the highlighted character. Only present when an existing character is highlighted. 100 by 40 pixels |
| "CHARACTER DETAILS" | Panel header | Fixed text | Static, gold |
| "Name:" | Label plus text field | Editable | The character name. Field is 250 pixels wide and 32 pixels tall. No character limit is applied |
| "Race:" | Label plus dropdown | Fixed list: "Elf", "Human", "Dwarf" | Default is "Human". Changing it updates the preview image. 200 pixels minimum width |
| "Class:" | Label plus dropdown | Fixed list: "Wizard", "Warrior" | Default is "Warrior". Changing it updates the preview image. 200 pixels minimum width |
| "Start with Materials" | Tick box | Off by default | When ticked at creation time the new character receives a starting stock of raw materials. Has no effect on an existing character |
| Preview image | Image | Chosen from race and class | Warrior shows race specific front facing artwork for Elf, Human and Dwarf. Wizard shows one shared wizard image for all three races. If the image cannot be loaded the box is left blank |
| "Create New" | Button | Fixed label | Clears the form to a blank new character. Only present when an existing character is highlighted and the roster is not empty. 140 by 45 pixels |
| "Create" | Button | Fixed label | Saves a new character from the form. Only present while creating. 120 by 45 pixels |
| "Update" | Button | Fixed label | Saves name, race and class changes to the highlighted character. Only present when an existing character is highlighted. 120 by 45 pixels |
| "Back" | Button | Fixed label | Returns to the main menu |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Browse the roster | Mouse wheel over the list | The list scrolls vertically |
| Highlight a character | Left click a list row | The row turns yellow, the form is filled with that character's name, race and class, the preview updates, and the buttons change to "Create New", "Update", "Set Current" and "Delete" |
| Start a new character | Left click "Create New" | The form resets to an empty name, "Human" and "Warrior", the list selection is cleared, and a randomly generated name suitable for the chosen race is placed in the name field. The buttons change to just "Create" |
| Enter a name | Click the name field and type | The name field accepts any text of any length |
| Choose a race | Left click "Race:" and pick from the list | The preview image updates. The pre-filled random name is not regenerated |
| Choose a class | Left click "Class:" and pick from the list | The preview image updates |
| Request starting materials | Left click "Start with Materials" | The tick box toggles. Only read at the moment "Create" is pressed |
| Save a new character | Left click "Create" | The character is created and written to disk with its starting equipment, becomes the highlighted row, and becomes the current active character. The list refreshes |
| Save edits | Left click "Update" | The highlighted character's name, race and class are overwritten with the form values and written to disk. The list refreshes |
| Choose the active character | Left click "Set Current" | That character becomes the current active character and its row turns lime green |
| Remove a character | Left click "Delete" | The character is removed and the change is written to disk immediately, with no confirmation prompt. The list refreshes and the first remaining character is highlighted |
| Leave | Left click "Back" | Returns to the main menu |

## 5. Dynamic content and states

The screen has two working modes and the visible buttons differ between them.

**Creating.** Entered by pressing "Create New", and also entered automatically when the screen
opens with an empty roster. No list row is highlighted, and the only button in the details panel is
"Create". The left panel shows no buttons at all. When the mode is entered by pressing "Create New"
the name field is pre-filled with a randomly generated name appropriate to the currently selected
race, checked against the existing roster so it is not a duplicate. Race defaults to "Human" and
class defaults to "Warrior".

**Editing.** Entered by clicking a list row, and entered automatically when the screen opens with
at least one saved character, in which case the first character in the list is highlighted. The
details panel shows "Create New" and "Update"; the left panel shows "Delete", plus "Set Current"
when the highlighted character is alive.

The roster is loaded from disk when the screen opens, together with each character's stored
inventory. The load is asynchronous, so on a slow disk the list is briefly empty before it
populates. There is no loading message or spinner during this.

Creating a character generates the full character behind the scenes from the chosen race: the
character receives a default weapon in hand, a starter cloth bag, and three starter mining picks in
small, medium and large sizes. If "Start with Materials" was ticked, ten stacks of raw material are
also added: iron ingot, gold ingot, oak wood and iron and gold ore in bulk, plus small quantities
of slag, coke, crushed granite, crystal and granite. Material purity is randomised per stack.

Deleting the current active character promotes the first remaining character to be the active one
automatically.

## 6. Validation, errors and empty states

| Situation | Behaviour |
|---|---|
| "Create" pressed with an empty or whitespace only name | The click is ignored. No message is shown, no field is highlighted, and the form stays as it is |
| "Delete" pressed when only one character remains | The click is ignored with no message. The last character can never be removed |
| "Set Current" on a dead character | The button is not shown for dead characters, so the action cannot be reached from this screen |
| Roster is empty | The list shows the grey text "No characters yet" and the screen opens directly in creating mode |
| Saving to disk fails | The change is silently rolled back for a create, or silently kept in memory only for an update or delete. The player sees no error |
| Character artwork missing | The preview box is left empty with its border still drawn |

There is no duplicate name check on the roster, so two characters can share a name.

## 7. Gaps and inconsistencies

- **No attributes are shown anywhere on this screen.** Race and class are chosen with no indication
  of what they change, and there is no display of strength, health, carry capacity, starting
  equipment or any other statistic. The player is picking blind.
- The details panel has no view of the character's inventory or equipped items even though creation
  hands out a weapon, a bag and three picks.
- "Delete" has no confirmation step. A single click permanently removes a character and writes the
  removal to disk immediately.
- "Update" does not validate the name. An existing character can be renamed to an empty string,
  which then shows in the list as "> ( Race Class )" with a blank name.
- The random name pre-fill only runs when "Create New" is pressed. Changing the race afterwards
  updates the artwork but leaves the previously generated name, which may not suit the new race.
- The name field has no length limit, so an arbitrarily long name can be entered and will overflow
  the list row.
- "Wizard" uses a single shared piece of artwork for all three races, so changing race while
  "Wizard" is chosen appears to do nothing. The wizard artwork is also visibly older in style than
  the warrior artwork.
- "Start with Materials" sits in the details form with no label to its left and no explanation of
  what materials are granted. It is also still shown and still clickable when an existing character
  is highlighted, where it does nothing at all.
- Nothing on the screen states which character is currently active except the lime green row
  colour, and there is no legend explaining what the row colours mean.
- Creating a character silently makes it the active character, overriding whatever the player had
  chosen with "Set Current" before.
- There is no way to start a game from this screen; the player must go back to the main menu.
