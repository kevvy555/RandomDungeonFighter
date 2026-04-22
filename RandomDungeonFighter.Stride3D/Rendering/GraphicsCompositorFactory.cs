using Stride.Core.Mathematics;
using Stride.Rendering;
using Stride.Rendering.Compositing;
using Stride.Rendering.Lights;
using Stride.Rendering.Materials;

namespace RandomDungeonFighter.Stride3D.Rendering;

/// <summary>
/// Creates a minimal Stride forward-rendering graphics compositor programmatically.
/// Required for any rendering to appear — without a compositor the window stays black.
/// </summary>
public static class GraphicsCompositorFactory
{
    public static GraphicsCompositor Create()
    {
        var compositor = new GraphicsCompositor();

        // Single camera slot
        var cameraSlot = new SceneCameraSlot { Name = "Main" };
        compositor.Cameras.Add(cameraSlot);

        // Render stages
        var opaqueStage = new RenderStage("Opaque", "Main");
        var transparentStage = new RenderStage("Transparent", "Main")
        {
            SortMode = new BackToFrontSortMode()
        };
        compositor.RenderStages.Add(opaqueStage);
        compositor.RenderStages.Add(transparentStage);

        // Mesh render feature with transform, material, and lighting sub-features
        var meshFeature = new MeshRenderFeature();
        meshFeature.RenderFeatures.Add(new TransformRenderFeature());
        meshFeature.RenderFeatures.Add(new MaterialRenderFeature());
        meshFeature.RenderFeatures.Add(new ForwardLightingRenderFeature());
        meshFeature.RenderStageSelectors.Add(new MeshTransparentRenderStageSelector
        {
            OpaqueRenderStage = opaqueStage,
            TransparentRenderStage = transparentStage,
            EffectName = "StrideForwardShadingEffect",
        });
        compositor.RenderFeatures.Add(meshFeature);

        // Forward renderer with dark clear colour (dungeon ambiance)
        var forwardRenderer = new ForwardRenderer
        {
            Clear = new ClearRenderer
            {
                Color = new Color4(0.02f, 0.02f, 0.04f, 1f),
                ClearFlags = ClearRendererFlags.ColorAndDepth,
            },
            OpaqueRenderStage = opaqueStage,
            TransparentRenderStage = transparentStage,
        };

        // Wire the camera slot to the forward renderer
        compositor.Game = new SceneCameraRenderer
        {
            Camera = cameraSlot,
            Child = forwardRenderer,
        };

        return compositor;
    }
}
