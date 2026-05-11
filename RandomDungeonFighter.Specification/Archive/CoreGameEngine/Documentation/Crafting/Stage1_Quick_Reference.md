# Stage 1 Processing - Quick Reference

## Common Scenarios

### 1. Convert Inventory Item to Processing Instance
```csharp
using RandomDungeonFighter.CoreGameEngine.Items.Processing;

// From inventory
var stack = new MaterialStack(materialId, mq: 50, quantity: 10.0);

// To processing instance
var instance = MaterialInstanceAdapter.StackToInstance(stack, defs);
```

### 2. Create Raw Gathered Material
```csharp
// Material just gathered from world (e.g., ore, bone, plant)
var rawOre = MaterialInstanceAdapter.CreateRawInstance(
    materialId: new DefinitionId("mat_iron_ore"),
    quantity: 5.0,
    defs: definitionStore,
    state: MaterialState.Solid,
    purity: 0.6  // 60% pure (common for raw materials)
);
```

### 3. Simple Deterministic Processing
```csharp
var request = new Stage1ProcessRequest(
    ProcessorId: playerId,
    Input: materialInstance,
    RecipeId: new DefinitionId("recipe_smelt_iron_ore"),
    HeatSetting: 800.0  // Optimal heat
);

var result = processingService.Process(request, defs);

if (result.IsSuccess)
{
    // Add to inventory
    var output = result.PrimaryOutput;
    var waste = result.WasteOutput;
}
```

### 4. Processing with Magic Augmentation
```csharp
var request = new Stage1ProcessRequest(
    ProcessorId: playerId,
    Input: materialInstance,
    RecipeId: new DefinitionId("recipe_purify_mithril"),
    HeatSetting: 1400.0,
    MagicAugmentationAmount: 3.0  // Moderate magic
);

var result = processingService.Process(request, defs);

switch (result.Outcome)
{
    case ProcessOutcome.Success:
        // Enhanced yield/quality
        var enhanced = result.PrimaryOutput;
        Console.WriteLine($"Quality: {result.Metrics.QualityFactor:P0}");
        Console.WriteLine($"Yield: {result.Metrics.YieldFactor:P0}");
        break;
        
    case ProcessOutcome.Destabilised:
        // Material warped
        var warped = result.PrimaryOutput;
        Console.WriteLine($"WARPED! Severity: {warped.WarpedSeverity:P0}");
        break;
        
    case ProcessOutcome.Catastrophic:
        // Material destroyed
        Console.WriteLine("CATASTROPHIC FAILURE! Material destroyed!");
        break;
}
```

### 5. Predict Outcome Before Processing
```csharp
var request = new Stage1ProcessRequest(
    ProcessorId: playerId,
    Input: materialInstance,
    RecipeId: recipeId,
    HeatSetting: 1200.0
    // No magic = predictable
);

var metrics = processingService.PredictOutcome(request, defs);
if (metrics != null)
{
    Console.WriteLine($"Expected Quality: {metrics.QualityFactor:P0}");
    Console.WriteLine($"Expected Yield: {metrics.YieldFactor:P0}");
    // Show to player before they commit
}
```

### 6. Check Quality of Material
```csharp
using RandomDungeonFighter.CoreGameEngine.Items.Processing;

var qualityScore = MaterialQualityCalculator.ComputeQualityScore(
    material.EffectiveProps
);

var grade = MaterialQualityCalculator.GetQualityGrade(qualityScore);
var tier = MaterialQualityCalculator.GetQualityTier(qualityScore);

Console.WriteLine($"Quality: {qualityScore:P1} ({grade})");
Console.WriteLine($"Tier: {tier}/10");
```

### 7. Validate Request Before Processing
```csharp
var validation = processingService.ValidateRequest(request, defs);

if (!validation.IsValid)
{
    Console.WriteLine($"Cannot process: {validation.ErrorMessage}");
    return;
}

if (validation.WarningMessage != null)
{
    Console.WriteLine($"Warning: {validation.WarningMessage}");
}
```

## Property Reference

### MaterialInstance Properties
| Property | Type | Range | Description |
|----------|------|-------|-------------|
| MaterialId | DefinitionId | - | Material type |
| State | MaterialState | Enum | Solid, Granular, Liquid, Gas, Energy |
| Quantity | double | > 0 | Amount of material |
| Purity | double | 0..1 | Usable fraction |
| ProcessedTier | int | ≥ 0 | Processing steps applied |
| Tags | ProcessingTag | Flags | Warped, Stabilized, Purified, etc. |
| WarpedSeverity | double? | 0..1 | Only if Warped |

### Effective Properties
| Property | Description | Typical Range |
|----------|-------------|---------------|
| Density | Mass/handling | 0.5 - 10.0 |
| StructuralStrength | Stress resistance | 0.0 - 100.0 |
| Durability | Wear resistance | 0.0 - 100.0 |
| Flexibility | Brittle resistance | 0.0 - 100.0 |
| MagicalAffinity | Magic receptiveness | 0.0 - 100.0 |
| MagicalConductivity | Magic flow | 0.0 - 100.0 |
| Stability | Process tolerance | 0.0 - 100.0 |
| InherentEssence | Extractable energy | 0.0 - 200.0 |

## Heat Window Guide

### Setting Heat Values
- **Below H_min**: Input preserved, fuel lost (underheat)
- **H_min to H_opt**: Success, quality increases toward optimal
- **H_opt**: Maximum quality (100%)
- **H_opt to H_max**: Success, quality decreases from optimal
- **Above H_max**: Input ruined to waste (overheat)

### Stability Impact
Higher Stability = wider effective window tolerance
```
effectiveQuality = baseQuality * (1 + stabilityBonus)
```

## Magic Augmentation Guide

### Risk vs Reward
| Magic Amount | Expected Benefit | Destab Risk | Catastrophic Risk |
|--------------|------------------|-------------|-------------------|
| 0 | None | 0% | 0% |
| 1 | +41% | 10% | ~0.01% |
| 3 | +73% | 30% | ~0.09% |
| 5 | +112% | 50% | ~0.25% |
| 10 | +216% | 100% | ~1.0% |

### Diminishing Returns Formula
```
benefit = magicAmount ^ 0.5  // Default exponent
```

### When to Use Magic
- ✅ When you need higher yield/quality
- ✅ When material is stable (reduces destab risk)
- ✅ When you can afford to lose the material
- ❌ On rare/irreplaceable materials
- ❌ Without Stabilization first
- ❌ When outcome is already good

## Process Type Quick Reference

| Type | Gating | Deterministic | Magic-Augmentable | Main Use |
|------|--------|---------------|-------------------|----------|
| Mechanical | None | ✅ | ✅ | Form conversion |
| Thermal | None | ✅ | ✅ | State change, refinement |
| Purification | Tier ≥ 1 | ✅ | ✅ | Remove impurities |
| Stabilisation | None | ✅ | ❌ | Increase Stability |
| Extraction | None | ✅ | ❌ | Extract essence |

## Common Mistakes to Avoid

### ❌ Don't:
1. Use magic on Extraction (not supported)
2. Try Purification on Tier 0 materials (requires Tier ≥ 1)
3. Expect magic to always help (can make things worse with variance)
4. Ignore Stability (reduces destabilisation risk)
5. Set heat outside the window (will fail)
6. Forget to check ProcessOutcome (could be catastrophic)

### ✅ Do:
1. Stabilize materials before high-magic processing
2. Use PredictOutcome for deterministic processes
3. Check ValidateRequest before processing
4. Store warped materials (they might be useful)
5. Process low-tier materials before purification
6. Use appropriate heat settings (near H_opt for best quality)

## Recipe Design Guidelines

### Mechanical Recipe
```csharp
new ProcessingRecipeDef(
    // ... basic fields
    ProcessType: ProcessType.Mechanical,
    MechanicalForceThreshold: 100.0  // Required
)
```

### Thermal Recipe
```csharp
new ProcessingRecipeDef(
    // ... basic fields
    ProcessType: ProcessType.Thermal,
    HeatWindow: new HeatWindowDef(600, 800, 1200)  // Required
)
```

### Purification Recipe
```csharp
new ProcessingRecipeDef(
    // ... basic fields
    ProcessType: ProcessType.Purification,
    MinProcessedTier: 1,  // Required for purification
    HeatWindow: new HeatWindowDef(1000, 1400, 1800)
)
```

### Stabilisation Recipe
```csharp
new ProcessingRecipeDef(
    // ... basic fields
    ProcessType: ProcessType.Stabilisation,
    StabilityIncrease: 25.0  // Required
)
```

### Extraction Recipe
```csharp
new ProcessingRecipeDef(
    // ... basic fields
    ProcessType: ProcessType.Extraction,
    ExtractionEfficiency: 0.8  // Required (0..1)
)
```

## UI Display Helpers

### Show Material Info
```csharp
var mat = materialInstance;
Console.WriteLine($"Material: {mat.MaterialId.Value}");
Console.WriteLine($"State: {mat.State}");
Console.WriteLine($"Quantity: {mat.Quantity:F2}");
Console.WriteLine($"Purity: {mat.Purity:P0}");
Console.WriteLine($"Tier: {mat.ProcessedTier}");
Console.WriteLine($"Quality: {MaterialQualityCalculator.GetQualityGrade(qualityScore)}");

if (mat.IsWarped)
    Console.WriteLine($"⚠️ WARPED (Severity: {mat.WarpedSeverity:P0})");
```

### Show Heat Window
```csharp
var window = recipe.HeatWindow;
Console.WriteLine($"Heat Range: {window.H_min} - {window.H_max}");
Console.WriteLine($"Optimal: {window.H_opt}");
Console.WriteLine($"Current: {currentHeat}");

if (window.IsUnderheat(currentHeat))
    Console.WriteLine("⚠️ TOO COLD - Process will fail");
else if (window.IsOverheat(currentHeat))
    Console.WriteLine("⚠️ TOO HOT - Material will be ruined!");
else
    Console.WriteLine($"✓ In Range - Quality: {window.ComputeQualityFactor(currentHeat):P0}");
```

### Show Magic Risks
```csharp
var magicParams = MagicAugmentationParams.Default;
var destabRisk = magicParams.ComputeDestabilisationRisk(magicAmount);
var catRisk = magicParams.ComputeCatastrophicRisk(magicAmount);

Console.WriteLine($"Magic Amount: {magicAmount}");
Console.WriteLine($"Destabilisation Risk: {destabRisk:P1}");
Console.WriteLine($"Catastrophic Risk: {catRisk:P2}");

if (catRisk > 0.01)
    Console.WriteLine("⚠️ HIGH CATASTROPHIC RISK!");
```

## Performance Tips

1. **Cache Quality Scores**: Recompute only when properties change
2. **Reuse Random**: Pass RandomSeed for deterministic testing
3. **Validate Once**: Don't re-validate on retry
4. **Predict First**: Show outcomes before committing
5. **Batch Processing**: Process multiple materials in sequence

## Integration Checklist

- [ ] Load recipes from JSON/database
- [ ] Create UI for heat selection
- [ ] Display heat windows visually
- [ ] Show magic risk indicators
- [ ] Implement station selection
- [ ] Add fuel/consumables tracking
- [ ] Store processed materials in inventory
- [ ] Show processing history (tier, tags)
- [ ] Filter/sort by quality
- [ ] Highlight warped materials
- [ ] Create recipe discovery system
- [ ] Add skill modifiers
