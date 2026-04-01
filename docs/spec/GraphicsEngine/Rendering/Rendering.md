# Rendering Subsystem

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

The rendering subsystem converts game-model data into MonoGame/Nez draw calls. It is entirely stateless with respect to game logic — renderers read from model objects and write to `SpriteBatch` or `RenderTarget2D`; they never mutate game state.

## Components

### ItemRenderer

Renders an `ItemInstance` (all constituent parts, each tinted by its assigned material texture) into a `RenderTarget2D`. The target can then be used as an inventory preview, dropped-part sprite, or equipped-weapon image.

**Key behaviours:**

- Output is always a `RenderTarget2D` whose size is specified by the caller. Returns `null` if the item has no parts.
- Each `ItemPart` is drawn centred and auto-scaled so the whole item fits within the target.
- Material texture selection uses a static `MaterialTextureMap` (23 entries, keyed by material id, case-insensitive). Some materials have multiple texture variants (e.g. `mat_gold_ingot` → `Gold1`–`Gold4`); a random variant is selected once per part and cached in `_partTextureAssignment`.
- Sprites are loaded from the active `SpriteAtlas` via `IDefinitionStore`.
- Caller owns the returned `RenderTarget2D` and is responsible for disposal.

**Material texture map (abridged):**

| Material Id | Texture(s) |
|---|---|
| mat_iron / mat_iron_ingot / mat_refined_iron_ingot / mat_pure_iron | Iron |
| mat_steel | Steel |
| mat_copper_ingot | Copper |
| mat_gold_ingot | Gold1, Gold2, Gold3, Gold4 (random) |
| mat_mithril | Mithril |
| mat_bronze | Bronze |
| mat_silver | Silver |
| mat_platinum | Platinum |
| mat_orichalcum | Orichalcum |
| mat_blacksteel | Blacksteel |
| mat_tin | Tin |
| mat_wood_oak / mat_wood_ash / mat_wood_yew / mat_wood_ebony | OakWood / AshWood / Yew / Ebony |
| mat_leather | Leather |
| mat_ogre_bone / mat_dragonbone / mat_ground_bone | Bone |

**Open questions:**
- The material texture map duplicates the one in `CanvasElement` — shared constant or separate? Should be consolidated.

---

### CharacterBodyRenderer

Renders the player character as a 7-part animated sprite (top-down view) with a sine-wave walk cycle.

**Body parts (draw order — back to front):**

| Part | Texture | Offset (normalised to body width = 1.0) |
|---|---|---|
| Rear left foot | RearLeftFoot | dynamic (gait) |
| Rear right foot | RearRightFoot | dynamic (gait) |
| Body (head + shoulders) | HeadAndShoulders | (0, 0) |
| Front left arm | FrontLeftArm | (-0.38, -0.08) |
| Front right arm | FrontRightArm | (0.38, -0.08) |
| Front left foot | FrontLeftFoot | dynamic (gait) |
| Front right foot | FrontRightFoot | dynamic (gait) |

**Walk cycle:**

| Constant | Value | Meaning |
|---|---|---|
| WalkCycleSpeed | 10 rad/s | Stride frequency (controls how fast legs cycle) |
| ArmSwingAmplitude | π/12 (±15°) | Arm rotation swing |
| FootStrideAmplitude | π/18 (±10°) | Foot rotation |
| BodyTwistAmplitude | π/60 (±3°) | Subtle body rotation |
| FootStrideTranslation | 0.08 | Fractional body-width forward/back foot translation |
| ArmStrideTranslation | 0.05 | Fractional body-width arm translation |

- Animation is driven by `_walkCycleT` (accumulated `deltaTime × WalkCycleSpeed`), advanced each `Update` call.
- Left and right limbs are 180° out of phase (opposing sine).
- The whole assembly rotates to match the character's facing direction.
- The equipped weapon attaches to the left arm anchor.

**Public API:**

```csharp
public float WalkCyclePhase { get; set; }   // allows per-instance override (MonsterRenderer)
public void LoadContent(NezContentManager content, float bodyWidth)
public void Update(float deltaTime, bool isMoving)
public void Draw(SpriteBatch spriteBatch, Vector2 position, float facingAngle, float scale, Color tint)
```

---

### MonsterRenderer

Reuses `CharacterBodyRenderer` for rendering AI creatures. Sets `WalkCyclePhase` per-monster so each creature has its own independent animation phase rather than a shared species-level cycle.

---

### DungeonTileTextureManager

Manages texture selection and caching for dungeon floor, wall, and ceiling tiles. Resolves tile variants based on adjacency bitmask and segment type.

---

### ContourRenderer

Draws edge contours around dungeon geometry using a distance-field approach. Toggled by `InputAction.ToggleSdf` / `ToggleContours` / `ToggleMask` / `ToggleDistanceField` (F1–F4).

## Data Model

```
ItemRenderer
  ├── IDefinitionStore         (part definitions + sprite atlas access)
  ├── Dictionary<string,Texture2D> _spriteCache
  └── Dictionary<Guid,string>  _partTextureAssignment  (random variant per part)

CharacterBodyRenderer
  ├── 7 × Texture2D (nullable, loaded via NezContentManager)
  └── float _walkCycleT (phase accumulator)
```

## Rules & Constraints

- Renderers **never** mutate game-model state.
- `ItemRenderer.Render()` returns `null` (not throws) when the item has no renderable parts.
- All `RenderTarget2D` instances returned by `ItemRenderer` are owned by the caller.
- `CharacterBodyRenderer.LoadContent` must be called before `Draw`; calling `Draw` before load is a no-op or draws nothing.

## Cross-References

- [WorldObject/Items](../../WorldObject/Items/Items.md) — `ItemInstance`, `ItemPart`, `IDefinitionStore`
- [Actor/Character](../../Actor/Character/Character.md) — `Character` model (position, facing, equipped weapon)
- [GameFlow/DungeonGame](../../GameFlow/DungeonGame/DungeonGame.md) — primary consumer of all renderers
- [GameFlow/AssemblyCanvas](../../GameFlow/AssemblyCanvas/AssemblyCanvas.md) — uses `ItemRenderer` for item preview
