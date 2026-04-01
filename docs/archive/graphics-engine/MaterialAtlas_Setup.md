# Material Atlas Setup Guide

## Overview
The MaterialAtlas is a sprite atlas containing icons for all materials in the game. It follows the same pattern as ForgeAtlas and is loaded via UiAtlasManager.

---

## File Structure

### Atlas Files Location
```
RandomDungeonFighter.GraphicsEngine/
└── Content/
    └── Images/
        └── Materials/
            ├── MaterialAtlas.png    (The actual texture image)
            └── MaterialAtlas.atlas  (Atlas metadata file)
```

### Content.mgcb Entries
```
#begin Images/Materials/MaterialAtlas.png
/copy:Images/Materials/MaterialAtlas.png

#begin Images/Materials/MaterialAtlas.atlas
/copy:Images/Materials/MaterialAtlas.atlas
```

---

## MaterialAtlas.png Specifications

### Texture Layout
- **Texture Size**: 720 x 432 pixels (minimum)
- **Icon Size**: 128 x 128 pixels each
- **Padding**: 12 pixels border, 12 pixels between icons
- **Format**: PNG with transparency
- **Background**: Transparent (alpha channel)

### Icon Grid Layout
```
Row 1 (y=12):
  - IronOre      (12, 12)
  - OgreBone     (152, 12)
  - Sand         (292, 12)
  - Iron         (432, 12)
  - Steel        (572, 12)

Row 2 (y=152):
  - Mithril      (12, 152)
  - OakWood      (152, 152)
  - AshWood      (292, 152)
  - Leather      (432, 152)
  - DragonBone   (572, 152)

Row 3 (y=292):
  - Crystal      (12, 292)
```

### Icon Design Guidelines
1. **Size**: Each icon is 128x128 pixels
2. **Style**: Match the game's art style (medieval fantasy)
3. **Clarity**: Icons should be recognizable at small sizes (64x64, 32x32)
4. **Transparency**: Use alpha channel for rounded edges or irregular shapes
5. **Lighting**: Consistent lighting direction (top-left preferred)
6. **Colors**: Match material properties:
   - **Metals**: Metallic sheen (Iron: grey/brown, Steel: silver, Mithril: blue-silver)
   - **Organics**: Natural tones (Woods: brown tones, Leather: tan/brown)
   - **Exotic**: Unique colors (Dragon Bone: ivory/gold, Crystal: vibrant colors)

---

## Atlas Metadata File

### MaterialAtlas.atlas Format
```
SpriteName
x,y,width,height
pivotX,pivotY
```

**Current Mapping:**
```
IronOre
12,12,128,128
0.5,0.5
OgreBone
152,12,128,128
0.5,0.5
Sand
292,12,128,128
0.5,0.5
Iron
432,12,128,128
0.5,0.5
Steel
572,12,128,128
0.5,0.5
Mithril
12,152,128,128
0.5,0.5
OakWood
152,152,128,128
0.5,0.5
AshWood
292,152,128,128
0.5,0.5
Leather
432,152,128,128
0.5,0.5
DragonBone
572,152,128,128
0.5,0.5
Crystal
12,292,128,128
0.5,0.5
```

**Pivot (0.5, 0.5)** = Center of icon for proper alignment

---

## Usage in Code

### Loading the Atlas
```csharp
var materialAtlas = UiAtlasManager.GetAtlas("Content/Images/Materials/MaterialAtlas.atlas");
```

### Getting a Specific Material Icon
```csharp
// Using MaterialDef.IconPath
var materialDef = _materialService.GetMaterialById(new DefinitionId("mat_iron_ore"));
var iconSprite = materialAtlas.GetSprite(materialDef.IconPath.Replace("Materials/", ""));
// iconSprite for "Materials/IronOre" -> gets sprite "IronOre"

// Or directly
var ironOreSprite = materialAtlas.GetSprite("IronOre");
var ogreBoneSprite = materialAtlas.GetSprite("OgreBone");
```

### Creating UI Image from Material Icon
```csharp
var materialDef = _materialService.GetMaterialById(new DefinitionId("mat_iron"));
var materialAtlas = UiAtlasManager.GetAtlas("Content/Images/Materials/MaterialAtlas.atlas");

// Extract sprite name from IconPath
var spriteName = materialDef.IconPath?.Replace("Materials/", "") ?? "Unknown";
var sprite = materialAtlas.GetSprite(spriteName);

if (sprite != null)
{
    var image = new Image(sprite);
    image.SetScale(0.5f); // Scale down from 128x128 to 64x64
    panel.Add(image).SetSize(64, 64);
}
```

### Example: Material Selection UI
```csharp
private void CreateMaterialIcon(Table panel, MaterialDef material, SpriteAtlas materialAtlas)
{
    var spriteName = material.IconPath?.Replace("Materials/", "");
    if (string.IsNullOrEmpty(spriteName))
        return;
    
    var sprite = materialAtlas.GetSprite(spriteName);
    if (sprite == null)
    {
        Debug.Warn($"Material icon not found: {spriteName}");
        return;
    }
    
    var iconContainer = new Table();
    
    // Add icon image
    var iconImage = new Image(sprite);
    iconContainer.Add(iconImage).SetSize(64, 64);
    iconContainer.Row();
    
    // Add material name below icon
    var nameLabel = new Label(material.DisplayName, _font22Style);
    iconContainer.Add(nameLabel);
    
    panel.Add(iconContainer).Pad(10);
}
```

---

## Creating MaterialAtlas.png

### Option 1: Manual Creation (Photoshop/GIMP)
1. Create new 720x432 canvas with transparent background
2. Create 128x128 icons for each material
3. Place icons according to grid layout above
4. Export as PNG-24 with transparency
5. Save to `Content/Images/Materials/MaterialAtlas.png`

### Option 2: Texture Packer Tools
1. Create individual 128x128 PNG files for each material:
   - `IronOre.png`, `OgreBone.png`, `Sand.png`, etc.
2. Use TexturePacker or Shoebox to combine into atlas
3. Export with custom .atlas format matching our spec
4. Place in `Content/Images/Materials/`

### Option 3: Placeholder Icons (For Testing)
Create simple colored squares as placeholders:
- **IronOre**: Brown/grey gradient
- **OgreBone**: Off-white/bone color
- **Sand**: Light tan/yellow
- **Iron**: Dark grey metallic
- **Steel**: Light grey metallic
- **Mithril**: Blue-silver
- **OakWood**: Medium brown with grain
- **AshWood**: Light brown with grain
- **Leather**: Tan/brown with texture
- **DragonBone**: Ivory with gold flecks
- **Crystal**: Translucent blue/purple

---

## Integration with ProcessingScene

### Display Input Material Icon
```csharp
private Table CreateInputMaterialPanel(Skin skin, SpriteAtlas materialAtlas)
{
    var panel = new Table();
    panel.Pad(15);

    // Header
    var header = new Label("INPUT MATERIAL", _font28Style);
    panel.Add(header);
    panel.Row();

    // Material icon
    if (_currentInput != null)
    {
        var materialDef = _defs.GetMaterial(_currentInput.MaterialId);
        var spriteName = materialDef?.IconPath?.Replace("Materials/", "");
        if (!string.IsNullOrEmpty(spriteName))
        {
            var sprite = materialAtlas.GetSprite(spriteName);
            if (sprite != null)
            {
                var iconImage = new Image(sprite);
                panel.Add(iconImage).SetSize(64, 64);
                panel.Row();
            }
        }
    }

    // Material name
    _materialNameLabel = new Label("Iron Ore", _font28Style);
    panel.Add(_materialNameLabel);
    panel.Row();
    
    // ... rest of properties
}
```

---

## Adding New Materials

When adding new materials to StubMaterialDefinitionService:

1. **Add Material Definition** with IconPath
```csharp
_materials.Add(new MaterialDef(
    Id: new DefinitionId("mat_new_material"),
    DisplayName: "New Material",
    BaseProps: new MaterialProps(...),
    IconPath: "Materials/NewMaterial"));
```

2. **Update MaterialAtlas.atlas** - Add new sprite entry
```
NewMaterial
712,12,128,128
0.5,0.5
```

3. **Update MaterialAtlas.png** - Add 128x128 icon at coordinates (712, 12)

4. **Rebuild Content** - MonoGame content pipeline will process the updated atlas

---

## Troubleshooting

### Icon Not Displaying
1. Check sprite name matches atlas file exactly (case-sensitive)
2. Verify MaterialAtlas.png exists in Content/Images/Materials/
3. Check Content.mgcb has both .png and .atlas entries
4. Rebuild MonoGame content (clean + rebuild)
5. Check console for "Failed to load atlas" errors

### Wrong Icon Showing
1. Verify coordinates in .atlas file match .png layout
2. Check icon size is exactly 128x128
3. Ensure no overlap between icons in texture

### Atlas Not Loading
1. Path must be: `"Content/Images/Materials/MaterialAtlas.atlas"`
2. Atlas file must reference correct .png file
3. Check file permissions and build action

---

## Status
**READY** - Atlas structure defined, Content.mgcb configured, waiting for MaterialAtlas.png creation.

**Next Steps:**
1. Create MaterialAtlas.png with 11 material icons (128x128 each)
2. Test loading in ProcessingScene
3. Add material selection UI with icons
4. Create additional material icons as needed
