# Arena Equipment Configuration - Refined Design

## Confirmed Answers

| Question | Answer |
|---|---|
| Weapon selection | Archetype name + material override |
| Armour UI | Needs explanation — see below |
| Monster armour | Same config as player (shared) |
| Fix material CategoryGroup | Yes |
| Stats to show | Weapon: Damage/Type/Reach/Speed. Armour: Layer/Hardness/Mass |

---

## Armour — The Full Picture (Explanation)

### What the layer system actually is

Each body part slot can hold up to **3 layers** of armour, worn in a fixed order:

```
Layer 1 (innermost):  Cloth     — slot cost 1  (e.g. mat_cloth / linen tunic)
Layer 2 (middle):     Leather   — slot cost 2  (e.g. mat_leather / leather jacket)
Layer 3 (outermost):  Metal     — slot cost 3  (e.g. mat_iron / iron plate)
```

A body part can hold layers whose combined slot cost does not exceed its `MaxWearSlots`.
From the species JSON files:

| Body Part  | MaxWearSlots | What fits                                  |
|------------|--------------|--------------------------------------------|
| Torso      | 6            | Cloth(1) + Leather(2) + Metal(3) = full    |
| Head       | 3            | Cloth(1) + Leather(2) OR Metal(3) — not all three |
| UpperArm   | 2            | Cloth(1) + Leather(1)... wait — see note   |
| LowerArm   | 2            | Same as UpperArm                           |
| Hand       | 2            | Same as UpperArm                           |
| UpperLeg   | 3            | Same as Head                               |
| LowerLeg   | 3            | Same as Head                               |
| Foot       | 2            | Same as UpperArm                           |

> **Note on UpperArm/LowerArm/Hand/Foot (MaxWearSlots=2):** With Cloth=1+Leather=2 that already exceeds 2.
> So these parts can hold either: Cloth only (1 slot), Leather only (2 slots), Metal only (3 — too many!),
> or Cloth+Cloth (2 slots). This means Metal armour cannot fit on Arms/Hands/Feet at all with current slot config.
> This is a real constraint to be aware of — and actually makes sense (gauntlets are just Leather-tier).

### The 6 armour piece types (what we currently have)

| Part Def ID         | Part Name   | Body Part Mapped To |
|---------------------|-------------|---------------------|
| armour_chestplate   | Chestplate  | Torso               |
| armour_helmet       | Helmet      | Head                |
| armour_pauldron     | Pauldron    | UpperArm            |
| armour_gauntlet     | Gauntlet    | LowerArm            |
| armour_greave       | Greave      | UpperLeg            |
| armour_boot         | Boot        | Foot                |

Each of these is a single-part armour item. The material of that item determines which layer it occupies
(via `ResolveMaterialCategory()` → `CategoryGroup`).

### The actual UI problem

Currently the arena has:
- A **Coverage %** slider — maps to "fill N of 6 slots" in priority order
- A **single Material** selector — same material for every body part

This means you cannot say "I want cloth on the torso, leather on the arms, metal on the chest."
You also cannot layer multiple materials on the same body part (e.g. cloth underneath metal on the torso).

### What the refined UI would let you do

For each of the 6 body parts, independently choose:
- Whether to put **Cloth** on it (yes/no)
- Whether to put **Leather** on it (yes/no)  
- Whether to put **Metal** on it (yes/no, only if the body part's MaxWearSlots allows it)

And for each material type (Cloth, Leather, Metal) — one material selector shared across all parts
(e.g. "Cloth material = mat_cloth", "Leather material = mat_leather", "Metal material = mat_iron").

This avoids a per-part-per-layer material selection (which would be 18 dropdowns) while still being
precise about which layers go where.

---

## Proposed UI Layout (ArenaSetupScene — Player Panel & Monster Panel)

### Weapon Section
```
[Weapon]
Archetype:   [Short Sword v]     Material: [Iron v]
─────────────────────────────────────────────────
Damage:  12.4   Type: Slashing
Reach:   1.2 tiles   Speed: 0.85x
Mass:    0.94 kg
```

- Archetype dropdown: populated from `DefaultWeaponCatalog.GetAllEntries()` (8 options)
- Material dropdown: metals only — Iron, Steel, Bronze, Mithril (filtered by `MaterialCategory.RefinedMetal`)
- Stats update live when either selection changes
- Stats computed by building a temp `ItemInstance` via catalog, then calling `DerivedStatsService.ComputeItem()`

### Armour Section
```
[Armour]
Cloth material:   [Cloth   v]
Leather material: [Leather v]
Metal material:   [Iron    v]

Body Part   | Cloth | Leather | Metal |
───────────────────────────────────────
Torso       |  [x]  |   [x]   |  [x]  |
Head        |  [x]  |   [ ]   |  [x]  |
Pauldron    |  [x]  |   [x]   |  [ ]  |  <- Metal can't fit (2-slot max)
Gauntlet    |  [x]  |   [ ]   |  [ ]  |
Greave      |  [ ]  |   [ ]   |  [x]  |
Boot        |  [ ]  |   [x]   |  [ ]  |
───────────────────────────────────────
[Selected piece preview when a checkbox is toggled]
Helmet (Iron) — Layer: Metal | Hardness: 0.70 | Mass: ~0.4 kg
```

- Three material selectors at the top (Cloth/Leather/Metal material — one selector per layer tier)
- Grid of checkboxes: 6 body parts × 3 layer options = 18 checkboxes total
- Invalid combinations (slot cost would exceed MaxWearSlots) are disabled/greyed out
- When user toggles a checkbox, a one-line preview appears below the grid showing the piece stats

---

## Data Model Changes

### ArenaConfig Changes

**Remove:**
```csharp
string PlayerWeaponStructuralPartId
string PlayerWeaponFinishingPartId
string PlayerWeaponMaterial
int PlayerArmourCoveragePercent
string PlayerArmourMaterial
string MonsterWeaponStructuralPartId  
string MonsterWeaponFinishingPartId
string MonsterWeaponMaterial
int MonsterArmourCoveragePercent
string MonsterArmourMaterial
```

**Add:**
```csharp
string PlayerWeaponArchetype          // "Short Sword", maps to DefaultWeaponCatalog builder
string PlayerWeaponMaterial           // "mat_iron", "mat_steel", etc.
ArenaArmourConfig PlayerArmour
string MonsterWeaponArchetype
string MonsterWeaponMaterial          // only used when MonsterWeaponMode == Specific
ArenaArmourConfig MonsterArmour
```

### New ArenaArmourConfig Record

```csharp
public sealed record ArenaArmourConfig(
    // Per-layer material selections
    string ClothMaterialId   = "mat_cloth",
    string LeatherMaterialId = "mat_leather",
    string MetalMaterialId   = "mat_iron",

    // Per-body-part layer toggles (6 parts x 3 layers)
    bool TorsoCloth    = false, bool TorsoLeather   = false, bool TorsoMetal    = true,
    bool HeadCloth     = false, bool HeadLeather    = false, bool HeadMetal     = true,
    bool UpperArmCloth = false, bool UpperArmLeather = false, bool UpperArmMetal = false,
    bool LowerArmCloth = false, bool LowerArmLeather = false, bool LowerArmMetal = false,
    bool UpperLegCloth = false, bool UpperLegLeather = false, bool UpperLegMetal = false,
    bool FootCloth     = false, bool FootLeather    = false, bool FootMetal     = false
)
{
    public static ArenaArmourConfig None => new();
    public static ArenaArmourConfig FullPlate => new(
        TorsoMetal: true, HeadMetal: true,
        UpperArmLeather: true, LowerArmLeather: true,
        UpperLegMetal: true, FootLeather: true);
    public static ArenaArmourConfig LeatherSuit => new(
        TorsoLeather: true, HeadLeather: false, // head only has 3 slots, leather=2+cloth won't fit
        UpperArmCloth: true, LowerArmCloth: true,
        UpperLegLeather: true, FootCloth: true);
}
```

> **Note on MaxWearSlots constraints per body part — enforced at UI level:**
> - Torso (6 slots): can have Cloth+Leather+Metal
> - Head (3 slots): Cloth+Leather (3) OR Metal (3) OR Cloth+Cloth — not Cloth+Leather+Metal (6 > 3)
> - UpperArm/LowerArm/Hand (2 slots): Cloth only (1) OR Leather only... wait, Leather=2, so Leather alone fits.
>   Cloth+Cloth would be 2 but we only have one Cloth layer. So: Cloth(1) OR Leather(2). Not Metal.
> - UpperLeg/LowerLeg (3 slots): Cloth+Leather(3) OR Metal(3) OR Cloth(1)+Metal(3) — exceeds, invalid.
>   Valid: Cloth+Leather, OR Metal alone, OR Cloth alone, OR Leather alone.
> - Foot (2 slots): Cloth(1) OR Leather(2). Not Metal.

This validation logic belongs in the `ArenaCharacterFactory` (silently skip invalid equips) and
optionally in the UI (disable checkboxes whose combination would exceed slot budget).

---

## Material Foundation Changes (Prerequisite — Phase 1)

### Materials to Fix

The `CategoryGroup`, `SlotsConsumed`, and `LayerOrder` fields exist on `MaterialDef` but are never set
(all default to `LightLayer = 1, SlotsConsumed = 1, LayerOrder = 1`). This breaks the layer system.

**Changes in StubMaterialDefinitionService:**

| Material ID   | Current CategoryGroup | New CategoryGroup | SlotsConsumed | LayerOrder |
|---------------|-----------------------|-------------------|---------------|------------|
| mat_iron      | LightLayer (default)  | HeavyLayer        | 3             | 3          |
| mat_steel     | LightLayer (default)  | HeavyLayer        | 3             | 3          |
| mat_bronze    | LightLayer (default)  | HeavyLayer        | 3             | 3          |
| mat_mithril   | LightLayer (default)  | HeavyLayer        | 3             | 3          |
| mat_leather   | LightLayer (default)  | MediumLayer       | 2             | 2          |
| mat_cloth     | (new)                 | LightLayer        | 1             | 1          |

**New material to add:**
```
mat_cloth — "Cloth" — Category: Organic — LightLayer — SlotsConsumed=1, LayerOrder=1
Density: 0.3, StructuralStrength: 0.05, Durability: 0.3, Flexibility: 0.95
```

### Fix mat_copper Bug
Remove `mat_copper` from `ArenaSetupScene` material arrays — replace with `mat_steel`.
`mat_copper` does not exist in `StubMaterialDefinitionService`.

---

## DefaultWeaponCatalog Changes

Add a material-override overload so catalog builders accept a material ID:

```csharp
// Existing:
public static ItemInstance? BuildShortSword(IDefinitionStore defs, EntityId ownerId)

// New overload:
public static ItemInstance? BuildShortSword(IDefinitionStore defs, EntityId ownerId, string materialId)
    => BuildWeapon(defs, ownerId, "struct_handle", "finish_blade_short", new DefinitionId(materialId));
```

Add a `Build(string archetypeName, IDefinitionStore defs, EntityId ownerId, string materialId)` dispatch
method so `ArenaCharacterFactory` can call into the catalog by name without a giant switch statement.

---

## DerivedStatsService — Arena Usage

`ComputeItem(item, wielder: null, defs)` can be called without a wielder.
When `wielder == null`, strength defaults to 50.0 — good enough for a stats preview.
This means weapon stats can be computed in `ArenaSetupScene` directly with no creature needed:

```csharp
// Pseudocode in ArenaSetupScene:
var tempId = EntityId.New();
var weapon = DefaultWeaponCatalog.Build(_selectedArchetype, _defs, tempId, _playerWeaponMaterial);
var stats = _derivedStatsService.ComputeItem(weapon, wielder: null, _defs);
// Display: stats.DamagePotential, stats.WeaponReachTiles, stats.AttackSpeedFactor, stats.TotalMass
// Per-part: stats.DamagePotentialByPart — shows damage type per contact part
```

**Dependency implication**: `ArenaSetupScene` (GraphicsEngine) needs access to `IDefinitionStore` and
`IDerivedStatsService`. Both are already wired in `Game1.cs` — we just need to pass them through to the scene.

---

## ArenaCharacterFactory Changes

### Weapon: Replace raw part builder with catalog dispatch

```csharp
// Current:
GenerateAndEquipWeapon(player, config.PlayerWeaponStructuralPartId, 
                        config.PlayerWeaponFinishingPartId, config.PlayerWeaponMaterial, seed)

// New:
var weapon = DefaultWeaponCatalog.Build(config.PlayerWeaponArchetype, _defs, player.Id, config.PlayerWeaponMaterial);
// store + equip weapon
```

### Armour: Replace coverage% logic with ArenaArmourConfig layer builder

The new `GenerateAndEquipArmour` reads the `ArenaArmourConfig` and, for each body part,
equips layers in the correct order (Cloth first, then Leather, then Metal):

```
For each body part (Torso, Head, UpperArm, LowerArm, UpperLeg, Foot):
    If Cloth toggled on: build armour piece with ClothMaterialId, equip on body part
    If Leather toggled on: build armour piece with LeatherMaterialId, equip on body part  
    If Metal toggled on: build armour piece with MetalMaterialId, equip on body part
    (EquipService enforces layer ordering and slot budget — silently skip on failure)
```

---

## Armour Stats Summary (Preview)

When a checkbox is toggled in the UI, compute a one-line preview:
- **Piece name** = armour part DisplayName (e.g. "Chestplate")
- **Material** = material DisplayName (e.g. "Iron")
- **Layer** = "Cloth" / "Leather" / "Metal"
- **Hardness** = `matDef.BaseProps.StructuralStrength` (0.0–1.0)
- **Mass** = `matDef.BaseProps.Density * partDef.DefaultWidth * partDef.DefaultHeight * partDef.DefaultDepth / 1e6`
  (approximate — same calculation used internally in DerivedStatsService)

This is read directly from the definition store, no temp item needed.

---

## Files That Will Change

| File | Layer | Change Type |
|------|-------|-------------|
| `StubMaterialDefinitionService.cs` | DataAccess/Core | Add mat_cloth; fix CategoryGroup on metals + leather |
| `ArenaConfig.cs` | Core | Replace weapon/armour fields with archetype + ArenaArmourConfig |
| `ArenaArmourConfig.cs` | Core | New file — the armour configuration record |
| `DefaultWeaponCatalog.cs` | Core | Add material-override overloads + dispatch-by-name method |
| `ArenaCharacterFactory.cs` | Core | Weapon from catalog; armour from ArenaArmourConfig |
| `ArenaSetupScene.cs` | GraphicsEngine | New weapon UI, armour grid UI, stats panels |
| `Game1.cs` | GraphicsEngine | Pass defs + derivedStats to ArenaSetupScene |

---

## Work Item Breakdown (Proposed)

### Phase 1 — Material Foundation (prerequisite, also fixes a bug)
- W01: Add `mat_cloth` to `StubMaterialDefinitionService`
- W02: Fix `CategoryGroup`/`SlotsConsumed`/`LayerOrder` on metals and `mat_leather`
- W03: Remove `mat_copper` from `ArenaSetupScene`; replace with `mat_steel`

### Phase 2 — Weapon Catalog Integration
- W04: Add material-override overloads + `Build(archetypeName, defs, ownerId, materialId)` dispatcher to `DefaultWeaponCatalog`
- W05: Add `PlayerWeaponArchetype`, `PlayerWeaponMaterial`, `MonsterWeaponArchetype`, `MonsterWeaponMaterial` to `ArenaConfig`; remove old part ID fields
- W06: Update `ArenaCharacterFactory` weapon builder to use catalog dispatcher
- W07: Replace weapon dropdowns in `ArenaSetupScene` with archetype + material selectors
- W08: Add weapon stats panel to `ArenaSetupScene` (pass `IDefinitionStore` + `IDerivedStatsService` via `Game1.cs`)

### Phase 3 — Armour Layer System
- W09: Create `ArenaArmourConfig` record with preset factory methods (`None`, `FullPlate`, `LeatherSuit`)
- W10: Replace armour fields in `ArenaConfig` with `PlayerArmour` and `MonsterArmour` of type `ArenaArmourConfig`
- W11: Rewrite `ArenaCharacterFactory.GenerateAndEquipArmour()` to build from `ArenaArmourConfig` (layer-by-layer)
- W12: Build the armour grid UI in `ArenaSetupScene` (3 material selectors + 6×3 checkbox grid)
- W13: Add slot-budget validation to UI (disable invalid checkboxes based on `MaxWearSlots` per body part)
- W14: Add armour piece preview line (Piece, Material, Layer, Hardness, Mass) when checkbox toggled

### Phase 4 — Polish
- W15: Live-update weapon stats panel when archetype/material changes
- W16: Consistent Player/Monster panel layout pass

**Total: 16 work items across 4 phases.**
Phase 1 (3 items) is a standalone prerequisite that also fixes a real bug.
Phase 2 (5 items) is the quick win — weapons are already catalogued.
Phase 3 (6 items) is the main effort.
Phase 4 (2 items) is cosmetic polish.
