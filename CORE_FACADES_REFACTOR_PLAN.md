# Core Facades Integration - Complete Refactor Plan

## ✅ COMPLETED SO FAR

### 1. Created `StubDefinitionStore.cs`
- Implements `IDefinitionStore` interface
- Wraps existing `StubPartDefinitionService` and `StubMaterialDefinitionService`
- Converts `PartDefStub` → `PartDef` with proper anchor definitions
- Provides default `HardLimitsDef` for validation

### 2. Updated `Game1.cs`
- ✅ Added fields for Core services: `_definitionStore`, `_snapFacade`, `_itemFacade`
- ✅ Created `InitializeCraftingServices()` method that instantiates:
  - `MaterialAggregationService`
  - `ItemAssemblyService`
  - `ValidationService`
  - `DerivedStatsService`
  - `AssemblyQueryService`
  - `SnapBuilderFacade`
  - `ItemSystemFacade`
- ✅ Updated `AssemblyCanvasScreen` creation to pass facades

### 3. Updated `AssemblyCanvasScreen.cs` Constructor
- ✅ Added facade parameters to constructor
- ✅ Added `_builderContext` field
- ✅ Added using statements for Core types
- ✅ Build successful

## 🚧 NEXT STEPS - Full Refactor Required

### Methods to Refactor in `AssemblyCanvasScreen`:

#### 1. **InitializeItem()** - Use `CreateEmptyItem`
**Current:**
```csharp
_currentItem = new ItemInstance(schema, version, itemId, rootPartId);
```

**Should Be:**
```csharp
// Create first part as PartInstance
var rootPart = CreatePartInstanceFromUI(initialPart, Vector2.Zero);
var result = _itemFacade.CreateEmptyItem(rootPart, new SchemaVersion(1), _definitionStore.DefinitionVersion);
_currentItem = result.Item;
```

#### 2. **AddPartToCanvas()** - Use `AttachPart`
**Current:**
```csharp
_placedParts.Add(placedPart);
PopulateItemInstance();
```

**Should Be:**
```csharp
// Create PartInstance from UI part
var partInstance = CreatePartInstanceFromUI(partDef, position);

// Add to Core ItemInstance using AttachPart
var req = new AttachPartRequest(
    _currentItem.ItemId,
    parentPartId, // Selected part or root
    partInstance.PartId,
    AnchorKind.Major,
    anchorSlotId
);

var ctx = CreateValidationContext();
var result = _itemFacade.AttachPart(_currentItem, req, _definitionStore, ctx);

if (result.Validation.IsValid)
{
    // Update UI state from Core result
    _currentItem = result.Item;
    SyncUIFromItemInstance();
}
else
{
    // Show validation errors to user
    DisplayValidationErrors(result.Validation);
}
```

#### 3. **FindSnapTarget()** - Use `GetSnapPreview`
**Current:**
```csharp
// Manual distance calculation and anchor checking
foreach (var otherPart in _placedParts)
{
    foreach (var anchor in otherPart.Anchors)
    {
        var distance = Vector2.Distance(...);
        // Manual snap logic
    }
}
```

**Should Be:**
```csharp
var snapQuery = new SnapQuery(
    DraggedChildPartId: _draggedPart.Id,
    DesiredChildTransform: new Transform2D(
        _draggedPart.Position.X,
        _draggedPart.Position.Y,
        _draggedPart.Rotation,
        _draggedPart.Scale,
        _draggedPart.Scale
    ),
    MaxSnapDistance: SnapDistance
);

var preview = _snapFacade.GetSnapPreview(
    _currentItem,
    snapQuery,
    _builderContext,
    _definitionStore
);

if (preview.HasCandidate)
{
    _snapTargetPart = FindPlacedPart(preview.BestCandidate.Slot.PartId);
    // Show preview UI
}
```

#### 4. **SnapToAnchor()** - Use `TryAttachAtBestSnap`
**Current:**
```csharp
// Manual connection creation
targetAnchor.ConnectedToPartId = part.Id;
closestAnchor.ConnectedToPartId = targetPart.Id;
PopulateItemInstance();
```

**Should Be:**
```csharp
var snapQuery = new SnapQuery(
    DraggedChildPartId: part.Id,
    DesiredChildTransform: GetTransform2DFromPlacedPart(part),
    MaxSnapDistance: SnapDistance
);

var result = _snapFacade.TryAttachAtBestSnap(
    _currentItem,
    snapQuery,
    _builderContext,
    _definitionStore
);

if (result.Validation.IsValid)
{
    _currentItem = result.Item;
    SyncUIFromItemInstance();
    
    // Display derived stats if available
    if (result.DerivedStatsPreview != null)
    {
        DisplayDerivedStats(result.DerivedStatsPreview);
    }
}
else
{
    DisplayValidationErrors(result.Validation);
}
```

#### 5. **Delete Part** - Use `Detach`
**Current:**
```csharp
_placedParts.Remove(_selectedPart);
PopulateItemInstance();
```

**Should Be:**
```csharp
var ctx = CreateValidationContext();
var result = _itemFacade.Detach(
    _currentItem,
    _selectedPart.Id,
    _definitionStore,
    ctx
);

_currentItem = result.Item;
Sync UIFromItemInstance();
```

#### 6. **Save Button** - Use `FinalizeItem`
**Current:**
```csharp
PopulateItemInstance();
_onItemComplete(_currentItem);
```

**Should Be:**
```csharp
var ctx = CreateValidationContext();
var result = _itemFacade.FinalizeItem(_currentItem, _definitionStore, ctx);

if (result.Validation.IsValid)
{
    _onItemComplete(result.Item);
}
else
{
    DisplayValidationErrors(result.Validation);
    // Don't allow saving invalid items
}
```

### Helper Methods Needed:

#### **CreatePartInstanceFromUI()**
```csharp
private PartInstance CreatePartInstanceFromUI(PartDefStub partDef, Vector2 position)
{
    var material = _selectedMaterialForNewParts ?? _materialService.GetAllMaterials()[0];
    
    return new PartInstance(
        partId: EntityId.New(),
        definitionId: new DefinitionId(partDef.Id),
        materialId: material.Id,
        mq: (int)(_manufacturingQuality * 100),
        aq: (int)(_assemblyQuality * 100),
        transform: new Transform2D(position.X, position.Y, 0, 1.0, 1.0),
        durability: new DurabilityState(1.0),
        instability: new InstabilityState(0)
    );
}
```

#### **SyncUIFromItemInstance()**
```csharp
private void SyncUIFromItemInstance()
{
    _placedParts.Clear();
    
    foreach (var part in _currentItem.Parts.Values)
    {
        var stubPart = _partService.GetPartById(part.DefinitionId.Value);
        if (stubPart == null) continue;
        
        var placedPart = new PlacedPart
        {
            Id = part.PartId,
            Definition = stubPart,
            Position = new Vector2((float)part.Transform.X, (float)part.Transform.Y),
            Rotation = (float)part.Transform.RotationDeg,
            Scale = (float)part.Transform.ScaleX,
            AssignedMaterial = _materialService.GetMaterialById(part.MaterialId)
        };
        
        GenerateAnchors(placedPart);
        _placedParts.Add(placedPart);
    }
    
    // Restore connections from ItemInstance.Connections
    foreach (var conn in _currentItem.Connections)
    {
        var parentPart = _placedParts.Find(p => p.Id == conn.ParentPartId);
        var childPart = _placedParts.Find(p => p.Id == conn.ChildPartId);
        
        if (parentPart != null && childPart != null)
        {
            // Find appropriate anchors and mark as connected
            // (This is UI-only state for visualization)
            var parentAnchor = parentPart.Anchors.FirstOrDefault(a => 
                a.Type == (conn.AnchorKind == AnchorKind.Major ? AnchorType.Major : AnchorType.Augment) &&
                a.ConnectedToPartId == null);
                
            if (parentAnchor != null)
            {
                parentAnchor.ConnectedToPartId = childPart.Id;
            }
        }
    }
}
```

#### **CreateValidationContext()**
```csharp
private ValidationContext CreateValidationContext()
{
    return new ValidationContext(
        GameMode.PvE,
        _definitionStore.DefinitionVersion,
        _definitionStore.Limits,
        ValidationScope.Assembly
    );
}
```

#### **DisplayValidationErrors()**
```csharp
private void DisplayValidationErrors(ValidationResult validation)
{
    _validationErrors = validation.Violations.ToList();
    // UI will display these in the properties panel
}
```

#### **DisplayDerivedStats()**
```csharp
private void DisplayDerivedStats(ItemDerivedStats stats)
{
    _currentDerivedStats = stats;
    // UI will display weight, balance, damage, etc. in properties panel
}
```

### UI Changes Needed:

#### 1. **Properties Panel** - Add Sections:
- **Validation Errors** (red text, show violations)
- **Derived Stats** (show weight, COM, damage, etc.)
- **Item State** (Draft/Finalized/Invalid)

#### 2. **Save Button Logic**:
- Only enable if validation passes
- Show "Finalize & Save" instead of "Save"
- Transition item from Draft → Finalized

#### 3. **Snap Preview**:
- Use Core's snap candidate data
- Show suggested transform
- Show anchor slot ID

### Methods to REMOVE:

- ❌ `PopulateItemInstance()` - No longer needed, Core handles this
- ❌ Manual connection logic in `SnapToAnchor()`
- ❌ Manual snap distance calculations

### New Fields Needed:

```csharp
private List<ValidationViolation> _validationErrors = new();
private ItemDerivedStats? _currentDerivedStats;
private MaterialDef? _selectedMaterialForNewParts; // For new parts
```

## Benefits of Full Refactor:

1. ✅ **Validation** - Items can't be saved if invalid
2. ✅ **Derived Stats** - Real-time weight, balance, damage calculations
3. ✅ **Proper Assembly** - Uses Core's topology graph building
4. ✅ **Event System** - Core generates events for gameplay integration
5. ✅ **Future-Proof** - When Core adds features, UI gets them automatically
6. ✅ **Testing** - Can test Core services independently
7. ✅ **Consistency** - Same rules in UI and gameplay

## Estimated Work:

- **Time:** 4-6 hours
- **Files Modified:** 1 (AssemblyCanvasScreen.cs)
- **Lines Changed:** ~500-700
- **Risk:** Medium (large refactor, needs careful testing)
- **Testing Required:** All 6 phases need re-verification

## Current State:

✅ Infrastructure ready (facades created and wired)
🚧 Implementation needed (refactor methods to use facades)
⏳ Testing pending (full end-to-end verification)

Would you like me to proceed with the full refactor?
