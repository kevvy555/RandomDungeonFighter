# ProcessingScene Material Display Enhancement

## Overview
Updated the ProcessingScene to display material icons and restructured the input material panel for better layout and information presentation.

---

## Changes Made

### 1. Added MaterialAtlas Support
**File**: `ProcessingScene.cs`

#### New Field
```csharp
private SpriteAtlas _materialAtlas;
```

#### Atlas Loading
```csharp
_materialAtlas = UiAtlasManager.GetAtlas("Content/Images/Materials/MaterialAtlas.atlas");
```
- Loads in `Initialize()` with try-catch error handling
- Gracefully handles missing atlas (logs warning, continues with placeholders)
- Debug logs success message when atlas loads

---

### 2. Restructured Input Material Panel

#### New Layout Structure
```
┌─────────────────────────────────────┐
│       INPUT MATERIAL                │
├─────────┬───────────────────────────┤
│         │  Iron Ore                 │
│ [ICON]  │  Purity: 72%    State: G  │
│ 64x64   │  Qty: 50        Stab: 48% │
│         │  Essence: 9.5             │
├─────────┴───────────────────────────┤
│       BASE PROCESS                  │
│  Thermal Processing                 │
│  Heat: 600C - 1200C                 │
└─────────────────────────────────────┘
```

#### Layout Details
- **Header**: "INPUT MATERIAL" (28pt font, spans 2 columns)
- **Left Column**: Material icon (64x64 pixels)
  - Loaded from MaterialAtlas using `MaterialDef.IconPath`
  - Scaled from 128x128 to 64x64 (0.5 scale)
  - Shows `[ICON]` placeholder when sprite not found
- **Right Column**: Material details
  - **Title**: Material display name (28pt font) from MaterialDef
  - **Properties Grid**: 2-column layout
    - Purity | State
    - Quantity | Stability
    - Essence (spans both columns)
- **Base Process Section**: Full width below icon/details
  - Process type label
  - Heat range (if applicable)

---

## Code Implementation

### CreateInputMaterialPanel

#### Icon Display Logic
```csharp
// Get MaterialDef for icon and display name
MaterialDef materialDef = null;
if (_currentInput != null)
{
    _defs.TryGetMaterial(_currentInput.MaterialId, out materialDef);
}

// Load sprite from atlas
if (_currentInput != null && materialDef != null && _materialAtlas != null)
{
    var iconSpriteName = materialDef.IconPath;
    var sprite = _materialAtlas.GetSprite(iconSpriteName);
    if (sprite != null)
    {
        var iconImage = new Image(sprite);
        iconImage.SetScale(0.5f); // 128x128 → 64x64
        panel.Add(iconImage).SetMinWidth(64).SetMinHeight(64).Top();
    }
}
```

#### Details Layout
```csharp
// Material Details (right side)
var detailsTable = new Table();

// Material name as title
var displayName = materialDef?.DisplayName ?? "Unknown Material";
_materialNameLabel = new Label(displayName, _font28Style);
detailsTable.Add(_materialNameLabel).Left();
detailsTable.Row();

// Properties grid (2 columns)
var propsTable = new Table();
_purityLabel = new Label("Purity: 72%", _font22Style);
propsTable.Add(_purityLabel).Left().SetPadRight(15);
_stateLabel = new Label("State: Granular", _font22Style);
propsTable.Add(_stateLabel).Left();
propsTable.Row();
// ... more properties
```

### UpdateInputDisplay

#### Uses MaterialDef for Display Name
```csharp
MaterialDef materialDef = null;
_defs.TryGetMaterial(_currentInput.MaterialId, out materialDef);

var displayName = materialDef?.DisplayName ?? _currentInput.MaterialId.Value;
_materialNameLabel?.SetText(displayName);
```

Now displays "Iron Ore" instead of "mat_iron_ore"!

---

## Data Flow

### Material Information Sources

#### From MaterialDef (via IDefinitionStore)
- **DisplayName**: "Iron Ore" (user-friendly name)
- **IconPath**: "IronOre" (sprite name in MaterialAtlas)

#### From MaterialInstance (current input)
- **Purity**: 0.72 → "72%"
- **State**: Granular
- **Quantity**: 50.0
- **EffectiveProps.Stability**: 48.0 → "48%"
- **EffectiveProps.InherentEssence**: 9.5

### Lookup Flow
```
MaterialInstance.MaterialId
    ↓
IDefinitionStore.TryGetMaterial()
    ↓
MaterialDef
    ├─ DisplayName → Label text
    └─ IconPath → MaterialAtlas.GetSprite()
        ↓
    Sprite → Image component
```

---

## Defensive Programming

### Handles Missing Resources
1. **No MaterialAtlas**: Shows `[ICON]` placeholder
2. **No Sprite in Atlas**: Shows `[ICON]` placeholder
3. **No MaterialDef**: Shows "Unknown Material" and MaterialId
4. **No IconPath**: Shows empty space

### Example Scenarios

#### Normal Case (All Resources Available)
```
[Iron Ore Icon]  Iron Ore
                 Purity: 72%    State: Granular
                 Qty: 50        Stab: 48%
                 Essence: 9.5
```

#### Missing Atlas Case
```
[ICON]          Iron Ore
                Purity: 72%    State: Granular
                Qty: 50        Stab: 48%
                Essence: 9.5
```

#### Missing MaterialDef Case
```
[ICON]          mat_iron_ore
                Purity: 72%    State: Granular
                Qty: 50        Stab: 48%
                Essence: 9.5
```

---

## Font Usage

| Element | Font | Size | Notes |
|---------|------|------|-------|
| "INPUT MATERIAL" | _font28Style | 28pt | Section header |
| Material Name | _font28Style | 28pt | Display name from MaterialDef |
| "BASE PROCESS" | _font28Style | 28pt | Subsection header |
| All Properties | _font22Style | 22pt | Purity, State, Quantity, etc. |
| Process Type | _font22Style | 22pt | "Thermal Processing" |
| Heat Range | _font22Style | 22pt | "Heat: 600C - 1200C" |

---

## Testing Checklist

### When MaterialAtlas.png is Created
- [ ] Icon displays correctly at 64x64
- [ ] Icon changes when different material is loaded
- [ ] All 11 material icons display correctly
- [ ] Icon aligns properly with details

### Edge Cases
- [x] Missing atlas shows placeholder `[ICON]`
- [x] Missing sprite shows placeholder `[ICON]`
- [x] Missing MaterialDef shows MaterialId
- [x] Display name updates correctly via UpdateInputDisplay()

### Layout Verification
- [ ] Icon and details align horizontally
- [ ] Properties grid shows 2 columns properly
- [ ] Base Process section spans full width
- [ ] Padding and spacing look good at various window sizes

---

## Future Enhancements

### Potential Additions
1. **Tooltip on Icon Hover**: Show full material properties
2. **Quality Indicator**: Color border or badge based on purity
3. **Processing Tags Display**: Show badges for Warped, Stabilized, Purified
4. **Tier Display**: Show ProcessedTier with visual indicator
5. **Animated Icon**: Glow effect for magical materials
6. **Icon Click Action**: Open material detail popup

### Alternative Layouts
1. **Icon Above Name**: Centered layout with icon on top
2. **3-Column Grid**: Icon | Name & Basic Props | Advanced Props
3. **Card Style**: Bordered container with background color based on material type

---

## Integration with Other Systems

### Material Selection UI (Future)
When adding material selection:
```csharp
private void CreateMaterialSelectionButton(MaterialDef material, SpriteAtlas atlas)
{
    var button = new Table();
    
    // Icon
    var sprite = atlas.GetSprite(material.IconPath);
    if (sprite != null)
    {
        var icon = new Image(sprite);
        icon.SetScale(0.25f); // 32x32 for selection list
        button.Add(icon).SetMinWidth(32).SetMinHeight(32);
    }
    
    // Name
    var label = new Label(material.DisplayName, _font22Style);
    button.Add(label).SetPadLeft(10);
    
    // Make clickable
    button.SetTouchable(Touchable.Enabled);
    button.OnMouseEnter += () => button.SetBackground(hoverBg);
    button.OnMouseExit += () => button.SetBackground(null);
    button.OnClicked += () => SelectMaterial(material.Id);
}
```

### Inventory Display
Same pattern can be used for:
- Material inventory lists
- Crafting ingredient selection
- Equipment material requirements
- Shop displays

---

## Status
✅ **IMPLEMENTED** - Layout restructured, icon support added, defensive handling complete
⏳ **PENDING** - MaterialAtlas.png creation (shows placeholders until available)
📝 **DOCUMENTED** - Complete implementation guide created

Build successful! Ready for MaterialAtlas.png creation and testing.
