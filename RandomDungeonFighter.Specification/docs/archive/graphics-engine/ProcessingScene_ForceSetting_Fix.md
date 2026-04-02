# Fix: ForceSetting Null for Mechanical Processing

## Issue
When selecting Mechanical processing type for Iron Ore, the `ForceSetting` was null, causing a NullReferenceException at line 191 in `Stage1ProcessingService.cs`.

## Root Cause
The `ProcessingScene.cs` was only setting `HeatSetting` and `MagicAugmentationAmount` when creating `Stage1ProcessRequest`, but **Mechanical** processing requires `ForceSetting` instead of `HeatSetting`.

## Solution
Updated the request creation logic to conditionally set the appropriate parameter based on process type:

### Changes in `ProcessingScene.cs`

#### 1. Updated `UpdateOutputDisplay()` method (line ~748)
```csharp
// Create request with appropriate settings based on process type
var request = _currentRecipe.ProcessType == ProcessType.Mechanical
    ? new Stage1ProcessRequest(
        ProcessorId: EntityId.New(),
        Input: _currentInput,
        RecipeId: _currentRecipe.Id,
        ForceSetting: _currentHeat,  // Use heat slider value as force for mechanical
        MagicAugmentationAmount: _currentMagic)
    : new Stage1ProcessRequest(
        ProcessorId: EntityId.New(),
        Input: _currentInput,
        RecipeId: _currentRecipe.Id,
        HeatSetting: _currentHeat,
        MagicAugmentationAmount: _currentMagic);
```

#### 2. Updated `BeginProcessing()` method (line ~781)
Same conditional logic as above to ensure the actual processing request uses the correct parameter.

#### 3. Updated `UpdateProcessDisplay()` method (line ~715)
```csharp
// Update the heat/force range label based on process type
if (_currentRecipe.ProcessType == ProcessType.Mechanical && _currentRecipe.MechanicalForceThreshold.HasValue)
{
    var threshold = _currentRecipe.MechanicalForceThreshold.Value;
    _heatRangeLabel?.SetText($"Force Required: {threshold:F0}N");
}
else if (_currentRecipe.HeatWindow != null)
{
    var window = _currentRecipe.HeatWindow;
    _heatRangeLabel?.SetText($"Heat: {window.H_min:F0}C - {window.H_max:F0}C");
}
```

#### 4. Updated `UpdateHeatDisplay()` method (line ~742)
```csharp
if (_currentRecipe != null && _currentRecipe.ProcessType == ProcessType.Mechanical)
{
    _heatValueLabel?.SetText($"{_currentHeat:F0}N");  // Show as Newtons
}
else
{
    _heatValueLabel?.SetText($"{_currentHeat:F0}C");  // Show as Celsius
}
```

## UI Improvements
- The slider control now serves dual purpose:
  - For **Thermal/Purification** processes: controls Heat (displayed in °C)
  - For **Mechanical** processes: controls Force (displayed in N - Newtons)
- The range label updates to show the appropriate requirement:
  - "Heat: 600C - 1200C" for thermal processes
  - "Force Required: 100N" for mechanical processes

## Process Type Behavior

| Process Type    | Required Setting | Slider Unit | Range Display |
|----------------|------------------|-------------|---------------|
| Mechanical     | ForceSetting     | N (Newtons) | "Force Required: XN" |
| Thermal        | HeatSetting      | °C          | "Heat: X°C - Y°C" |
| Purification   | HeatSetting      | °C          | "Heat: X°C - Y°C" |
| Stabilisation  | None             | N/A         | (empty) |
| Extraction     | None             | N/A         | (empty) |

## Testing
✅ Build successful
✅ Mechanical processing now receives ForceSetting correctly
✅ Thermal/Purification processes continue to work with HeatSetting
✅ UI labels update appropriately based on process type

## Future Enhancements
Consider adding separate sliders for Heat and Force to make the distinction clearer, or dynamically rename the slider label based on the selected process type.
