# Material Dropdown Selector - Implementation Summary

## Overview
Added a Nez SelectBox dropdown control to ProcessingScene that allows users to select different materials. The dropdown displays all available materials and dynamically updates the input material and related recipe when a selection is made.

## Files Modified

### 1. RandomDungeonFighter.GraphicsEngine/Services/StubDefinitionStore.cs
**Changes:**
- Added `GetAllMaterials()` method to expose all materials from StubMaterialDefinitionService
- This method returns `IReadOnlyList<MaterialDef>` for use in UI dropdowns

```csharp
public IReadOnlyList<MaterialDef> GetAllMaterials()
{
    return _materialService.GetAllMaterials();
}
```

### 2. RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/CraftingWorkshop/ProcessingScene.cs
**Changes:**

#### Added Field
- `SelectBox<MaterialDef> _materialSelectBox` - Dropdown control for material selection

#### Modified CreateInputMaterialPanel Method
- Added material dropdown selector positioned beneath "INPUT MATERIAL" header
- Populated dropdown with all materials from StubDefinitionStore
- Set initial selection to match current input material
- Added OnChanged handler to load selected material and update displays

```csharp
_materialSelectBox = new SelectBox<MaterialDef>(skin);
var allMaterials = new List<MaterialDef>();
if (_defs is StubDefinitionStore stubStore)
{
    var materials = stubStore.GetAllMaterials();
    if (materials != null)
    {
        allMaterials.AddRange(materials);
    }
}

_materialSelectBox.SetItems(allMaterials);
_materialSelectBox.SetSelected(_currentInput != null && allMaterials.Count > 0 
    ? allMaterials.Find(m => m.Id == _currentInput.MaterialId) ?? allMaterials[0]
    : null);

_materialSelectBox.OnChanged += selectedMaterial => {
    if (selectedMaterial != null)
    {
        LoadMaterialById(selectedMaterial.Id);
        UpdateAllDisplays();
    }
};
```

#### Added LoadMaterialById Method
Creates a new MaterialInstance based on selected MaterialDef:
- Sets default state to Solid
- Sets default quantity to 50 units
- Sets default purity to 85%
- Converts BaseProps to EffectiveProps (normalized values)
- Calls LoadRecipeForMaterial to find appropriate recipe

#### Added LoadRecipeForMaterial Method
Searches for a processing recipe that matches the selected material:
- Checks ExampleProcessingRecipes for matching InputMaterialId
- Updates heat slider to optimal heat if recipe has HeatWindow
- Falls back to current recipe if no match found

## UI Layout
The dropdown is positioned in the Input Material panel as follows:

```
┌─────────────────────────────────────┐
│      INPUT MATERIAL (header)        │
├─────────────────────────────────────┤
│  [Material Dropdown ▼]              │  ← NEW
├──────────────┬──────────────────────┤
│  [Icon]      │  Material Name       │
│  64x64       │  Property 1 | Prop 2 │
│              │  Property 3 | Prop 4 │
│              │  Property 5          │
├──────────────┴──────────────────────┤
│      BASE PROCESS                   │
│  Thermal Processing                 │
│  Heat: 600°C - 1200°C               │
└─────────────────────────────────────┘
```

## Material Selection Behavior

### When Material is Selected:
1. **LoadMaterialById** creates new MaterialInstance with:
   - Selected material's ID
   - Default state: Solid
   - Default quantity: 50 units
   - Default purity: 85%
   - Base properties scaled to effective properties

2. **LoadRecipeForMaterial** searches for matching recipe:
   - Checks: SmeltIronOre, CrushIronOre, PurifyMithril, StabilizeDragonbone, ExtractCrystalEssence
   - Sets heat slider to optimal temperature if recipe found
   - Logs warning if no recipe matches

3. **UpdateAllDisplays** refreshes all UI panels:
   - Input material panel (name, icon, properties)
   - Process display (process type, heat range)
   - Output preview (expected yield, quality)

## Available Materials (11 Total)
The dropdown includes all materials from StubMaterialDefinitionService:

**Raw Materials:**
1. Iron Ore
2. Ogre Bone
3. Sand

**Metals:**
4. Iron
5. Steel
6. Mithril

**Organic:**
7. Oak Wood (icon: "Oakwood")
8. Ash Wood (no icon in atlas)
9. Leather

**Exotic:**
10. Dragon Bone (no icon in atlas)
11. Crystal

## Technical Notes

### Type Casting
Used pattern matching to cast IDefinitionStore to StubDefinitionStore:
```csharp
if (_defs is StubDefinitionStore stubStore)
{
    var materials = stubStore.GetAllMaterials();
}
```

### Default Material Properties
When creating MaterialInstance from MaterialDef:
- BaseProps values (0.0-1.0) are multiplied by 100 for EffectiveProps
- Density and Stability values are used directly
- InherentEssence is copied as-is

### Recipe Matching
Currently limited to example recipes. Materials without matching recipes will:
- Keep the current recipe (default: SmeltIronOre)
- Log a warning message
- Still be selectable and processable

## Future Enhancements
1. **Add missing material icons** - AshWood and DragonBone currently show placeholder "[ICON]"
2. **Expand recipe database** - Add more recipes to cover all materials
3. **Material state selection** - Allow changing initial state (Solid/Liquid/Granular/Vapor)
4. **Purity/Quantity controls** - Add sliders to adjust initial material properties
5. **Recipe auto-detection** - Automatically select best recipe for material+state combination

## Testing Checklist
- [✓] Build compiles successfully
- [ ] Dropdown displays all 11 materials
- [ ] Selecting material updates icon (for 9 materials with icons)
- [ ] Selecting material updates all property labels
- [ ] Selecting material finds appropriate recipe (for 5 materials)
- [ ] Heat slider adjusts to optimal temperature
- [ ] Output preview updates with new calculations
- [ ] Materials without recipes still function with default recipe

## Build Status
✅ Build successful - all changes compile without errors
