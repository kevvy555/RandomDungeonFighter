using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class WorldVolumeQueriesTest
{
    [Test]
    public void BoxCrossesSegmentBoundariesWithoutFalseContactCollision()
    {
        var world = new WorldVolumeQueries(8, a => new UniformSegmentVolume(a, 8,
            a.SegX < 0 ? SegmentTileKind.Space : SegmentTileKind.Rock));
        var start = new SpatialCoordinate(-1, 0, 0, 7.5f, 1, 1);
        Assert.That(world.HasClearance(start, 0.5, 1, 1), Is.True);
        Assert.That(world.HasClearance(start, 0.51, 1, 1), Is.False);
        Assert.That(world.IsSolid(new SpatialCoordinate(0, 0, 0, 0, 1, 1)), Is.True);
    }

    [Test]
    public void SupportProbeUsesDirectionAndCrossesZBoundary()
    {
        var world = new WorldVolumeQueries(8, a => new UniformSegmentVolume(a, 8,
            a.SegZ < 0 ? SegmentTileKind.Rock : SegmentTileKind.Space));
        var foot = new SpatialCoordinate(0, 0, 0, 2, 2, 0);
        Assert.That(world.HasSupport(foot, 0, 0, -1), Is.True);
        Assert.That(world.HasSupport(foot, 0, 0, 1), Is.False);
        Assert.Throws<ArgumentException>(() => world.HasSupport(foot, 0, 0, 0));
    }

    [Test]
    public void QueriesObserveLiveExcavationMaterialAndStructure()
    {
        var state = new CelestialBodyState();
        var sphere = new SphereRegionShape(0.5, 0.5, 0.5, 2);
        var world = new WorldVolumeQueries(8, a => new CelestialSegmentVolume(a, 8, sphere, state));
        var voxel = new VoxelAddress(SegmentAddress.Origin, 3, 4, 5);
        state.SetMaterialId(3, 4, 5, new DefinitionId("iron"));
        Assert.That(world.GetSolidMaterial(voxel), Is.EqualTo(new DefinitionId("iron")));
        state.SetRoom(3, 4, 5);
        Assert.That(world.IsSolid(voxel), Is.False);
        Assert.That(world.GetTileType(voxel), Is.EqualTo(VoxelTileType.Room));
        Assert.That(world.GetSolidMaterial(voxel), Is.Null);
    }

    [Test]
    public void EntityVoxelNormalizesCanonicalPositionAndRejectsUnplacedObjects()
    {
        var world = new WorldVolumeQueries(8, a => new UniformSegmentVolume(a, 8, SegmentTileKind.Space));
        var position = new SpatialCoordinate(3, 2, 1, 8.5f, -0.5f, 3f);
        var entity = new PlaceholderEntity(EntityId.New(), position);
        Assert.That(world.TryGetEntityVoxel(entity, out var voxel), Is.True);
        Assert.That(voxel, Is.EqualTo(new VoxelAddress(new SegmentAddress(4, 1, 1), 0, 7, 3)));
        Assert.That(entity.Position, Is.EqualTo(position));
        entity.Position = SpatialCoordinate.None;
        Assert.That(world.TryGetEntityVoxel(entity, out _), Is.False);
    }

    [Test]
    public void VoxelOffsetsPreserveLargeAddressesAndNormalizeNegatives()
    {
        var start = new VoxelAddress(new SegmentAddress(long.MaxValue - 1, 0, 0), 7, 0, 0);
        var next = start.Offset(1, -1, -9, 8);
        Assert.That(next, Is.EqualTo(new VoxelAddress(new SegmentAddress(long.MaxValue, -1, -2), 0, 7, 7)));
        Assert.That(VoxelAddress.FromPosition(next.Center, 8), Is.EqualTo(next));
    }
}
