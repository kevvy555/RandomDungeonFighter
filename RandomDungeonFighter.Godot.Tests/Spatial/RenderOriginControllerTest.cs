using Godot;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.Tests.Spatial;

public sealed class RenderOriginControllerTest
{
    [Test]
    public void RebaseOccursOnceOnBoundaryAndPreservesWorldPosition()
    {
        var start = new SpatialCoordinate(9000000000000, 0, 0, 7.5f, 1, 2);
        var origin = new RenderOriginController(start, 8);
        var events = 0;
        origin.OriginChanged += _ => events++;
        Assert.That(origin.Update(start), Is.False);
        var next = SpatialCoordinateMath.Translate(start, 8, 1, 0, 0);
        Assert.That(origin.Update(next), Is.True);
        Assert.That(origin.ToRender(next), Is.EqualTo(new Vector3(0.5f, 2, -1)));
        Assert.That(origin.Mapper.FromRender(origin.ToRender(next)), Is.EqualTo(next));
        Assert.That(origin.Update(next), Is.False);
        Assert.That(events, Is.EqualTo(1));
    }
}
