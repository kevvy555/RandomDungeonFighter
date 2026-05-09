using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using Stride.Engine;
using ThirdPersonPlatformer.Scenes;

namespace ThirdPersonPlatformer;

/// <summary>
/// Game subclass — replaces the default template scene with the dungeon bootstrap scene.
/// The graphics compositor and rendering pipeline come from Game Studio's assets.
/// </summary>
public sealed class DungeonGame : Game
{
    /// <summary>When set, the bootstrap uses this config instead of its hardcoded defaults.</summary>
    public SessionConfig? ConfigOverride { get; set; }
    protected override void PrepareContext()
    {
        base.PrepareContext();

        // Clear the template's default scene URL so SceneSystem doesn't load
        // it over our dungeon scene. Keep InitialGraphicsCompositorUrl intact
        // so the Game Studio rendering pipeline is still used.
        SceneSystem.InitialSceneUrl = null;
    }

    protected override void BeginRun()
    {
        base.BeginRun();

        Window.Title = "Random Dungeon Fighter 3D";

        var scene = new Scene();
        var bootstrapEntity = new Entity("Bootstrap");
        bootstrapEntity.Add(new DungeonBootstrap { ConfigOverride = ConfigOverride });
        scene.Entities.Add(bootstrapEntity);

        SceneSystem.SceneInstance = new SceneInstance(Services, scene);
    }
}
