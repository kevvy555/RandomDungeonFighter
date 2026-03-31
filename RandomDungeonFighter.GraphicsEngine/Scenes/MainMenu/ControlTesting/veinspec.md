## 1. Purpose

Create a **2D concept animation** in **C#** showing the operation of a **four-vane, mechanically actuated, elliptical rotary machine**. The machine should be animated as a **pure concept model** that is **mechanically correct in kinematic behavior** but intentionally simple in rendering and implementation.

The animation is intended to visualize:

- a **fixed true elliptical stator**
- a **circular rotor** centered in the stator
- **four equally spaced radial vane slots**
- **four rounded-tip vanes**
- a **separate coaxial crankshaft**
- **four eccentric crank journals**, one per vane
- **four connecting rods**, one per vane
- **1:1 counter-rotation** between rotor and crankshaft via external gears
- **continuous vane tip contact** with the stator wall
- **all chamber regions**
- **inlet and outlet port arcs**
- **live chamber-area values**

This specification is for Copilot to generate a working 2D animation using a C# rendering approach such as **WinForms + GDI+**, **WPF**, **MonoGame**, or another basic 2D rendering engine.

---

## 2. Machine Summary

### 2.1 Core Concept

The machine consists of a **circular rotor** rotating inside a **fixed true elliptical stator cavity**. The rotor contains **four radial slots**, equally spaced at 90° intervals. A **single-sided vane** slides in each slot.

Each vane is **positively driven** by its own **connecting rod** linked to its own **eccentric crank journal** on a **separate coaxial crankshaft**. The crankshaft rotates at the **same angular speed** as the rotor but in the **opposite direction**.

The vane tips remain in **continuous sealing contact** with the elliptical stator wall. As the rotor turns, the vanes divide the annular region into multiple variable-volume chambers. Chamber area changes represent suction and discharge behavior through stator-wall ports.

### 2.2 Intended Modes of Interpretation

The design may conceptually represent any of the following:

- pump
- compressor
- expander
- motor

For this animation, it should be treated as a **generic fluid-working rotary machine**, with emphasis on geometry and kinematics rather than thermodynamics.

---

## 3. Confirmed Design Assumptions

The following are fixed requirements from the design description:

- stator is a **true geometric ellipse**
- stator is **fixed**
- rotor center is **coincident with ellipse center**
- rotor outer body is a **true circle**
- vane slots are **strictly radial**
- vane count is **4**
- vane slots are **equally spaced**
- each vane has a **dedicated crank journal**
- crankshaft and rotor are **separate coaxial shafts**
- crankshaft and rotor share the **same center**
- crankshaft rotates **opposite** the rotor at a **1:1 ratio**
- synchronization is via **external gears**
- each connecting rod is pinned to the vane root by a **simple revolute joint**
- vane tips are **rounded**
- vane tips maintain **zero-clearance contact** with the stator wall
- vane sides are assumed to seal against slot walls
- ports are primarily in the **stator wall**
- ports are arranged as symmetric inlet/outlet pairs
- there is **no closed compression zone** between inlet closing and outlet opening
- **every chamber** should be shown
- chamber area should be **computed and displayed live**
- the first implementation should be **mechanically correct but simple**
- this is a **pure concept animation**, not a final engineering validation tool

---

## 4. Coordinate System and Conventions

Use the following conventions consistently.

### 4.1 World Coordinate System

- 2D Cartesian coordinates
- origin at machine center
- +X to the right
- +Y upward
- angles measured **counterclockwise** from +X
- internal math in **radians**
- UI labels may also show **degrees**

### 4.2 Rotation Conventions

Let:

- `thetaRotor` = rotor angle
- `thetaCrank` = crankshaft angle

Required relationship:

```text
thetaCrank = -thetaRotor + crankPhaseBase
```

Default:

```text
crankPhaseBase = 0
```

### 4.3 Vane Angular Positions

For four equally spaced vanes, local slot angles relative to rotor are:

```text
slotPhase[i] = i * (2π / 4), for i = 0..3
```

So:

- vane 0: 0°
- vane 1: 90°
- vane 2: 180°
- vane 3: 270°

World-space vane slot direction:

```text
phi[i] = thetaRotor + slotPhase[i]
```

---

## 5. Geometry Definition

### 5.1 Stator Ellipse

The stator inner wall is a true ellipse centered at the origin.

Parameters:

- `a` = semi-major axis
- `b` = semi-minor axis
- `a > b`

Default orientation:

- major axis aligned with X axis
- minor axis aligned with Y axis

Ellipse equation:

```text
x² / a² + y² / b² = 1
```

#### 5.1.1 Recommended Initial Dimensions

Use normalized concept dimensions first:

- `a = 160`
- `b = 120`

Units may be pixels or arbitrary machine units.

This gives a moderate ellipticity that is visually clear without creating extreme vane motion.

### 5.2 Rotor

The rotor is a circle centered at the origin.

Parameter:

- `Rr` = rotor radius

Recommended initial value:

- `Rr = 85`

Constraint:

```text
Rr < b
```

This leaves sufficient radial travel for the vanes across the full ellipse.

### 5.3 Vane Slots

Each slot is radial, equally spaced, and centered on the rotor centerline.

Parameters:

- `slotCount = 4`
- `slotWidth = 12`
- `slotInnerMargin = 10`
- `slotOuterMargin = 4`

Recommended slot length:

```text
slotLength = (a - Rr) + 30
```

This length only needs to be long enough for drawing and root-joint motion.

### 5.4 Vanes

Each vane is single-sided and slides outward from the rotor body.

Parameters:

- `vaneThickness = 10`
- `tipRadius = vaneThickness / 2`
- `vaneRootInset = 18`

The vane should be drawn as a rectangular stem with a rounded endcap.

#### 5.4.1 Vane Contact Point

The vane centerline follows the radial direction `phi[i]`. The vane tip should touch the ellipse at the radial intersection point for that angle.

---

## 6. Ellipse Contact Math

For a given radial direction `phi`, the distance from the origin to the ellipse boundary is:

```text
rEllipse(phi) = 1 / sqrt((cos²(phi) / a²) + (sin²(phi) / b²))
```

This is the primary geometric driver for concept animation.

Tip point:

```text
tipX = rEllipse(phi) * cos(phi)
tipY = rEllipse(phi) * sin(phi)
```

Required vane extension beyond rotor radius:

```text
extension(phi) = rEllipse(phi) - Rr
```

Vane root point on the rotor surface centerline:

```text
rootGuideX = Rr * cos(phi)
rootGuideY = Rr * sin(phi)
```

A simple centerline body may extend from inside the slot to the tip point.

### 6.1 Contact Rule

For concept animation, the vane tip must always visually satisfy:

- continuous contact with the ellipse
- no visible gap
- no visible over-penetration

Because this is a concept-first model, the **ellipse-contact position is the master constraint**.

---

## 7. Crankshaft and Linkage Representation

### 7.1 General Arrangement

There is a separate coaxial crankshaft centered at the origin. It counter-rotates relative to the rotor at a 1:1 ratio.

Each vane has:

- one crank journal
- one connecting rod
- one revolute pin at vane root

Journal phases correspond to vane spacing.

### 7.2 Journal Phase

For initial implementation:

```text
journalPhase[i] = slotPhase[i]
```

Journal world angle:

```text
journalAngle[i] = thetaCrank + journalPhase[i]
```

### 7.3 Journal Radius

Recommended concept value:

- `Rc = 24`

### 7.4 Connecting Rod Length

Recommended concept value:

- `Lrod = 78`

These values are intentionally chosen for a plausible-looking mechanism, not for exact closure proof.

### 7.5 Journal Coordinates

```text
journalX = Rc * cos(journalAngle[i])
journalY = Rc * sin(journalAngle[i])
```

### 7.6 Vane Root Joint Location

Each vane should include a visible root-pin point somewhere inside the slot body. For concept animation, define the pin along the vane centerline a fixed offset behind the vane stem front.

Recommended:

```text
pinDistanceBehindRotorSurface = 10
```

Approximate vane pin target position:

```text
pinRadius[i] = Rr + extension(phi[i]) * 0.35
pinX = pinRadius[i] * cos(phi[i])
pinY = pinRadius[i] * sin(phi[i])
```

This allows rods to be drawn cleanly and plausibly.

#### 7.6.1 Important Note

The exact crank-slider geometry required to perfectly reproduce the true ellipse may not be matched by a simple fixed rod-length mechanism. For this concept animation:

- **ellipse-contact motion is authoritative**
- rods and journals are rendered as synchronized mechanism elements
- if small geometric mismatch appears, the vane root pin may be treated as a visualized driven point rather than a strict solved linkage closure point

This is acceptable because the user explicitly requested a **pure concept animation**.

---

## 8. External Gear Synchronization

Although the crankshaft and rotor are coaxial in the rendered mechanism, the animation should indicate that their opposite 1:1 motion is maintained by external gears.

### 8.1 Gear Logic

Use:

```text
omegaCrank = -omegaRotor
```

### 8.2 Rendering Suggestion

Include two small off-to-side conceptual gears for illustration only:

- gear A labeled “Rotor Drive”
- gear B labeled “Crank Drive”

These do not need to be mechanically connected to the coaxial shafts in a physically exact way. They may simply communicate synchronization conceptually.

Alternative: show text annotation:

```text
Counter-rotating 1:1 via external gears
```

---

## 9. Porting Specification

### 9.1 Port Locations

Port centers are specified in degrees measured counterclockwise from +X:

- inlet 1 center: `10°`
- outlet 1 center: `170°`
- inlet 2 center: `190°`
- outlet 2 center: `350°`

These are symmetric in two opposed pairs.

### 9.2 Estimated Port Width

Because exact dimensions were not specified, estimate based on the scale of the machine and the absence of a closed compression zone.

Recommended initial angular width per port:

- `portWidth = 24°`

Thus each port spans ±12° around its center.

This gives:

- inlet 1: `[-2°, 22°]`
- outlet 1: `[158°, 182°]`
- inlet 2: `[178°, 202°]`
- outlet 2: `[338°, 2°]` with wraparound handling

#### 9.2.1 Rationale

This width is wide enough to be visually obvious and to avoid accidental dead zones, while still leaving distinct transition regions between ports.

### 9.3 Port Rendering

Ports should be drawn as highlighted stator-wall arc segments:

- inlet ports in a cool color or hatch
- outlet ports in a warm color or hatch
- labels optional but recommended

### 9.4 Chamber/Port State Rule

Because there is no closed compression zone requirement, chamber state may transition directly from:

- suction
- to discharge

depending on angular exposure to the next port region.

For the concept animation, each chamber can be classified by the angular position of its leading boundary midpoint.

---

## 10. Chamber Definition

### 10.1 Chamber Topology

With four vanes, the annular region is divided into **four active chambers** between adjacent vane centerlines.

Each chamber is bounded by:

- one vane trailing side
- one vane leading side
- the arc of the stator wall between their tip contact points
- the corresponding arc or contour of the rotor outer circle between slot lines

### 10.2 Chamber Indexing

Let chamber `i` be the region between:

- vane `i`
- vane `(i + 1) mod 4`

following positive angular order.

### 10.3 Chamber Polygon Approximation

For rendering and area calculation, each chamber may be approximated by a polygon made from:

1. rotor arc from `phi[i]` to `phi[i+1]`
2. radial/edge transition to vane `i+1` tip
3. stator arc from tip `i+1` back to tip `i`
4. radial/edge transition back to vane `i` at rotor surface

This is sufficient for concept visualization.

---

## 11. Chamber Area Calculation

### 11.1 Requirement

Each chamber’s area should be numerically estimated and displayed live.

### 11.2 Recommended Numerical Method

Use sampled boundary points.

#### 11.2.1 Build the chamber polygon from:

- `NrotorArc` sampled points along the rotor circular arc
- one or two points on each vane side
- `NstatorArc` sampled points along the stator arc

Recommended:

- `NrotorArc = 16`
- `NstatorArc = 24`

### 11.3 Polygon Area Formula

Use the shoelace formula:

```text
Area = 0.5 * abs(sum over i of (x_i * y_{i+1} - y_i * x_{i+1}))
```

### 11.4 Display

Display for each chamber:

- chamber index
- current area
- optional state: expanding or contracting

Determine state by comparing current area to previous frame area.

---

## 12. Animation Logic

### 12.1 Time Integration

Use a stable frame-based update.

Parameters:

- `rpmRotor = 30` for initial concept speed
- `omegaRotor = rpmRotor * 2π / 60`

At each frame:

```text
thetaRotor += omegaRotor * dt
thetaCrank = -thetaRotor + crankPhaseBase
```

Normalize angles to `[0, 2π)` where convenient.

### 12.2 Per-Frame Update Sequence

For each frame:

1. update time
2. update `thetaRotor`
3. compute `thetaCrank`
4. for each vane:
   - compute `phi[i]`
   - compute ellipse contact radius `rEllipse(phi[i])`
   - compute vane extension
   - compute tip point
   - compute root/pin point
   - compute journal point
5. construct chamber boundaries
6. estimate chamber areas
7. classify chamber states
8. classify port exposure
9. render all geometry

---

## 13. Rendering Requirements

### 13.1 Must Show

The animation must show all of the following:

- stator ellipse
- rotor circle
- four radial slots
- four vanes
- four vane tips touching stator
- separate crankshaft
- four eccentric journals
- four connecting rods
- indication of counter-rotation
- inlet and outlet ports
- all chamber regions
- chamber area values

### 13.2 Rendering Order

Recommended order:

1. background
2. stator outer body
3. stator inner ellipse
4. port arcs
5. chamber fills
6. rotor body
7. rotor slots
8. vanes
9. crankshaft
10. journals
11. rods
12. labels and arrows
13. numeric chamber data

### 13.3 Chamber Visualization

Shade all chamber regions distinctly.

Recommended strategy:

- use four semi-transparent alternating fills
- overlay text for chamber area near chamber centroid
- mark expanding chambers with `↑A`
- mark contracting chambers with `↓A`

### 13.4 Labels

Recommended labels:

- Rotor
- Stator
- Vane 1..4
- Crankshaft
- Journal 1..4
- Inlet
- Outlet

---

## 14. Suggested Initial Parameter Set

Use these as the first runnable defaults.

```text
a = 160
b = 120
Rr = 85

slotCount = 4
slotWidth = 12
vaneThickness = 10
tipRadius = 5

Rc = 24
Lrod = 78

rpmRotor = 30
crankPhaseBase = 0

portCentersDeg = [10, 170, 190, 350]
portTypes = [Inlet, Outlet, Inlet, Outlet]
portWidthDeg = 24
```

These values are intended to produce a clear animation, not final machine feasibility.

---

## 15. Recommended Software Structure

### 15.1 Core Types

Copilot should create types similar to the following.

#### 15.1.1 `MachineConfig`

Stores all constant machine parameters.

Suggested fields:

- `double SemiMajorA`
- `double SemiMinorB`
- `double RotorRadius`
- `int VaneCount`
- `double SlotWidth`
- `double VaneThickness`
- `double TipRadius`
- `double CrankRadius`
- `double RodLength`
- `double RotorRpm`
- `double CrankPhaseBase`
- `List<PortSpec> Ports`

#### 15.1.2 `PortSpec`

Suggested fields:

- `double CenterAngleRad`
- `double WidthAngleRad`
- `PortType Type`

#### 15.1.3 `VaneState`

Suggested fields:

- `int Index`
- `double SlotPhase`
- `double WorldAngle`
- `double EllipseRadius`
- `double Extension`
- `Vector2 TipPoint`
- `Vector2 RootGuidePoint`
- `Vector2 PinPoint`
- `Vector2 JournalPoint`

#### 15.1.4 `ChamberState`

Suggested fields:

- `int Index`
- `List<Vector2> BoundaryPoints`
- `double Area`
- `double PreviousArea`
- `bool IsExpanding`
- `PortType? ActivePortType`
- `Vector2 LabelPoint`

#### 15.1.5 `MachineState`

Suggested fields:

- `double Time`
- `double ThetaRotor`
- `double ThetaCrank`
- `VaneState[] Vanes`
- `ChamberState[] Chambers`

### 15.2 Helper Math Functions

Required helpers:

- `double NormalizeAngle(double angle)`
- `double DegToRad(double deg)`
- `double RadToDeg(double rad)`
- `Vector2 Polar(double r, double angle)`
- `double EllipseRadius(double phi, double a, double b)`
- `List<Vector2> SampleEllipseArc(double a, double b, double ang0, double ang1, int samples)`
- `List<Vector2> SampleCircleArc(double r, double ang0, double ang1, int samples)`
- `double PolygonArea(List<Vector2> pts)`
- `Vector2 PolygonCentroid(List<Vector2> pts)`

---

## 16. Chamber Port Classification

### 16.1 Chamber Representative Angle

For concept logic, define a chamber representative angle:

```text
chamberMidAngle[i] = midpoint angle between phi[i] and phi[i+1]
```

Use wraparound-safe averaging.

### 16.2 Port Exposure Rule

If `chamberMidAngle` lies within a port span, assign that chamber to that port type.

This is a simplification but adequate for concept animation.

#### 16.2.1 Alternative Better Rule

Optionally determine whether the **stator arc of the chamber** overlaps a port arc. If so, mark it as exposed to that port.

This is preferred if easy to implement.

---

## 17. UI and Interaction Recommendations

Optional but useful controls:

- Start / Pause
- Reset
- Speed slider
- Show / Hide rods
- Show / Hide chamber labels
- Show / Hide area values
- Show / Hide port arcs
- Toggle “debug outlines”
- Toggle “show angle markers”

Optional numeric debug overlay:

- `thetaRotor`
- `thetaCrank`
- area of each chamber
- area derivative sign
- active port for each chamber

---

## 18. Acceptance Criteria

Copilot’s result is acceptable if all of the following are true:

1. A runnable C# 2D animation is produced.
2. The stator is drawn as a true ellipse.
3. The rotor is drawn as a centered circle.
4. Four vanes are shown in equally spaced radial slots.
5. Vanes move radially as rotor angle changes.
6. Vane tips stay in visible contact with the ellipse.
7. Rotor and crankshaft counter-rotate at 1:1.
8. One journal and one rod are shown per vane.
9. Four chambers are rendered and updated continuously.
10. Chamber areas are calculated and displayed.
11. Ports are shown at the specified four angular positions.
12. The code is structured clearly enough for later extension.
13. The animation is simple, understandable, and mechanically plausible as a concept model.

---

## 19. Known Simplifications and Non-Goals

The first implementation does **not** need to prove full physical manufacturability or dynamic correctness.

The following are intentionally out of scope for v1:

- exact linkage-closure solution proving perfect ellipse generation
- contact stress analysis
- leakage modeling
- pressure simulation
- fluid momentum or compressibility
- friction or wear
- bearing loads
- side-plate sealing model
- exact port timing optimization
- thermal effects
- 3D geometry

These may be added later.

---

## 20. Recommended Build Strategy for Copilot

Copilot should build the project in this order:

### Phase 1
Create the static drawing:

- ellipse
- rotor
- four slots
- four vanes at one angle

### Phase 2
Animate rotor angle and compute vane ellipse-contact positions.

### Phase 3
Add counter-rotating crankshaft, journals, and rods.

### Phase 4
Construct and fill all four chambers.

### Phase 5
Compute live chamber areas.

### Phase 6
Add ports and chamber-port classification.

### Phase 7
Add labels, controls, and debug overlays.

---

## 21. Explicit Copilot Implementation Prompt
Explicit Copilot Implementation Prompt
Use the following as the direct implementation brief.
Build a C# 2D animation of a four-vane elliptical rotary pump concept. The machine has a fixed true elliptical stator centered at the origin, a circular rotor centered at the same point, and four equally spaced radial vane slots. Each vane is single-sided, slides radially, and has a rounded tip that stays in continuous contact with the ellipse. Vane tip position should be driven by the exact radial intersection of the vane angle with the ellipse using r(phi) = 1 / sqrt((cos(phi)^2 / a^2) + (sin(phi)^2 / b^2)).
Add a separate coaxial crankshaft that counter-rotates at 1:1 relative to the rotor. Give each vane a dedicated eccentric journal and connecting rod, with one journal per vane and phase angles matching vane spacing. The linkage can be rendered conceptually; ellipse contact is the master constraint for vane motion.
Draw four chamber regions between adjacent vanes, compute each chamber area numerically from sampled boundary points, and display the live area values. Add stator wall ports centered at 10°, 170°, 190°, and 350°, with estimated width 24° each and types inlet, outlet, inlet, outlet respectively.
Keep the project mechanically plausible but simple. Prioritize clean code, clear math helpers, and a working animation over advanced physics or polished UI.