using Godot;
using RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;
using RandomDungeonFighter.Godot.UI.Screens;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Composition boundary for the isolated POC.</summary>
public static class BodyGenerationRoute
{
    public static Control Create(Action back)
    {
        var preview=new HeadGenerationPreview();
        return new BodyGenerationScreen(preview.Root,preview.Refresh,preview.Load,preview.ResetSource,preview.Benchmark,back).Root;
    }
}
