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
using RandomDungeonFighter.Stride3D.Rendering;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Rendering.Colors;
using Stride.Rendering.Lights;

namespace RandomDungeonFighter.Stride3D.Scenes;

/// <summary>
/// Bootstrap script: generates the dungeon, bakes all Z-slice segments into DensityMaps,
/// builds the 3D meshes, places the player, and adds lighting.
/// </summary>
public sealed class DungeonBootstrap : AsyncScript
{
    private const int SegSize = 64;
    private const int Seed = 42;

    public override async System.Threading.Tasks.Task Execute()
    {
        // Wait one frame so the graphics device is ready
        await Script.NextFrame();

        var rootScene = SceneSystem.SceneInstance.RootScene;

        // 1. Configure and generate dungeon
        var config = new SessionConfig(
            SegmentSizeTiles: SegSize,
            Seed: Seed,
            PlayerSpeedTilesPerSecond: 6f);

        var sphere = new SphereRegionShape(0.5, 0.5, 0.5, 3.0);
        var result = SphereDungeonGenerator.Generate(sphere, config, SegSize, Seed);
        var digState = result.DigState;
        var layout = result.Layout;

        // 2. Pick the first level's Z-slice
        if (layout.Levels.Count == 0)
            return; // nothing generated

        var level = layout.Levels[0];
        var absZ = level.AbsZ;

        // 3. Determine which segments to bake at this Z level
        var segZ = (long)Math.Floor(level.WorldZ);
        var centerSegX = (long)Math.Floor(sphere.CenterX);
        var centerSegY = (long)Math.Floor(sphere.CenterY);

        var segmentsAtLevel = new List<SegmentAddress>();
        foreach (var seg in layout.AllocatedSegments)
        {
            if (seg.SegZ == segZ)
                segmentsAtLevel.Add(seg);
        }

        // Fallback: at least bake the center segment
        if (segmentsAtLevel.Count == 0)
            segmentsAtLevel.Add(new SegmentAddress(centerSegX, centerSegY, segZ));

        // 4. Bake each segment and build meshes — use center segment for player collision
        DensityMap? playerMap = null;
        var meshEntities = new List<Entity>();
        foreach (var seg in segmentsAtLevel)
        {
            var segMap = new DensityMap(SegSize, SegSize);
            ZSliceBaker.Bake(sphere, digState, seg.SegX, seg.SegY, absZ, SegSize, segMap);

            var segEntity = DungeonMeshBuilder.Build(segMap, GraphicsDevice, rootScene);
            segEntity.Transform.Position = new Vector3(
                (seg.SegX - centerSegX) * SegSize,
                0,
                (seg.SegY - centerSegY) * SegSize);
            rootScene.Entities.Add(segEntity);
            meshEntities.Add(segEntity);

            if (seg.SegX == centerSegX && seg.SegY == centerSegY)
                playerMap = segMap;
        }

        playerMap ??= new DensityMap(SegSize, SegSize);

        // 5. Spawn player at the first walkable tile
        var spawnPos = SpawnFinder.FindFirstFloor(playerMap);
        var player = new CharacterEntity(EntityId.New(), spawnPos.X + 0.5f, spawnPos.Y + 0.5f);
        var world = new SegmentWorld(playerMap, player);

        // 6. Create player entity with scripts
        var playerEntity = new Entity("Player");
        playerEntity.Transform.Position = new Vector3(player.X, 1.5f, player.Y);

        var playerScript = new PlayerScript
        {
            World = world,
            SpeedTilesPerSecond = config.PlayerSpeedTilesPerSecond
        };
        playerEntity.Add(playerScript);

        // 7. Camera and torch as children of player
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

        // 8. Point lights at rooms and junctions
        var lightEntities = DungeonLightPlacer.CreateLightsForLevel(
            layout, 0, centerSegX, centerSegY, SegSize);
        foreach (var le in lightEntities)
        {
            rootScene.Entities.Add(le);
            meshEntities.Add(le);
        }

        // 9. Low ambient light (underground — point lights are the main source)
        var ambientEntity = new Entity("AmbientLight");
        ambientEntity.Add(new LightComponent
        {
            Type = new LightAmbient { Color = new ColorRgbProvider(new Color3(0.12f, 0.12f, 0.15f)) },
            Intensity = 0.3f,
        });
        rootScene.Entities.Add(ambientEntity);

        // 10. Level transition controller (PageUp/PageDown to change levels)
        var levelEntity = new Entity("LevelController");
        var levelScript = new LevelTransitionScript();
        levelScript.Init(sphere, digState, layout, SegSize, world, playerEntity, meshEntities, 0);
        levelEntity.Add(levelScript);
        rootScene.Entities.Add(levelEntity);

        // 11. Window title with level info
        Game.Window.Title = $"Random Dungeon Fighter 3D — Level 1 of {layout.Levels.Count}";

        // Keep alive
        while (Game.IsRunning)
        {
            await Script.NextFrame();
        }
    }
}
