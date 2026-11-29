# 17 - Arena Setup

Arena Setup is the configuration screen for a one off combat test. The player builds a
player side fighter and a monster side opposition, chooses weapons and armour layers for
both, sets the arena seed and room size, and presses "FIGHT!" to drop straight into a single
square room and fight. It is reached from the "Arena" entry on the main menu and is the
screen the player returns to after every arena fight ends.

## 1. Entry and exit

| Direction | Trigger | Goes to |
|---|---|---|
| In | "Arena" on the main menu | Arena Setup |
| In | "Fight Again" on the arena result overlay | Arena Setup, rebuilt from scratch with a new random seed |
| In | "Back to Setup" on the arena result overlay | Arena Setup, rebuilt from scratch with a new random seed |
| In | Automatic return when the chosen roster character can no longer be loaded at fight start | Arena Setup |
| Out | "Back" button | Main menu |
| Out | "FIGHT!" button with a roster character selected | The dungeon game screen running in arena mode |

Pressing "FIGHT!" with no roster character selected does not leave the screen.

## 2. Layout

The title "ARENA SETUP" is centred across the top in the largest font.

Below it the screen is divided into three equal columns, each a third of the width, each
with a bordered frame. The left column is the player, the middle column is the monster and
the right column is the fight settings. The left and middle columns scroll vertically
because their content is taller than the screen; the right column does not.

Each column opens with a gold heading: "Player", "Monster" and "Fight Settings".

Inside the player and monster columns the controls run top to bottom as one long list. Each
control is a right aligned caption of fixed width followed by the control itself. Sliders
have a small "-" button on the left, the slider track in the middle, a small "+" button on
the right, and a yellow number showing the current value at the far right. Dropdowns are a
single fixed width box.

Both the player and the monster column end with an armour block: three bulk rows labelled
"Cloth:", "Leather:" and "Metal:", each with an "All On" and an "All Off" button, then a
column header row reading "Cloth", "Leather", "Metal", then sixteen body part rows each
with three checkboxes.

A button bar runs across the bottom of the screen: "Back" on the far left and "FIGHT!" on
the far right.

## 3. Elements

### Player column

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "Player" | Column heading | Fixed | Static |
| "Species:" | Dropdown | Fixed list: human, elf, dwarf, orc, orc_boss, orc_spider. Default human | Changing it refilters the "Character:" dropdown to roster characters of that species |
| "Character:" | Dropdown | Roster characters whose species matches the "Species:" selection | Populated asynchronously after the screen opens. Shows "(none)" when no roster character matches. The selection is the character that actually fights |
| "Create" | Button | Fixed | Creates a new roster character from the current player column settings, with an auto generated name for the selected species and the Warrior class, no starting materials, then refreshes the "Character:" dropdown. Only present when the interface art loaded |
| "Strength:" | Slider | Default 10, minimum 1, maximum 2000, step 1 | Fine buttons step by 1 |
| "Dexterity:" | Slider | Default 10, minimum 1, maximum 100, step 1 | Fine buttons step by 1 |
| "Blood Vol:" | Slider | Default 0, minimum 0, maximum 200, step 1 | 0 means use the species default blood volume |
| "Stamina:" | Slider | Default 100, minimum 10, maximum 1000, step 1 | Fine buttons step by 1 |
| "Weapon" | Section heading | Fixed | Static |
| "Type:" | Dropdown | Fixed list of 16 weapons: Short Sword, Long Sword, Axe, Spear, Hammer, Mace, Halberd, War Hammer, Dagger, Greatsword, Hatchet, Greataxe, Flail, War Pick, Maul, Quarterstaff. Default Short Sword | Changing it rebuilds the weapon stats line |
| "Material:" | Dropdown | Fixed list: mat_iron, mat_steel, mat_bronze, mat_mithril, mat_blacksteel, mat_platinum. Default mat_iron | Changing it rebuilds the weapon stats line |
| Weapon stats line | Text, pale blue | Computed from the weapon type and material | Reads "Dmg:<value> \| <damage type> \| Reach:<tiles> \| Spd:<factor> \| Mass:<kg>" |
| "Armour" | Section heading | Fixed | Static |
| "Cloth Mat:" | Dropdown | Single entry: mat_cloth. Default mat_cloth | Only one choice exists |
| "Leather Mat:" | Dropdown | Single entry: mat_leather. Default mat_leather | Only one choice exists |
| "Metal Mat:" | Dropdown | Fixed list: mat_iron, mat_steel, mat_bronze, mat_mithril, mat_blacksteel, mat_platinum. Default mat_iron | Applies to every metal layer ticked in the grid |
| "Cloth:" / "Leather:" / "Metal:" bulk rows | "All On" and "All Off" buttons | Fixed | Tick or clear that layer on every one of the sixteen body rows at once |
| Armour grid | 16 rows of 3 checkboxes | Fixed body part list | Rows in order: Torso, Head, Hand L, Hand R, Finger L, Finger R, Upper Arm L, Upper Arm R, Lower Arm L, Lower Arm R, Upper Leg L, Upper Leg R, Lower Leg L, Lower Leg R, Foot L, Foot R. Columns are Cloth, Leather, Metal. Defaults: Torso Metal ticked and Head Metal ticked, all other 46 checkboxes clear |

### Monster column

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "Monster" | Column heading | Fixed | Static |
| "Species:" | Dropdown | Fixed list: human, elf, dwarf, orc, orc_boss, orc_spider. Default orc | Sets the monster species |
| "Tier:" | Dropdown | Fixed list: Normal, Boss. Default Normal | Sets the monster tier |
| "Speed:" | Slider | Default 3, minimum 1, maximum 20, step 1 | Movement speed |
| "Count:" | Slider | Default 3, minimum 0, maximum 100, step 1 | 0 means a solo test with no opponents |
| "Strength:" | Slider | Default 10, minimum 1, maximum 100, step 1 | Fine buttons step by 1 |
| "Dexterity:" | Slider | Default 10, minimum 1, maximum 100, step 1 | Fine buttons step by 1 |
| "Blood Vol:" | Slider | Default 0, minimum 0, maximum 200, step 1 | 0 means use the species default blood volume |
| "Stamina:" | Slider | Default 100, minimum 10, maximum 1000, step 1 | Fine buttons step by 1 |
| "HP Regen:" | Slider | Default 1, minimum 0, maximum 20, step 1 | Health regeneration rate |
| "Weapon" | Section heading | Fixed | Static |
| "Mode:" | Dropdown | Fixed list: Random, Specific. Default Random | Random gives each monster a procedurally chosen weapon. Specific gives every monster the "Type:" and "Material:" chosen below |
| "Type:" | Dropdown | Same 16 weapon list as the player. Default Short Sword | Changing it rebuilds the monster weapon stats line |
| "Material:" | Dropdown | Same six materials as the player weapon. Default mat_iron | Changing it rebuilds the monster weapon stats line |
| Weapon stats line | Text, pale blue | Computed | Same format as the player line |
| "Armour" | Section heading | Fixed | Static |
| "Cloth Mat:" / "Leather Mat:" / "Metal Mat:" | Dropdowns | Same lists and defaults as the player column | Apply to the monster armour grid |
| "Cloth:" / "Leather:" / "Metal:" bulk rows | "All On" and "All Off" buttons | Fixed | As the player column |
| Armour grid | 16 rows of 3 checkboxes | Fixed body part list | Same rows and same defaults as the player column: Torso Metal and Head Metal ticked, everything else clear |

### Fight settings column and button bar

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "Fight Settings" | Column heading | Fixed | Static |
| "Seed:" | Slider | Minimum 0, maximum 99999, step 1. Default is a fresh random number in that range each time the screen opens | Drives arena generation, monster placement and procedural armour |
| "Seed Mode:" | Dropdown | Fixed list: Reuse, Increment. Default Reuse | Intended to control whether the seed advances between fights |
| "Room Size:" | Slider | Default 20, minimum 10, maximum 60, step 1 | Sets both the minimum and maximum room size, so the arena is always a square room of exactly this size in tiles |
| "Back" | Button | Fixed | Returns to the main menu without starting a fight |
| "FIGHT!" | Button | Fixed | Starts the fight with the current settings |

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Change player species | Pick from the player "Species:" dropdown | The "Character:" dropdown reloads with only roster characters of that species, or "(none)" |
| Pick a fighter | Pick from "Character:" | That roster character will be the one that fights |
| Create a fighter | Click "Create" | A new roster character is generated from the current player column settings and appears in the "Character:" dropdown |
| Adjust any numeric setting | Drag a slider, or click its "-" or "+" button | The yellow number next to the slider updates immediately. The fine buttons move the value by exactly 1 and clamp at the minimum and maximum |
| Choose a weapon | Pick from a "Type:" or "Material:" dropdown | The pale blue stats line under that weapon section updates immediately |
| Toggle one armour piece | Click a checkbox in the armour grid | That layer is added to or removed from that body part |
| Toggle a whole layer | Click "All On" or "All Off" on a bulk row | Every checkbox in that layer column is set or cleared, and every checkbox visibly updates |
| Scroll a column | Mouse wheel or drag inside the player or monster column | The column scrolls vertically. The fight settings column and the button bar do not move |
| Start the fight | Click "FIGHT!" | The arena is built from the settings and the dungeon game screen opens in arena mode |
| Leave | Click "Back" | The main menu opens. Nothing is saved |

## 5. Dynamic content and states

The "Character:" dropdown is the only part of the screen that loads asynchronously. The
screen is drawn first and the dropdown is filled once the roster has been read from
storage, so for a moment after opening it is empty. Once loaded it is refiltered every time
the player species changes and refreshed after "Create" succeeds.

The weapon list is data driven from the weapon catalogue, so adding a weapon to the
catalogue adds it to both "Type:" dropdowns. Species, materials, tiers, weapon modes and
seed modes are all fixed lists defined by the screen.

The two weapon stats lines are recomputed on every weapon type or material change by
building a throwaway weapon and reading its derived statistics.

The seed is randomised each time the screen is constructed, which includes every return
from the result overlay. Nothing else on the screen is remembered between visits: every
slider, dropdown and checkbox returns to the defaults listed above.

The armour grid checkboxes and the underlying selections are kept in step, so a bulk "All
On" updates all forty eight visible checkboxes in that column immediately.

## 6. Validation, errors and empty states

The only blocked action is "FIGHT!" with no roster character selected. The button appears
active, the click is swallowed, the screen does not change, and the reason is written only
to the developer log. This is the state a new player is in the first time they open the
screen, because the "Character:" dropdown will read "(none)" until a character exists.

If the roster fails to load, the dropdown stays empty and the failure is logged rather than
shown.

If a weapon cannot be built from the chosen type and material the stats line reads
"(unknown weapon)". If the statistics cannot be computed it reads "(stats unavailable)".

Setting the monster "Count:" to 0 is allowed and produces an arena with no opponents.

No other input is validated. Every slider is clamped by its own minimum and maximum, so out
of range values cannot be entered.

## 7. Gaps and inconsistencies

- There is no iterations control. The screen runs exactly one fight per "FIGHT!" press; the
  repeated run count belongs to the separate combat test tool, not to this screen.
- The monster column has no effect on the fight. Species, tier, speed, strength, dexterity,
  blood volume, stamina, health regeneration, weapon mode, weapon type, weapon material and
  the entire monster armour grid are collected and passed along, but the arena spawns its
  opponents through the ordinary dungeon monster spawner. Only "Count:" reaches the fight,
  and only as a spawn budget.
- The player weapon and armour selections have the same problem. The chosen roster character
  fights with whatever it already owns; the player column's weapon type, weapon material,
  armour materials and armour grid are not applied to it.
- Because of the two points above, the player stat sliders ("Strength:", "Dexterity:",
  "Blood Vol:", "Stamina:") only matter when they are used through the "Create" button to
  build a new roster character.
- "Seed Mode:" has no effect. The seed is never incremented between fights; instead a brand
  new random seed is generated every time the screen is rebuilt, so even "Reuse" does not
  reuse anything once the player has returned from a fight.
- Because the seed is randomised on every entry, the same fight cannot be repeated. There is
  no way to type an exact seed either - the seed can only be dragged or stepped on a slider
  from 0 to 99999.
- The player and monster armour grids are labelled "Finger L" and "Finger R" and offer cloth,
  leather and metal layers on fingers, which is unlikely to be meaningful armour content.
- "Cloth Mat:" and "Leather Mat:" are dropdowns with exactly one entry each, so they look
  like choices but are not.
- Material identifiers are shown raw, for example "mat_blacksteel", instead of readable
  names, in all five material dropdowns on both columns.
- The "Create" button only appears if the interface art loaded successfully; if it did not,
  a player with an empty roster has no way to create a fighter from this screen at all.
- Nothing on the screen is persisted. A carefully built armour and stat configuration is lost
  the moment the player leaves or finishes a fight.
