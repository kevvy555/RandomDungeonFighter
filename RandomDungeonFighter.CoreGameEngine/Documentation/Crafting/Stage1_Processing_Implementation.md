# Stage 1 Material Processing - Implementation Documentation

## Overview

This document describes the implementation of the Stage 1 Material Processing system for RandomDungeonFighter, based on the specification in `Stage1_Material_Processing_Final_v3.json`.

## Architecture

### Core Concepts

1. **MaterialInstance vs MaterialStack**
   - `MaterialStack`: Inventory/container primitive (simple: MaterialId + MQ + Quantity)
   - `MaterialInstance`: Processing/crafting primitive (full state: State, Purity, Tier, Tags, Properties, etc.)
   - Adapters provided for conversion between the two

2. **Processing Types** (5 deterministic operations)
   - **Mechanical**: Physical transformation (Solid ↔ Granular)
   - **Thermal**: Heat-based state conversion with heat window model
   - **Purification**: Impurity removal (Thermal subtype, requires Tier ≥ 1)
   - **Stabilisation**: Permanent Stability increase (safe, no catastrophic outcomes)
   - **Extraction**: Extract Inherent Essence as Energy (deterministic, non-augmentable)

3. **Magic Augmentation** (optional layer on top of any process)
   - Increases outcomes with diminishing returns (power-law scaling)
   - Introduces randomness and variance
   - Risk: Destabilisation → Warped output
   - Risk: Catastrophic failure (always non-zero when magic > 0)

## File Structure

### Core Models
- `Items/Processing/MaterialInstance.cs` - Material instance definition with state, purity, tags, properties
- `Items/Processing/ProcessingEnums.cs` - ProcessType, ProcessOutcome, MaterialState
- `Items/Processing/ProcessedMaterialProps.cs` - Effective properties after processing

### Definitions
- `Items/Processing/ProcessingRecipeDef.cs` - Recipe definitions, heat windows, magic params
- `Items/Processing/ProcessingStationDef.cs` - Station definitions with supported processes
- `Items/Definitions/MaterialDef.cs` - Enhanced with Stability and InherentEssence

### Services
- `Items/Processing/IStage1ProcessingService.cs` - Service interface
- `Items/Processing/Stage1ProcessingService.cs` - Full implementation of all processes
- `Items/Processing/MaterialQualityCalculator.cs` - Derived quality score calculator

### Utilities
- `Items/Processing/MaterialInstanceAdapter.cs` - Stack ↔ Instance conversion
- `Items/Processing/Stage1ProcessingModels.cs` - Request/Result/Metrics models

### Updated Files
- `Items/Definitions/MaterialDef.cs` - Added Stability and InherentEssence to MaterialProps
- `Items/Materials/MaterialAggregationModels.cs` - Added Stability and InherentEssence to EffectiveMaterialProps
- `Items/Materials/MaterialAggregationService.cs` - Updated to handle new properties
- `Items/Definitions/IDefinitionStore.cs` - Added ProcessingRecipe and ProcessingStation lookups
- `GraphicsEngine/Services/StubDefinitionStore.cs` - Implemented new interface methods
- `Desktop/Screens/StubDefinitionStore.cs` - Implemented new interface methods

## Material Instance Model

```csharp
public sealed record MaterialInstance(
    DefinitionId MaterialId,          // Link to material definition
    MaterialState State,              // Solid, Granular, Liquid, Gas, Energy
    double Quantity,                  // Amount of material
    double Purity,                    // Usable fraction [0..1]
    int ProcessedTier,                // Number of processing steps applied
    ProcessingTag Tags,               // Warped, Stabilized, Purified, etc.
    ProcessedMaterialProps EffectiveProps,  // All 8 properties
    double? WarpedSeverity = null)    // Only if Warped tag is set
```

### Properties (8 total)
1. **Density** - Mass/handling, physical systems
2. **StructuralStrength** - Resistance to stress/deformation
3. **Durability** - Resistance to wear/erosion
4. **Flexibility** - Resistance to brittle failure
5. **MagicalAffinity** - Receptiveness to magical influence
6. **MagicalConductivity** - How well magic flows through
7. **Stability** - Tolerance to process variability/magic interference
8. **InherentEssence** - Intrinsic extractable magical energy

## Processing Flow

### 1. Mechanical Processing
- **Purpose**: Physical transformation only, no refinement
- **Transitions**: Solid ↔ Granular (crush/grind or compact/press)
- **Rules**:
  - Deterministic force threshold check
  - Purity preserved (no improvement, no loss)
  - No randomness, no waste on failure
  - Output uses new material template
- **Failure**: Input unchanged if force < threshold

### 2. Thermal Processing
- **Purpose**: State conversion + controlled transformation
- **Heat Window**: H_min, H_opt, H_max
- **Outcomes**:
  - Underheat (H < H_min): FAIL, input preserved
  - Overheat (H > H_max): FAIL, input ruined into waste
  - In-range: SUCCESS, quality based on distance from H_opt
- **Yield**: Governed by Purity (higher purity → more primary output, less waste)
- **Stability**: Widens effective window tolerance

### 3. Purification
- **Gating**: Requires ProcessedTier ≥ 1
- **Purpose**: Remove impurities, increase Purity
- **Model**: Same as Thermal (heat window)
- **Outputs**:
  - Purified primary material (quantity scales with Purity)
  - Impurity byproduct (quantity scales with 1 - Purity)
- **Energy Condensation**: Treated as Purification recipe for Energy-state inputs

### 4. Stabilisation
- **Purpose**: Permanently increase Stability
- **Rules**:
  - Deterministic, safe (no catastrophic outcomes)
  - Produces output with increased Stability
  - Does not change Purity
  - Adds Stabilized tag
  - No randomness
- **Impact**: Wider heat windows, reduced destabilisation rate for future magic use

### 5. Extraction
- **Purpose**: Extract Inherent Essence as Energy-state output
- **Rules**:
  - Deterministic
  - NOT augmentable by magic (prevents infinite loops)
  - Yield based on InherentEssence × ExtractionEfficiency
- **Outputs**:
  - Extracted Energy material (Energy state)
  - Optional Drained material (same family, reduced essence)

## Magic Augmentation

### Parameters (tunable per station/recipe)
```csharp
public sealed record MagicAugmentationParams(
    double DiminishingReturnsExponent = 0.5,      // Power-law exponent
    double VarianceMultiplier = 0.15,             // Outcome variance
    double DestabilisationRiskMultiplier = 0.1,   // Risk of warping
    double CatastrophicRiskMultiplier = 0.01,     // Risk of destruction
    double CatastrophicRiskExponent = 2.0,        // Superlinear catastrophic risk
    double MaxModifiersAffectedBase = 2.0)        // Expected modifier count
```

### Behavior
1. **Benefit Calculation**: `benefit = magicAmount^DiminishingReturnsExponent`
   - Never caps, always provides marginal benefit
   - Diminishing returns built-in via exponent < 1

2. **Modifier Selection**: Randomly selects which modifiers to affect
   - Eligible: Yield, Quality, Tolerance, Efficiency
   - More magic → more modifiers likely affected
   - "Spread thin" rule: Total benefit divided by modifiers affected

3. **Variance**: Even on success, introduces randomness
   - `variance = [-range, +range]` where range = VarianceMultiplier × magicAmount
   - Outcomes can exceed or fall short of expected

4. **Risks**:
   - **Destabilisation**: Linear with magic, mitigated by Stability
   - **Catastrophic**: Superlinear with magic, always non-zero, destroys material

### Warped Outputs
When destabilisation occurs:
- Material NOT destroyed (always identifiable)
- Warped tag applied
- WarpedSeverity assigned (0..1, scales with magic)
- Properties randomized (extremeness scales with severity)
- Quantity distorted (usually reduced, rarely increased)
- Can create "legendary accidents" or complete junk

## Quality Score Calculation

Quality is **computed** (not stored) from effective properties:

```csharp
qualityScore = 
    normStrength * 0.20 +
    normDurability * 0.20 +
    normFlexibility * 0.15 +
    normAffinity * 0.15 +
    normConductivity * 0.15 +
    normStability * 0.15
```

**Grades**:
- Legendary: ≥ 95%
- Epic: 85-95%
- Superior: 75-85%
- Fine: 60-75%
- Common: 40-60%
- Poor: 20-40%
- Trash: < 20%

**Quality Tier**: 0-10 (for recipe gating)

## Usage Examples

### Converting MaterialStack to MaterialInstance
```csharp
var stack = new MaterialStack(materialId, mq: 50, quantity: 10.0);
var instance = MaterialInstanceAdapter.StackToInstance(stack, defs);
```

### Processing without Magic
```csharp
var request = new Stage1ProcessRequest(
    ProcessorId: entityId,
    Input: materialInstance,
    RecipeId: new DefinitionId("recipe_smelt_iron_ore"),
    HeatSetting: 800.0  // Between H_min and H_opt
);

var result = processingService.Process(request, defs);
if (result.IsSuccess)
{
    var output = result.PrimaryOutput;  // Smelted iron ingot
    var waste = result.WasteOutput;     // Slag
}
```

### Processing with Magic Augmentation
```csharp
var request = new Stage1ProcessRequest(
    ProcessorId: entityId,
    Input: materialInstance,
    RecipeId: new DefinitionId("recipe_purify_mithril"),
    HeatSetting: 1200.0,
    MagicAugmentationAmount: 5.0  // Medium magic input
);

var result = processingService.Process(request, defs);

// Possible outcomes:
// - Success with enhanced yield/quality
// - Destabilised → Warped output
// - Catastrophic → Material destroyed
```

### Predicting Outcomes (Deterministic only)
```csharp
var metrics = processingService.PredictOutcome(request, defs);
if (metrics != null)
{
    Console.WriteLine($"Quality: {metrics.QualityFactor:P0}");
    Console.WriteLine($"Yield: {metrics.YieldFactor:P0}");
}
else
{
    Console.WriteLine("Cannot predict (magic augmentation applied)");
}
```

## Integration with Existing Systems

### Inventory Integration
- Use `MaterialInstanceAdapter.InstanceToStack()` to store processed materials in inventory
- Loses processing state (tier, tags, purity) - consider enhancing MaterialStack in future

### Crafting Integration
- `MaterialInstance` is designed to be the crafting primitive
- Can be used directly in Stage 2 (multi-material combinations)
- Quality score can gate recipe requirements

### Definition Store
- `IDefinitionStore` extended with `GetProcessingRecipe()` and `GetProcessingStation()`
- Stub implementations provided for testing
- Real implementations should load from JSON/database

## Future Enhancements

1. **Enhanced Storage**: Extend MaterialStack or create new inventory model to preserve processing state
2. **Recipe Discovery**: Add recipe discovery system based on material types
3. **Station Instances**: Link station EntityId to station definitions for magic params lookup
4. **UI Feedback**: Create comprehensive UI for heat windows, risk display, warped materials
5. **Backlash Events**: Implement catastrophic failure consequences (damage, station harm, area effects)
6. **Stage 2 Integration**: Multi-material combination system (alloys, composites, super-elements)

## Testing Recommendations

1. **Test Deterministic Processes**: Verify same inputs → same outputs without magic
2. **Test Heat Windows**: Verify underheat/overheat/optimal outcomes
3. **Test Magic Scaling**: Verify diminishing returns, variance, risk escalation
4. **Test Warped Outputs**: Verify property randomization, severity scaling
5. **Test Quality Calculator**: Verify monotonic behavior (improving properties → higher quality)
6. **Test Purity Impact**: Verify yield calculations scale correctly with purity
7. **Test Tier Gating**: Verify Purification requires Tier ≥ 1

## Performance Considerations

- All processing operations are O(1)
- No complex graph traversal or iterative algorithms
- Random number generation only when magic is used
- Quality calculation is simple weighted sum
- Recipe lookup should be cached/indexed in real implementation

## Conclusion

The Stage 1 Material Processing system provides a comprehensive, spec-compliant foundation for single-material transformations. It balances deterministic predictability with optional magical risk-reward mechanics, creates interesting player decisions through heat windows and magic augmentation, and maintains clear separation from Stage 2 (multi-material combinations).

All components are well-documented, strongly-typed, and designed for extension. The system is ready for integration with UI, persistence, and gameplay systems.
