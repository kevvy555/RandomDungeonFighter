using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World;
using ThirdPersonPlatformer.Rendering;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Rendering.Colors;
using Stride.Rendering.Lights;

namespace ThirdPersonPlatformer.Scenes;

/// <summary>
/// Bootstrap script: generates the dungeon, bakes Z-slice segments into DensityMaps,
/// builds 3D meshes, places the player, and adds lighting.
/// </summary>
public sealed class DungeonBootstrap : AsyncScript
{
    private const int SegSize = 64;
    private const int Seed = 42;

    /// <summary>When set, overrides the default generation constants with values from the GraphicsEngine UI.</summary>
    public RandomDungeonFighter.CoreGameEngine.Gameplay.SessionConfig? ConfigOverride { get; set; }

    public override async System.Threading.Tasks.Task Execute()
    {
        await Script.NextFrame();

        var rootScene = SceneSystem.SceneInstance.RootScene;

        var config = ConfigOverride ?? new SessionConfig(
            SegmentSizeTiles: SegSize,
            Seed: Seed,
            PlayerSpeedTilesPerSecond: 6f);

        var segSize = config.SegmentSizeTiles;
        var seed = config.Seed;

        var sphere = new SphereRegionShape(0.5, 0.5, 0.5, 3.0);
        var result = SphereDungeonGenerator.Generate(sphere, config, segSize, seed);
        var digState = result.DigState;
        var layout = result.Layout;

        if (layout.Levels.Count == 0)
            return;

        var level = layout.Levels[0];
        var absZ = level.AbsZ;
        var segZ = (long)Math.Floor(level.WorldZ);
        var centerSegX = (long)Math.Floor(sphere.CenterX);
        var centerSegY = (long)Math.Floor(sphere.CenterY);

        var segmentsAtLevel = new List<SegmentAddress>();
        foreach (var seg in layout.AllocatedSegments)
        {
            if (seg.SegZ == segZ)
                segmentsAtLevel.Add(seg);
        }
        if (segmentsAtLevel.Count == 0)
            segmentsAtLevel.Add(new SegmentAddress(centerSegX, centerSegY, segZ));

        DensityMap? playerMap = null;
        var meshEntities = new List<Entity>();
        foreach (var seg in segmentsAtLevel)
        {
            var segMap = new DensityMap(segSize, segSize);
            ZSliceBaker.Bake(sphere, digState, seg.SegX, seg.SegY, absZ, segSize, segMap);

            var segEntity = DungeonMeshBuilder.Build(segMap, GraphicsDevice, rootScene);
            segEntity.Transform.Position = new Vector3(
                (seg.SegX - centerSegX) * segSize, 0,
                (seg.SegY - centerSegY) * segSize);
            rootScene.Entities.Add(segEntity);
            meshEntities.Add(segEntity);

            if (seg.SegX == centerSegX && seg.SegY == centerSegY)
                playerMap = segMap;
        }

        playerMap ??= new DensityMap(segSize, segSize);

        var spawnPos = SpawnFinder.FindFirstFloor(playerMap);
        var player = new CharacterEntity(EntityId.New(), spawnPos.X + 0.5f, spawnPos.Y + 0.5f);
        var world = new SegmentWorld(playerMap, player);

        var playerEntity = new Entity("Player");
        playerEntity.Transform.Position = new Vector3(player.X, 1.5f, player.Y);

        var playerScript = new PlayerScript { World = world, SpeedTilesPerSecond = config.PlayerSpeedTilesPerSecond };
        playerEntity.Add(playerScript);

        var cameraEntity = new Entity("Camera");
        cameraEntity.Add(new CameraComponent
        {
            Slot = SceneSystem.GraphicsCompositor.Cameras[0].ToSlotId(),
            NearClipPlane = 0.1f,
            FarClipPlane = 500f,
        });
        var cameraScript = new DungeonCameraScript();
        cameraEntity.Add(cameraScript);
        playerScript.CameraScript = cameraScript;
        playerEntity.AddChild(cameraEntity);

        var torch = DungeonLightPlacer.CreatePlayerTorch();
        torch.Add(new TorchFlickerScript());
        playerEntity.AddChild(torch);

        rootScene.Entities.Add(playerEntity);

        var lightEntities = DungeonLightPlacer.CreateLightsForLevel(layout, 0, centerSegX, centerSegY, SegSize);
        foreach (var le in lightEntities)
        {
            rootScene.Entities.Add(le);
            meshEntities.Add(le);
        }

        var ambientEntity = new Entity("AmbientLight");
        ambientEntity.Add(new LightComponent
        {
            Type = new LightAmbient { Color = new ColorRgbProvider(new Color3(0.12f, 0.12f, 0.15f)) },
            Intensity = 0.3f,
        });
        rootScene.Entities.Add(ambientEntity);

        var levelEntity = new Entity("LevelController");
        var levelScript = new LevelTransitionScript();
        levelScript.Init(sphere, digState, layout, segSize, world, playerEntity, meshEntities, 0);
        levelEntity.Add(levelScript);
        rootScene.Entities.Add(levelEntity);

        Game.Window.Title = $"Random Dungeon Fighter 3D — Level 1 of {layout.Levels.Count}";

        while (Game.IsRunning)
            await Script.NextFrame();
    }
}
