# Compact Combat Condition Interface UI Specification

Source basis: body damage combat system spec and the agreed UI direction for the player condition system. This document covers the **compact combat condition interface** only.

---

## 1. Purpose

The compact combat condition interface shall sit on the right-hand side of the gameplay screen.

It shall provide fast, readable combat-time feedback without requiring the player to open the full inspection screen.

It shall show:
- what is currently exposed
- what is currently armoured
- what has been destroyed
- what has been severed
- how much blood remains
- what critical internal warnings are active

This interface exists because the underlying combat system tracks body parts, internal organs, blood loss, armour by body region, wounds of different severities, armour destruction, and body-part loss.

---

## 2. Layout

The compact combat condition interface shall contain four stacked sections.

### A. Blood Section
A blood bar shall sit at the top of the panel.

It shall show:
- current blood amount
- blood loss severity
- flashing critical state when blood is dangerously low
- Shows total blood amount in litres to the right side of the bar

### B. Combat Body Display
A simplified body figure shall occupy the centre of the panel.

It shall show:
- body regions currently visible
- armour where armour is covering the region
- exposed body where armour is absent
- destroyed armour removed from the display
- severed body parts removed from the display

### C. Internal Warning List
A compact organ condition list shall sit below or beside the body figure.

It shall not show full organ art.

It shall show short condition lines such as:
- Heart: Critical
- Lungs: Damaged
- Brain: Fatal
- Blood Loss: Heavy

### D. Alert Area
A high-priority alert area shall display immediate combat warnings.

Examples:
- Heavy Bleeding
- Right Arm Lost
- Cannot Walk
- Accuracy Reduced
- Strength Reduced

---

## 3. Combat Body Display Rules

The compact body figure shall only show what matters during active combat.

### 3.1 Armour Rendering
If armour exists on a visible region, the armour shall be shown instead of bare body.

### 3.2 Armour Destruction
If armour is destroyed, it shall disappear from the combat body display and reveal the underlying body part.

### 3.3 Body-Part Loss
If a body part is severed, it shall disappear from the combat body display.

### 3.4 Exposed Regions
If no armour covers a targetable region, the exposed body part shall be shown.

### 3.5 Wound Visibility
The combat body display shall only show wounds that are large enough to matter visually in combat.
Minor scratches shall not clutter the combat panel.

---

## 4. Combat HUD Simplicity Rules

The compact combat condition interface shall be readable in a glance.

It shall not attempt to display:
- full detailed organ art
- complete wound lists
- full armour item data
- all body sub-part text labels at once

It shall prioritise:
- exposure
- destruction
- severing
- blood loss
- immediate danger

This is especially important because the underlying attack system already involves probabilistic hits to top, mid, and lower regions in a top-down view, so the combat HUD needs to stay visually simple.

---

## 5. Blood Section Rules

The blood section shall be the top-most high-visibility status element.

It shall:
- use a single blood bar to represent remaining blood volume
- expose current blood state clearly
- indicate whether blood is stable or currently being lost
- support critical emphasis when blood is dangerously low

The compact combat interface shall show the simplified version of blood state, not the full medical breakdown used by the full inspection interface.

---

## 6. Internal Warning List Rules

The internal warning list shall summarise internal conditions relevant during active combat.

It shall:
- use compact text entries instead of anatomical graphics
- show only damaged, failing, destroyed, or otherwise relevant internal states
- keep the list short enough to remain readable during combat
- prioritise fatal and rapidly escalating conditions first

It may include entries such as:
- Heart: Critical
- Lungs: Failing
- Brain: Fatal
- Blood Loss: Severe

---

## 7. Alert Area Rules

The alert area shall show immediate combat-relevant condition changes and high-priority status effects.

It shall:
- prioritise the most dangerous conditions first
- remain short and readable
- emphasise changes that affect player decision-making during combat

Typical alert content includes:
- Heavy Bleeding
- Arm Severed
- Leg Severed
- Cannot Walk
- Accuracy Reduced
- Strength Reduced
- Weapon Arm Lost

---

## 8. Shared Visual State Rules Relevant to Combat HUD

## 8.1 Body Part States

Every body part shown by the interface shall support these display states:
- Healthy
- Scratched
- Cut
- Deep Wound
- Broken
- Severed
- Missing

If gameplay does not yet distinguish Broken from Deep Wound for a part, the UI shall still support the state so the model can grow later.

## 8.2 Organ States

Every organ shown by the interface shall support:
- Healthy
- Damaged
- Failing
- Destroyed

The compact combat condition interface shall only show organ states through the compact warning list, not as full organ art.

## 8.3 Armour States

Every armour piece shown by the interface shall support:
- Intact
- Damaged
- Broken
- Destroyed

Destroyed armour shall not remain visible on the combat body display.

## 8.4 Blood States

The interface shall support:
- Stable
- Losing Slowly
- Losing Moderately
- Losing Quickly
- Critical Loss

---

## 9. Rendering Priority Rules for Combat HUD

To avoid visual confusion, rendering shall follow a strict priority.

### In Combat HUD
1. Missing/severed state
2. Armour if present
3. Exposed body if armour absent
4. Major wound markers
5. Critical alert overlays

---

## 10. Information Priority Rules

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

## 11. UI Data Requirements

The compact combat condition interface shall consume a player condition report containing at minimum:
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

The compact combat condition interface shall display a filtered subset of this data.
It shall not display the full set used by the full inspection interface.

---

## 12. Behavioural Assumptions for Unspecified Areas

The current combat spec does not yet define full effects for hand and fingers in the injury section, even though those parts are tracked. Until those effects are formally defined, the compact combat condition interface should still support the states for those areas and may use temporary generic combat-facing labels such as:
- Function Impaired
- Grip Impaired
- Fine Control Reduced

Where space is limited, those temporary labels should be summarised into short alerts rather than detailed descriptions.

---

## 13. Recommended MVP Scope

For the first implementation, the compact combat condition interface MVP should include:
- blood bar
- simplified combat body
- armour/exposed-body switching
- destroyed armour disappearance
- severed-part disappearance
- compact organ warning list
- critical alert list
