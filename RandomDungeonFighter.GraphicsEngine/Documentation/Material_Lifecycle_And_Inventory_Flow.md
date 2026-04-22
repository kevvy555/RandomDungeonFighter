# Material Lifecycle & Inventory Flow

## Complete Material Cycle

The ProcessingScene implements a full material lifecycle where materials flow through processing and outputs return to inventory for further processing.

### 1. Initial Inventory State
Materials start in the inventory with example quantities:
```csharp
LoadExampleInventory()
{
    _materialInventory[new DefinitionId("mat_iron_ore")] = 150.0;
    _materialInventory[new DefinitionId("mat_mithril")] = 75.0;
    _materialInventory[new DefinitionId("mat_dragonbone")] = 50.0;
    _materialInventory[new DefinitionId("mat_crystal")] = 100.0;
}
```

### 2. Queue for Processing
User clicks +1, +10, or +100 to add materials to processing queue:

```csharp
AddMaterialToProcessing(double amount)
{
    // INVENTORY: 150.0 Iron Ore
    // Click +10
    // RESULT:
    // INVENTORY: 140.0 Iron Ore
    // QUEUE: 10.0 Iron Ore
}
```

**Code Flow:**
- Subtract from `_materialInventory`
- Add to `_processingQueue`
- Update both display lists
- Remove material entirely if quantity reaches 0

### 3. Process Material
User clicks BEGIN PROCESS button:

```csharp
BeginProcessing()
{
    // 1. Get first item from queue
    var firstMaterial = _processingQueue.First();
    
    // 2. Create MaterialInstance for processing
    var materialToProcess = CreateMaterialInstance(materialId, quantity);
    
    // 3. Execute processing via Stage1ProcessingService
    var result = _processingService.Process(request, _defs);
    
    // 4. Show results (outcome, warnings, metrics)
    ShowProcessingResult(result);
    
    // 5. Remove from queue
    _processingQueue.Remove(materialId);
    
    // 6. Add outputs back to inventory
    // ... (see step 4 below)
}
```

### 4. Outputs Added to Inventory
All outputs from processing are automatically added back:

```csharp
// PRIMARY OUTPUT - Main product
if (result.PrimaryOutput != null)
{
    _materialInventory[result.PrimaryOutput.MaterialId] += result.PrimaryOutput.Quantity;
}

// WASTE OUTPUT - Byproduct/waste material
if (result.WasteOutput != null)
{
    _materialInventory[result.WasteOutput.MaterialId] += result.WasteOutput.Quantity;
}

// BYPRODUCT OUTPUT - Additional output
if (result.ByproductOutput != null)
{
    _materialInventory[result.ByproductOutput.MaterialId] += result.ByproductOutput.Quantity;
}

// Refresh displays to show new inventory
UpdateInventoryDisplay();
UpdateAllDisplays();
```

## Example Processing Cycle

**Initial State:**
```
INVENTORY: Iron Ore: 150.0
           Mithril: 75.0
QUEUE: (empty)
```

**After clicking +10:**
```
INVENTORY: Iron Ore: 140.0
           Mithril: 75.0
QUEUE: Iron Ore: 10.0
```

**Processing begins - SmeltIronOre recipe:**
- Input: 10.0 Iron Ore (Granular, Purity 85%)
- Heat: 800°C
- Magic: 0

**Possible Output (Success case):**
```
PRIMARY OUTPUT: 8.5 Iron (Yield: 85%)
WASTE OUTPUT: 1.2 Slag
BYPRODUCT: 0.3 Ore Dust
```

**After processing completes:**
```
INVENTORY: Iron Ore: 140.0  (unchanged - was in queue)
           Mithril: 75.0
           Iron: 8.5        (from primary output)
           Slag: 1.2        (from waste output)
           Ore Dust: 0.3    (from byproduct)
QUEUE: (empty)
```

**Now can process again:**
```
User can select Iron: 8.5 and queue it for the next process
Or select any other material and repeat the cycle
```

## State Management Details

### Inventory Dictionary
```csharp
private Dictionary<DefinitionId, double> _materialInventory;

// Keys: Material IDs (e.g., "mat_iron_ore")
// Values: Quantity available
```

### Processing Queue Dictionary
```csharp
private Dictionary<DefinitionId, double> _processingQueue;

// Keys: Material IDs (same as inventory)
// Values: Quantity queued for processing
// ALWAYS EMPTY after processing completes
```

### Key Invariant
**Total quantity is always conserved** (or increases):
- Materials in inventory + Materials in queue = Original total
- After processing: inventory total + queue total >= original (due to processing yields)

## Display Updates

When `UpdateInventoryDisplay()` is called:

```csharp
UpdateInventoryDisplay()
{
    // Rebuild the ListBox completely
    var items = new List<string>();
    
    foreach (var entry in _materialInventory.OrderBy(x => x.Key.Value))
    {
        if (_defs.TryGetMaterial(entry.Key, out var materialDef))
        {
            items.Add($"{materialDef.DisplayName}: {entry.Value:F1}");
        }
    }
    
    _inventoryListBoxWidget.SetItems(items);
    // ListBox now shows all materials with current quantities
}
```

## Error Handling

**What if output material doesn't exist in inventory yet?**
```csharp
if (_materialInventory.ContainsKey(outputId))
{
    _materialInventory[outputId] += result.PrimaryOutput.Quantity;
}
else
{
    // Create new entry if material type doesn't exist yet
    _materialInventory[outputId] = result.PrimaryOutput.Quantity;
}
```

**What if processing fails?**
- Material stays in queue
- User must clear queue to get materials back to inventory
- OR try processing again with different settings

## Processing Outcomes & Inventory Impact

### Success ✅
```
Input removed from queue
Outputs (Primary + Waste + Byproduct) added to inventory
Expected: Inventory ≥ Input (due to yield calculation)
```

### Destabilised ⚠️
```
Input removed from queue
Warped output added to inventory (with WarpedSeverity flag)
Waste/Byproduct may not be produced
```

### Catastrophic ❌
```
Input removed from queue
All outputs null (material destroyed)
Inventory unchanged
```

### Failed (Input Preserved) ⚠️
```
Input removed from queue
Material added back to INVENTORY (not re-queued)
No waste/byproduct
User can select it again if needed
```

### Failed (Input Ruined) ❌
```
Input removed from queue
No outputs produced
Inventory unchanged
Material lost
```

## UI Workflow for Continuous Processing

1. **Select Material** from inventory → Details show on left panel
2. **Queue Material** using +1/+10/+100 → Material moves to queue list
3. **Adjust Settings** using sliders
4. **Begin Processing** → Material processes, outputs appear
5. **Select New Material** from updated inventory → Can process chain
6. **Repeat** as needed

## Verification

The complete cycle is confirmed in `BeginProcessing()`:

1. ✅ Materials removed from queue (`_processingQueue.Remove()`)
2. ✅ Primary output added to inventory (if not null)
3. ✅ Waste output added to inventory (if not null)
4. ✅ Byproduct output added to inventory (if not null)
5. ✅ Both display lists refreshed (`UpdateInventoryDisplay()`)
6. ✅ UI updates show new inventory state

**Result:** Materials process successfully and outputs are immediately available for further processing, enabling chains of transformations.
