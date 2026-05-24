using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionZSlicePolicyTest
{
    private const int MapSize = 64;

    [Test]
    public void IsInsideSphereCrossSection_centre_tile_at_equator_is_inside()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var seg = new SegmentAddress(0, 0, 0);
        var tileSize = 1.0 / MapSize;
        var worldX = seg.SegX + (32 + 0.5) * tileSize;
        var worldY = seg.SegY + (32 + 0.5) * tileSize;

        Assert.That(GameSessionZSlicePolicy.IsInsideSphereCrossSection(sphere, worldX, worldY, sliceZ: 0), Is.True);
    }

    [Test]
    public void ClassifyTile_surface_legacy_inside_sphere_is_walkable_floor()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var seg = new SegmentAddress(0, 0, 0);

        var tile = GameSessionZSlicePolicy.ClassifyTile(
            undergroundMode: false, sphere, MapSize, seg, tileX: 32, tileY: 32, sliceZ: 0, digState: null);

        Assert.That(tile.Density, Is.EqualTo(-1f));
        Assert.That(tile.TileType, Is.EqualTo((byte)VoxelTileType.Floor));
    }

    [Test]
    public void ClassifyTile_underground_undug_rock_is_solid()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var seg = new SegmentAddress(0, 0, 0);
        var dig = new CelestialBodyState();

        var tile = GameSessionZSlicePolicy.ClassifyTile(
            undergroundMode: true, sphere, MapSize, seg, tileX: 32, tileY: 32, sliceZ: 0, dig);

        Assert.That(tile.Density, Is.EqualTo(1f));
        Assert.That(tile.TileType, Is.EqualTo((byte)VoxelTileType.Rock));
    }

    [Test]
    public void ClassifyTile_underground_dug_floor_is_walkable()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var seg = new SegmentAddress(0, 0, 0);
        var dig = new CelestialBodyState();
        dig.SetDug(32, 32, 0);

        var tile = GameSessionZSlicePolicy.ClassifyTile(
            undergroundMode: true, sphere, MapSize, seg, tileX: 32, tileY: 32, sliceZ: 0, dig);

        Assert.That(tile.Density, Is.EqualTo(-1f));
        Assert.That(tile.TileType, Is.EqualTo((byte)VoxelTileType.Floor));
    }

    [Test]
    public void ClassifyTile_underground_outside_sphere_undug_is_void()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 2);
        var seg = new SegmentAddress(100, 100, 0);
        var dig = new CelestialBodyState();

        var tile = GameSessionZSlicePolicy.ClassifyTile(
            undergroundMode: true, sphere, MapSize, seg, tileX: 0, tileY: 0, sliceZ: 0, dig);

        Assert.That(tile.TileType, Is.EqualTo((byte)VoxelTileType.OutsideSphere));
        Assert.That(tile.Density, Is.EqualTo(1f));
    }

    [Test]
    public void ClassifyTile_underground_stairs_tile_type()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var seg = new SegmentAddress(0, 0, 0);
        var dig = new CelestialBodyState();
        dig.SetStairs(40, 40, 0);

        var tile = GameSessionZSlicePolicy.ClassifyTile(
            undergroundMode: true, sphere, MapSize, seg, tileX: 40, tileY: 40, sliceZ: 0, dig);

        Assert.That(tile.TileType, Is.EqualTo((byte)VoxelTileType.Stairs));
        Assert.That(tile.Density, Is.EqualTo(-1f));
    }
}
