using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Spatial;

[TestFixture]
public sealed class DensityMapTest
{
    [Test]
    public void Sample_OutOfBounds_ReturnsSolid()
    {
        var map = new DensityMap(4, 4);

        Assert.That(map.Sample(-1, 0), Is.EqualTo(1f));
        Assert.That(map.Sample(0, -1), Is.EqualTo(1f));
        Assert.That(map.Sample(4, 0), Is.EqualTo(1f));
        Assert.That(map.Sample(0, 4), Is.EqualTo(1f));
    }

    [Test]
    public void At_AndSample_WalkableDensity_IsNegativeOne()
    {
        var map = new DensityMap(3, 3);
        map.At(1, 1) = -1f;

        Assert.That(map.At(1, 1), Is.EqualTo(-1f));
        Assert.That(map.Sample(1, 1), Is.EqualTo(-1f));
    }

    [Test]
    public void At_AndSample_SolidDensity_IsPositiveOne()
    {
        var map = new DensityMap(3, 3);
        map.At(0, 2) = 1f;

        Assert.That(map.At(0, 2), Is.EqualTo(1f));
        Assert.That(map.Sample(0, 2), Is.EqualTo(1f));
    }

    [Test]
    public void SampleType_OutOfBounds_ReturnsRock()
    {
        var map = new DensityMap(2, 2);

        Assert.That(map.SampleType(-1, 0), Is.EqualTo(VoxelTileType.Rock));
        Assert.That(map.SampleType(2, 2), Is.EqualTo(VoxelTileType.Rock));
    }
}
