using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.SpatialCollisions;

[TestFixture]
internal sealed class AabbSeparation2DTest
{
    [Test]
    public void ResolveInterpenetration_SeparatesAlongAxisWithSmallerPenetration()
    {
        var ax = 0f; var ay = 0f;
        var bx = 0.1f; var by = 0f;
        var distBefore = MathF.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
        AabbSeparation2D.ResolveInterpenetration(
            ref ax, ref ay, 0.3f, 0.3f,
            ref bx, ref by, 0.3f, 0.3f,
            0.5f);
        var distAfter = MathF.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
        Assert.That(distAfter, Is.GreaterThan(distBefore + 0.0001f));
    }

    [Test]
    public void Intersects_TouchingOnEdge_ReturnsTrue()
    {
        var hit = AabbSeparation2D.Intersects(0, 0, 1, 1, 2, 0, 1, 1);
        Assert.That(hit, Is.True);
    }
}
