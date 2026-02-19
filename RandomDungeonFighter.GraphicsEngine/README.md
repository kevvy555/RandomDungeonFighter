# RandomDungeonFighter.GraphicsEngine

This project demonstrates proper Nez integration following Nez's architectural patterns.

## Architecture

- **Game1.cs**: Inherits from `Nez.Core` (not MonoGame's `Game`), which is the entry point for Nez-based games
- **EmptyScene.cs**: A simple Nez `Scene` that displays a dark gray background
- **MainMenuScene.cs**: Main menu using Nez's built-in UI system (UICanvas, Table, TextButton)
- **CraftingHubScene.cs**: Crafting workshop hub with navigation to various crafting features
- **PartAuthoringScene.cs**: Part editor with visual preview and anchor placement
- Uses Nez's rendering pipeline and default BitmapFont

## Key Nez Patterns

1. **Core over Game**: The main game class extends `Nez.Core` instead of MonoGame's `Game` class
2. **Scene-based**: All game logic lives in `Scene` objects, not in the main game class
3. **Entity-Component System**: Nez uses an ECS architecture
   - MainMenu and CraftingHub create UI entities with `UICanvas` components
4. **Built-in UI System**: Uses Nez.UI for declarative UI layout
   - `UICanvas` - Component that houses the UI Stage
   - `Table` - Layout container for organizing UI elements
   - `TextButton` - Interactive button widgets
   - `Label` - Text display elements
   - `Skin.CreateDefaultSkin()` - Provides default styling
5. **Custom Renderers**: For drawing content outside the UI system
   - PartAuthoringScene uses `PartAuthoringRenderer` for preview panel

## Scenes

### MainMenuScene
- Uses Nez's `UICanvas` and `Table` for layout
- Five `TextButton` widgets for navigation
- Built-in hover and click effects from Nez.UI
- Uses Nez's default BitmapFont (scaled 3x)
- Navigates to CraftingHubScene

### CraftingHubScene
- Modular part-based item construction hub
- Four main action buttons with custom colors:
  - **Create New Item** (Green) - Start crafting from scratch
  - **Build Parts** (Dark Slate Blue) - Author custom parts
  - **Browse Templates** (Dark Blue) - Browse saved templates
  - **Manage Materials** (Gray - Coming Soon) - Material management
- Instructions panel at bottom
- Back button returns to main menu
- Demonstrates custom button styling with `PrimitiveDrawable`

### PartAuthoringScene
- Visual part editor for creating custom equipment parts
- **Left Panel**: List of all existing parts
- **Right Panel**: Part properties editor
  - Name, Category, Width, Height
  - Sprite selection from Content folder
  - Anchor point editing (Major and Augment)
- **Preview Panel**: Visual representation with clickable anchor placement
  - Click to add new anchors (Major = yellow, Augment = blue)
  - Click existing anchor to select and edit coordinates
  - Visual feedback for selected anchors
- Demonstrates custom rendering with `PartAuthoringRenderer` class
- Uses `StubPartDefinitionService` from CoreGameEngine for persistence

## Configuration

- **Resolution**: 1920x1080 (windowed)
- **Window**: User-resizable
- **Mouse**: Visible
- **Clear Color**: Dark gray for main menu, dark blue for crafting hub

## Running the Project

You can run this project directly from Visual Studio (F5) or via:
```
dotnet run --project RandomDungeonFighter.GraphicsEngine\RandomDungeonFighter.GraphicsEngine.csproj
```

## Nez UI System

The scenes demonstrate Nez's declarative UI approach:

```csharp
// Create UI entity with canvas
var uiEntity = CreateEntity("ui");
var canvas = uiEntity.AddComponent(new UICanvas());

// Layout with Table
var table = stage.AddElement(new Table());
table.SetFillParent(true).Center();

// Add buttons with custom styling
var buttonStyle = skin.Get<TextButtonStyle>().Clone();
buttonStyle.Up = new PrimitiveDrawable(Color.DarkGreen, 6, 2);

var button = table.Add(new TextButton("Text", buttonStyle));
button.OnClicked += btn => DoSomething();
```

### Benefits of Nez.UI
- ✅ No manual font loading required (uses built-in BitmapFont)
- ✅ Automatic layout management with Table
- ✅ Built-in hover/click states
- ✅ Responsive design support
- ✅ Easy custom styling with PrimitiveDrawable
- ✅ Event-driven with OnClicked handlers

### Custom Button Colors
You can create custom button styles by cloning the default and modifying:
```csharp
var customStyle = skin.Get<TextButtonStyle>().Clone();
customStyle.Up = new PrimitiveDrawable(new Color(0, 100, 0), 6, 2);      // Normal
customStyle.Over = new PrimitiveDrawable(new Color(0, 150, 0));          // Hover
customStyle.Down = new PrimitiveDrawable(new Color(0, 80, 0));           // Pressed
```

## Font Rendering

**Current State**: Using Nez's default BitmapFont scaled 3x
- **Appearance**: Pixelated/retro aesthetic
- **Reason**: Point filtering + scaling = blocky pixels
- **Acceptable**: For pixel-art style games

**For Smooth Text** (future improvement):
Create a BitmapFont at desired size using:
- BMFont: https://www.angelcode.com/products/bmfont/
- Hiero: https://github.com/libgdx/libgdx/wiki/Hiero  
- ShoeBox: http://renderhjs.net/shoebox/

## DirectX Support

This project uses MonoGame.Framework.WindowsDX and includes fixes to Nez for proper DirectX effect loading. The `EffectResource.cs` in Nez has been updated to automatically detect and load the correct shader files (.dx11.mgfxo for DirectX, .ogl.mgfxo for OpenGL).

## Next Steps

- Add more scenes (character selection, part authoring, assembly canvas)
- Implement actual crafting logic integration
- Create scene transitions for polish
- Add input handling for keyboard/gamepad
- Integrate with Core project for game logic

## References

- Nez Documentation: https://github.com/prime31/Nez
- Nez.UI Documentation: https://github.com/prime31/Nez/tree/master/Nez.Portable/UI
- MonoGame Documentation: https://docs.monogame.net/
