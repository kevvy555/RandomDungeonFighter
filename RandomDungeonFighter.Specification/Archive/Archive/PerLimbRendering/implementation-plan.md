# Per-Limb Creature Rendering - Implementation Plan

> **Specification**: `specification-per-limb-creature-rendering.md` (same folder)
> **Branch**: `ImplementCrafting`
> **Architecture**: Core (engine-agnostic) | GraphicsEngine (MonoGame/Nez) | DataAccess (persistence)

---

## Phase 1: Core + Layout Foundation

### Step 1 - Add `SideIndex` to `BodyPartComponent`
- [x] **File**: `RandomDungeonFighter.CoreGameEngine\Physical\Components\BodyPartComponent.cs`
- **What**: Add `public int SideIndex { get; set; }` property in the Anatomy region.
- **Purpose**: Identifies which side (left=0, right=1, etc.) this part belongs to. Unpaired parts (Head, Torso) default to 0.
- **Details**: Place after `CanRegenerate`. Default value is 0. No constructor change needed (it's a settable property).
- **Validation**: Build Core project. No other files reference this yet.

### Step 2 - Update `SpeciesBodyGenerator` to assign `SideIndex`
- [x] **File**: `RandomDungeonFighter.CoreGameEngine\Physical\Species\SpeciesBodyGenerator.cs`
- **What**: In `GenerateSlots()`, pass the loop index `i` to `CreatePart()` and set `SideIndex = i` on the created part. Sub-parts inherit parent's SideIndex.
- **Details**:
  1. Change `GenerateSlots` to accept an optional `int? parentSideIndex` parameter (default null).
  2. In the `for (int i = 0; i < count; i++)` loop, compute `int sideIndex = parentSideIndex ?? i;`
  3. Pass `sideIndex` to `CreatePart()` which sets `part.SideIndex = sideIndex`.
  4. When recursing into `slot.SubParts`, pass `parentSideIndex: sideIndex`.
  5. Organs keep `SideIndex = 0` (set in `GenerateOrgans`, no change needed since default is 0).
- **Validation**: Build Core project. Existing tests should still pass.

### Step 3 - Create `LimbLayoutEntry` model
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\Layout\LimbLayoutEntry.cs` *(NEW)*
- **What**: Data class holding computed layout for one body part.
- **Properties**:
  - `BodyPartComponent Part` - reference to the body part
  - `Vector2 RestOffset` - normalised offset from creature centre (torso width = 1.0)
  - `Vector2 NormSize` - normalised draw size (width, height relative to torso width)
  - `int DrawOrder` - base draw order (0 = furthest back)
  - `BodyPartType ParentPartType` - which part this chains from for animation
  - `int SideIndex` - copied from Part.SideIndex
  - `bool IsOrgan` - true for internal organs
  - `bool IsLeftSide` - true if SideIndex is even (0, 2, 4...) for left convention
- **Validation**: File compiles.

### Step 4 - Create `LimbHierarchyRules`
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\Layout\LimbHierarchyRules.cs` *(NEW)*
- **What**: Static class encoding the anatomical parent-child tree. This is the ONLY place the hierarchy exists. Core stays engine-agnostic.
- **Key methods**:
  - `static BodyPartType? GetParentType(BodyPartType partType)` - returns the parent in the anatomical tree (e.g., LowerArm -> UpperArm, Hand -> LowerArm, Eye -> Head, UpperArm -> Torso). Returns null for Torso (root).
  - `static bool IsRootPart(BodyPartType partType)` - true for Torso only
  - `static IReadOnlyList<BodyPartType> GetChildTypes(BodyPartType partType)` - returns direct children
- **Hierarchy** (from spec section 5.2):
  - Torso -> Head, UpperArm, UpperLeg, Tail, Wing
  - Head -> Eye, Ear, Nose, Antenna, Mandible
  - UpperArm -> LowerArm
  - LowerArm -> Hand
  - Hand -> Finger
  - UpperLeg -> LowerLeg
  - LowerLeg -> Foot
  - Foot -> Toe
- **Validation**: File compiles.

### Step 5 - Create `CreatureBodyLayout` calculator
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\Layout\CreatureBodyLayout.cs` *(NEW)*
- **What**: Computes `List<LimbLayoutEntry>` from a creature's body parts. All offsets normalised to torso width = 1.0.
- **Key method**: `List<LimbLayoutEntry> ComputeLayout(IReadOnlyList<BodyPartComponent> parts)`
- **Algorithm**:
  1. Find Torso. If none, return empty list.
  2. Compute `torsoNormW = 1.0`, `torsoNormH = torso.Height / torso.Width`.
  3. For each BodyPartType group (non-severed parts only), compute offset per spec section 5.3.
  4. Handle multi-limb distribution (spec 5.3.8).
  5. Handle organs (spec 5.3.7).
  6. Assign draw order based on type priority.
  7. Exclude severed parts and all their children.
- **Details**: See spec sections 5.3.1 through 5.3.8 for exact offset formulas.
- **Validation**: Build GraphicsEngine. Unit tests can verify offsets.

---

## Phase 2: Renderers

### Step 6 - Create `ILimbDrawStrategy` interface
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\Strategies\ILimbDrawStrategy.cs` *(NEW)*
- **Methods** (from spec section 7.1):
  ```csharp
  void DrawLimb(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos, float pixelSize, float totalRotation, float transparency);
  void DrawOrgan(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos, float pixelSize, float totalRotation, float transparency);
  void DrawEquipment(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos, float pixelSize, float totalRotation, WornItemEntry item);
  ```

### Step 7 - Create `DebugLimbDrawStrategy`
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\Strategies\DebugLimbDrawStrategy.cs` *(NEW)*
- **What**: Draws limbs as pink rounded shapes with dark red outlines. Head = ellipse, all others = rounded rectangles.
- **Colours** (from spec section 7.3):
  - External fill: `Color(255, 200, 200, alpha)`, outline: `Color(180, 40, 40)`, 2px
  - Organ fills: distinct per organ type (Brain=light purple, Heart=muted red, etc.)
  - Equipment: `Color(160, 160, 160, 180)` fill, `Color(80, 80, 80)` outline, 1px
- **Shapes**: Use procedurally generated textures (1px white texture scaled, or pixel-by-pixel rounded rect).
- **Corner radius**: `min(width, height) * 0.2` for rounded rects.
- **Wound indicators**: Thin/medium/thick dark lines per spec section 7.3.4.

### Step 8 - Create `TextureLimbDrawStrategy`
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\Strategies\TextureLimbDrawStrategy.cs` *(NEW)*
- **What**: Loads one texture per BodyPartType per species. Falls back to debug strategy for missing textures.
- **Texture path**: `Images/Creatures/{SpeciesId}/Limbs/{BodyPartType}` or `SpritePathTemplate` from the part.
- **Mirroring**: Right-side parts use `SpriteEffects.FlipHorizontally`.
- **Caching**: `Dictionary<(string SpeciesId, BodyPartType), Texture2D?>` loaded once per species.
- **Fallback**: Holds reference to a `DebugLimbDrawStrategy` instance. If texture is null, delegates to it.
- **WoundLineRenderer**: Called per textured limb (same overlay as current system).

### Step 9 - Create `CreatureLimbRenderer`
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\CreatureLimbRenderer.cs` *(NEW)*
- **What**: Unified replacement for CharacterBodyRenderer. Renders any creature using layout + strategy.
- **Key fields**:
  - `CreatureBodyLayout _layout`
  - `ILimbDrawStrategy _activeStrategy` (switched by RenderModeState)
  - `DebugLimbDrawStrategy _debugStrategy`
  - `TextureLimbDrawStrategy _textureStrategy`
  - `float _walkCycleT` (walk phase)
  - `List<LimbLayoutEntry>? _cachedLayout`
- **Key methods**:
  - `void Update(float deltaTime, bool isMoving)` - advances walk cycle
  - `void Draw(SpriteBatch sb, Vector2 screenCentre, float bodyPixelWidth, float facingAngle, IReadOnlyList<BodyPartComponent> parts, HashSet<BodyPartType>? transparentTypes)` 
  - `void InvalidateLayout()` - forces recomputation on next draw
- **Animation**: Chained sine-wave rotations per spec section 6.1. Walk cycle phase alternates left/right.
- **Z-ordering**: Depth score = `dot(partOffset, facingDirection)`. Higher depth draws first (further from camera). Spec section 9.
- **WalkCyclePhase**: Exposed as get/set for per-monster tracking (same pattern as CharacterBodyRenderer).
- **Validation**: Build GraphicsEngine.

### Step 10 - Create `RenderModeState`
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\RenderModeState.cs` *(NEW)*
- **What**: Static class holding global debug mode toggle.
- **Property**: `static bool IsDebugMode { get; set; }` - default false. Toggled by F10.
- **Scope**: Only creature body rendering. Does NOT affect tiles, UI, blood, health bars.

---

## Phase 3: Integration

### Step 11 - Add F11 toggle to DungeonGameScene
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Scenes\DungeonGameScene.cs`
- **What**: In `ProcessKeyboardToggles()`, detect F11 key-down edge and toggle `RenderModeState.IsDebugMode`.
- **Note**: F10 was already bound to `_useGameGraphics`, so F11 is used instead.

### Step 12 - Refactor MonsterRenderer to use CreatureLimbRenderer
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\MonsterRenderer.cs`
- **What**: Replace `CharacterBodyRenderer` usage with `CreatureLimbRenderer` per species.
- **Details**:
  1. Replace `_bodyRenderers` dictionary (species -> CharacterBodyRenderer) with `CreatureLimbRenderer` instances.
  2. In `DrawMonster()`, call `CreatureLimbRenderer.Draw()` with the monster's body parts, screen pos, and facing angle.
  3. Retain walk cycle per-monster tracking, health bars, blood splatters.
  4. Update corpse rendering to use frozen limb-based pose (phase = 0, no animation).

### Step 13 - Refactor DungeonTileRenderer player draw
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\DungeonTileRenderer.cs`
- **What**: Replace player's CharacterBodyRenderer usage with CreatureLimbRenderer.
- **Details**: Player creature uses same limb renderer. Species = player's species (e.g., "Human" or whatever the player character is).

### Step 14 - Update SeveredLimbManager for per-species textures + debug
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\SeveredLimbManager.cs`
- **What**:
  1. Add `string SpeciesId` field to `SeveredLimbProjectile` struct.
  2. Add `speciesId` parameter to `Spawn()`.
  3. Replace hardcoded texture loading with dynamic per-species cache.
  4. When `RenderModeState.IsDebugMode`, draw projectiles as pink rounded shapes.
  5. Cascade: spawn child projectiles for all children of severed limb.

### Step 15 - Add SpeciesId to SeveredLimbInfo / SeveranceReport bridge
- [x] **File**: `RandomDungeonFighter.CoreGameEngine\Physical\SeveredLimbInfo.cs`
- [x] **File**: `RandomDungeonFighter.CoreGameEngine\Combat\SeveranceReport.cs`
- **What**: Add `string SpeciesId` to `SeveredLimbInfo`. Update `SeveranceReport.ToSeveredLimbInfo()` to populate it.
- **Purpose**: Severed limb spawn in GraphicsEngine needs to know the species for texture lookup.

### Step 16 - Implement DebugTransparencyPanel
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\DebugTransparencyPanel.cs` *(NEW)*
- **What**: UI panel with checkboxes per external BodyPartType. Checking a box makes that type 50% transparent on all creatures, revealing organs.
- **Position**: Middle-left of screen, vertically centred.
- **Visibility**: Only when `RenderModeState.IsDebugMode` is true.
- **Output**: `HashSet<BodyPartType>` of transparent types, read by CreatureLimbRenderer.
- **Scroll**: Vertical scroll if > 12 part types.

---

## Phase 4: Cleanup + Polish

### Step 17 - Retire CharacterBodyRenderer
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\CharacterBodyRenderer.cs`
- **What**: Marked with `[Obsolete]` attribute. Retained as legacy fallback during migration.
- **Validation**: Search for all references. Ensure no remaining usage.

### Step 18 - Update corpse rendering to frozen limb pose
- [x] **File**: `RandomDungeonFighter.GraphicsEngine\Rendering\MonsterRenderer.cs`
- **What**: In `DrawCorpse()`, render using CreatureLimbRenderer with walk phase = 0 and facing = death angle.
- **Details**: Severed parts absent (layout excludes them). Equipment visible. Blood splatters on top.

### Step 19 - Verify full build + visual testing
- [x] Build entire solution
- [ ] F11 toggle switches all creatures between texture and debug mode
- [ ] Debug mode shows pink shapes, organ colours, equipment grey overlays
- [ ] Transparency panel checkboxes reveal organs beneath transparent parts
- [ ] Walk animation chains correctly (shoulders drive arms drive hands)
- [ ] Severed limbs fly with per-species textures (or debug shapes)
- [ ] Corpses render as frozen limb poses
- [ ] Multi-limb creatures (4 arms) distribute correctly

---

## Notes for Context Recovery

- **Spec file**: `RandomDungeonFighter.Specification\Planning And Implmentation\PerLimbRendering\specification-per-limb-creature-rendering.md`
- **Project boundaries**: Core = no MonoGame/Nez. GraphicsEngine = all rendering. See `.github/copilot-instructions.md`.
- **Key design**: Layout is normalised to torso width = 1.0. All offsets computed in GraphicsEngine only.
- **Strategy pattern**: `ILimbDrawStrategy` with `TextureLimbDrawStrategy` and `DebugLimbDrawStrategy`.
- **Hierarchy**: Encoded in `LimbHierarchyRules` (GraphicsEngine only). Core has flat body part list.
- **SideIndex**: 0-based per instance. Sub-parts inherit parent's SideIndex. Organs stay at 0.
- **Existing CharacterBodyRenderer**: Has animation constants (ArmSwingAmplitude=Pi/12, FootStrideAmplitude=Pi/18, BodyTwistAmplitude=Pi/60) that should be reused in CreatureLimbRenderer.
