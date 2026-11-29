# Random Dungeon Fighter - Game Design Specification

This folder is the functional specification for Random Dungeon Fighter. It describes
**what the game does** from a player and designer point of view. It is derived from the
current behaviour of the shipping code, not from earlier design intent, so where a system
is declared but not yet active that is called out explicitly.

Technical structure (projects, classes, services, file layouts) is deliberately out of
scope here. For architecture see `Documentation/Architecture`.

## How to read this set

- **Game Overview** is the one page summary. Read it first.
- **Features/** contains one document per major feature. Each document is divided into
  sub sections, one per sub feature, covering the rules, the numbers, the player facing
  feedback and the known gaps.
- **Screens/** contains one document per user interface screen. Each document lists the
  exact on screen elements, every user action, navigation in and out, and the validation
  and empty states.

## Index

### Overview

- [Game Overview](Game%20Overview.md)

### Features

| # | Document | Covers |
|---|---|---|
| 01 | [Combat System](Features/01%20-%20Combat%20System.md) | Swings, hit resolution, the damage pipeline, armour, severance, feedback |
| 02 | [Creature Anatomy and Injury](Features/02%20-%20Creature%20Anatomy%20and%20Injury.md) | Body parts, wounds, bleeding, organs, death, disability effects |
| 03 | [Character Creation and Attributes](Features/03%20-%20Character%20Creation%20and%20Attributes.md) | Creation choices, attributes, starting kit, roster, progression |
| 04 | [Species and Bestiary](Features/04%20-%20Species%20and%20Bestiary.md) | Every species, their bodies, stats, organs and combat profiles |
| 05 | [Monster AI and Encounters](Features/05%20-%20Monster%20AI%20and%20Encounters.md) | AI states, perception, spawning, budget, bosses, naming |
| 06 | [Items and Item Composition](Features/06%20-%20Items%20and%20Item%20Composition.md) | Parts, item graphs, derived stats, condition, durability, breakage |
| 07 | [Materials](Features/07%20-%20Materials.md) | Material properties, the full material catalogue, quality effects |
| 08 | [Equipment, Armour and Inventory](Features/08%20-%20Equipment%2C%20Armour%20and%20Inventory.md) | Wear slots, layering, coverage, containers, encumbrance, pickup |
| 09 | [Item Magic and Structural Integrity](Features/09%20-%20Item%20Magic%20and%20Structural%20Integrity.md) | Lifeforce, magical reinforcement, instability, collapse, effects |
| 10 | [Crafting and Assembly](Features/10%20-%20Crafting%20and%20Assembly.md) | Part fabrication, the assembly canvas rules, templates, weapon catalogue |
| 11 | [Material Processing](Features/11%20-%20Material%20Processing.md) | Process types, heat and force windows, magic augmentation, recipes |
| 12 | [Mining and Resource Gathering](Features/12%20-%20Mining%20and%20Resource%20Gathering.md) | Digging, voxel HP, yields, purity, chunk handling, tool wear |
| 13 | [World Structure and Dungeon Generation](Features/13%20-%20World%20Structure%20and%20Dungeon%20Generation.md) | Planets, depth bands, the generation algorithm, every parameter |
| 14 | [Doors, Keys and Locks](Features/14%20-%20Doors%2C%20Keys%20and%20Locks.md) | Door states, swing rules, materials by depth, locks and key placement |
| 15 | [Objectives, Rewards and Dungeon Progression](Features/15%20-%20Objectives%2C%20Rewards%20and%20Dungeon%20Progression.md) | Themes, room roles, the kill boss objective, refined metal rewards |
| 16 | [Navigation, Perception and Collision](Features/16%20-%20Navigation%2C%20Perception%20and%20Collision.md) | Pathfinding, line of sight, vision cones, corpse blocking, pushing |
| 17 | [Player Movement and Stamina](Features/17%20-%20Player%20Movement%20and%20Stamina.md) | Walking, running, jumping, facing, stamina zones, exhaustion debt |
| 18 | [Game Flow, Session and Run End](Features/18%20-%20Game%20Flow%2C%20Session%20and%20Run%20End.md) | Screen flow, run modes, traversal modes, game clock, run end policies |
| 19 | [Save, Load and Settings](Features/19%20-%20Save%2C%20Load%20and%20Settings.md) | What is saved, save slots, continue, every setting and its default |
| 20 | [Controls and Input](Features/20%20-%20Controls%20and%20Input.md) | Full key binding table, mouse behaviour, hotkey conflicts |
| 21 | [Presentation, Animation and Visual Feedback](Features/21%20-%20Presentation%2C%20Animation%20and%20Visual%20Feedback.md) | Animation set, gore, particles, camera, tiles, floating text |
| 22 | [Audio](Features/22%20-%20Audio.md) | Sound events, triggers, attenuation, the asset set, music status |
| 23 | [Arena and Combat Testing](Features/23%20-%20Arena%20and%20Combat%20Testing.md) | In game arena, headless simulation, scenarios, reports, presets |
| 24 | [Multiplayer](Features/24%20-%20Multiplayer.md) | Lobby, hosting, joining, what is synchronised, current limits |
| 25 | [Developer and Debug Tools](Features/25%20-%20Developer%20and%20Debug%20Tools.md) | Render modes, debug panel, limb inspector, logging |

### Screens

| # | Document |
|---|---|
| 00 | [Shared Screen Framework](Screens/00%20-%20Shared%20Screen%20Framework.md) |
| 01 | [Main Menu](Screens/01%20-%20Main%20Menu.md) |
| 02 | [Character Creation and Selection](Screens/02%20-%20Character%20Creation%20and%20Selection.md) |
| 03 | [Universe and Dungeon Generation](Screens/03%20-%20Universe%20and%20Dungeon%20Generation.md) |
| 04 | [Dungeon Game Screen](Screens/04%20-%20Dungeon%20Game%20Screen.md) |
| 05 | [Inventory Panel](Screens/05%20-%20Inventory%20Panel.md) |
| 06 | [Inspect Overlay](Screens/06%20-%20Inspect%20Overlay.md) |
| 07 | [Pickup Popup](Screens/07%20-%20Pickup%20Popup.md) |
| 08 | [Pause and Save](Screens/08%20-%20Pause%20and%20Save.md) |
| 09 | [Game Over](Screens/09%20-%20Game%20Over.md) |
| 10 | [Crafting Workshop Hub](Screens/10%20-%20Crafting%20Workshop%20Hub.md) |
| 11 | [Assembly Canvas](Screens/11%20-%20Assembly%20Canvas.md) |
| 12 | [Part Library](Screens/12%20-%20Part%20Library.md) |
| 13 | [Part Authoring](Screens/13%20-%20Part%20Authoring.md) |
| 14 | [Template Browser](Screens/14%20-%20Template%20Browser.md) |
| 15 | [Material Processing](Screens/15%20-%20Material%20Processing.md) |
| 16 | [Forge](Screens/16%20-%20Forge.md) |
| 17 | [Arena Setup](Screens/17%20-%20Arena%20Setup.md) |
| 18 | [Arena Result Overlay](Screens/18%20-%20Arena%20Result%20Overlay.md) |
| 19 | [Settings](Screens/19%20-%20Settings.md) |
| 20 | [Multiplayer Lobby](Screens/20%20-%20Multiplayer%20Lobby.md) |
| 21 | [Control Testing Menu](Screens/21%20-%20Control%20Testing%20Menu.md) |
| 22 | [Button Testing](Screens/22%20-%20Button%20Testing.md) |
| 23 | [Select Box Testing](Screens/23%20-%20Select%20Box%20Testing.md) |
| 24 | [Particle Graphics Tester](Screens/24%20-%20Particle%20Graphics%20Tester.md) |
| 25 | [Combat Test Tool - Shell](Screens/25%20-%20Combat%20Test%20Tool%20-%20Shell.md) |
| 26 | [Combat Test Tool - Scenario Page](Screens/26%20-%20Combat%20Test%20Tool%20-%20Scenario%20Page.md) |
| 27 | [Combat Test Tool - Run Page](Screens/27%20-%20Combat%20Test%20Tool%20-%20Run%20Page.md) |
| 28 | [Combat Test Tool - Results Page](Screens/28%20-%20Combat%20Test%20Tool%20-%20Results%20Page.md) |
| 29 | [Combat Test Tool - Reports Page](Screens/29%20-%20Combat%20Test%20Tool%20-%20Reports%20Page.md) |

## Conventions used in these documents

- **Tiles** are the world unit. One tile is 0.5 metres. One voxel is 0.125 cubic metres.
- **Litres per second** is the unit for bleeding.
- **MQ** is Material Quality (0-100 on parts). **AQ** is Assembly Quality (0-100 on parts).
- A **Gaps and inconsistencies** section at the end of every document lists things that are
  declared in the game but have no active behaviour, plus data inconsistencies a designer
  should resolve before balancing against the numbers quoted.
- Section 7 of the Game Overview collects the gaps that affect planning across the whole
  game, and section 8 collects the data conflicts. Read both before treating any number in
  these documents as a balance target.
