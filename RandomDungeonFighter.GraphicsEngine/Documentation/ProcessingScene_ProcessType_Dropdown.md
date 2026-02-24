# ProcessType Dropdown Implementation Summary

## Overview
Added a **ProcessType dropdown** to the ProcessingScene UI that allows users to select which processing method to apply to the selected material. The dropdown is located under the "BASE PROCESS" header in the left panel.

## Changes Made

### 1. **ProcessingScene.cs - New Fields**
```csharp
private SelectBox<string> _processTypeSelectBox;
private Dictionary<string, ProcessType> _processTypeLookup;
```

### 2. **ProcessingScene.cs - UI Layout**
Added ProcessType dropdown in `CreateInputMaterialPanel()` under the BASE PROCESS section:

```csharp
// BASE PROCESS header
var processHeader = new Label("BASE PROCESS", _font28Style);

// Process Type dropdown
_processTypeSelectBox = new SelectBox<string>(skin);
_processTypeLookup = new Dictionary<string, ProcessType>();

// Populate and handle selection changes
UpdateProcessTypeDropdown();
_processTypeSelectBox.OnChanged += selectedTypeName => {
    // Load appropriate recipe when process type selected
};

// Display labels below dropdown
_processTypeLabel = new Label("Thermal Processing", _font22Style);
_heatRangeLabel = new Label("Heat: 600C - 1200C", _font22Style);
```

### 3. **ProcessingScene.cs - New Methods**

#### `UpdateProcessTypeDropdown()`
- Clears and repopulates process type dropdown based on current material
- Uses `GetAvailableProcessTypesForMaterial()` to get valid options
- Sets initial selection to match current recipe

#### `LoadRecipeForMaterialAndProcess(materialId, processType)`
- Loads specific recipe for given material + process type combination
- Uses `GetRecipeForMaterialAndProcess()` from IDefinitionStore
- Sets optimal heat for recipes with heat windows
- Updates all displays

#### `GetProcessTypeName(processType)`
- Converts ProcessType enum to display-friendly string
- Maps: Mechanical, Thermal, Purification, Stabilisation, Extraction

### 4. **Updated LoadRecipeForMaterial()**
Now calls `UpdateProcessTypeDropdown()` and selects the process type of the loaded recipe in the dropdown.

### 5. **IDefinitionStore.cs - New Interface Methods**
```csharp
IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId);
ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType);
IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId);
```

### 6. **StubDefinitionStore.cs - Implementation (Both Projects)**
Implemented the three new interface methods in both:
- `RandomDungeonFighter.GraphicsEngine\Services\StubDefinitionStore.cs`
- `RandomDungeonFighter.Desktop\Screens\StubDefinitionStore.cs`

#### `GetAllRecipes()` (private helper)
Returns all example recipes from `ExampleProcessingRecipes`.

#### `GetRecipesForMaterial(materialId)`
Filters recipes by matching `InputMaterialId`.

#### `GetRecipeForMaterialAndProcess(materialId, processType)`
Filters recipes by both `InputMaterialId` and `ProcessType`.

#### `GetAvailableProcessTypesForMaterial(materialId)`
Returns unique `ProcessType` values for all recipes matching the material.

## User Flow

### Material Selection Flow
1. User selects material from material dropdown (e.g., "Iron Ore")
2. `LoadMaterialById()` creates MaterialInstance
3. `LoadRecipeForMaterial()` is called
4. **ProcessType dropdown populates** with available options for that material
5. First available recipe is loaded by default
6. UI displays process type, heat range, and projections

### Process Type Selection Flow
1. User changes ProcessType dropdown (e.g., from "Mechanical" to "Thermal")
2. `OnChanged` handler fires
3. `LoadRecipeForMaterialAndProcess()` loads specific recipe
4. Heat slider updates to optimal temperature for new recipe
5. All displays refresh with new recipe parameters
6. Output preview recalculates based on new process

## UI Layout (Left Panel)

```
┌─────────────────────────────────────┐
│      INPUT MATERIAL (header)        │
├─────────────────────────────────────┤
│  [Material Dropdown ▼]              │
├──────────────┬──────────────────────┤
│  [Icon]      │  Material Name       │
│  64x64       │  Purity | State      │
│              │  Quantity | Stability│
│              │  Essence             │
├──────────────┴──────────────────────┤
│      BASE PROCESS (header)          │
├─────────────────────────────────────┤
│  [Process Type Dropdown ▼]          │ ← NEW
├─────────────────────────────────────┤
│  Thermal Process                    │
│  Heat: 600°C - 1200°C               │
└─────────────────────────────────────┘
```

## Example Material-Process Mappings

Based on current `ExampleProcessingRecipes`:

| Material | Available Process Types | Recipe |
|----------|------------------------|--------|
| mat_iron_ore_chunk | Mechanical | Crush Iron Ore |
| mat_iron_ore_powder | Thermal | Smelt Iron Ore |
| mat_mithril_raw | Purification | Purify Mithril |
| mat_dragonbone_raw | Stabilisation | Stabilize Dragonbone |
| mat_crystal | Extraction | Extract Crystal Essence |
| mat_starsteel_raw | Thermal | Forge Starsteel (Advanced Magic) |

**Note:** Currently most materials only have 1 recipe/process type. To demonstrate the dropdown functionality properly, you would need to add multiple recipes for the same material with different ProcessTypes.

## Example: Adding Multiple Recipes for One Material

To showcase the dropdown, you could add to `ExampleProcessingRecipes.cs`:

```csharp
// Iron can be processed multiple ways
public static ProcessingRecipeDef RefineIron => new(
    Id: new DefinitionId("recipe_refine_iron"),
    DisplayName: "Refine Iron",
    ProcessType: ProcessType.Purification,
    InputMaterialId: new DefinitionId("mat_iron"),
    RequiredInputState: MaterialState.Solid,
    MinProcessedTier: 1,
    PrimaryOutput: new ProcessingOutputDef(...),
    HeatWindow: new HeatWindowDef(800, 1000, 1400));

public static ProcessingRecipeDef StabilizeIron => new(
    Id: new DefinitionId("recipe_stabilize_iron"),
    DisplayName: "Stabilize Iron",
    ProcessType: ProcessType.Stabilisation,
    InputMaterialId: new DefinitionId("mat_iron"),
    RequiredInputState: MaterialState.Solid,
    MinProcessedTier: 0,
    PrimaryOutput: new ProcessingOutputDef(...),
    StabilityIncrease: 15.0);
```

Then when you select Iron, the dropdown would show:
- Purification
- Stabilisation

## Technical Implementation Details

### String-Based SelectBox
Used `SelectBox<string>` with `Dictionary<string, ProcessType>` lookup rather than `SelectBox<ProcessType>` to avoid ToString() formatting issues (same pattern as material dropdown).

### Null Safety
Added null checks for `_currentInput?.MaterialId` when loading recipes to handle nullable DefinitionId.

### Dropdown Synchronization
- When material changes → dropdown repopulates
- When dropdown changes → recipe reloads
- Current recipe determines dropdown selection on load

### Heat Slider Auto-Adjustment
When switching process types, heat slider automatically adjusts to the new recipe's optimal heat (H_opt).

## Testing Checklist
- [✓] Build compiles successfully
- [ ] Material dropdown works
- [ ] ProcessType dropdown populates when material selected
- [ ] Selecting process type loads correct recipe
- [ ] Heat slider adjusts to optimal for new process
- [ ] Process type label updates
- [ ] Heat range label updates
- [ ] Output preview recalculates
- [ ] Materials with no recipes show "No recipes available"
- [ ] Materials with 1 recipe show that recipe
- [ ] Materials with multiple recipes allow selection

## Build Status
✅ Build successful - all changes compile without errors

## Future Enhancements
1. Add visual indicators for process complexity/difficulty
2. Show required ProcessedTier in dropdown or disable unavailable processes
3. Add tooltips explaining each ProcessType
4. Add icons for each ProcessType
5. Group recipes by category (Basic, Advanced, Expert)
6. Show process duration/cost estimates in dropdown
