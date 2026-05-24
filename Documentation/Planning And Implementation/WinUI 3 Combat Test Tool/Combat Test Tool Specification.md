# WinUI 3 Combat Test Tool Specification

Status: Draft specification

Date: 2026-05-24

Purpose of document: Define the product requirements for a standalone WinUI 3 combat test tool. This document is a specification only. It is not an implementation plan.

## Contents

- [1. Purpose](#section-1-purpose)
- [2. Source Basis And Current-System Findings](#section-2-source-basis-and-current-system-findings)
- [3. Product Goals](#section-3-product-goals)
- [4. Initial Scope](#section-4-initial-scope)
- [5. Architecture And Boundary Requirements](#section-5-architecture-and-boundary-requirements)
- [6. Combat Scenario Model](#section-6-combat-scenario-model)
- [7. Combatant Creation Requirements](#section-7-combatant-creation-requirements)
- [8. Weapon And Armour Requirements](#section-8-weapon-and-armour-requirements)
- [9. Simulation Execution Requirements](#section-9-simulation-execution-requirements)
- [10. Live Logging Requirements](#section-10-live-logging-requirements)
- [11. End-Of-Fight Results Requirements](#section-11-end-of-fight-results-requirements)
- [12. JSON Report Specification](#section-12-json-report-specification)
- [13. Recommended WinUI 3 Layout](#section-13-recommended-winui-3-layout)
- [14. Suggested Additional Requirements](#section-14-suggested-additional-requirements)
- [15. Out Of Scope For Initial Release](#section-15-out-of-scope-for-initial-release)
- [16. Acceptance Criteria](#section-16-acceptance-criteria)

<a id="section-1-purpose"></a>
<details>
<summary><strong>1. Purpose</strong></summary>

This tool shall be a new standalone WinUI 3 desktop project in the solution.

The tool shall exist to let developers and designers:
- create combat test scenarios outside the main game UI
- configure a player combatant and a monster combatant
- configure weapons and armour used by both sides
- run deterministic melee combat simulations
- inspect live and final combat outcomes
- store self-contained JSON reports for later analysis

The tool shall be intended for:
- combat balancing
- debugging combat regressions
- analysing weapon durability behaviour
- analysing armour wear and destruction
- analysing wounds, bleeding, and death outcomes
- comparing scenario outcomes across seeds and setup changes

The tool shall not be a replacement for the main gameplay client. It is a specialist testing and analysis application.

</details>

<a id="section-2-source-basis-and-current-system-findings"></a>
<details>
<summary><strong>2. Source Basis And Current-System Findings</strong></summary>

This specification is based on the currently implemented combat and setup surfaces in the solution.

Relevant current-system sources include:
- RandomDungeonFighter.CoreGameEngine/Combat/CreatureMeleeCombatService.cs
- RandomDungeonFighter.CoreGameEngine/Combat/CreatureMeleeCombatTypes.cs
- RandomDungeonFighter.CoreGameEngine/Combat/Motion/AttackMotionRunner.cs
- RandomDungeonFighter.CoreGameEngine/Creatures/CreatureFactory.cs
- RandomDungeonFighter.CoreGameEngine/Creatures/CreatureBlueprint.cs
- RandomDungeonFighter.CoreGameEngine/Arena/ArenaArmourConfig.cs
- RandomDungeonFighter.CoreGameEngine/Arena/CombatLogger.cs
- RandomDungeonFighter.CoreGameEngine/Arena/CombatLogEntry.cs
- RandomDungeonFighter.CoreGameEngine/Combat/CombatHitOutcome.cs
- RandomDungeonFighter.CoreGameEngine/Combat/Pipeline/DamageReport.cs
- RandomDungeonFighter.CoreGameEngine/Combat/Pipeline/ArmourResolutionService.cs
- RandomDungeonFighter.CoreGameEngine/Physical/Components/BodyPartComponent.cs
- RandomDungeonFighter.CoreGameEngine/Physical/Body/WoundService.cs
- RandomDungeonFighter.CoreGameEngine/Physical/Body/BleedService.cs
- RandomDungeonFighter.CoreGameEngine/Combat/DeathTimerService.cs
- RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Arena/ArenaSetupScene.cs
- RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Arena/ArenaSetupScenePolicy.cs

Validated findings that drive this specification:
- The current CoreGameEngine already supports synchronous melee resolution through dedicated player-to-monster and monster-to-player request and result models.
- The current game already has a useful arena setup concept that separates player setup, monster setup, and fight settings.
- The current arena JSON log captures high-level hit outcomes but does not preserve all data needed for deep analysis of armour durability progression and weapon wear progression.
- The current wound model stores wound counts on body parts rather than a complete persisted list of wound instances.
- Blood loss and death timers advance over elapsed simulation time, not only at strike resolution time.

These findings mean the combat test tool should reuse the current combat and creation surfaces where possible, but it must define a richer reporting model than the current arena logger.

</details>

<a id="section-3-product-goals"></a>
<details>
<summary><strong>3. Product Goals</strong></summary>

The tool shall provide a fast and repeatable way to test melee combat without launching the full game.

The tool shall make combat configuration explicit and visible before a run.

The tool shall make every round and every action inspectable.

The tool shall produce self-contained JSON reports that can be stored, reopened, and analysed later.

The tool shall reuse the existing core combat and creature creation models wherever those models already represent the required gameplay behaviour.

The tool shall avoid introducing a second combat ruleset inside the UI project.

</details>

<a id="section-4-initial-scope"></a>
<details>
<summary><strong>4. Initial Scope</strong></summary>

The initial release shall be scoped to one player character versus one monster.

The initial release shall be scoped to melee combat only.

The initial release shall support:
- creating a temporary player combatant
- creating a temporary monster combatant
- configuring weapons for both sides
- configuring armour for both sides
- configuring round count and attack mode
- executing a simulation
- displaying a live combat log
- displaying end-of-fight summaries
- exporting a JSON report
- reopening previously saved JSON reports inside the tool

The initial release shall assume a synthetic combat context rather than a full dungeon run.

The initial release shall favour stable and analyzable setup over full gameplay coverage.

</details>

<a id="section-5-architecture-and-boundary-requirements"></a>
<details>
<summary><strong>5. Architecture And Boundary Requirements</strong></summary>

The new WinUI 3 project shall sit at the presentation layer only.

The WinUI 3 project may depend on:
- RandomDungeonFighter.CoreGameEngine
- RandomDungeonFighter.DAL
- RandomDungeonFighter.Common

The WinUI 3 project shall not depend on:
- RandomDungeonFighter.GraphicsEngine
- Nez
- MonoGame-specific rendering orchestration

The tool shall use existing definition-driven data for species, materials, parts, and item generation inputs.

The tool shall not introduce long-lived hardcoded content maps that duplicate authoritative game data.

The tool shall keep simulation presets and report files separate from normal gameplay save data.

The tool may load existing roster characters as inputs, but it shall not mutate production saves by default.

The tool shall default to simulation-local data and ephemeral combat sessions.

</details>

<a id="section-6-combat-scenario-model"></a>
<details>
<summary><strong>6. Combat Scenario Model</strong></summary>

A combat scenario shall represent one configured fight definition.

Each scenario shall contain:
- scenario name
- optional notes
- seed
- maximum rounds
- attack mode
- stop condition
- player combatant definition
- monster combatant definition
- report export preferences
- time advancement settings

The supported attack modes shall be:
- Player attacks monster only
- Monster attacks player only
- Both attack each other

The scenario shall contain exactly two combatants in the initial release:
- one Character role on the player side
- one MonsterInstance role on the opposing side

The simulation shall run in a synthetic flat arena context with:
- fighters placed in immediate melee-valid range
- fighters facing each other
- no dungeon navigation
- no pathfinding requirement
- no doors
- no world clutter

The scenario model shall capture both an initial snapshot and a final snapshot for:
- combatants
- weapons
- armour
- body state
- blood state
- stamina state

The scenario model shall be saveable independently from report output so that the same setup can be rerun later.

</details>

<a id="section-7-combatant-creation-requirements"></a>
<details>
<summary><strong>7. Combatant Creation Requirements</strong></summary>

The player side shall support creating a temporary Character using the current blueprint-compatible data surface.

The monster side shall support creating a temporary MonsterInstance using the current blueprint-compatible data surface.

Player creation shall support at least:
- display name
- species
- strength
- dexterity
- intelligence
- stamina maximum
- stamina regeneration scale where relevant
- max blood volume override
- health regeneration where relevant

Monster creation shall support at least:
- display name or generated label
- species
- tier
- strength
- dexterity
- intelligence
- speed
- stamina maximum
- max blood volume override
- health regeneration
- other monster-specific combat fields needed by the current factory path

The tool shall show a derived summary for each combatant before simulation, including at minimum:
- blood volume
- stamina
- species
- weapon summary
- armour summary

The tool should allow the user to load an existing roster character as a player-side starting point.

The tool should allow the user to save and reload combatant presets without writing back to the live roster by default.

The tool shall use the current creature creation path rather than a separate duplicate combatant model.

</details>

<a id="section-8-weapon-and-armour-requirements"></a>
<details>
<summary><strong>8. Weapon And Armour Requirements</strong></summary>

Initial weapon setup shall be based on the current definition-driven weapon surface rather than a brand new freeform item editor.

Weapon setup shall support:
- selecting a weapon archetype
- selecting a weapon material
- assigning one weapon to the player side
- assigning one weapon to the monster side
- showing derived weapon preview values before simulation

The derived weapon preview should show at least:
- damage potential
- damage type
- reach
- attack speed factor
- mass

Initial armour setup shall be based on the current arena layered armour model.

Armour setup shall support:
- cloth layer enablement by body region
- leather layer enablement by body region
- metal layer enablement by body region
- separate material selection for cloth, leather, and metal tiers
- separate armour setup for player and monster

The armour setup shall provide a readable coverage summary before the fight starts.

The initial release shall not require full part-by-part item construction, joint editing, or full item workshop authoring.

That deeper item-authoring workflow may be considered for a later phase, but it is not required to satisfy the initial combat test tool objective.

</details>

<a id="section-9-simulation-execution-requirements"></a>
<details>
<summary><strong>9. Simulation Execution Requirements</strong></summary>

A round of combat shall mean one completed attack action equivalent to the player pressing attack and the attack being performed.

In Player attacks monster only mode:
- one player action shall execute per round

In Monster attacks player only mode:
- one monster action shall execute per round

In Both attack each other mode:
- the player action shall execute first
- the monster action shall execute second if the monster is still alive and still able to attack

If the second actor in a round is dead, incapacitated, or has no usable attack source, that second action shall be skipped and the skip reason shall be recorded.

The user shall be able to configure the maximum number of rounds before the run starts.

The simulation shall support both:
- single-step execution by round
- full-run execution to completion

Fight termination shall happen when the earliest applicable termination condition is reached:
- configured maximum rounds reached
- player dies
- monster dies
- both combatants die
- no further valid action can be resolved under the active stop policy
- user cancellation

The termination reason shall always be recorded in both the UI and the report.

The simulation shall advance simulation time after each completed action.

The default time advancement model should be attack-duration based so that bleed, death timers, and related time-driven outcomes can actually progress.

The tool should also allow an additional configurable inter-action delay for analysis cases where the user wants more realistic recovery spacing between attacks.

The simulation shall record all action outcomes, including:
- no target in range
- line of sight blocked
- pre-roll miss
- strike resolved with no contact
- landed with no damage
- damaged
- severed
- killed
- weapon broken
- actor unable to attack

The simulation shall not silently hide failed or skipped actions.

</details>

<a id="section-10-live-logging-requirements"></a>
<details>
<summary><strong>10. Live Logging Requirements</strong></summary>

The tool shall display a live chronological combat log while a run is executing.

The live log shall be grouped by round and action order.

Each log entry shall display at least:
- round number
- action order within round
- acting side
- defending side
- outcome type
- hit body part
- damage after armour
- wound severity
- penetration depth
- bleed rate change
- lethal flag

Selecting a log entry shall display deeper detail for that action, including where available:
- organs hit
- injury effects triggered
- death timers started
- weapon wear summary
- armour impact summary
- wound event summary
- before and after state for both combatants

The live logging surface shall support filtering by:
- round
- actor
- defender
- outcome
- wound severity
- lethal event
- severance event

The live simulation view shall also keep current status visible for both combatants, including at minimum:
- blood remaining
- current bleed rate
- stamina
- weapon condition
- armour condition
- alive or dead state

</details>

<a id="section-11-end-of-fight-results-requirements"></a>
<details>
<summary><strong>11. End-Of-Fight Results Requirements</strong></summary>

At the end of the fight the tool shall display a final summary.

The final summary shall include:
- winner or final termination state
- total rounds completed
- total actions executed
- total hits
- total misses
- total severances
- total lethal actions
- total simulated time
- fight termination reason

For each combatant, the tool shall display:
- whether the combatant survived
- the round on which death occurred, if applicable
- the simulated time at death, if applicable
- the cause of death, if applicable
- final blood ratio
- final bleed rate
- final stamina
- final wound summary by body part
- organs damaged or hit during the fight
- active or started death timers

For each weapon used during the fight, the tool shall display:
- initial condition
- each wear event
- overall condition before and after each relevant action
- break round if the weapon broke
- break simulated time if the weapon broke
- how many successful actions occurred before the weapon became unusable
- final condition if the weapon survived the fight

For each armour item and protected region, the tool shall display:
- all blows taken
- which body part was being protected
- durability before each blow
- durability lost on each blow
- durability after each blow
- whether the blow destroyed that armour coverage
- the round and simulated time when the armour became non-protective
- the final armour state at end of fight

For wounds, the tool shall display:
- every wound-causing action recorded during the fight
- which combatant received the wound
- which body part was affected
- wound type applied by that action
- whether the result caused severance
- bleed outcome of that action
- the final wound totals by body part

Because the current body model stores wound counts rather than a full wound object list, the per-wound analysis view shall treat recorded wound events from the simulation as the authoritative wound history.

</details>

<a id="section-12-json-report-specification"></a>
<details>
<summary><strong>12. JSON Report Specification</strong></summary>

Each simulation run shall produce one self-contained JSON report.

The report shall be readable without requiring access to current live save files.

The root report object shall contain at minimum:
- schema version
- tool version
- generated timestamp
- scenario metadata
- initial scenario configuration snapshot
- initial combatant snapshots
- final combatant snapshots
- rounds collection
- summary object

Scenario metadata shall contain at minimum:
- scenario name
- notes
- seed
- attack mode
- maximum rounds
- stop condition
- time advancement settings

Initial and final combatant snapshots shall contain at minimum:
- side or role
- display name
- species
- relevant combat stats
- blood state
- stamina state
- equipment summary
- body-part wound summary
- alive or dead state

The rounds collection shall contain one object per executed round.

Each round object shall contain at minimum:
- round number
- simulation time at start
- simulation time at end
- actions collection
- round termination or continuation state

Each action object shall contain at minimum:
- action order within the round
- actor role
- defender role
- action start time
- action end time
- resolved outcome type

Each action object shall also contain a hit outcome block where applicable, including:
- raw damage
- damage after armour
- wound severity result
- penetration depth result
- bleed rate change
- lethal flag
- hit body part
- organs hit
- injury effects triggered
- death timers started
- severance result where applicable

Each action object shall contain a weapon wear block for the acting weapon where applicable, including:
- overall condition before
- overall condition after
- whether wear was applied
- whether the weapon root part became spent
- part-level condition changes
- whether the weapon became unusable on that action

Each action object shall contain an armour impact block for the defending side where applicable, including:
- armour item identity
- armour part identity
- protected body part
- armour material
- durability before
- durability loss
- durability after
- destroyed flag
- exposed body parts where relevant

Each action object shall contain a wound event block where applicable, including:
- body part affected
- applied wound type
- previous severity
- new severity
- severed flag
- bleed rate after the wound event

The summary object shall contain at minimum:
- final termination reason
- winner or draw state
- death round and death time for each combatant where applicable
- total rounds
- total actions
- total hits
- total misses
- total severances
- total lethal events
- weapon break summary
- armour destruction summary

The report filename should include enough identity to support later analysis, at minimum:
- scenario name or scenario identifier
- seed
- timestamp

Reports shall be stored in a dedicated tool-specific local report directory rather than mixed into the existing arena log output directory.

</details>

<a id="section-13-recommended-winui-3-layout"></a>
<details>
<summary><strong>13. Recommended WinUI 3 Layout</strong></summary>

Recommended shell structure:
- Scenario
- Run
- Results
- Reports

This should be implemented as a single desktop window with clear top-level navigation rather than one overloaded page.

Recommended Scenario page:
- left panel for player setup
- middle panel for monster setup
- right panel for simulation settings

This deliberately mirrors the mental model already used by the current arena setup scene.

Recommended Player panel contents:
- load existing character or create temporary test fighter
- species
- core stats
- weapon setup
- armour setup
- derived summary preview

Recommended Monster panel contents:
- species
- tier
- core stats
- weapon setup
- armour setup
- derived summary preview

Recommended Simulation panel contents:
- scenario name
- notes
- seed
- maximum rounds
- attack mode
- stop condition
- time advancement settings
- save preset
- load preset
- begin simulation

Recommended Run page:
- top command bar with Run One Round, Run Full Fight, Stop, Export Report
- central live round log
- right-side combatant state inspectors for player and monster
- bottom summary strip showing current round, current action, and current termination state

Recommended Results page:
- summary cards at the top
- main results tabs for Overview, Rounds, Wounds, Weapons, Armour, and Raw JSON

Recommended Reports page:
- saved report list
- filter and search controls
- reopen report action
- delete report action
- compare-ready metadata view for future extension

Reasoning for this layout:
- setup and analysis are different tasks and should not compete on the same screen
- the current arena setup already proves the value of separating player, monster, and fight settings
- the requested final outputs are too detailed to fit cleanly into a single setup page
- a separate results surface makes raw JSON, armour impact history, weapon wear history, and wound history easier to inspect

</details>

<a id="section-14-suggested-additional-requirements"></a>
<details>
<summary><strong>14. Suggested Additional Requirements</strong></summary>

These are the most important additional requirements that should be included so the tool is genuinely useful in practice:

- Scenario presets should be saveable and reloadable independently from reports.
- The tool should support batch repeat mode across many fights so results can be analysed statistically rather than only one fight at a time.
- The tool should support deterministic reruns of the same scenario with the same seed.
- The tool should allow report tagging or notes so users can remember why a run was created.
- The tool should support isolated simulation storage by default so test work does not pollute gameplay saves.
- The tool should expose the time advancement model because bleed and death outcomes depend on elapsed time, not just strike order.
- The tool should support raw JSON viewing inside the UI because analysis often needs to inspect exact stored values, not only the formatted summary.
- The tool should later support side-by-side report comparison because balancing work is usually comparative.
- The tool should later support unarmed or natural melee test cases if those combat paths matter to balancing.
- The tool should record unable-to-act states explicitly so broken-weapon or no-attack-source scenarios are visible instead of disappearing into missing rounds.

</details>

<a id="section-15-out-of-scope-for-initial-release"></a>
<details>
<summary><strong>15. Out Of Scope For Initial Release</strong></summary>

The initial release shall not attempt to cover:
- ranged combat
- magic or spell combat
- environmental hazard combat
- pathfinding and movement combat scenarios
- multi-monster encounters
- party versus party combat
- dungeon navigation or room traversal
- full AI behaviour tuning beyond ordered melee exchange
- full item-part workshop authoring
- progression, levelling, economy, or loot flow
- mutation of production saves by default

The initial release is a melee exchange analysis tool, not a general gameplay simulator.

</details>

<a id="section-16-acceptance-criteria"></a>
<details>
<summary><strong>16. Acceptance Criteria</strong></summary>

This specification is satisfied when all of the following are true:

- A user can create or load a player-side combatant and create a monster-side combatant in the WinUI 3 tool.
- A user can configure weapons and layered armour for both sides before running a simulation.
- A user can choose maximum rounds and one of the three attack modes.
- A user can execute the simulation one round at a time or to completion.
- Every executed action is visible in a live round log.
- End-of-fight results clearly show how long each combatant survived, how long each weapon lasted, what wounds were inflicted, and how each armour piece degraded or failed.
- Each run produces a self-contained JSON report that stores enough information to analyse the fight later without re-running it.
- The WinUI 3 tool uses the current core combat and creation systems rather than duplicating combat rules in the UI layer.
- The WinUI 3 tool does not depend on the graphics engine layer or Nez.

</details>