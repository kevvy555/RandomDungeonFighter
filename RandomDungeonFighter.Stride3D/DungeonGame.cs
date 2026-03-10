using RandomDungeonFighter.Stride3D.Rendering;
using Stride.Engine;

namespace RandomDungeonFighter.Stride3D;

/// <summary>
/// Stride Game subclass — installs the graphics compositor and boots the dungeon scene.
/// </summary>
public sealed class DungeonGame : Game
{
    protected override void Initialize()
    {
        base.Initialize();

        // Wire up the shader file provider so the runtime compiler can find
        // the .sdsl sources copied from NuGet cache into output/shaders/.
        StrideShaderResolver.Configure(this);
    }

    protected override void BeginRun()
    {
        base.BeginRun();

        Window.Title = "Random Dungeon Fighter 3D";

        // Install the forward-rendering compositor before any scene is created.
        // Without this the window renders black — Stride requires a compositor pipeline.
        SceneSystem.GraphicsCompositor = GraphicsCompositorFactory.Create();

        var scene = new Scene();
        var bootstrapEntity = new Entity("Bootstrap");
        bootstrapEntity.Add(new Scenes.DungeonBootstrap());
        scene.Entities.Add(bootstrapEntity);

        SceneSystem.SceneInstance = new SceneInstance(Services, scene);
    }
}
