using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Spatial;

[TestFixture]
public sealed class SpatialTypesTest
{
    [Test]
    public void SegmentAddress_Offset_adds_deltas()
    {
        var a = new SegmentAddress(1, 2, 3);
        var b = a.Offset(-1, 0, 2);
        Assert.That(b, Is.EqualTo(new SegmentAddress(0, 2, 5)));
    }

    [Test]
    public void SegmentAddress_Invalid_is_sentinel()
    {
        Assert.That(SegmentAddress.Invalid.SegX, Is.EqualTo(long.MinValue));
    }

    [Test]
    public void LocalPosition_stores_components()
    {
        var p = new LocalPosition(1.5f, 2.5f, 0f);
        Assert.That(p.X, Is.EqualTo(1.5f).Within(1e-5));
    }

    [Test]
    public void SpatialCoordinate_None_uses_invalid_segment()
    {
        Assert.That(SpatialCoordinate.None.Segment, Is.EqualTo(SegmentAddress.Invalid));
    }

    [Test]
    public void DensityMap_sample_and_write_round_trip()
    {
        var map = new DensityMap(8, 8);
        map.At(3, 4) = -1f;
        Assert.That(map.Sample(3, 4), Is.EqualTo(-1f).Within(1e-5));
        Assert.That(map.Width, Is.EqualTo(8));
    }

    [Test]
    public void TileMap_wall_and_door_treated_as_blocked()
    {
        var tiles = new TileMap(4, 4);
        tiles.Tiles[0][0] = TileType.Floor;
        tiles.Tiles[1][1] = TileType.Wall;
        tiles.Tiles[2][2] = TileType.Door;
        Assert.That(tiles.IsWall(1, 1), Is.True);
        Assert.That(tiles.IsWall(2, 2), Is.True);
        Assert.That(tiles.IsWall(0, 0), Is.False);
    }

    [Test]
    public void SegmentContent_CreateSimple_exposes_world_and_map()
    {
        var map = new DensityMap(8, 8);
        var tileMap = new TileMap(8, 8);
        var player = new PlaceholderEntity(EntityId.New(), 4f, 4f);
        var world = new SegmentWorld(map, player);
        var content = SegmentContent.CreateSimple(map, tileMap, world, baseSeed: 1);
        Assert.That(content.World, Is.SameAs(world));
        Assert.That(content.Map, Is.SameAs(map));
    }

    [Test]
    public void WorldLayoutConstants_voxel_volume_is_positive()
    {
        Assert.That(WorldLayoutConstants.VoxelVolumeCubicMetres, Is.GreaterThan(0));
    }
}
