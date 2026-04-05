# MVP Requirements — Dungeon Objective Baseline

## 1. Purpose

The game shall support a minimum viable end-to-end dungeon objective loop so that a player can enter a dungeon, understand the dungeon’s goal, complete that goal, and receive clear completion feedback.

This MVP shall establish the baseline architecture for future expansion into additional themes, room types, objective types, world objects, rewards, and dungeon progression systems.

---

## 2. MVP Goal

The MVP shall deliver a single complete playable scenario with the following outcome:

- A dungeon has an identity.
- A dungeon has a clear objective.
- At least one room has special meaning.
- A boss exists as the target of the objective.
- The player can complete the objective by gameplay actions already supported by the game.
- The game recognises completion and communicates it to the player.

---

## 3. MVP Scope

### 3.1 In Scope

The MVP shall include:

- Dungeon theme assignment
- Dungeon difficulty assignment
- Room role assignment
- A single objective type
- A boss-tier monster
- Objective state tracking
- Player-facing objective display
- Dungeon completion feedback
- A simple reward or completion outcome

### 3.2 Out of Scope

The MVP shall not require:

- Multiple themes
- Multiple objective types
- Room furniture population
- Containers or treasure chests
- Full loot table systems
- Puzzle systems
- Failure states beyond normal player death
- Escape/extraction gameplay after completion
- Theme-specific art or tile set changes
- Unique boss AI beyond stat/tier distinction
- Quest givers or overworld mission sourcing

---

## 4. Functional Requirements by Phase

# Phase 1 — Dungeon Identity Requirements

## 4.1 Dungeon Theme

Each generated dungeon shall have exactly one theme assigned to it.

For MVP, the system shall support one dungeon theme:

- Orc Lair

The dungeon theme shall be available to gameplay systems for:

- objective generation
- room role assignment
- monster spawning
- HUD display

## 4.2 Dungeon Difficulty

Each generated dungeon shall have a dungeon-level difficulty value assigned to it.

This difficulty shall be separate from level depth and shall represent the overall difficulty of the dungeon.
However a dungeon with a higher depth may have a higher difficulty value, but this is not guaranteed. 
The difficulty value may be influenced by other factors such as theme, random variation.

The difficulty value shall be available to gameplay systems for:

- monster spawning
- boss scaling
- HUD display
- future reward scaling

## 4.3 Dungeon Scenario Identity

Each generated dungeon shall have a gameplay scenario identity that exists separately from geometric generation data.

This scenario identity shall be capable of storing:

- theme
- difficulty
- room role assignments
- active objective
- completion state

### Phase 1 Success Criteria

- A generated dungeon can report its theme.
- A generated dungeon can report its difficulty.
- A generated dungeon can hold scenario data independently of room geometry.

# Phase 2 — Room Meaning Requirements

## 4.4 Room Role Assignment

The game shall assign a gameplay role to generated rooms after geometric generation is complete.

For MVP, the system shall support the following room roles:

- Standard
- Boss

## 4.6 Boss Room Requirement

Each dungeon shall contain exactly one boss room.

The boss room shall be identifiable by gameplay systems and objective systems.


## 4.7 Standard Room Requirement

All rooms that are not assigned as Entrance or Boss shall default to Standard.

## 4.8 Room Identity

Each room shall have a stable identity that can be referenced by scenario, spawning, and objective systems.

### Phase 2 Success Criteria

- Every room has a role.
- Exactly one room is marked as Boss.
- The boss room can be referenced as the objective location.

# Phase 3 — Objective Requirements

## 4.9 Objective System

The game shall support an active dungeon objective for each dungeon scenario.

For MVP, the system shall support one objective type:

- Kill Boss

## 4.10 Objective State

Each dungeon objective shall track its current state.

For MVP, the system shall support at minimum:

- Not Started
- In Progress
- Completed

## 4.11 Objective Targeting

The active objective shall reference the boss room as its target location.

The active objective shall also be capable of referencing the specific boss monster that must be defeated.

## 4.12 Objective Display Text

The active objective shall expose player-facing text describing the goal.

For MVP, this text shall clearly communicate the kill-boss objective in theme-appropriate form, such as:

- Kill the Orc Chieftain


## 4.13 One Active Objective

Each dungeon shall have exactly one primary active objective in MVP.

### Phase 3 Success Criteria

- A dungeon can expose an active objective.
- The objective has a visible state.
- The objective text is suitable for HUD display.
- The objective links to the boss room and later to the spawned boss monster.

# Phase 4 — Boss Target Requirements

## 4.14 Monster Tier Support

The game shall support a monster tier concept distinct from ordinary monster spawning.

For MVP, the system shall support:

- Normal
- Boss

4.15.1 Bosses will always have a uniquely generated orc type name with three parts.
4.15.2 Any monster in a dungeon should be given a unique name with just 1 part.

## 4.15 Boss Spawn Requirement

The boss room shall contain exactly one boss-tier monster.

## 4.16 Boss Objective Link

The boss-tier monster spawned for the boss room shall be linked to the active dungeon objective as the required kill target.

## 4.17 Boss Distinction Requirement

The boss-tier monster shall be meaningfully distinguishable from normal monsters.

For MVP, this distinction shall require:

- boss-tier classification
- stronger combat capability than normal monsters
- unique or clearly differentiated display name
- Is physically larger than normal monsters by at least 25%

## 4.18 Non-Boss Room Spawning

Rooms that are not boss rooms shall not spawn the boss-target monster for the active objective.

### Phase 4 Success Criteria

- The boss room always contains a boss-tier monster.
- The active objective points to that boss.
- The boss is clearly stronger or more important than normal monsters.

# Phase 5 — Objective Completion Requirements

## 4.19 Completion Trigger

The dungeon objective shall complete when the linked boss monster is defeated.

## 4.20 Completion State Update

When the boss monster is defeated:

- the objective state shall change from In Progress to Completed
- the dungeon scenario shall be marked as completed

## 4.21 Completion Feedback

When the objective completes, the game shall notify the player with clear completion feedback.

This feedback will be in the form of text "Dungeon Completed!" in the middle of the screen in large green font for 5 seconds and then fade away.

## 4.22 Single Completion

The dungeon objective shall only be completed once.

Further monster deaths or repeated checks shall not re-trigger completion effects.

## 4.23 Completion Persistence in Session

Once completed, the dungeon objective shall remain completed for the current gameplay session.

There will be a objective for every dungeon that is generated in the dungeongeneration scene
For MVP the objective will always be to kill the orc boss for each dungeon
The completion of the objective must be tracked per dungeon, so that if the player enters multiple dungeons in one session, the completion of one dungeon does not affect the completion state of another dungeon.


### Phase 5 Success Criteria

- Killing the correct boss completes the dungeon.
- Completion happens only once.
- The player receives immediate confirmation.

# Phase 6 — Player Communication Requirements

## 4.24 HUD Dungeon Information

The HUD shall display dungeon-level identity information.

For MVP, this shall include:

- dungeon theme
- dungeon difficulty

## 4.25 HUD Objective Information

The HUD shall display the active primary objective.

For MVP, this shall include:

- objective text
- objective state

## 4.26 Completion Visibility

When the objective is completed, the HUD or equivalent player-facing UI shall reflect the completed state.

## 4.27 Clarity Requirement

The player shall be able to determine from the game UI:

- what kind of dungeon they are in
- what they need to do
- whether they have completed it

### Phase 6 Success Criteria

- The player can always see the current objective.
- The player can always see whether the objective is completed.
- The dungeon no longer feels goal-less.

The dungeon and objective HUD shall be displayed in a rectangle box at the top of the dungeon game screen with a transparent 50% black background and a green border outline.
It will have a title of Dungeon Info at the top of the box and then the objectives and dungeon info text below.



# Phase 7 — Reward Outcome Requirements

## 4.28 Completion Outcome

Completing the dungeon objective shall produce a reward.

The reward will be a random amount of ingots in KG from the materials availiable called ingots.
The amount of ingots rewarded will be determined by the difficulty of the dungeon, with higher difficulty dungeons yielding more ingots.
There will always be a random variation of both material types and weight in kg received.
The reward will be in the bosses material storage and as soon as the boss is killed the reward will drop onto the room floor, in the same place as the boss is.


## 4.29 Reward Separation

The completion reward shall be granted only when the dungeon objective enters the Completed state.

The completion reward shall not be granted as a result of entering the objective room, interacting with room contents, damaging the objective target, or performing unrelated actions within the objective area.

## 4.30 Future Expandability

The reward/completion outcome shall be structured so that future versions can expand it into:

- unlocking doors
- unlocking furniture

Which should be considered in the design but are not required for MVP.

4.30 Dungeon completion record

The hero shall have a list of completed dungeons that is updated when a dungeon is completed, stored against the character as a simple text.
The list will also store the date and time of completion for each dungeon, as well as the difficulty level of the completed dungeon.
The list will also the name and strength of the boss that was defeated in the completed dungeon.


### Phase 7 Success Criteria

- Completing the objective produces a recognisable gameplay outcome.
- The reward path is clearly tied to objective completion.

---

## 5. Data/Architecture Requirements

## 5.1 Separation of Geometry and Gameplay Meaning

Dungeon geometry data shall remain separate from gameplay meaning.

Room shape, size, and position shall not be relied on as the only representation of room purpose.

## 5.2 Scenario Layer Requirement

The game shall support a dungeon scenario layer that can represent:

- dungeon identity
- room roles
- active objective
- completion state

## 5.3 Stable References

Rooms and objective targets shall be stably referenceable during a dungeon run.

## 5.4 Expandability

The MVP architecture shall be capable of future extension to support:

- more themes
- more room roles
- more objective types
- themed objects and furniture
- loot tables
- fail states
- escape states
- multi-stage objectives

---

## 6. MVP Content Requirements

For MVP, the playable content baseline shall be limited to:

### 6.1 Themes

- Orc Lair only

### 6.2 Room Roles

- Standard
- Boss

### 6.3 Objective Types

- Kill Boss only

### 6.4 Monster Tiers

- Normal
- Boss

### 6.5 Completion Messaging

- In-progress state
- Completed state

This limited content set is intentional and is required to keep MVP scope controlled.

---

## 7. Acceptance Criteria

The MVP shall be considered complete when all of the following are true:

1. A dungeon is generated with a theme and difficulty.
2. Rooms are assigned gameplay roles.
3. Exactly one boss room exists.
4. A kill-boss objective is created for the dungeon.
5. A boss-tier monster spawns in the boss room.
6. The HUD shows the active objective and dungeon identity.
7. Defeating the boss completes the objective.
8. The game marks the dungeon as completed.
9. The player receives clear completion feedback.
10. A reward or completion outcome is granted.

---

## 8. Post-MVP Expansion Direction

The MVP requirements shall form the foundation for later requirements covering:

- additional dungeon themes
- richer room role sets
- themed room content
- boss variants
- retrieval objectives
- destroy-object objectives
- prisoners/rescue objectives
- treasure containers
- room furniture
- loot scaling
- extraction phases
- fail states
- dynamic dungeon reaction states
