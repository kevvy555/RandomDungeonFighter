using Godot;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.Tests.Spatial;

public sealed class RenderCoordinateMapperTest
{
    [Test]
    public void MapUsesRightHandedAxesAndReversibleScale()
    {
        var origin = new SpatialCoordinate(0, 0, 0, 10, 10, 10);
        var point = new SpatialCoordinate(0, 0, 0, 11, 12, 13);
        var mapper = new RenderCoordinateMapper(origin, 64, 2);
        Assert.That(mapper.ToRender(point), Is.EqualTo(new Vector3(2, 6, -4)));
        Assert.That(mapper.FromRender(new Vector3(2, 6, -4)), Is.EqualTo(point));
        Assert.That(RenderCoordinateMapper.DirectionToRender(Vector3.Right)
            .Cross(RenderCoordinateMapper.DirectionToRender(new Vector3(0, 1, 0))),
            Is.EqualTo(Vector3.Up));
    }

    [Test]
    public void RebaseKeepsCanonicalPositionAndNearbyPrecision()
    {
        var origin = new SpatialCoordinate(9_000_000_000_000_000, -9_000_000_000_000_000, 2, 63, 2, 4);
        var point = SpatialCoordinateMath.Translate(origin, 64, 2.5, -3.5, 1);
        var first = new RenderCoordinateMapper(origin, 64);
        var second = first.WithOrigin(point);
        Assert.That(first.ToRender(point), Is.EqualTo(new Vector3(2.5f, 1, 3.5f)));
        Assert.That(second.ToRender(point), Is.EqualTo(Vector3.Zero));
        Assert.That(first.FromRender(first.ToRender(point)), Is.EqualTo(point));
        Assert.That(second.FromRender(Vector3.Zero), Is.EqualTo(point));
    }
}
