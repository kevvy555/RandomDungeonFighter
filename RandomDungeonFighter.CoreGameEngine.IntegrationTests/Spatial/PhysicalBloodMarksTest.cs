using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class PhysicalBloodMarksTest
{
    [Test]
    public void DepositsAggregateAtCanonicalCellsAndRemainBodyLocal()
    {
        const int size = 8;
        var body = new CelestialBodyState();
        var other = new CelestialBodyState();
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var world = new WorldVolumeQueries(size, a => new CelestialSegmentVolume(a, size, sphere, body));
        var cell = VoxelAddress.FromAbsolute(-1, 1, 0, size);
        body.SetRoom(-1, 1, 0);
        body.BloodMarks.Add(world, cell.Center, 2, 0xFF0000FF);
        body.BloodMarks.Add(world, cell.Center, 18, 0xFF0000FF);
        body.BloodMarks.Add(world, cell.Center, 5, 0x00FF00FF);
        var marks = body.BloodMarks.Near(new SpatialCoordinate(0, 0, 0, .5f, 1.5f, .5f), size, 2).ToArray();
        Assert.That(marks.Length, Is.EqualTo(2));
        Assert.That(marks.All(m => m.Cell == cell), Is.True);
        Assert.That(marks.Single(m => m.Colour == 0xFF0000FF).Intensity, Is.EqualTo(20));
        Assert.That(other.BloodMarks.Near(cell.Center, size, 2), Is.Empty);
        Assert.That(body.BloodMarks.Near(new SpatialCoordinate(5, 0, 0, .5f, 1.5f, .5f), size, 2), Is.Empty);
    }

    [Test]
    public void SolidAndUnsupportedCellsCannotReceiveFloorDeposits()
    {
        var body = new CelestialBodyState();
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var world = new WorldVolumeQueries(8, a => new CelestialSegmentVolume(a, 8, sphere, body));
        var cell = VoxelAddress.FromAbsolute(1, 1, 1, 8);
        body.BloodMarks.Add(world, cell.Center, 8, 0xFF0000FF);
        body.SetRoom(1, 1, 1);
        body.SetRoom(1, 1, 0);
        body.BloodMarks.Add(world, cell.Center, 8, 0xFF0000FF);
        Assert.That(body.BloodMarks.Near(cell.Center, 8, 2), Is.Empty);
    }
}
