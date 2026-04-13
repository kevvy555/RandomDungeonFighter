# Arena Equipment Configuration - Analysis & Design (Refined)

## What You Asked

Replace the low-level "pick structural + finishing part + material" approach in Arena Setup with:
1. **Weapons**: Select from named weapon archetypes (Short Sword, Axe, Spear, etc.) using the existing `DefaultWeaponCatalog`. Show a stats summary of the selected weapon.
2. **Armour**: Per-body-part configuration using the existing 3-layer system (Cloth/Leather/Metal). Show a summary of each armour piece before adding it. Apply to both player and monsters.

---

## Current State

### Weapons (Arena Setup Today)
- Player/Monster each pick: Structural Part ID, Finishing Part ID, Material ID
- Hardcoded dropdowns: 3 structural, 4 finishing, 3 material options
- `mat_copper` is listed as an option but **does not exist** in `StubMaterialDefinitionService` (bug)
- No stats preview - user has no idea what the weapon actually does
- `DefaultWeaponCatalog` already has 8 named archetypes with `GetAllEntries()` and per-archetype builders

### Armour (Arena Setup Today)
- Single "Coverage %" slider (0-100%) mapped to how many of 6 body-slot types get filled
- Single material selector (Iron/Copper/Bronze) - same material for all pieces
- Slots fill in priority order: Chestplate > Helmet > Pauldron > Gauntlet > Greave > Boot
- **No cloth or leather materials** have `CategoryGroup` set to `MediumLayer` or `HeavyLayer` - every material defaults to `LightLayer`
- Existing `EquipService` supports 3 layers per body part: Cloth (cost 1) + Leather (cost 2) + Metal (cost 3) = 6 max slots
- `ArenaCharacterFactory.ResolveMaterialCategory()` maps `CategoryGroup` to "Cloth"/"Leather"/"Metal" strings
- 6 armour part definitions exist: chestplate, helmet, pauldron, gauntlet, greave, boot

### Layer System
- `MaterialCategoryGroup`: LightLayer (Cloth, cost=1), MediumLayer (Leather, cost=2), HeavyLayer (Metal, cost=3)
- `BodyPartWearCapability.MaxWearSlots` = 6 default
- Equip ordering enforced: innermost first (Cloth before Leather before Metal)
- Unequip ordering: outermost first
- A body part can wear up to: 1 Cloth + 1 Leather + 1 Metal = 6/6 slots = full protection

---

## Questions

### Q1: Weapon Material Override?
The `DefaultWeaponCatalog` hardcodes `mat_iron` for all weapons. Do you want to:
- **(A)** Just pick the weapon archetype name (Short Sword, Axe, etc.) - always iron. Simplest.
- **(B)** Pick archetype + material override. This would let you see how a Bronze Spear compares to an Iron Spear.

**Suggestion**: Option B is small extra work and makes the arena much more useful for testing material impact on combat.

### Q2: Armour Per-Body-Part Granularity
You mentioned needing to select armour for each body part due to the layer system. How detailed do you want this?
- **(A)** Per body part, choose which layers to apply (Cloth/Leather/Metal checkboxes per part). Most flexible, but 6 body parts x 3 layers = 18 toggles per entity.
- **(B)** Choose an "armour preset" (Unarmoured / Cloth Only / Leather Only / Full Plate / Cloth+Leather / Cloth+Leather+Metal) and then select which body parts to cover. Simpler UI.
- **(C)** Hybrid: preset + per-part override. Set a baseline, then toggle individual parts on/off.

**Suggestion**: Option B with a body-part checklist. You'd pick "Leather" as the armour tier, then check which of the 6 body parts get it. The summary shows the layer stack per part. This avoids drowning in toggles while still being precise.

### Q3: Same Armour Config for All Monsters?
Currently all arena monsters share the same config. Should armour config also be shared (all monsters get the same armour), or do you want per-monster-group armour?

**Suggestion**: Keep shared for now (matches existing pattern). Per-monster config is a bigger scope change.

### Q4: Cloth & Leather Material Definitions
No materials currently have `CategoryGroup = MediumLayer` (Leather) or `HeavyLayer` (Metal) set. The existing `mat_leather` defaults to `LightLayer`. To make the layer system actually work in arena, we need to:
- Set `mat_leather` to `CategoryGroup = MediumLayer, SlotsConsumed = 2, LayerOrder = 2`
- Set metals (`mat_iron`, `mat_steel`, `mat_bronze`, etc.) to `CategoryGroup = HeavyLayer, SlotsConsumed = 3, LayerOrder = 3`
- Add a `mat_cloth` / `mat_cotton` material with `CategoryGroup = LightLayer`

**This is a prerequisite** - without it the layer system is cosmetic only.

### Q5: What Statistics to Show?
For the **weapon summary**, the `ItemDerivedStats` gives us:
- Total Damage Potential
- Per-part damage + damage type (Slashing/Piercing/Blunt)
- Weapon Reach (tiles)
- Attack Speed Factor
- Total Mass / Handling Demand
- Overall Condition

For the **armour summary**, we could show per-piece:
- Material + layer type (Cloth/Leather/Metal)
- Slot cost
- Surface hardness (from material StructuralStrength)
- Mass (affects encumbrance)

Which stats matter most to you for quick decision-making?

**Suggestion**: Weapon: show Damage, Damage Type, Reach, Speed. Armour: show Layer, Hardness, Mass per piece.

---

## Suggestions

### S1: Fix `mat_copper` Bug
The arena dropdown includes `mat_copper` but that material doesn't exist. Replace with `mat_steel` or `mat_bronze` (both exist), or add a copper definition.

### S2: Remove the Old Part-Picker Fields
Once weapons use the catalog, remove `PlayerWeaponStructuralPartId`, `PlayerWeaponFinishingPartId` (and monster equivalents) from `ArenaConfig`. Replace with a single `PlayerWeaponArchetype` string field. Keep material as a separate field if going with Q1 Option B.

### S3: Armour Config Structure
Replace the flat `CoveragePercent` + `Material` with a richer model:
```
ArenaArmourConfig:
  - ArmourTier: None / Cloth / Leather / Metal / Cloth+Leather / Cloth+Leather+Metal
  - CoveredParts: Set<BodyPartType> (default: all 6)
  - ClothMaterial: (if applicable)
  - LeatherMaterial: (if applicable)  
  - MetalMaterial: (if applicable)
```

### S4: Stats Panel Location
Add a "Stats Preview" section below (or beside) the weapon/armour selectors in each panel. Updates live when the user changes selections. This avoids a separate popup.

### S5: Monster Random Weapon Should Show Preview Too
When monster weapon mode is "Random", show "Stats will vary per monster" instead of a stats panel. When "Specific", show the same catalog selector + stats preview as the player.

---

## Proposed Plan (High-Level)

### Phase 1: Material Foundation
1. Add `mat_cloth` material definition (LightLayer)
2. Fix `mat_leather` CategoryGroup to MediumLayer
3. Fix metal materials CategoryGroup to HeavyLayer
4. Remove or replace `mat_copper` reference
5. Fix `mat_copper` in `ArenaSetupScene` dropdown

### Phase 2: Weapon Catalog Selector
6. Replace weapon part/material fields in `ArenaConfig` with `WeaponArchetype` + optional `WeaponMaterial`
7. Replace the 3 weapon dropdowns in `ArenaSetupScene` with a single archetype selector (populated from `DefaultWeaponCatalog.GetAllEntries()`)
8. Add weapon stats summary panel (builds temp weapon, computes `ItemDerivedStats`, displays key stats)
9. Update `ArenaCharacterFactory` to build weapons from catalog instead of raw part IDs

### Phase 3: Armour Layer Selector
10. Replace armour coverage/material fields in `ArenaConfig` with `ArenaArmourConfig` (tier + body parts + materials)
11. Build armour tier selector + body-part checklist in `ArenaSetupScene`
12. Add armour piece summary panel (shows layer stack per covered part)
13. Update `ArenaCharacterFactory.GenerateAndEquipArmour()` to build multi-layer armour from the new config

### Phase 4: Polish
14. Live-updating stats preview as selections change
15. Consistent layout between Player and Monster panels
16. Remove dead fields from `ArenaConfig`

---

## Files That Will Change

| File | Change |
|---|---|
| `StubMaterialDefinitionService.cs` | Add `mat_cloth`, fix `CategoryGroup` on leather + metals |
| `ArenaConfig.cs` | Replace weapon/armour fields with new models |
| `ArenaSetupScene.cs` | New weapon selector, armour tier+body-part UI, stats panels |
| `ArenaCharacterFactory.cs` | Build from catalog + new armour config |
| `DefaultWeaponCatalog.cs` | Possibly add material-override variants of builders |

---

## Estimated Scope
- ~4 phases, ~16 work items
- Phase 1 is a prerequisite that also fixes a real bug (CategoryGroup defaults)
- Phase 2 is the simplest win (weapons already have the catalog infrastructure)
- Phase 3 is the most complex (multi-layer UI + multi-layer equip logic)
