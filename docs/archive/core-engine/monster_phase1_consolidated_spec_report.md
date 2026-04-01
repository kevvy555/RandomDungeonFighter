# Consolidated Monster Phase 1 Specification Report

## 1. Document Purpose

### 1.1 Objective
This document consolidates the original Monster Phase 1 specification and all clarified implementation decisions that were agreed before implementation began.

### 1.2 Intended Use
This report is intended to be used as a cross-reference document to compare the agreed specification against what was actually implemented.

### 1.3 Basis of This Report
- The original Monster Phase 1 specification is treated as the baseline.
- Clarifications agreed during the follow-up question and answer rounds are integrated into the relevant sections below.
- Where clarification changed or expanded the original intent, the clarified agreement takes precedence for implementation comparison purposes.

## 2. Consolidated Phase 1 Monster Specification

### 2.1 Phase 1 Goal
The goal of Phase 1 is to get monsters into the game, doing basic things, so the player can attack them and have an interesting fight.

### 2.2 Monster Creation
#### 2.2.1 Shared Character Model
- Monsters will use the same `Character` class as the player.
- Monster-specific functionality must be decoupled from player functionality.
- The `Character` model will include a discriminator to distinguish player and monster usage, using a `CharacterKind` style flag or enum.

#### 2.2.2 Shared Character Resources
- Monsters will use `StaminaCurrent`, `StaminaMax`, `LifeforceCurrent`, `LifeforceMax`, and `Essence`.
- `Lifeforce` is a magic resource only and is not health.
- This applies equally to monsters and players.

#### 2.2.3 Inventory and Equipment
- For Phase 1, monsters need equipment for their weapon.
- For Phase 1, monsters do not need an inventory.

### 2.3 Shared Health, Death and Damage Foundations
#### 2.3.1 Death Rule
- For Phase 1, `Health <= 0` means dead.
- Death sets `IsActive = false`.
- This is a temporary simplified death model only.
- A more realistic future death model may later use organ failure, blood loss, or similar systems.

#### 2.3.2 Player Health
- Player health is rolled at character creation.
- Player health range is random between 50 and 150.
- Player health regenerates very slowly at 1 HP per second.

#### 2.3.3 Monster Health
- Monster health is generated the same way as player health.
- Monster health range is random between 50 and 150.
- Monster health contributes to monster placement cost.

#### 2.3.4 Surface Hardness and Flesh Material
- Characters and monsters are treated as being made from a `Flesh` material.
- `Flesh` must be added as a full `MaterialDef` now, not as a stub.
- Character and monster surface hardness is derived from the `Flesh` material rather than from Strength.
- The suggested `Flesh` structural strength range of approximately `0.05–0.15` was accepted.

#### 2.3.5 Meat Material
- Destroyed corpse material yields `Meat`.
- `Meat` must be added as a full `MaterialDef`.
- `Meat` is processable.
- `Meat` will eventually support a cooked meat recipe.
- `Meat` has no special properties beyond that for Phase 1.

### 2.4 Combat Pipeline and Damage Architecture
#### 2.4.1 Shared Combat Logic
- The same combat logic must be used for player attacking monster and monster attacking player.
- Characters and monsters are both just characters and should not use separate damage systems.

#### 2.4.2 Orchestrator Generalisation
- The current mining swing pipeline is to be generalized for all target types.
- The straight rename from `Mining*` to `Combat*` or `Swing*` is accepted.
- This includes the orchestrator, request/result types, and related services.
- The logic remains the same, but the naming becomes target-agnostic.

#### 2.4.3 Damage Resolution
- Damage is derived using the target material resistance, the same way as mining.
- For flesh targets, damage is derived from the flesh or meat material.
- Overall `Health` is still used as the HP pool for Phase 1.
- `EffectiveDamage` is applied via `IDamageable.ApplyDamage()`.

#### 2.4.4 Armour Future Hook
- Armour is a future concept.
- The intended future model is that hits can land on armour instead of flesh, with the armour taking damage.
- No special armour implementation is required in Phase 1 beyond keeping the architecture compatible with this direction.

### 2.5 Generation
#### 2.5.1 Base Stats
- Monsters will be generated the same as players but with very low statistics.
- Initial base stat range is `1–5`.
- Monster stats scale with dungeon level.
- This scaling should not be too aggressive initially.
- The stat range and scaling must be configurable.

#### 2.5.2 Monster Species
- Phase 1 contains one monster species only: `Orc`.
- The architecture must support easily adding more species later.

#### 2.5.3 Weapon Generation
- Monsters will spawn with a very simple weapon.
- Weapons are randomly generated from the current Structural, Finishing, and Augment parts.
- Weapon generation must be configurable.
- Weapon composition rules are:
  - Minimum: 1 Structural part only.
  - Middle: 1 Structural part and 1 Finishing part.
  - Maximum: 1 Structural, 1 Finishing, and 1 Augment part.
- Weapon material selection uses the allowed material list.
- Weapon quality is random.

### 2.6 Placement Budget
#### 2.6.1 Dungeon Level Definition
- “Dungeon level” means the depth floor index within a dungeon.
- The first level is the easiest.
- The deepest levels are the hardest.

#### 2.6.2 Budget Curve
- Each dungeon level receives a monster placement budget.
- Deeper dungeon levels have higher budgets.
- The initial budget rule is:
  - Minimum budget = dungeon level.
  - Maximum budget = dungeon level × 2–3.
- Budget values must be configurable.
- Maximum budget cap is 1000.

### 2.7 Monster Cost
- Monster cost is used to place monsters within the budget.
- Monster cost is calculated from:
  - Sum of base stats.
  - AttackPower.
  - Speed.
  - Health.
- Up to 10% budget overshoot is allowed.

### 2.8 Placement in the Dungeon
#### 2.8.1 Spawn Timing and Persistence
- Monsters are generated when the player first enters a dungeon level.
- Monsters persist forever once spawned.
- Monsters do not respawn.

#### 2.8.2 Spawn Density
- Rooms: random `0–10` monsters.
- Corridors: random `0–3` monsters.
- Corridor density applies per entire corridor between two junctions.
- Random allocations should be worked out first and then filled using the available budget as well as possible.

#### 2.8.3 Level Exit Behaviour
- If the player leaves the dungeon level, monsters freeze and stop processing logic.
- When the player returns to the dungeon level, monsters resume processing logic.

### 2.9 Dungeon Room and Region Ownership
- Each monster knows its origin room.
- Monsters assigned to corridors do not track an origin corridor.
- Monsters are assigned to a dungeon level.
- Monsters must stay within their dungeon level.
- Monsters must treat stairs as impassable.

### 2.10 Active, Reduced and Frozen Simulation
#### 2.10.1 Simulation Tiers
- Full simulation applies within 20 tiles.
- Reduced simulation applies within 30 tiles.
- Frozen simulation applies beyond 30 tiles.
- These thresholds must be configurable.

#### 2.10.2 Activated Monster Rule
- Once a monster has been activated, it stays in full simulation until it dies or the hero leaves the level.

#### 2.10.3 Reduced Simulation Set
Reduced simulation runs only the following:
1. Skip invalid entities.
2. Refresh timers and cooldowns.
3. Simplified perception update.
4. State transition and decision making.
5. Navigation target selection.
6. Low-frequency pathfinding and repath.
7. Simplified movement steering and locomotion command.
8. Persistence snapshot and dirty marking.

#### 2.10.4 Systems Explicitly Not Run in Reduced Simulation
- Combat range and facing check.
- Action execution.
- Resolve results.
- Animation state update.

### 2.11 Detection and Awareness
#### 2.11.1 Facing
- Monsters have facing direction.
- Facing uses 8 directions.

#### 2.11.2 Vision Arc and Range
- Vision arc is 120 degrees.
- Vision range is 20 tiles.
- Vision range must be configurable per monster.
- This visibility concept will also later support player sight limits and fog of war.

#### 2.11.3 Line of Sight
- Line of sight uses a Bresenham line check against solid tiles.
- Solid rock and equivalent solid tiles block line of sight.
- Corpse stacks 2–3 high block line of sight.
- A single corpse does not block line of sight.

#### 2.11.4 Additional Detection Hooks
The architecture must include the concept of these future detection sources even if they are not fully implemented now:
- Vision range.
- Field of view angle.
- Line-of-sight blockers.
- Last seen position.
- Detection refresh rate.

### 2.12 Memory of the Player
- If a monster sees the hero, it stores `lastKnownPlayerPosition`.
- When line of sight is lost, the monster moves to that point and searches before giving up.
- During leashing and search behaviour, monsters search in the direction they last saw the player travelling.

### 2.13 Pathfinding
- Pathfinding uses A* on the tile grid.
- The pathfinder should live in `CoreGameEngine` as shared infrastructure.
- Maximum path length or search cap should exist and be configurable.
- Repathing when blocked must support:
  - Stuck timeout.
  - Fallback behaviour if no path exists.
  - Behaviour when the player is unreachable.

### 2.14 Non-Combat Behaviour and States
#### 2.14.1 Room and Corridor Behaviour
- Room behaviour is wander within the assigned room.
- Monsters stay in their rooms when wandering.
- Corridor behaviour is wandering through corridors, with occasional turn-back behaviour.
- Monsters do not wander to a new dungeon level.

#### 2.14.2 Explicit Monster States
The architecture must include these explicit monster states:
- Idle.
- Wander.
- Investigate.
- Chase.
- Attack.
- Search.
- Return.
- Dead.

#### 2.14.3 State Restoration
- Save and load must restore the exact state.
- `Investigate` is future-facing and kept for later functionality.

### 2.15 Behaviour When in Combat
#### 2.15.1 Targeting and Engagement
- If the monster sees the player, it moves to attack.
- Combat uses the same attack swing and damage logic as the player.
- Character-to-monster and monster-to-player combat must both work through the shared combat pipeline.

#### 2.15.2 Attack Range and Positioning
- Monsters must get right next to the player to attack.
- Attack range uses coordinate distance and must be adjacent.
- Monsters should be close without clipping.
- If the player is surrounded, other monsters hold off.
- Monsters can get very close to each other when attacking.

#### 2.15.3 Ally Blocking Rule
- A monster must not attack if an ally monster is in the way.
- This applies even if the monster has a large enough ranged weapon.

#### 2.15.4 Stamina-Based Combat Behaviour
- Monsters keep attacking while stamina is not too low.
- If stamina gets low, they back off.
- They re-engage when stamina has recovered enough.

#### 2.15.5 Corpse Interference in Combat
- If corpses are in the way and the monster cannot get to the player, it first tries to jump over.
- If jumping does not work, it moves around the corpse.

### 2.16 Leashing
- Monsters chase until they have not seen the hero for 10 seconds.
- After losing the hero, they search for 20 seconds in the direction last seen.
- If they still cannot find the player:
  - If the monster has an origin room, it returns there.
  - If the monster started in a corridor, it returns to wander mode.

### 2.17 Corpses
#### 2.17.1 Corpse Collision and Traversal
- One corpse high is jumpable for the player.
- Two to three corpses high is impassable.
- A single corpse requires the player to jump over it.

#### 2.17.2 Corpse Line of Sight
- A single corpse does not block line of sight.
- Corpse stacks two to three high do block line of sight.

#### 2.17.3 Corpse Stacking
- Corpses can stack.
- Maximum stable stack is three high.
- When a fourth corpse piles up, it starts large on top and then slides off until it hits the floor.
- The sliding corpse can slide onto another corpse and stack there.
- Corpse sprite size should increase visually as the stack height increases.

#### 2.17.4 Corpse Processing and Destruction
- When a monster dies it is removed from the intelligence processing loop.
- The corpse remains attackable.
- The player can attack the corpse like a wall.
- Corpse durability must be tracked until the corpse expires.
- Blood marks on the corpse increase as it is attacked.
- When the corpse is destroyed, it yields `Meat`.

#### 2.17.5 Corpse Entity Model
- Corpses should be treated architecturally as a lightweight `WorldEntity`.
- `WorldEntity` should have:
  - Position.
  - `IDamageable` implementation.
  - `WorldEntityKind` enum, with `Corpse` required now.
  - Item containment support.
  - Material-based destruction yield.
- This provides future grounding for furniture-style entities such as chests and tables.

### 2.18 Death and Rewards
- Any weapons or items a monster has when it dies are dropped on the floor.
- The full weapon drops if it is still intact.
- Dead monsters persist forever and are displayed on the floor with a dead graphic.
- No corpse cleanup or rotting system is included in Phase 1.

### 2.19 Monster Update Order and Guidelines
#### 2.19.1 Full Simulation Order
1. Skip invalid entities.
2. Refresh timers and cooldowns.
3. Perception update.
4. State transition and decision making.
5. Navigation target selection.
6. Pathfinding and repath.
7. Movement steering and locomotion command.
8. Combat range and facing check.
9. Action execution.
10. Resolve results.
11. Animation state update.
12. Persistence snapshot and dirty marking.

#### 2.19.2 Update Step Meanings
- Skip invalid entities: dead, disabled, unloaded, or inactive monsters early exit.
- Refresh timers and cooldowns: attack cooldowns, reaction timers, leash timers, state timers, and repath timers are updated first.
- Perception update: determine whether the monster can currently see the player and update awareness data.
- State transition and decision making: run the AI state machine.
- Navigation target selection: choose the desired destination based on state.
- Pathfinding and repath: build or refresh route when needed.
- Movement steering and locomotion command: convert route into character movement commands.
- Combat range and facing check: confirm valid attack position and readiness.
- Action execution: issue attack or other action through the shared character action model.
- Resolve results: apply damage, death, hit reactions, aggro changes, and drop triggers.
- Animation state update: animation reflects the chosen state and action and does not drive the logic.
- Persistence snapshot and dirty marking: record state changes for save systems.

#### 2.19.3 Update Rate
- Monster update rate is 10 times per second.
- This value must be configurable.

### 2.20 Persistence and Save State
#### 2.20.1 Save Container
- Monster persistence is stored in `CelestialBodyStateDto`.
- Monsters are bound to a specific celestial body dungeon.

#### 2.20.2 Save Contents
- Every monster is stored explicitly.
- Monster position is stored.
- If the game is saved during combat, monster combat state and pathing-related state are stored.
- The exact AI state is stored.

#### 2.20.3 Repath on Load
- Active paths do not need to be restored exactly.
- Monsters can repath on load.

#### 2.20.4 Unexplored Level Generation
- The random seed should still be stored for generating monsters in levels not yet explored.

### 2.21 Architecture and Code Location
- Monster logic lives in `CoreGameEngine/Monsters/`.
- `Character.cs` remains the shared character model with a `CharacterKind` discriminator.
- `DungeonGameScene.cs` is responsible for rendering and sprite display only.
- Pathfinding lives in shared core infrastructure.

### 2.22 Rendering, Movement and Animation
#### 2.22.1 Rendering Approach
- Monsters render the same way as the player.
- Monsters use the same full animation system as the player.
- Monsters use the same movement system as the player.
- This includes smooth tile-to-tile movement, smooth turning, sidestepping, walk cycle support, facing, and weapon attachment.

#### 2.22.2 Monster Body Assets
- Orcs use the same body-part style asset model as the player.
- Orc sprites are body parts that should plug straight into the existing player-style animation logic.
- Phase 1 species is Orc only.

#### 2.22.3 Dead Sprites
- `DeadOrc.png` and `DeadHuman.png` are single-sprite corpse textures for now.
- Multi-part corpse rendering is future work and is not required in Phase 1.

### 2.23 Player Death Presentation
- Player death transitions to a new Nez scene.
- The scene starts black.
- “Game Over” text begins tiny in the middle of the screen.
- The text scales up until it is massive.
- Timing is approximately 4 seconds growth plus 1 second hold.
- The text is blood red.
- The game then cuts to the main menu.

## 3. Asset and Content References Agreed for Phase 1

### 3.1 Orc Assets
- `RandomDungeonFighter.GraphicsEngine/Content/Images/Monsters/Orc`
- This folder contains the Orc body parts used by the shared animation system.
- `RandomDungeonFighter.GraphicsEngine/Content/Images/Monsters/Orc/DeadOrc.png`

### 3.2 Human Death Asset
- `RandomDungeonFighter.GraphicsEngine/Content/Images/Characters/DeadHuman.png`

## 4. Summary of Implementation-Critical Agreed Additions Beyond the Baseline
- Add `CharacterKind` support.
- Add full `Flesh` and `Meat` material definitions.
- Generalize mining swing logic into shared combat and swing logic.
- Introduce shared health and death handling for both player and monsters.
- Introduce `WorldEntity` as a lightweight placed object base, with corpse support now.
- Store monsters in `CelestialBodyStateDto`.
- Use Orc as the only initial monster species, but keep the architecture extensible.
- Use the same renderer, movement and animation systems for monsters as for the player.
