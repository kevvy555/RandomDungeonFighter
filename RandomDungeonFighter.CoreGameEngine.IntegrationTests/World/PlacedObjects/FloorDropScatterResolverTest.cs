using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.World.PlacedObjects;

[TestFixture]
public sealed class FloorDropScatterResolverTest
{
    [Test]
    public void ScatterAroundOrigin_PlacesWithinMaxRadiusWhenWalkable()
    {
        var rng = new Random(42);
        var originX = 10.5f;
        var originY = 20.5f;

        var (x, y) = FloorDropScatterResolver.ScatterAroundOrigin(
            rng,
            originX,
            originY,
            (_, _) => true);

        var dx = x - originX;
        var dy = y - originY;
        var dist = MathF.Sqrt(dx * dx + dy * dy);
        Assert.That(dist, Is.LessThanOrEqualTo(FloorDropScatterResolver.MaxRadiusTiles + 1e-4f));
    }

    [Test]
    public void ScatterAroundOrigin_NeverLandsOnUnwalkableTiles()
    {
        var rng = new Random(7);
        var walkable = new HashSet<(long X, long Y)>
        {
            (10, 20), (11, 20), (10, 21), (11, 21)
        };

        for (var i = 0; i < 50; i++)
        {
            var (x, y) = FloorDropScatterResolver.ScatterAroundOrigin(
                rng,
                10.5f,
                20.5f,
                (wx, wy) =>
                {
                    var tx = (long)Math.Floor(wx);
                    var ty = (long)Math.Floor(wy);
                    return walkable.Contains((tx, ty));
                });

            var tileX = (long)Math.Floor(x);
            var tileY = (long)Math.Floor(y);
            Assert.That(walkable.Contains((tileX, tileY)), Is.True);
        }
    }

    [Test]
    public void ScatterAroundOrigin_FallsBackToOriginWhenNoWalkable()
    {
        var rng = new Random(1);
        var (x, y) = FloorDropScatterResolver.ScatterAroundOrigin(
            rng,
            5f,
            6f,
            (_, _) => false);

        Assert.That(x, Is.EqualTo(5f).Within(1e-4f));
        Assert.That(y, Is.EqualTo(6f).Within(1e-4f));
    }
}
