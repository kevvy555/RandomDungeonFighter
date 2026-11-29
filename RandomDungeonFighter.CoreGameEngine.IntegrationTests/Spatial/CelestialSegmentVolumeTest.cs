using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class CelestialSegmentVolumeTest
{
    [Test]
    public void VoxelClassificationUsesActualZNotMiddleSlice()
    {
        var sphere = new SphereRegionShape(0.5, 0.5, 0.25, 0.35);
        var view = new CelestialSegmentVolume(SegmentAddress.Origin, 8, sphere, new CelestialBodyState());
        Assert.That(view.GetKind(3, 3, 1), Is.EqualTo(SegmentTileKind.Rock));
        Assert.That(view.GetKind(3, 3, 7), Is.EqualTo(SegmentTileKind.Space));
    }

    [Test]
    public void ExcavationsAreImmediatelyVisibleAcrossSeparateViews()
    {
        var body = new CelestialBodyState();
        var sphere = new SphereRegionShape(0, 0, 0, 4);
        var address = new SegmentAddress(-1, -2, -1);
        var first = new CelestialSegmentVolume(address, 8, sphere, body);
        var second = new CelestialSegmentVolume(address, 8, sphere, body);
        var absolute = first.GetAbsolute(7, 2, 5);
        Assert.That(absolute, Is.EqualTo((-1L, -14L, -3L)));
        Assert.That(first.GetKind(7, 2, 5), Is.EqualTo(SegmentTileKind.Rock));
        body.SetDug(absolute.X, absolute.Y, absolute.Z);
        Assert.That(second.GetKind(7, 2, 5), Is.EqualTo(SegmentTileKind.Open));
        body.UndoDug(absolute.X, absolute.Y, absolute.Z);
        Assert.That(first.GetKind(7, 2, 5), Is.EqualTo(SegmentTileKind.Rock));
    }

    [Test]
    public void OutOfBoundsLocalVoxelIsRejected()
    {
        var volume = new CelestialSegmentVolume(SegmentAddress.Origin, 8,
            new SphereRegionShape(0.5, 0.5, 0.5, 1), new CelestialBodyState());
        Assert.Throws<ArgumentOutOfRangeException>(() => volume.GetKind(0, 0, 8));
        Assert.Throws<ArgumentOutOfRangeException>(() => volume.GetAbsolute(-1, 0, 0));
    }
}
