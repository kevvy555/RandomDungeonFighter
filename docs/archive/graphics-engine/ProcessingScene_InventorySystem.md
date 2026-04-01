# Processing Scene Inventory System

## Overview
Completely redesigned the left panel of ProcessingScene to use a full inventory management system with material queuing, replacing the simple dropdown selector.

## Changes Made

### 1. New Data Structures

#### Inventory Management
```csharp
private Dictionary<DefinitionId, double> _materialInventory; // MaterialId -> Quantity
private Dictionary<DefinitionId, double> _processingQueue;   // MaterialId -> Quantity queued for processing
private DefinitionId _selectedMaterialId;                     // Currently selected material
```

#### UI Components
```csharp
private List<string> _inventoryListBox;          // Backing list for inventory display
private List<string> _processingQueueListBox;    // Backing list for processing queue display
```

### 2. Inventory System Features

#### Material Inventory ListBox
- Displays all materials in inventory with quantities
- Format: `"Material Name: XXX.X"`
- Clicking a material selects it and shows details
- Materials are sorted alphabetically by ID

#### Add to Processing Buttons
- **+1**: Adds 1 unit to processing queue
- **+10**: Adds 10 units to processing queue
- **+100**: Adds 100 units to processing queue
- **Clear**: Returns all queued materials back to inventory

#### Processing Queue ListBox
- Shows materials that have been queued for processing
- Same format as inventory: `"Material Name: XXX.X"`
- Cleared when processing completes

### 3. Material Flow

```
┌─────────────────┐
│   INVENTORY     │  ← Initial stock
└────────┬────────┘
         │ [+1/+10/+100 buttons]
         ▼
┌─────────────────┐
│ PROCESSING QUEUE│  ← Materials staged for processing
└────────┬────────┘
         │ [BEGIN PROCESS button]
         ▼
┌─────────────────┐
│   PROCESSING    │  ← Process first queued material
└────────┬────────┘
         │
         ▼
┌─────────────────┐
│  OUTPUTS ADDED  │  ← Primary/Waste/Byproduct → back to INVENTORY
│  TO INVENTORY   │
└─────────────────┘
```

### 4. Key Methods

#### Inventory Display
```csharp
UpdateInventoryDisplay()           // Refreshes inventory ListBox
UpdateProcessingQueueDisplay()     // Refreshes processing queue ListBox
```

#### Material Selection
```csharp
OnInventoryItemSelected(string)    // Handles clicking material in inventory
                                   // - Parses material name from list item
                                   // - Sets _selectedMaterialId
                                   // - Creates MaterialInstance for display
                                   // - Updates material details panel
```

#### Material Queuing
```csharp
AddMaterialToProcessing(double amount)  
  // - Removes material from inventory
  // - Adds to processing queue
  // - Updates both displays
  // - Handles quantity limits (can't add more than available)

ClearProcessingQueue()
  // - Returns all queued materials to inventory
  // - Clears processing queue
  // - Updates both displays
```

#### Processing
```csharp
BeginProcessing()
  // 1. Gets first material from processing queue
  // 2. Creates MaterialInstance for that material
  // 3. Processes it using current recipe/heat/magic settings
  // 4. Removes processed material from queue
  // 5. Adds all outputs (primary/waste/byproduct) back to inventory
  // 6. Updates all displays
```

#### Helper Methods
```csharp
CreateMaterialInstance(DefinitionId, double quantity)
  // Creates a MaterialInstance from inventory material
  // Uses material def base properties
  // Sets standard purity (0.85) and state (Solid)

UpdateMaterialDetailsDisplay()
  // Updates the "SELECTED MATERIAL" section
  // Shows icon, name, purity, state, available quantity, stability, essence
```

### 5. UI Layout

```
┌─────────────────────────────────┐
│  MATERIAL INVENTORY             │
├─────────────────────────────────┤
│  ┌─ Inventory ListBox ───────┐  │
│  │ Iron Ore: 150.0           │  │
│  │ Mithril: 75.0             │  │
│  │ Dragonbone: 50.0          │  │
│  │ Crystal: 100.0            │  │
│  └───────────────────────────┘  │
├─────────────────────────────────┤
│  [+1]  [+10]  [+100]  [Clear]   │
├─────────────────────────────────┤
│  PROCESSING QUEUE               │
│  ┌─ Queue ListBox ───────────┐  │
│  │ Iron Ore: 10.0            │  │
│  └───────────────────────────┘  │
├─────────────────────────────────┤
│  SELECTED MATERIAL              │
│  ┌───┐ Iron Ore                 │
│  │[I]│ Purity: 85%               │
│  └───┘ State: Solid              │
│        Available: 140.0          │
│        Stability: 48%            │
│        Essence: 9.5              │
├─────────────────────────────────┤
│  BASE PROCESS                   │
│  [Thermal ▼]                    │
│  Thermal Processing             │
│  Heat: 600C - 1200C             │
└─────────────────────────────────┘
```

### 6. Example Inventory Initialization
```csharp
LoadExampleInventory()
{
    _materialInventory[new DefinitionId("mat_iron_ore")] = 150.0;
    _materialInventory[new DefinitionId("mat_mithril")] = 75.0;
    _materialInventory[new DefinitionId("mat_dragonbone")] = 50.0;
    _materialInventory[new DefinitionId("mat_crystal")] = 100.0;
}
```

## User Workflow

1. **Select Material**: Click material in inventory list
   - Material details show on right
   - Available quantity displays
   - Process types load for that material

2. **Queue for Processing**: Click +1, +10, or +100
   - Material moves from inventory to processing queue
   - Inventory quantity decreases
   - Processing queue quantity increases

3. **Adjust Settings**: Use sliders for magic and heat
   - Output preview updates in real-time

4. **Begin Processing**: Click BEGIN PROCESS button
   - First queued material is processed
   - Material removed from queue
   - Outputs added back to inventory
   - Results panel shows outcome

5. **Clear Queue** (optional): Click Clear
   - All queued materials return to inventory
   - Processing queue empties

## Benefits

1. **Realistic Inventory Management**: Tracks materials like a real crafting system
2. **Batch Processing**: Can queue multiple materials
3. **Material Conservation**: Materials only consumed when processed
4. **Output Recycling**: All outputs automatically return to inventory
5. **Visual Feedback**: Two separate lists show inventory vs. queued materials
6. **Flexible Quantities**: Choose how much to process (1/10/100 units)

## Future Enhancements

- Add drag-and-drop from inventory to queue
- Support processing multiple materials in batch
- Add "Process All" button to process entire queue
- Show predicted outputs before adding to queue
- Add inventory categories/filters
- Persist inventory between sessions
- Add inventory capacity limits
- Show material icons in listboxes
- Add tooltips with material details on hover
