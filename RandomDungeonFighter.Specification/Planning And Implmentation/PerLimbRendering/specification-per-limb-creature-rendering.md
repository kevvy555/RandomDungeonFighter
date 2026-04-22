# Per-Limb Creature Rendering System - Specification

## 1. Overview

Replace the current 7-slot composite-sprite renderer (`CharacterBodyRenderer`) with a **per-limb rendering system** that draws every `BodyPartComponent` individually on every creature (players and monsters). Provide two rendering modes:

- **Texture Mode** (default): One texture per `BodyPartType` per species, loaded dynamically. Falls back to debug rendering when a texture is missing.
- **Debug Mode** (F10 toggle): Light pink filled rounded shapes with dark red outlines. Organ visibility. Equipment overlays in grey. Transparency panel for X-ray inspection.

Both modes share identical layout computation, animation, Z-ordering, and severed-limb behaviour. The only difference is how each limb is drawn.

---

## 2. Design Decisions (from Q&A)

| # | Decision |
|---|----------|
| 1 | **Computed layout (option b)** in GraphicsEngine. No skeleton data in Core. Supports multi-head, multi-arm, random layouts. Symmetric distribution for now. |
| 2 | **Distinct rounded shapes per part type.** Head = ellipse. All others = rounded rectangles. Sized from `Width`/`Height` on `BodyPartComponent`. |
| 3 | **One texture per BodyPartType per species** (~13+ external textures). Missing textures fall back to debug rendering for that part. |
| 4 | **Texture mirroring** for symmetric pairs. Load one texture, flip horizontally for opposite side. |
| 5 | **Chained sine-wave rotations** down limb hierarchy (shoulder drives upper arm, which drives lower arm, etc.). |
| 6 | **Equipment rendered in debug mode** as grey overlays with dark grey outlines, reflecting actual coverage area (may not cover the full limb). |
| 7 | **Dynamic per-species texture loading** for severed limbs. Debug rendering is the universal fallback. |
| 8 | **F10 toggles debug mode globally** for all creature bodies (players + monsters). Severed projectiles, dropped limbs, and non-body elements are unaffected. |
| 9 | **Organs visible in both modes.** Debug mode has a transparency panel (checkboxes per part) to make external parts 50% transparent, revealing internal organs. |
| 10 | **Corpses render as limb-based frozen pose** with severed parts absent (replaces single dead sprite). |
| 11 | **Dynamic Z-ordering** based on facing direction. Parts further from camera draw first. |
| 12 | **Non-humanoid parts (Tail, Wing, Antenna, Mandible)** included in spec with layout rules. |
| 13 | **Small extremities (Fingers, Toes, Eyes, Ears, Nose)** always rendered individually, true to the body model. |

---

## 3. Architecture

### 3.1 Project Boundaries

```
Core (engine-agnostic)
  Physical/Components/BodyPartComponent.cs  -- add SideIndex property
  Physical/Species/SpeciesBodyGenerator.cs  -- assign SideIndex at generation

GraphicsEngine (rendering)
  Rendering/Layout/CreatureBodyLayout.cs          -- layout calculator
  Rendering/Layout/LimbLayoutEntry.cs             -- per-part position/size output
  Rendering/Layout/LimbHierarchyRules.cs          -- implicit anatomical hierarchy
  Rendering/CreatureLimbRenderer.cs               -- unified renderer (replaces CharacterBodyRenderer)
  Rendering/Strategies/ILimbDrawStrategy.cs        -- draw strategy interface
  Rendering/Strategies/TextureLimbDrawStrategy.cs  -- texture mode
  Rendering/Strategies/DebugLimbDrawStrategy.cs    -- debug mode
  Rendering/SeveredLimbManager.cs                  -- generalise for per-species textures + debug
  Rendering/DebugTransparencyPanel.cs              -- UI checkboxes for part transparency
  Rendering/RenderModeState.cs                     -- global debug toggle state
```

### 3.2 Dependency Flow

```
DungeonGameScene
  --> CreatureLimbRenderer (one per creature, or pooled per species)
        --> CreatureBodyLayout (computes positions)
        --> ILimbDrawStrategy (TextureLimbDrawStrategy or DebugLimbDrawStrategy)
        --> RenderModeState (reads debug flag)
  --> SeveredLimbManager (projectiles use same strategy pattern)
  --> DebugTransparencyPanel (reads/writes transparency set)
```

### 3.3 Relationship to Existing Code

| Current Class | Fate |
|---------------|------|
| `CharacterBodyRenderer` | **Replaced** by `CreatureLimbRenderer`. Retired after migration. |
| `MonsterRenderer` | **Refactored** to use `CreatureLimbRenderer` per species instead of `CharacterBodyRenderer`. Walk cycle, health bar, blood splatter logic retained. |
| `DungeonTileRenderer` | Updated to use `CreatureLimbRenderer` for player draw calls. |
| `SeveredLimbManager` | **Extended** with species-aware texture loading + debug draw path. |
| `WoundLineRenderer` | **Retained**. Called by `TextureLimbDrawStrategy` per limb (same as today, but on individual parts). |

---

## 4. Core Changes

### 4.1 `BodyPartComponent` - Add `SideIndex`

```
Property: int SideIndex { get; set; }
```

- **Purpose**: Identifies which side of the body this part belongs to for symmetric distribution.
- **Values**: 0-based index. For a humanoid with 2 arms: left arm = 0, right arm = 1. For a 4-armed creature: 0, 1, 2, 3.
- **Default**: 0 for unpaired parts (Head, Torso).
- **Assigned by**: `SpeciesBodyGenerator` during generation, based on instance index within the slot count.
- **Rationale**: The flat body-part list has no parent-child linkage for external parts (only organs have `ParentBodyPartId`). `SideIndex` lets the layout calculator pair upper arm 0 with lower arm 0, hand 0, fingers 0-3, etc.

### 4.2 `SpeciesBodyGenerator` - Assign SideIndex

When generating N instances of a slot:
- Instance `i` gets `SideIndex = i`.
- Sub-parts inherit their parent's `SideIndex` (so Eye 0 under Head 0 gets SideIndex 0).
- Organs retain `SideIndex = 0` (irrelevant for organ rendering position; they render inside their container).

### 4.3 No Other Core Changes

- No MonoGame/Nez types introduced into Core.
- `BodyPartType` enum unchanged.
- `BodyPartSlotTemplate`, `SpeciesDefinition` unchanged.
- The implicit anatomical hierarchy (Torso → UpperArm → LowerArm → Hand → Finger) is encoded in GraphicsEngine's `LimbHierarchyRules`, not in Core.

---

## 5. Layout System

### 5.1 `CreatureBodyLayout`

**Input**: `IReadOnlyList<BodyPartComponent>` (the creature's current body parts)

**Output**: `List<LimbLayoutEntry>` - one per renderable body part, containing:
- `BodyPartComponent Part` - reference to the part
- `Vector2 RestOffset` - normalised offset from creature centre (torso-width = 1.0)
- `Vector2 NormSize` - normalised draw size (width, height relative to torso width)
- `int DrawOrder` - base draw order (0 = furthest back; higher = on top)
- `BodyPartType ParentPartType` - which part this chains from (for animation)
- `int SideIndex` - which side (for symmetric mirroring)
- `bool IsOrgan` - true for internal organs
- `bool IsLeftSide` - true if SideIndex is on the left (odd/even convention)

### 5.2 `LimbHierarchyRules` - Implicit Anatomical Hierarchy

Encodes the parent-child attachment rules. This is the **only place** that knows the anatomical tree structure. Kept in GraphicsEngine so Core remains engine-agnostic.

**Hierarchy Tree:**
```
Torso (root)
  +-- Head
  |     +-- Eye (sub-part, inside head bounds)
  |     +-- Ear (sub-part, sides of head)
  |     +-- Nose (sub-part, front of head)
  |     +-- Antenna (sub-part, top of head)
  |     +-- Mandible (sub-part, bottom-front of head)
  |     +-- [Brain] (organ, inside head)
  +-- UpperArm (per side)
  |     +-- LowerArm
  |           +-- Hand
  |                 +-- Finger (distributed across hand width)
  +-- UpperLeg (per side)
  |     +-- LowerLeg
  |           +-- Foot
  |                 +-- Toe (distributed across foot width)
  +-- Tail (extends behind torso)
  +-- Wing (upper back of torso, per side)
  +-- [Heart] (organ, inside torso)
  +-- [Lung] (organ, inside torso)
  +-- [Liver] (organ, inside torso)
  +-- [Kidney] (organ, inside torso)
  +-- [Stomach] (organ, inside torso)
```

### 5.3 Layout Computation Rules

All offsets are **normalised to torso width = 1.0** and converted to pixels at draw time.

#### 5.3.1 Root: Torso
- Position: centre (0, 0)
- Size: `(1.0, torsoHeight/torsoWidth)` normalised

#### 5.3.2 Head
- Position: top-centre of torso, offset `(0, -(torsoNormH * 0.5 + headNormH * 0.4))`
- Size: `(headW/torsoW, headH/torsoW)`

#### 5.3.3 Arms (per side, symmetric)
- **UpperArm**: Attaches at torso shoulder. Left side: `(-0.5 - armNormW * 0.5, -torsoNormH * 0.2)`. Right side: mirrored X.
- **LowerArm**: Chains below UpperArm. Offset from UpperArm pivot: `(0, upperArmNormH * 0.9)`
- **Hand**: Chains below LowerArm. Offset: `(0, lowerArmNormH * 0.9)`
- **Finger**: Distributed across hand width. 4 fingers per hand (split by SideIndex). Offset from hand bottom, fanned horizontally.

#### 5.3.4 Legs (per side, symmetric)
- **UpperLeg**: Attaches at torso bottom. Left side: `(-0.2, torsoNormH * 0.5)`. Right side: mirrored X.
- **LowerLeg**: Chains below UpperLeg. Offset: `(0, upperLegNormH * 0.9)`
- **Foot**: Chains below LowerLeg. Offset: `(0, lowerLegNormH * 0.9)`
- **Toe**: Distributed across foot width, similar to fingers.

#### 5.3.5 Head Sub-Parts
- **Eye**: Inside head bounds, `(+/-headNormW * 0.25, -headNormH * 0.1)` per side
- **Ear**: Sides of head, `(+/-headNormW * 0.5, 0)` per side
- **Nose**: Front-centre, `(0, headNormH * 0.15)`
- **Antenna**: Top of head, `(+/-headNormW * 0.15, -headNormH * 0.5)` per side
- **Mandible**: Bottom-front of head, `(+/-headNormW * 0.2, headNormH * 0.4)` per side

#### 5.3.6 Other Appendages
- **Tail**: Back of torso, `(0, torsoNormH * 0.5 + tailNormH * 0.3)` (below torso in top-down view)
- **Wing**: Upper back, `(+/-torsoNormW * 0.4, -torsoNormH * 0.3)` per side

#### 5.3.7 Organs
- Positioned inside their container part at a fixed fractional offset:
  - **Brain**: centre of Head, 60% of head size
  - **Heart**: left-centre of Torso, `(-0.15, -0.1)` relative to torso centre
  - **Lung**: `(+/-0.2, -0.15)` per side within Torso
  - **Liver**: right of Torso centre, `(0.15, 0.15)`
  - **Kidney**: `(+/-0.2, 0.2)` per side within Torso
  - **Stomach**: centre of Torso, `(0, 0.1)`
- Organs are always drawn **behind** their container part (lower draw order) so they're hidden unless the container is transparent.

#### 5.3.8 Multi-Limb Distribution

When a creature has N instances of a part type on one axis (e.g., 4 arms = 2 per side):
- Distribute vertically along the torso edge, evenly spaced.
- For 2 arms per side: upper at `torsoNormH * -0.15`, lower at `torsoNormH * 0.15`.
- General formula for M parts on one side: spread from `-torsoNormH * 0.3` to `+torsoNormH * 0.3`, evenly spaced.

When a creature has multiple heads:
- Distribute horizontally across the top of the torso.
- 2 heads: `(+/-torsoNormW * 0.25, ...)`. 3 heads: `(-0.3, 0, +0.3)` etc.

### 5.4 Severed Part Handling

When `BodyPartComponent.IsSevered == true`:
- The part and all its children (sub-parts, chained limbs) are **excluded** from the layout output.
- Example: If UpperArm is severed, UpperArm + LowerArm + Hand + Fingers on that side are all excluded.
- Organs inside a severed container are also excluded.

---

## 6. Animation System

### 6.1 Walk Cycle (Chained Sine-Wave)

Retain the existing sine-wave approach but chain rotations down the limb hierarchy.

**Walk cycle phase**: `t` (0 to 2pi), advanced at `WalkCycleSpeed * deltaTime` when moving.

**Per-part animation:**

| Part | Rotation | Translation |
|------|----------|-------------|
| Torso | `sin(t) * BodyTwistAmplitude` (3 deg) | None |
| Head | Inherits torso twist | None |
| UpperArm (L) | `sin(t) * ArmSwingAmplitude` (15 deg) | `sin(t) * ArmStride` along Y |
| UpperArm (R) | `-sin(t) * ArmSwingAmplitude` | `-sin(t) * ArmStride` |
| LowerArm | Inherits parent rotation + `sin(t) * 0.5 * ArmSwingAmplitude` (dampened) | Chained from parent |
| Hand | Inherits parent rotation + `sin(t) * 0.3 * ArmSwingAmplitude` | Chained |
| Finger | Inherits hand rotation (rigid) | Chained |
| UpperLeg (L) | `sin(t) * FootStrideAmplitude` (10 deg) | `sin(t) * FootStride` |
| UpperLeg (R) | `-sin(t) * FootStrideAmplitude` | `-sin(t) * FootStride` |
| LowerLeg | Inherits parent + `sin(t) * 0.4 * FootStrideAmplitude` | Chained |
| Foot | Inherits parent rotation | Chained |
| Toe | Inherits foot rotation (rigid) | Chained |
| Tail | `sin(t) * TailSwayAmplitude` (8 deg) opposite to torso twist | None |
| Wing | `sin(t * 2) * WingFlapAmplitude` (20 deg) — double frequency | None |

**Side alternation**: Left/right alternate. Left parts use `sin(t)`, right parts use `sin(t + pi)` = `-sin(t)`.

**Multi-limb pairs**: When multiple arms exist on one side, stagger phase slightly: arm `i` on a side uses `sin(t + i * pi/6)` for visual variety.

### 6.2 Attack Animation

Weapon swing rotation is applied to the weapon-holding hand's entire arm chain:
- UpperArm → LowerArm → Hand all receive the swing rotation additively.
- Non-weapon arms are unaffected.

### 6.3 Rest Pose

When not moving, `t` smoothly returns to 0 (same logic as current implementation). All parts return to their rest offsets with no rotation.

---

## 7. Rendering Modes

### 7.1 `ILimbDrawStrategy` Interface

```
void DrawLimb(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
              float pixelSize, float totalRotation, float transparency)
void DrawOrgan(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
               float pixelSize, float totalRotation, float transparency)
void DrawEquipment(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
                   float pixelSize, float totalRotation, WornItemEntry item)
```

### 7.2 Texture Mode (`TextureLimbDrawStrategy`)

- Loads one texture per `BodyPartType` per species.
- **Texture naming convention**: `Images/Creatures/{SpeciesId}/Limbs/{BodyPartType}` (e.g., `Images/Creatures/Orc/Limbs/UpperArm`).
- If `BodyPartComponent.SpritePathTemplate` is set, use that path instead.
- **Mirroring**: Right-side parts drawn with `SpriteEffects.FlipHorizontally`.
- **Missing texture fallback**: If a texture fails to load for a part, delegate to `DebugLimbDrawStrategy.DrawLimb` for that specific part. This means a creature can have a mix of textured and debug-rendered parts.
- **Wound lines**: `WoundLineRenderer` is called on each textured part (same overlay approach as current system, but per individual limb instead of per visual group).
- **Organs in texture mode**: Rendered as small textured sprites inside their container. Uses the same species texture path convention: `Images/Creatures/{SpeciesId}/Organs/{OrganType}`. Falls back to debug style if missing.

### 7.3 Debug Mode (`DebugLimbDrawStrategy`)

#### 7.3.1 External Parts

- **Fill**: Light pink (`Color(255, 200, 200, alpha)`) where alpha is 255 normally, or 128 when transparency is active for that part.
- **Outline**: Dark red (`Color(180, 40, 40)`), 2px width.
- **Shape**: Rounded rectangle for all parts except Head. Head = ellipse.
- **Corner radius** for rounded rectangles: `min(partPixelWidth, partPixelHeight) * 0.2`
- **Size**: Derived from `BodyPartComponent.Width` and `BodyPartComponent.Height`, scaled to screen pixels via the layout's normalised size.

#### 7.3.2 Organs

- **Fill**: Distinct colour per organ type:
  - Brain: `Color(220, 180, 220)` (light purple)
  - Heart: `Color(220, 100, 100)` (muted red)
  - Lung: `Color(180, 200, 220)` (light blue)
  - Liver: `Color(160, 120, 80)` (brown)
  - Kidney: `Color(180, 140, 100)` (tan)
  - Stomach: `Color(200, 200, 160)` (pale yellow)
  - Eye: `Color(240, 240, 220)` (off-white)
- **Outline**: `Color(100, 60, 60)` (dark brown), 1px width.
- **Shape**: Ellipse for all organs.
- **Visibility**: Organs render behind their container part. When the container's transparency is active (50% alpha), organs become visible through it.

#### 7.3.3 Equipment Overlays

- **Fill**: Medium grey (`Color(160, 160, 160, 180)`).
- **Outline**: Dark grey (`Color(80, 80, 80)`), 1px width.
- **Shape**: Same rounded rectangle as the limb, but sized to reflect actual coverage. Coverage is determined by the `WornItemEntry`'s coverage data. If coverage data indicates partial coverage, the overlay is proportionally smaller than the limb.
- **Draw order**: On top of the limb, below wound lines.
- **Visible in debug mode only**: Texture mode renders equipment via its own textures (future scope) or not at all for now.

#### 7.3.4 Wound Indicators (Debug Mode)

In debug mode, wounds are shown as:
- **Scratches**: Thin dark lines on the limb surface (1px, `Color(120, 40, 40)`).
- **Cuts**: Medium lines (2px, `Color(160, 30, 30)`).
- **Deep wounds**: Thick lines (3px, `Color(180, 20, 20)`).
- Uses the same `WoundLineRenderer` logic as texture mode — applied on top of the debug shape.

---

## 8. Debug Transparency Panel

### 8.1 Purpose

Allows the player to make individual body part types semi-transparent in debug mode, enabling X-ray inspection of organs and internal structure.

### 8.2 UI Layout

- **Position**: Middle-left of screen, vertically centred.
- **Visibility**: Only shown when debug mode is active (F10).
- **Controls**: One checkbox per external `BodyPartType` present on the viewed creature.
- **Label**: Part type name (e.g., "Head", "Torso", "UpperArm").
- **Behaviour**: Checking a box sets that part type to 50% transparency for all creatures.
- **Default state**: All unchecked (fully opaque).
- **Scroll**: If more than ~12 part types, the panel scrolls vertically.

### 8.3 Transparency Effect

- Checked part types render at 50% alpha (`alpha = 128`).
- Organs inside transparent parts become visible (they render at full alpha behind the now-transparent container).
- Equipment overlays on transparent parts also render at 50% alpha.

---

## 9. Z-Ordering (Dynamic)

### 9.1 Facing-Based Draw Order

The creature's facing angle determines which parts are "further from camera" and should draw first.

**Facing angle**: 0 = up (north), increases clockwise. This is a top-down game.

**Algorithm**:
1. For each `LimbLayoutEntry`, compute a **depth score** based on its offset relative to the creature centre, projected onto the facing direction.
2. `depthScore = dot(partOffset, facingDirection)` where `facingDirection` is the unit vector of the facing angle.
3. Parts with **higher** depth scores (further "forward" in the facing direction) are further from the camera and draw **first** (lower layer).
4. Parts with **lower** depth scores (behind the creature's facing) are closer to the camera and draw **last** (on top).

**Tie-breaking**: When depth scores are equal (symmetric parts), use a fixed priority:
- Legs before Torso before Arms before Head.
- Organs before their container.
- Equipment after the limb it's on.

### 9.2 Organ Draw Order

Organs always draw **immediately before** their container part, so:
- Container at 50% transparency → organ is visible beneath.
- Container at full opacity → organ is hidden behind.

---

## 10. Severed Limb System Changes

### 10.1 Per-Species Dynamic Textures

**Current**: `SeveredLimbManager.LoadTextures()` hardcodes Orc limb texture paths.

**New**: Replace with a dynamic per-species texture cache:
- `LoadSpeciesTextures(string speciesId, Func<string, Texture2D?> loadTexture)` — loads all limb textures for a species using the convention `Images/Creatures/{SpeciesId}/Limbs/{BodyPartType}`.
- Internal dictionary: `Dictionary<(string SpeciesId, BodyPartType), Texture2D?>`.
- `Spawn()` accepts a `speciesId` parameter.
- `Draw()` looks up the species+part texture. Falls back to debug rendering if null.

### 10.2 Spawn Extension

Add `speciesId` parameter to `Spawn()`:
```
void Spawn(float screenX, float screenY,
    BodyPartType partType, double mass, double damageDealt,
    float directionX, float directionY,
    float worldX, float worldY,
    int depthLevel, int dungeonIndex,
    float tileSize,
    string speciesId)        // NEW
```

`SeveredLimbProjectile` struct gains a `string SpeciesId` field.

### 10.3 Debug Mode Drawing

When `RenderModeState.IsDebugMode` is true, severed limb projectiles draw using the debug style:
- Same rounded rectangle / ellipse shape as the body part in debug mode.
- Light pink fill + dark red outline.
- Tumble rotation and shadow rendering unchanged.

### 10.4 Cascade Rendering

When a limb is severed, **all child parts** should also spawn as separate projectiles:
- Severing UpperArm spawns: UpperArm + LowerArm + Hand + Fingers as individual projectiles.
- Each has its own arc with slight random scatter from the parent's trajectory.
- This is already partially handled by `SeveranceService` in Core (it marks child parts as severed). The rendering layer needs to spawn a projectile per severed child part.

### 10.5 Dropped Limbs on Floor

`DroppedLimb` items on the floor render using the same strategy:
- Texture mode: species-specific limb texture.
- Debug mode: pink rounded shape with red outline.
- Size from `SeveredLimbManager.PartTypeToSize()` (already exists, may need adjustment to use actual body part dimensions).

---

## 11. Corpse Rendering Changes

### 11.1 Current State

Corpses render as a single "dead" sprite per species (`_deadSprites[speciesId]`).

### 11.2 New Behaviour

Corpses render as a **frozen limb-based pose**:
- Use `CreatureLimbRenderer` with the corpse's body parts.
- Walk cycle phase = 0 (rest pose, frozen).
- Facing angle = `DeathState.FacingAngleAtDeath`.
- Severed parts absent from render (handled by layout excluding `IsSevered` parts).
- Equipment still visible on remaining parts.
- Blood splatters render on top (existing logic retained).
- Debug mode applies to corpses too (pink shapes instead of textures).

### 11.3 Stack Scaling

Retain existing stack-based size scaling for corpse piles: `bodySize * (1 + 0.15 * (stackHeight - 1))`.

---

## 12. Global Debug Toggle

### 12.1 `RenderModeState`

Static or singleton class in `GraphicsEngine.Rendering`:

```
bool IsDebugMode { get; set; }   // toggled by F10
```

- **Default**: `false` (texture mode).
- **Toggle**: F10 key press (checked in scene Update loop, on key-down edge).
- **Scope**: All creature body rendering. Does NOT affect:
  - Tile rendering
  - UI elements
  - Collision debug overlays (separate toggle)
  - Blood splatters
  - Floating text
  - Health/stamina bars

### 12.2 F10 Key Handling

In `DungeonGameScene.Update()`:
```
if (currentKeyboard.IsKeyDown(Keys.F10) && !_prevKeyboard.IsKeyDown(Keys.F10))
    RenderModeState.IsDebugMode = !RenderModeState.IsDebugMode;
```

### 12.3 Debug Panel Visibility

The transparency checkbox panel appears/disappears with `RenderModeState.IsDebugMode`.

---

## 13. Migration Strategy

### 13.1 Phase 1: Core + Layout

1. Add `SideIndex` to `BodyPartComponent`.
2. Update `SpeciesBodyGenerator` to assign `SideIndex`.
3. Implement `LimbHierarchyRules` in GraphicsEngine.
4. Implement `CreatureBodyLayout` layout calculator.
5. Implement `LimbLayoutEntry` model.

### 13.2 Phase 2: Renderers

6. Implement `ILimbDrawStrategy` interface.
7. Implement `DebugLimbDrawStrategy` (debug shapes — can test immediately without textures).
8. Implement `TextureLimbDrawStrategy` (texture loading, mirroring, fallback).
9. Implement `CreatureLimbRenderer` (animation, Z-ordering, strategy delegation).

### 13.3 Phase 3: Integration

10. Implement `RenderModeState` + F10 toggle.
11. Refactor `MonsterRenderer` to use `CreatureLimbRenderer`.
12. Refactor `DungeonTileRenderer` player draw to use `CreatureLimbRenderer`.
13. Update `SeveredLimbManager` for per-species + debug support.
14. Update corpse rendering to use limb-based frozen pose.
15. Implement `DebugTransparencyPanel` UI.

### 13.4 Phase 4: Cleanup

16. Remove old `CharacterBodyRenderer` (or keep as deprecated fallback for one release).
17. Update texture content pipeline: ensure species limb texture folders exist (Orc first, others fall back to debug).
18. Update `SeveredLimbInfo` / `SeveranceReport` to include `SpeciesId`.

---

## 14. Texture Asset Requirements

### 14.1 Per-Species Folder Structure

```
Content/Images/Creatures/{SpeciesId}/Limbs/
  Head.png
  Torso.png
  UpperArm.png
  LowerArm.png
  Hand.png
  Finger.png
  UpperLeg.png
  LowerLeg.png
  Foot.png
  Toe.png
  Ear.png
  Eye.png
  Nose.png
  Tail.png          (if species has one)
  Wing.png          (if species has one)
  Antenna.png       (if species has one)
  Mandible.png      (if species has one)

Content/Images/Creatures/{SpeciesId}/Organs/
  Brain.png
  Heart.png
  Lung.png
  Liver.png
  Kidney.png
  Stomach.png
```

### 14.2 Existing Assets

The existing Orc limb textures at `Images/Monsters/Orc/Limbs/` can be moved/aliased to the new convention: `Images/Creatures/Orc/Limbs/`.

### 14.3 Fallback Chain

For any missing texture:
1. Check `SpritePathTemplate` on the `BodyPartComponent` → load from that path.
2. Check species convention path → `Images/Creatures/{SpeciesId}/Limbs/{PartType}`.
3. Fall back to `DebugLimbDrawStrategy` for that part (pink rounded shape).

This means **no species needs textures to be renderable** — debug mode is always available.

---

## 15. Edge Cases

| Scenario | Handling |
|----------|----------|
| Creature with 0 body parts | Render nothing (guard clause). |
| Creature with no torso | Skip layout entirely, render nothing. Torso is required as root. |
| Body part with 0 Width or Height | Use minimum 2px draw size. |
| All limbs severed (torso only) | Render torso alone. |
| 100 fingers | Layout distributes across available hands. Overflow fingers stack. |
| Species has parts not in hierarchy rules | Skip unknown parts with a warning log. Do not crash. |
| Texture loaded for some parts, not others | Mixed rendering — textured parts use texture, others use debug. |
| Organ's container is severed | Organ excluded from layout (container and children all removed). |
| F10 pressed during combat animation | Immediate switch, no transition. All creatures swap mode next frame. |
| Multiple creatures of different species | Each uses its own texture cache. Debug mode applies uniformly. |

---

## 16. Performance Considerations

- **Batch rendering**: Group all limb draws within a single `SpriteBatch.Begin/End` block per creature. Avoid per-limb Begin/End calls.
- **Texture caching**: Species textures loaded once and cached in `Dictionary<(string, BodyPartType), Texture2D>`. No per-frame loading.
- **Layout caching**: Recompute layout only when body parts change (severance, regeneration). Cache the `List<LimbLayoutEntry>` per creature. Invalidate on body-part mutation.
- **Debug shape generation**: Generate rounded rectangle / ellipse textures at startup (a few small procedural textures), not per frame.
- **Draw call count**: A humanoid orc has ~25 external parts + ~6 organs = ~31 draw calls per creature. With 20 monsters on screen = ~620 draw calls. This is within SpriteBatch performance budget.

---

## 17. Testing Strategy

- **Visual testing**: F10 toggle between modes to visually verify layout, animation, Z-ordering, transparency.
- **Unit tests**: `CreatureBodyLayout` can be tested with mock body-part lists → verify correct offsets and sizes.
- **Integration tests**: Spawn creatures of different species (orc, human, future multi-limbed), verify all parts render without errors.
- **Severance testing**: Sever limbs at each level of the hierarchy, verify child parts are excluded and projectiles spawn correctly.
- **Edge case testing**: 0-part creatures, single-torso creatures, creatures with Tail/Wing/Antenna.

---

## 18. Out of Scope (Future Work)

- Per-limb equipment textures in texture mode (armour sprites on individual limbs).
- Limb regeneration animation.
- Ragdoll physics on death.
- Per-part damage decals (burn marks, frost, etc.).
- Custom skeleton data in species JSON files.
- Asymmetric limb distribution.
- Procedurally generated limb textures.
