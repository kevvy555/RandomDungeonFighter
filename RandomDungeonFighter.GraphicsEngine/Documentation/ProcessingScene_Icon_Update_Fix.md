# Material Icon Dynamic Update Fix

## Problem
When selecting different materials from the dropdown, the icon image was not updating. Only the text labels were being refreshed.

## Root Cause
The material icon Image element was created once during `CreateInputMaterialPanel()` setup, but no reference to it was stored. When materials changed via the dropdown:
- `UpdateInputDisplay()` was called
- Only text labels were updated  
- The icon Image element remained unchanged with the original material's sprite

## Solution
1. **Store icon Image reference** - Added `_materialIconImage` field to store the Image element
2. **Create single Image element** - Changed panel setup to create one Image that can be updated
3. **Update icon on material change** - Added `UpdateMaterialIcon()` method called from `UpdateInputDisplay()`
4. **Fix atlas path** - Corrected MaterialAtlas path from `Content/Images/Materials/` to `Content/Images/UI/`

## Changes Made

### Files Modified
**RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/CraftingWorkshop/ProcessingScene.cs**

#### 1. Added Field
```csharp
private Image _materialIconImage;
```

#### 2. Modified CreateInputMaterialPanel
**Before:** Created inline Image/Label elements conditionally
```csharp
if (_currentInput != null && materialDef != null && _materialAtlas != null)
{
    var iconSpriteName = materialDef.IconPath;
    if (!string.IsNullOrEmpty(iconSpriteName))
    {
        var sprite = _materialAtlas.GetSprite(iconSpriteName);
        if (sprite != null)
        {
            var iconImage = new Image(sprite);
            iconImage.SetScale(0.5f);
            panel.Add(iconImage).SetMinWidth(64).SetMinHeight(64).Top();
        }
        // ... multiple branches with different elements
    }
}
```

**After:** Create single Image element and store reference
```csharp
// Material Icon (left side) - create placeholder that will be updated
_materialIconImage = new Image();
_materialIconImage.SetScale(0.5f);
panel.Add(_materialIconImage).SetMinWidth(64).SetMinHeight(64).Top();
```

#### 3. Updated UpdateInputDisplay
Added call to update icon:
```csharp
private void UpdateInputDisplay()
{
    if (_currentInput == null) return;

    // Get MaterialDef for display name
    MaterialDef materialDef = null;
    _defs.TryGetMaterial(_currentInput.MaterialId, out materialDef);
    
    // ... update text labels ...
    
    // Update material icon
    UpdateMaterialIcon(materialDef);
}
```

#### 4. Added UpdateMaterialIcon Method
```csharp
private void UpdateMaterialIcon(MaterialDef materialDef)
{
    if (_materialIconImage == null || _materialAtlas == null) return;

    if (materialDef != null && !string.IsNullOrEmpty(materialDef.IconPath))
    {
        var sprite = _materialAtlas.GetSprite(materialDef.IconPath);
        if (sprite != null)
        {
            _materialIconImage.SetDrawable(new SpriteDrawable(sprite));
        }
        else
        {
            // Clear drawable if sprite not found
            _materialIconImage.SetDrawable(null);
            Debug.Warn($"Sprite '{materialDef.IconPath}' not found in MaterialAtlas");
        }
    }
    else
    {
        // Clear drawable if no icon path
        _materialIconImage.SetDrawable(null);
    }
}
```

#### 5. Fixed MaterialAtlas Path
**Before:**
```csharp
_materialAtlas = UiAtlasManager.GetAtlas("Content/Images/Materials/MaterialAtlas.atlas");
```

**After:**
```csharp
_materialAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/MaterialAtlas.atlas");
```

## Technical Details

### Nez UI Image Update
- Nez UI `Image` elements have a `SetDrawable(IDrawable drawable)` method
- Sprites must be wrapped in `SpriteDrawable` to implement `IDrawable` interface
- Setting drawable to `null` clears the image (displays nothing)

### Update Flow
1. User selects material from dropdown
2. `OnChanged` handler calls `LoadMaterialById()`
3. `UpdateAllDisplays()` is called
4. `UpdateInputDisplay()` is called
5. `UpdateMaterialIcon()` updates the sprite:
   - Gets sprite from MaterialAtlas using `materialDef.IconPath`
   - Wraps in `SpriteDrawable`
   - Calls `_materialIconImage.SetDrawable()`
   - Image visually updates on screen

## Materials with Icons (9 of 11)
The following materials have icons in MaterialAtlas and will display:
1. **Iron Ore** (IronOre)
2. **Ogre Bone** (OgreBone)  
3. **Sand** (Sand)
4. **Iron** (Iron)
5. **Steel** (Steel)
6. **Mithril** (Mithril)
7. **Oak Wood** (Oakwood)
8. **Leather** (Leather)
9. **Crystal** (Crystal)

## Materials without Icons (2 of 11)
These materials will show blank icon (null drawable):
1. **Ash Wood** - No sprite in atlas
2. **Dragon Bone** - No sprite in atlas

## Testing Checklist
- [✓] Build compiles successfully
- [ ] Dropdown displays all 11 materials
- [ ] Selecting Iron Ore shows iron ore icon
- [ ] Selecting Mithril shows mithril icon
- [ ] Selecting Oak Wood shows oakwood icon
- [ ] Selecting Ash Wood shows blank (no icon)
- [ ] Selecting Dragon Bone shows blank (no icon)
- [ ] Material name updates with icon
- [ ] Properties update with icon
- [ ] Switching between materials updates icon smoothly

## Build Status
✅ Build successful - all changes compile without errors

## Future Enhancements
1. Add placeholder icon for materials without sprites (e.g., a "?" icon)
2. Add missing sprite assets for Ash Wood and Dragon Bone
3. Add animation/transition when icon changes
4. Cache SpriteDrawable instances to avoid recreating on each update
