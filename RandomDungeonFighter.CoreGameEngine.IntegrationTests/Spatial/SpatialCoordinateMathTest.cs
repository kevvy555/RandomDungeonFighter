using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class SpatialCoordinateMathTest
{
    [Test]
    public void NormalizeCrossesPositiveAndNegativeBoundariesOnAllAxes()
    {
        var input = new SpatialCoordinate(2, -2, 3, 64f, -0.5f, 130f);
        var actual = SpatialCoordinateMath.Normalize(input, 64);
        Assert.That(actual, Is.EqualTo(new SpatialCoordinate(3, -3, 5, 0f, 63.5f, 2f)));
    }

    [Test]
    public void RelativeCoordinatesRetainSmallOffsetsAtLargeAddresses()
    {
        var origin = new SpatialCoordinate(long.MaxValue - 3, -9_000_000_000_000_000, 0, 63.5f, 1f, 0f);
        var next = SpatialCoordinateMath.Translate(origin, 64, 1, -2, 64);
        Assert.That(SpatialCoordinateMath.RelativeTo(next, origin, 64), Is.EqualTo((1d, -2d, 64d)));
    }

    [Test]
    public void InvalidSentinelAndOverflowAreRejected()
    {
        Assert.Throws<ArgumentException>(() => SpatialCoordinateMath.Normalize(SpatialCoordinate.None, 64));
        Assert.Throws<OverflowException>(() => SpatialCoordinateMath.Translate(
            new SpatialCoordinate(long.MaxValue, 0, 0, 63, 0, 0), 64, 1, 0, 0));
    }

    [Test]
    public void NegativeExactBoundaryAndFractionRoundTrip()
    {
        var origin = new SpatialCoordinate(0, 0, 0, 0, 0, 0);
        var result = SpatialCoordinateMath.Translate(origin, 64, -64, -64.25, 63.5);
        Assert.That(result, Is.EqualTo(new SpatialCoordinate(-1, -2, 0, 0, 63.75f, 63.5f)));
        Assert.That(SpatialCoordinateMath.RelativeTo(result, origin, 64), Is.EqualTo((-64d, -64.25d, 63.5d)));
    }
}
