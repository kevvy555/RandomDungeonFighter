using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Providers;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class ComposedSegmentVolumeTest
{
    [Test]
    public void TwoBodiesInSameSegmentResolveByActualVoxelCoverage()
    {
        var spatial = new SpatialManager(42) { SegmentSizeTiles = 8 };
        var bounds = new RegionBounds(SegmentAddress.Origin, SegmentAddress.Origin);
        var galaxy = new Region(Guid.NewGuid(), "Space", RegionType.Galaxy, bounds, 42);
        var left = new SphereRegionShape(0.2, 0.5, 0.5, 0.19);
        var right = new SphereRegionShape(0.8, 0.5, 0.5, 0.19);
        var a = new Region(Guid.NewGuid(), "A", RegionType.CelestialBody, left.BoundingBox, 1, galaxy, left);
        var b = new Region(Guid.NewGuid(), "B", RegionType.CelestialBody, right.BoundingBox, 2, galaxy, right);
        spatial.AddRootRegion(galaxy);
        spatial.RegisterContentProvider(RegionType.Galaxy, new SpaceContentProvider(8));
        spatial.RegisterContentProvider(RegionType.CelestialBody, new RockContentProvider(8, walkable: true));
        var states = new Dictionary<Guid, CelestialBodyState> { [a.Id] = new(), [b.Id] = new() };
        var volume = spatial.CreateVolume(SegmentAddress.Origin, id => states.GetValueOrDefault(id));

        Assert.That(volume.GetKind(1, 3, 3), Is.EqualTo(SegmentTileKind.Rock));
        Assert.That(volume.GetKind(4, 3, 3), Is.EqualTo(SegmentTileKind.Space));
        Assert.That(volume.GetKind(6, 3, 3), Is.EqualTo(SegmentTileKind.Rock));
        states[b.Id].SetMaterialId(6, 3, 3, new DefinitionId("ore"));
        Assert.That(volume.GetSolidMaterial(6, 3, 3), Is.EqualTo(new DefinitionId("ore")));
        states[b.Id].SetDug(6, 3, 3);
        Assert.That(volume.GetKind(6, 3, 3), Is.EqualTo(SegmentTileKind.Open));
        Assert.That(volume.GetSolidMaterial(6, 3, 3), Is.Null);
        Assert.That(spatial.TrackedSegmentCount, Is.Zero);
    }

    [Test]
    public void OutsideKnownRegionsIsEmptyAndAllocatesNoLegacyContent()
    {
        var spatial = new SpatialManager(42) { SegmentSizeTiles = 8 };
        var address = new SegmentAddress(-10, 3, 42);
        var volume = spatial.CreateVolume(address, _ => null);
        Assert.That(volume.Address, Is.EqualTo(address));
        Assert.That(volume.GetKind(0, 7, 2), Is.EqualTo(SegmentTileKind.Space));
        Assert.That(spatial.TrackedSegmentCount, Is.Zero);
        Assert.Throws<ArgumentOutOfRangeException>(() => volume.GetKind(8, 0, 0));
    }

    [Test]
    public void MissingSphereStateFailsRatherThanInventingRock()
    {
        var spatial = new SpatialManager(42) { SegmentSizeTiles = 8 };
        var sphere = new SphereRegionShape(0.5, 0.5, 0.5, 1);
        spatial.AddRootRegion(new Region(Guid.NewGuid(), "Body", RegionType.CelestialBody, sphere.BoundingBox, 42, shape: sphere));
        spatial.RegisterContentProvider(RegionType.CelestialBody, new RockContentProvider(8));
        Assert.Throws<InvalidOperationException>(() => spatial.CreateVolume(SegmentAddress.Origin, _ => null));
    }
}
