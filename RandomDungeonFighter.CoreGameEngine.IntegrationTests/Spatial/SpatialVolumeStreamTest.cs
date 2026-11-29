using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Providers;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class SpatialVolumeStreamTest
{
    [Test]
    public void StreamBudgetAndStubCountStayBoundedWhileMoving()
    {
        var spatial = new SpatialManager(1) { SegmentSizeTiles = 8, MaxGeneratedSegments = 7 };
        using var stream = new SpatialVolumeStream(spatial, _ => null);
        for (var i = 0; i < 30; i++)
        {
            var address = new SegmentAddress(i * 10, -i, i);
            stream.Update(new SpatialCoordinate(address, LocalPosition.Zero));
            Assert.That(stream.ResidentCount, Is.EqualTo(7));
            Assert.That(spatial.TrackedSegmentCount, Is.EqualTo(7));
            Assert.That(stream.ResidentAddresses, Does.Contain(address));
        }
        var remote = new SegmentAddress(5000, 1, 0);
        Assert.That(stream.GetVolume(remote).GetKind(0, 0, 0), Is.EqualTo(SegmentTileKind.Space));
        Assert.That(spatial.TrackedSegmentCount, Is.EqualTo(7));
        spatial.MaxGeneratedSegments = 2;
        stream.Update(new SpatialCoordinate(290, -29, 29, 0, 0, 0));
        Assert.That(stream.ResidentCount, Is.EqualTo(2));
    }

    [Test]
    public void ExcavationSurvivesReleaseAndRegenerationWithResidencyEvents()
    {
        var spatial = new SpatialManager(1) { SegmentSizeTiles = 8, MaxGeneratedSegments = 1 };
        var shape = new SphereRegionShape(0.5, 0.5, 0.5, 1);
        var region = new Region(Guid.NewGuid(), "Body", RegionType.CelestialBody, shape.BoundingBox, 1, shape: shape);
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody, new RockContentProvider(8));
        var body = new CelestialBodyState();
        var changes = new List<(SegmentAddress, bool)>();
        spatial.Events.VolumeResidencyChanged += (a, resident) => changes.Add((a, resident));
        using var stream = new SpatialVolumeStream(spatial, id => id == region.Id ? body : null);
        var start = new SpatialCoordinate(0, 0, 0, 1, 1, 1);
        stream.Update(start);
        body.SetDug(1, 1, 1);
        stream.Update(new SpatialCoordinate(10, 0, 0, 0, 0, 0));
        Assert.That(spatial.TryGetSegment(SegmentAddress.Origin), Is.Null);
        stream.Update(start);
        Assert.That(stream.GetVolume(SegmentAddress.Origin).GetKind(1, 1, 1), Is.EqualTo(SegmentTileKind.Open));
        Assert.That(changes, Does.Contain((SegmentAddress.Origin, false)));
        stream.Dispose();
        Assert.That(spatial.TrackedSegmentCount, Is.Zero);
    }

    [Test]
    public void ExistingModifiedSegmentIsNeverRemovedByVolumeRelease()
    {
        var spatial = new SpatialManager(1) { SegmentSizeTiles = 8, MaxGeneratedSegments = 1 };
        var original = spatial.GetOrCreateSegment(SegmentAddress.Origin);
        original.IsModified = true;
        using var stream = new SpatialVolumeStream(spatial, _ => null);
        stream.Update(new SpatialCoordinate(0, 0, 0, 0, 0, 0));
        stream.Dispose();
        Assert.That(spatial.TryGetSegment(SegmentAddress.Origin), Is.SameAs(original));
        Assert.That(original.PhysicalVolume, Is.Null);
    }
}
