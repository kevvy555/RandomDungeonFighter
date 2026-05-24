using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Spatial;

[TestFixture]
public sealed class SegmentWorldTest
{
    private static DensityMap CreateRoomMap(int width, int height)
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

    [Test]
    public void IsWalkable_CenterFloor_ReturnsTrue()
    {
        var map = CreateRoomMap(7, 7);
        var player = new CreatureEntity { X = 3.5f, Y = 3.5f, CollisionRadius = 0.2f };
        var world = new SegmentWorld(map, player);

        Assert.That(world.IsWalkable(player.X, player.Y), Is.True);
    }

    [Test]
    public void IsWalkable_InsideWall_ReturnsFalse()
    {
        var map = CreateRoomMap(7, 7);
        var player = new CreatureEntity { X = 0.5f, Y = 0.5f, CollisionRadius = 0.2f };
        var world = new SegmentWorld(map, player);

        Assert.That(world.IsWalkable(player.X, player.Y), Is.False);
    }

    [Test]
    public void GetDistanceToWall_CenterFloor_IsPositive()
    {
        var map = CreateRoomMap(9, 9);
        var player = new CreatureEntity { X = 4.5f, Y = 4.5f, CollisionRadius = 0.25f };
        var world = new SegmentWorld(map, player);

        Assert.That(world.GetDistanceToWall(player.X, player.Y), Is.GreaterThan(0.1f));
    }

    [Test]
    public void SwapMap_UpdatesWalkability()
    {
        var open = CreateRoomMap(5, 5);
        var sealedMap = new DensityMap(5, 5);
        for (var i = 0; i < sealedMap.Density.Length; i++)
            sealedMap.Density[i] = 1f;

        var player = new CreatureEntity { X = 2.5f, Y = 2.5f, CollisionRadius = 0.2f };
        var world = new SegmentWorld(open, player);

        Assert.That(world.IsWalkable(player.X, player.Y), Is.True);

        world.SwapMap(sealedMap);

        Assert.That(world.IsWalkable(player.X, player.Y), Is.False);
    }

    private static DensityMap CreateEastWestPortalMaps(int width, int height, out DensityMap local, out DensityMap eastNeighbor)
    {
        local = new DensityMap(width, height);
        eastNeighbor = new DensityMap(width, height);

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var localSolid = x == 0 || y == 0 || y == height - 1;
                var eastSolid = x == width - 1 || y == 0 || y == height - 1;
                local.At(x, y) = localSolid ? 1f : -1f;
                eastNeighbor.At(x, y) = eastSolid ? 1f : -1f;
            }
        }

        // Open the shared east/west seam (local right column + neighbor left column).
        for (var y = 1; y < height - 1; y++)
        {
            local.At(width - 1, y) = -1f;
            eastNeighbor.At(0, y) = -1f;
        }

        return local;
    }

    [Test]
    public void NeighborMap_ExtendsWalkableFloorAcrossEastEdge()
    {
        CreateEastWestPortalMaps(5, 5, out var local, out var east);

        var player = new CreatureEntity { X = 3.8f, Y = 2.5f, CollisionRadius = 0.15f };
        var world = new SegmentWorld(local, player);
        world.SetNeighborMap(1, 0, east);

        Assert.That(world.IsFloorTile(5, 2), Is.True);
        Assert.That(world.IsWalkable(4.6f, 2.5f), Is.True);
    }

    [Test]
    public void ClearNeighborMaps_OutOfBoundsTileIsNotFloor()
    {
        var local = CreateRoomMap(5, 5);
        var east = CreateRoomMap(5, 5);
        var player = new CreatureEntity { X = 2.5f, Y = 2.5f, CollisionRadius = 0.15f };
        var world = new SegmentWorld(local, player);
        world.SetNeighborMap(1, 0, east);
        world.ClearNeighborMaps();

        Assert.That(world.IsFloorTile(5, 2), Is.False);
    }
}
