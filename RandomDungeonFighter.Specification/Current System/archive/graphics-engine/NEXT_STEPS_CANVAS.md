# Quick Reference: Adding Canvas Rendering to AssemblyCanvasScene

## Overview
The current AssemblyCanvasScene has basic UI but no canvas rendering. This guide shows how to add it.

## Step 1: Add Fields for Canvas State

```csharp
// Add to AssemblyCanvasScene class fields:
private List<PlacedPart> _placedParts = new();
private PlacedPart? _selectedPart;
private Vector2 _canvasCenter = new Vector2(600, 400);
private float _canvasZoom = 1.0f;
private Rectangle _canvasRect;
```

## Step 2: Create Custom Renderer

```csharp
// Add after SetupUI() in Initialize():
private void SetupCanvasRenderer()
{
    var renderer = AddRenderer(new CanvasRenderer(100, this));
}

// Add nested class at bottom of file:
private class CanvasRenderer : Nez.Renderer
{
    private readonly AssemblyCanvasScene _scene;
    private Texture2D _pixel;

    public CanvasRenderer(int renderOrder, AssemblyCanvasScene scene) 
        : base(renderOrder, null)
    {
        _scene = scene;
    }

    public override void Render(Nez.Scene scene)
    {
        if (_pixel == null)
        {
            _pixel = new Texture2D(Core.GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });
        }

        var batch = Graphics.Instance.Batcher;
        batch.Begin();
        
        // Draw grid
        DrawGrid(batch);
        
        // Draw parts
        foreach (var part in _scene._placedParts)
        {
            DrawPart(batch, part);
        }
        
        batch.End();
    }

    private void DrawGrid(Batcher batch)
    {
        // Grid drawing logic from Desktop version
    }

    private void DrawPart(Batcher batch, PlacedPart part)
    {
        // Part drawing logic from Desktop version
    }
}
```

## Step 3: Initialize First Part

```csharp
// Add to Initialize() after SetupUI():
private void InitializeWithStartingPart()
{
    // Create first PlacedPart from _initialPart
    var placedPart = new PlacedPart
    {
        Id = EntityId.New(),
        Definition = _initialPart,
        Position = Vector2.Zero,
        Rotation = 0,
        Scale = 1.0f
    };
    
    GenerateAnchors(placedPart);
    _placedParts.Add(placedPart);
}

private void GenerateAnchors(PlacedPart part)
{
    // Copy from Desktop\AssemblyCanvasScreen.Utilities.cs
}
```

## Step 4: Add Helper Methods

```csharp
private Vector2 CanvasToScreen(Vector2 canvasPos)
{
    return _canvasCenter + (canvasPos * _canvasZoom);
}

private Vector2 ScreenToCanvas(Vector2 screenPos)
{
    return (screenPos - _canvasCenter) / _canvasZoom;
}
```

## Reference Files

Look at these Desktop files for implementation details:
- **Drawing**: `AssemblyCanvasScreen.Drawing.cs` (DrawGrid, DrawPart, DrawAnchors)
- **Utilities**: `AssemblyCanvasScreen.Utilities.cs` (GenerateAnchors, helper methods)

## Key Differences from Desktop Version

1. **No SpriteBatch.Begin()**: Use `Graphics.Instance.Batcher` instead
2. **Custom Renderer**: Inherit from `Nez.Renderer`, not override Scene.Render()
3. **Drawing**: Use Batcher methods, not SpriteBatch directly

## Testing

After adding canvas rendering:
1. Build should succeed
2. Run and navigate to Assembly Canvas
3. Should see grid and initial part in center
4. Part should be colored based on category (Structural=blue, etc.)

---

**Next After This**: Add input handling for part selection and dragging
