using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.GraphicsEngine.Tests.TestSupport;

/// <summary>
/// Builds a minimal <see cref="GameSessionController"/> with a walkable room map for graphics-layer tests.
/// </summary>
internal static class MinimalGameSessionTestHelper
{
    internal static DensityMap CreateRoomMap(int width, int height)
    {
        var map = new DensityMap(width, height);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var edge = x == 0 || y == 0 || x == width - 1 || y == height - 1;
                map.At(x, y) = edge ? 1f : -1f;
                map.AtType(x, y) = edge ? (byte)VoxelTileType.Rock : (byte)VoxelTileType.Floor;
            }
        }

        return map;
    }

    internal static SegmentWorld CreateWorld(
        DensityMap map,
        float playerX,
        float playerY,
        long segX = 0,
        long segY = 0,
        long segZ = 0)
    {
        var player = new CreatureEntity { X = playerX, Y = playerY, CollisionRadius = 0.2f };
        player.Position = new SpatialCoordinate(new SegmentAddress(segX, segY, segZ), player.Position.Local);
        return new SegmentWorld(map, player);
    }

    internal static GameSession CreateSession(SegmentWorld world, int segmentSizeTiles = 16)
    {
        var config = new SessionConfig(segmentSizeTiles, Seed: 1, PlayerSpeedTilesPerSecond: 6f);
        var map = CreateRoomMap(segmentSizeTiles, segmentSizeTiles);
        var tileMap = new TileMap(segmentSizeTiles, segmentSizeTiles);
        var exposed = new int[segmentSizeTiles][];
        for (var y = 0; y < segmentSizeTiles; y++)
            exposed[y] = new int[segmentSizeTiles];

        return new GameSession(
            EntityId.New(),
            config,
            GameRunMode.Campaign,
            map,
            tileMap,
            new TileLayer(),
            world,
            [map],
            [tileMap],
            [true],
            totalLayers: 1,
            exposed,
            baseSeed: 0,
            layerTileVariants: [-1],
            layerHasMap: [true]);
    }

    internal static GameSessionController CreateController(
        SegmentWorld world,
        int segmentSizeTiles = 16,
        long segX = 0,
        long segY = 0)
    {
        world.Player.Position = new SpatialCoordinate(
            new SegmentAddress(segX, segY, 0),
            world.Player.Position.Local);

        var session = CreateSession(world, segmentSizeTiles);
        return new GameSessionController(session, new MultiplayerManager());
    }

    /// <summary>
    /// Session with a celestial-body region and dig state so <see cref="GameSessionController.CurrentDigState"/> resolves.
    /// </summary>
    internal static GameSessionController CreateControllerWithDigState(
        out CelestialBodyState digState,
        int segmentSizeTiles = 16,
        float playerX = 8f,
        float playerY = 8f)
    {
        digState = new CelestialBodyState();
        var bodyRegionId = Guid.NewGuid();

        var map = CreateRoomMap(segmentSizeTiles, segmentSizeTiles);
        var world = CreateWorld(map, playerX, playerY);
        var config = new SessionConfig(segmentSizeTiles, Seed: 1, PlayerSpeedTilesPerSecond: 6f);
        var tileMap = new TileMap(segmentSizeTiles, segmentSizeTiles);
        var exposed = new int[segmentSizeTiles][];
        for (var y = 0; y < segmentSizeTiles; y++)
            exposed[y] = new int[segmentSizeTiles];

        var spatial = new SpatialManager(1) { SegmentSizeTiles = segmentSizeTiles };
        var bounds = new RegionBounds(
            new SegmentAddress(-2, -2, -2),
            new SegmentAddress(2, 2, 2));
        spatial.AddRootRegion(new Region(
            bodyRegionId,
            "TestBody",
            RegionType.CelestialBody,
            bounds,
            derivedSeed: 1,
            shape: new SphereRegionShape(0, 0, 0, segmentSizeTiles * 64)));

        var session = new GameSession(
            EntityId.New(),
            config,
            GameRunMode.Campaign,
            map,
            tileMap,
            new TileLayer(),
            world,
            [map],
            [tileMap],
            [true],
            totalLayers: 1,
            exposed,
            baseSeed: 0,
            layerTileVariants: [-1],
            layerHasMap: [true])
        {
            Spatial = spatial
        };
        session.SphereDigStates[bodyRegionId] = digState;

        return new GameSessionController(session, new MultiplayerManager());
    }
}
