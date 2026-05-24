# Compact Combat Condition Interface Specification

## 1. Context

The compact combat condition interface exists to make the player's live combat state visible during gameplay so combat behaviour, wounds, armour interaction, blood loss, severing, and internal danger states can be understood immediately without opening the full inspection screen.

Its purpose is to make it easy to answer, at a glance:

- what has just happened to the player
- what state each body region is currently in
- what is armoured and what is exposed
- what has been severed or destroyed
- how much blood remains and how fast it is being lost
- what internal conditions are currently dangerous
- what penalties are actively affecting the player

The interface shall prioritise combat readability and debugging value during active play.

---

## 2. Interface Overview

The compact combat condition interface shall sit on the left-hand side of the gameplay screen.

It shall contain five sections:

1. Blood Section
2. Recent Hit Section
3. Full Body Condition Display
4. Internal Warning Section
5. Active Penalties and Alerts Section

The interface shall use the target creature's full external body (per the runtime body model) as the main visual indicator of current combat condition. The compact combat condition snapshot is defined for the player during normal play; the same data contract applies for any species so non-humanoid or multi-limb bodies are supported without a fixed humanoid part list.

When horizontal space is constrained, the interface may use a scrollable area inside one or more sections or reduce lower-priority blocks so the playfield remains usable. The layout shall cooperate with other left-side HUD elements (for example a surface-mode dungeon browser) without making this panel unusable.

---

## 3. Blood Section

The blood section shall be displayed at the top of the interface.

It shall show:

- current blood litres
- total blood litres
- percentage blood remaining
- current total bleed rate in litres per second
- blood state label

The blood state label shall be derived from live runtime values and shall use the following states:

- Stable
- Losing Slowly
- Losing Moderately
- Losing Quickly
- Critical Loss

The blood section shall apply critical emphasis when blood is dangerously low.

---

## 4. Recent Hit Section

The recent hit section shall show the most recent resolved combat event affecting the player.

It shall display:

- result
- hit body part
- damage after armour
- wound severity
- bleed delta caused by the hit
- organs hit
- armour outcome
- special effects triggered by the hit

The hit body part line shall use the snapshot's `LastHitBodyPart` (label) and shall align with `LastHitBodyPartId` when a specific external part instance was hit, so the recent-hit readout matches the same instance as the full-body view and detail panel.

The result field shall distinguish between:

- Miss
- Blocked
- Hit
- Severed
- Fatal

A landed hit that was fully absorbed by armour shall be shown as **Blocked** and shall not be shown as **Miss**.

The recent hit section shall update when a new combat result is applied to the player.

---

## 5. Full Body Condition Display

The full body condition display shall be the main visual component of the interface.

It shall show the full body of the entity described by the compact combat condition snapshot (typically the player).

Each visible *external* body part instance shall indicate its current combat state.

### 5.1 Runtime body model (source of truth)

The set of parts shown shall not be taken from a fixed written list. It shall be derived from the live creature body: every **external** `BodyPartComponent` instance in `CreatureEntity.BodyParts` (Core), generated from that creature's `SpeciesDefinition` and `BodyPartSlotTemplate` data.

- **Taxonomy** of part *types* is the `BodyPartType` enum (for example Head, Torso, Shoulder, UpperArm, Finger, Eye, and species-specific types such as Wing or Tail as used by a definition). The UI must not assume a humanoid-only layout.
- **Instance-level parts:** a species may have multiple instances of the same `BodyPartType` (for example two arms, four legs, two heads, ten fingers per hand, multiple toes). Each instance is a separate row in `BodyPartStates` with its own stable `BodyPartId`. The display shall represent **each instance** (for example each finger, each toe, each additional limb) so combat state and clicks map to a single part instance.
- **Internal organs** are `BodyPartComponent` records linked to a parent external part. They shall **not** be drawn as separate regions on the outer full-body silhouette. Their dangerous states appear in the Internal Warning Section and in the body-part detail view (section 6) when the user selects the containing external part. The full-body view remains external parts only, unless a future spec explicitly adds organ overlays.

There is **no** static whitelist in this document. If the runtime model gains new part types or counts, the interface shall show them without a spec change.

### 5.2 Ordering and Body Display

`BodyPartStates[]` shall be ordered deterministically for stable rendering and hit-testing, for example:

1. `PartType` in a fixed enum order (the same order as `BodyPartType` in code, or an explicit table shared with the renderer)
2. then `SideIndex` (unpaired or single-instance parts use 0)
3. then `InstanceOrdinalWithinType` (0-based index among instances of the same type and side)
4. then stable `BodyPartId` if a tie remains

The snapshot producer must emit this order; the UI shall not re-sort combat truth.

The full body display shall not render text labels directly on the body parts.

The user shall identify parts by clicking them and reading their detailed summary.

Each body part shown in the display shall represent:

- whether the part is present
- whether the part is severed or missing
- whether armour is covering the part
- the condition of the armour on that part
- the worst visible wound state on that part
- whether the part was recently hit

The full body display shall use the following visible body-part states:

- Healthy
- Scratch
- Cut
- Deep Wound
- Severed
- Missing

Body-part state colour behaviour shall be:

- Healthy: normal base body colour
- Scratch: slightly darker shade of red applied to the body part
- Cut: darker shade of red applied to the body part
- Deep Wound: darkest solid red body-part state
- Severed: the body part shall remain visible only as a transparent black silhouette so the user can still click it, but it shall clearly read as no longer physically present
- Missing: the body part shall remain visible only as a transparent black silhouette so the user can still click it, but it shall clearly read as absent

The full body display shall use the following visible armour states:

- Intact
- Damaged
- Broken
- Destroyed
- Absent

Armour state colour behaviour shall be:

- Intact: darkest grey armour state
- Damaged: medium-dark grey armour state
- Broken: lighter grey armour state
- Destroyed: armour shall no longer appear as present armour on the part
- Absent: no armour shall be shown on the part

If armour is present on a body part, the armour shall be shown as the visible outer state for that body part.

If armour is destroyed, it shall no longer be shown as protecting that body part and the underlying body state shall be visible.

If a body part is severed or missing, that state shall take visual priority over armour and wound display.

If a body part has only minor damage, the highest-priority visible state for that part shall be shown rather than multiple overlapping wound markers.

The rendering priority for each body part shall be:

1. Missing
2. Severed
3. Armour state if armour is present
4. Exposed body state if no armour is present
5. Recent-hit highlight
6. Critical alert overlay

---

## 6. Body Part Interaction

The user shall be able to click on each visible **external** body part instance in the full body condition display.

The click target shall resolve to the `BodyPartId` of that instance (from `BodyPartStates`). Detail views and any highlight state shall use the same id so the correct instance is identified when there are many fingers, toes, or extra limbs of the same `BodyPartType`.

Clicking a body part shall open a focused detail view for that selected body part.

The body-part detail view shall show the selected part's relevant combat state, including:

- body-part name (`DisplayName` and underlying `PartType` / side / index as needed)
- current visible wound state
- severed or missing state
- armour covering that part, if present
- armour condition
- active bleed associated with that part, if applicable
- internal organs linked to that area, if relevant
- penalties or special effects caused by damage to that part, if applicable

The body-part detail view shall show the selected part's current runtime state only. It shall not require the full inspection screen to be opened.

---

## 7. Internal Warning Section

The internal warning section shall show compact text warnings for dangerous internal conditions.

It shall display only conditions that are currently relevant.

It shall not display healthy organs.

It shall show:

- damaged organs
- failing organs
- destroyed organs
- fatal organ states
- active death timers
- severe blood-loss warnings

Each warning entry shall include:

- label
- severity
- countdown if a death timer is active

The section shall sort entries by urgency, with fatal and timed conditions first.

---

## 8. Active Penalties and Alerts Section

The active penalties and alerts section shall show gameplay-affecting conditions that are currently active on the player.

It shall display compact lines such as:

- Heavy Bleeding
- Cannot Walk
- Accuracy Reduced
- Strength Reduced
- Attack Speed Reduced
- Weapon Dropped
- Right Arm Lost
- Fatal Blood Loss

This section shall remain short and readable during combat.

It shall show the highest-priority active conditions first.

---

## 9. Data Requirements

The compact combat condition interface shall consume a single aggregated player combat condition snapshot. All fields are produced in Core (or a dedicated presenter fed by Core) so the **GraphicsEngine** does not recompute combat rules from raw `CreatureEntity` state during draw.

The snapshot shall contain, at minimum:

### Blood
- `CurrentBloodLitres`
- `TotalBloodLitres`
- `BloodRatio`
- `TotalBleedRateLitresPerSec`
- `BloodLossState`

### Recent Hit
- `LastHitResult`
- `LastHitBodyPartId` (stable id of the struck external part, or null when not applicable; matches `BodyPartId` in `BodyPartStates` when the hit landed on a part)
- `LastHitBodyPart` (display string for the recent-hit line, for example `Left Finger 3` or `Head`)
- `LastDamageAfterArmour`
- `LastWoundSeverity`
- `LastBleedDelta`
- `LastOrgansHit`
- `LastArmourOutcome`
- `LastSeveranceTriggered`
- `LastSpecialEffectsTriggered`

### Body
- `BodyPartStates[]` — one entry per **external** body part instance on the creature, ordered per section 5.2. Internal organ parts are omitted from this array; they surface via `InternalWarnings` and parent detail views.

Each body part entry shall include:
- `BodyPartId` (stable, matches `BodyPartComponent` identity; used for clicks and for correlating with `LastHitBodyPartId`)
- `PartType` (anatomical role: `BodyPartType` in Core)
- `SideIndex` (0-based side for paired parts; 0 for unpaired)
- `InstanceOrdinalWithinType` (0-based index disambiguating multiple instances of the same `PartType` and `SideIndex`, for example finger index on that hand)
- `DisplayName` (human-readable label, ASCII only in UI; for example `Left Finger 2`)
- `IsPresent`
- `IsSevered`
- `HasArmour`
- `ArmourState`
- `WorstVisibleWoundState`
- `WasRecentlyHit`
- `BleedRate`
- `IsClickable`

### Internal Warnings
- `InternalWarnings[]`

Each internal warning entry shall include:
- `Label`
- `Severity`
- `Countdown`
- `SortPriority`

### Active Effects
- `ActivePenalties[]`
- `ActiveSpecialEffects[]`

### Fatality State
- `HasActiveDeathTimers`
- `DeathTimers[]`
- `IsDying`
- `IsDead`

The UI shall read from this aggregated snapshot and shall not calculate combat truth independently during rendering.

---

## 10. Behaviour Rules

The interface shall refresh live scalar values frequently enough to remain accurate during combat.

The recent hit section shall update when the player receives a new resolved combat result.

The full body condition display shall update whenever body-part state, armour state, severance state, wound state, or recent-hit state changes.

The internal warning section shall update whenever organ state, blood-loss severity, or death-timer state changes.

The active penalties and alerts section shall update whenever gameplay-affecting penalties or special effects are added, removed, or changed.

The interface shall show truthful combat-state labels.

It shall display:
- Blocked when armour fully absorbs a hit
- Miss when a hit does not land
- the actual wound severity applied
- the actual bleed-rate change applied
- the actual active death timer state when present

---

## 11. Acceptance Criteria

The compact combat condition interface is complete when:

- the panel is laid out on the **left** side of the gameplay screen and degrades gracefully when space is tight (for example scroll or collapse) without hiding the playfield entirely
- the full-body view shows every **external** body part instance from the runtime model for the snapshot's creature (no reliance on a fixed humanoid list in this document)
- species with atypical counts or layout (for example more than two arms, more than two legs, multiple heads) still render a consistent instance per part and a usable silhouette or equivalent
- repeated part types (fingers, toes, extra fingers per species) appear as **separate** instances, each with distinct `BodyPartId`, and the recent-hit and detail views can refer to the correct instance
- each visible external body part instance clearly shows its current combat-relevant state
- each visible external body part instance can be clicked for more detail, resolving by `BodyPartId`
- body-part states use progressively darker red shading for increasing wound severity
- armour states use progressively lighter grey shading as armour worsens
- severed and missing parts remain clickable through transparent black silhouettes
- blood remaining and current bleed rate are both visible
- the most recent hit on the player is visible and readable, including binding to `LastHitBodyPartId` when a part was hit
- blocked hits are distinguishable from misses
- internal dangerous conditions are visible without opening the full inspection screen (organs are not required to be separate clickable regions on the outer body silhouette)
- active penalties and alerts affecting gameplay are visible during combat
- the UI is driven by one aggregated combat condition snapshot; rendering does not independently derive combat truth
