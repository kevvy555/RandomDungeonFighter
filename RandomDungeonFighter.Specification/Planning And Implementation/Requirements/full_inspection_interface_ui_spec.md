# Full Inspection Interface UI Specification

Source basis: body damage combat system spec and the agreed UI direction for the player condition system. This document covers the **full inspection interface** only.

---

## 1. Purpose

The full inspection interface shall exist inside the main player information screen.

It shall be used for:
- post-combat assessment
- wound treatment
- armour inspection
- armour repair
- general condition review

It shall present a detailed anatomical and equipment view of the player.

It shall allow the player to:
- inspect all external body parts
- inspect internal organs
- inspect current blood state
- inspect all visible armour pieces
- inspect all wounds
- identify severed or missing parts
- repair armour
- patch wounds
- assess general condition after combat

This interface exists because the underlying combat system tracks body parts, internal organs, blood loss, armour by body region, wounds of different severities, and body-part loss.

---

## 2. Screen Layout

The full inspection interface shall be split into four main areas.

### A. Top Summary Strip
A fixed summary strip shall sit across the top of the interface.

It shall display:
- overall condition state
- blood level
- current bleed severity
- mobility state
- combat capability state
- active critical warnings

### B. Main Body Display Area
The largest central area of the screen shall show the player body.

This area shall support switching between:
- Armour Layer
- Body Condition View
- Internal View

### C. Detail Panel
A persistent detail panel shall sit to the right of the main body display.

It shall update based on the currently selected object:
- armour piece
- body part
- organ

### D. Action Panel
A bottom action area shall provide available actions for the current selection.

Examples:
- patch wound
- bandage wound
- remove armour
- equip armour
- repair armour
- inspect item
- inspect body part
- inspect organ

---

## 3. View Modes

## 3.1 Armour Layer

The Armour Layer shall show the full player body with all currently equipped armour pieces visually attached to the body regions they cover.

It shall show:
- all equipped armour pieces
- their exact coverage regions
- layering across supported body parts
- armour that spans multiple sub-parts
- missing armour where no item is equipped

It shall not prioritise internal injuries visually.

It may show wounds only where:
- the wound is on an exposed area not covered by armour
- the player enables a wound overlay toggle

Clicking an armour piece in this view shall select that armour piece and populate the detail panel.

This directly reflects the armour coverage rules, including local armour, full-part armour, layered armour, and small armour pieces such as rings.

## 3.2 Body Condition View

The Body Condition View shall show the player body without armour.

It shall display:
- all external body parts
- all visible wounds
- wound type per body part
- missing or severed parts
- broken or impaired regions where applicable

The body shall be drawn without equipped armour obscuring it.

If a body part has been severed, that body part shall not be shown.

If a body part is present but wounded, the wound shall be visibly marked on that body part.

The initial wound types shown on the UI shall be:
- Scratch
- Cut
- Deep Wound

This view exists because the damage system applies wounds and body-part-specific effects independently from armour, and because the player needs a clean view of the body underneath equipment.

## 3.3 Internal View

The Internal View shall show internal condition rather than external surface condition.

It shall display:
- brain
- heart
- lungs
- liver
- kidneys
- stomach
- current blood state

The Internal View shall focus on:
- organ damage
- organ failure state
- internal trauma severity
- blood remaining
- blood loss severity

The Internal View shall not show external armour.

The Internal View shall be visually distinct from the external body views so the player immediately understands they are viewing internal condition rather than the body surface.

The need for this view comes from the explicit organ damage model and the fact that internal injuries can cause rapid death or major performance reduction independently of visible surface damage.

---

## 4. Body Display Rules

## 4.1 External Body Parts

The inspection interface shall support separate display and selection for:
- head
- ears
- nose
- eyes
- torso
- left upper arm
- left lower arm
- left hand
- left fingers
- right upper arm
- right lower arm
- right hand
- right fingers
- left upper leg
- left lower leg
- left ankle
- left foot
- left toes
- right upper leg
- right lower leg
- right ankle
- right foot
- right toes

Left and right sides shall be treated as separate display regions.

## 4.2 Internal Parts

The inspection interface shall support separate display and selection for:
- brain
- heart
- lungs
- liver
- kidneys
- stomach
- blood

## 4.3 Missing and Severed Parts

If a part is severed:
- the body part shall disappear from the body display
- any armour attached only to that body part shall also disappear
- the detail panel shall still be able to show that the part is missing if selected through a list or history entry
- the summary strip shall raise a critical warning where relevant

## 4.4 Armour Visibility Toggle

The full inspection interface shall include a clear toggle to show or hide armour.

When armour is hidden:
- the body display shall remain visible
- wounds shall remain visible
- the detail panel shall still reflect any selected body part

When armour is shown:
- armour shall visually replace the surface view of any covered body region
- underlying body visuals shall not clutter the display unless a wound overlay is enabled

---

## 5. Selection Behaviour

## 5.1 Clicking Armour

When the player clicks an armour piece, the detail panel shall show:
- item name
- item type
- covered body regions
- layer position
- material
- weight
- size
- current durability or condition
- current protection quality
- current damage state

This follows directly from the armour model, which includes coverage, layering, material, size, and weight.

## 5.2 Clicking a Body Part

When the player clicks a body part, the detail panel shall show:
- body part name
- current state
- current wound list
- worst wound type
- bleed contribution from that part
- current functional penalties caused by that part
- armour currently covering that part
- whether the part is intact, damaged, broken, severed, or missing

## 5.3 Clicking an Organ

When the player clicks an organ, the detail panel shall show:
- organ name
- current condition state
- whether damaged, failing, or destroyed
- current gameplay impact
- urgency level
- death risk where applicable

---

## 6. Detail Panel Content Rules

The detail panel shall always show one selected target.

It shall support three panel templates.

### Armour Detail Template
Fields:
- Name
- Slot / Coverage
- Layer
- Material
- Weight
- Size
- Condition
- Protection Summary
- Damage Notes

### Body Part Detail Template
Fields:
- Body Part Name
- State
- Wounds
- Bleeding
- Functional Effects
- Armour Covering This Part
- Local Notes

### Organ Detail Template
Fields:
- Organ Name
- Condition
- Severity
- Active Effects
- Criticality
- Time Risk

---

## 7. Action Rules

The full inspection interface shall allow contextual actions based on the current selection.

### Armour Actions
Possible actions:
- inspect
- unequip
- repair
- replace

### Body Part Actions
Possible actions:
- inspect
- patch wound
- bandage wound
- stabilise
- clean wound

### Organ Actions
Possible actions:
- inspect
- stabilise if supported by gameplay
- view related warnings

If an action is not valid for the selected target, it shall not be shown.

---

## 8. Summary Strip Rules

The top summary strip shall show a concise condition overview.

It shall include:
- Overall State
- Blood Level
- Bleeding State
- Mobility State
- Combat Efficiency State
- Urgent Alerts

### Overall State
Initial states:
- Healthy
- Injured
- Critical
- Dying
- Dead

### Bleeding State
Initial states:
- None
- Light
- Moderate
- Heavy
- Fatal

### Mobility State
Initial states:
- Normal
- Reduced
- Severely Reduced
- Cannot Walk

### Combat Efficiency State
Initial states:
- Normal
- Impaired
- Severely Impaired

### Urgent Alerts
The strip shall show highest-priority alerts first, such as:
- Heavy Bleeding
- Heart Damage
- Lung Failure
- Brain Damage
- Limb Severed
- Weapon Arm Lost
- Blood Critically Low

These reflect the injury and death consequences described in the combat system.

---

## 9. Shared Visual State Rules Relevant to Full Inspection

## 9.1 Body Part States

Every body part shown by the interface shall support these display states:
- Healthy
- Scratched
- Cut
- Deep Wound
- Broken
- Severed
- Missing

If gameplay does not yet distinguish Broken from Deep Wound for a part, the UI shall still support the state so the model can grow later.

## 9.2 Organ States

Every organ shown by the interface shall support:
- Healthy
- Damaged
- Failing
- Destroyed

## 9.3 Armour States

Every armour piece shown by the interface shall support:
- Intact
- Damaged
- Broken
- Destroyed

Destroyed armour shall not remain visible on the body.

## 9.4 Blood States

The interface shall support:
- Stable
- Losing Slowly
- Losing Moderately
- Losing Quickly
- Critical Loss

---

## 10. Rendering Priority Rules for Full Inspection

To avoid visual confusion, rendering shall follow a strict priority.

### In Armour Layer
1. Missing/severed state
2. Armour surface
3. Optional wound overlay
4. Base body

### In Body Condition View
1. Missing/severed state
2. Base body
3. Wounds
4. Impairment markers

### In Internal View
1. Blood state
2. Organ state
3. Internal critical warnings

---

## 11. Information Priority Rules

The interface shall always prioritise fatal and time-critical conditions above ordinary injuries.

Highest priority:
- Brain damage
- Heart damage
- Loss of head
- Fatal blood loss
- Total lung failure

Medium priority:
- heavy bleeding
- upper leg loss
- lower leg loss
- upper arm loss
- severe mobility loss
- severe combat impairment

Lower priority:
- scratches
- minor cuts
- light armour damage
- non-critical awareness penalties

These priorities are based on the injury and death outcomes in the combat system.

---

## 12. UI Data Requirements

The full inspection interface shall consume a player condition report containing at minimum:
- overall condition state
- current blood amount
- current blood loss severity
- external body-part states
- internal organ states
- wound list by body part
- severed/missing flags
- armour pieces by covered region
- armour condition states
- active penalties
- active critical alerts

The full inspection interface shall display the full set.

---

## 13. Behavioural Assumptions for Unspecified Areas

The current combat spec does not yet define full effects for hand and fingers in the injury section, even though those parts are tracked. Until those effects are formally defined, the full inspection interface should still show their condition and use a temporary generic effect label such as:
- Function Impaired
- Grip Impaired
- Fine Control Reduced

That keeps the UI complete without blocking implementation.

---

## 14. Recommended MVP Scope

For the first implementation, the full inspection interface MVP should include:
- top summary strip
- Armour Layer tab
- Body Condition tab
- Internal View tab
- clickable body parts
- clickable armour pieces
- clickable organs
- detail panel
- armour visibility toggle
- wound markers
- severed-part removal
- blood display
- critical warning display
