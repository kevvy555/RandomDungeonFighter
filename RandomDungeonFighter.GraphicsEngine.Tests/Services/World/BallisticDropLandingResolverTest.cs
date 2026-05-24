using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Services.World;
using RandomDungeonFighter.GraphicsEngine.Tests.TestSupport;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.World;

[TestFixture]
public sealed class BallisticDropLandingResolverTest
{
    private const int SegSize = 16;

    [Test]
    public void ResolveNear_WalkableOrigin_ReturnsSameWorldCoordinates()
    {
        var map = MinimalGameSessionTestHelper.CreateRoomMap(SegSize, SegSize);
        var world = MinimalGameSessionTestHelper.CreateWorld(map, playerX: 8.5f, playerY: 8.5f);
        var controller = MinimalGameSessionTestHelper.CreateController(world, SegSize);

        var loc = BallisticDropLandingResolver.ResolveNear(controller, 8.5f, 8.5f, depthLevel: 2, dungeonIndex: 1, maxRadiusTiles: 3f);

        Assert.Multiple(() =>
        {
            Assert.That(loc.WorldX, Is.EqualTo(8.5f).Within(1e-4f));
            Assert.That(loc.WorldY, Is.EqualTo(8.5f).Within(1e-4f));
            Assert.That(loc.DepthLevel, Is.EqualTo(2));
            Assert.That(loc.DungeonIndex, Is.EqualTo(1));
        });
    }

    [Test]
    public void ResolveNear_NonWalkableOrigin_SnapsToNearestWalkableWithinRadius()
    {
        var map = MinimalGameSessionTestHelper.CreateRoomMap(SegSize, SegSize);
        var world = MinimalGameSessionTestHelper.CreateWorld(map, playerX: 8.5f, playerY: 8.5f);
        var controller = MinimalGameSessionTestHelper.CreateController(world, SegSize);

        var loc = BallisticDropLandingResolver.ResolveNear(controller, 0.5f, 0.5f, depthLevel: 0, dungeonIndex: 0, maxRadiusTiles: 4f);

        Assert.That(world.IsWalkable(loc.WorldX, loc.WorldY), Is.True);
        Assert.That(loc.WorldX, Is.GreaterThan(0.5f));
        Assert.That(loc.WorldY, Is.GreaterThan(0.5f));
    }

    [Test]
    public void ResolveNear_ZeroRadiusOnWall_ReturnsOriginalCoordinates()
    {
        var map = MinimalGameSessionTestHelper.CreateRoomMap(SegSize, SegSize);
        var world = MinimalGameSessionTestHelper.CreateWorld(map, playerX: 8.5f, playerY: 8.5f);
        var controller = MinimalGameSessionTestHelper.CreateController(world, SegSize);

        var loc = BallisticDropLandingResolver.ResolveNear(controller, 0.2f, 0.2f, depthLevel: 0, dungeonIndex: 0, maxRadiusTiles: 0f);

        Assert.Multiple(() =>
        {
            Assert.That(loc.WorldX, Is.EqualTo(0.2f).Within(1e-4f));
            Assert.That(loc.WorldY, Is.EqualTo(0.2f).Within(1e-4f));
        });
    }

    [Test]
    public void SnapWorldNear_ReturnsResolvedTuple()
    {
        var map = MinimalGameSessionTestHelper.CreateRoomMap(SegSize, SegSize);
        var world = MinimalGameSessionTestHelper.CreateWorld(map, playerX: 8.5f, playerY: 8.5f);
        var controller = MinimalGameSessionTestHelper.CreateController(world, SegSize);

        var (x, y) = BallisticDropLandingResolver.SnapWorldNear(controller, 8.5f, 8.5f, 3, 2, maxRadiusTiles: 2f);
        var loc = BallisticDropLandingResolver.ResolveNear(controller, 8.5f, 8.5f, 3, 2, maxRadiusTiles: 2f);

        Assert.That(x, Is.EqualTo(loc.WorldX).Within(1e-4f));
        Assert.That(y, Is.EqualTo(loc.WorldY).Within(1e-4f));
    }

    [Test]
    public void ResolveNear_SegmentOffset_ConvertsSnappedLocalToWorldSpace()
    {
        const long segX = 2;
        const long segY = 3;
        var map = MinimalGameSessionTestHelper.CreateRoomMap(SegSize, SegSize);
        var world = MinimalGameSessionTestHelper.CreateWorld(map, playerX: 8.5f, playerY: 8.5f, segX, segY);
        var controller = MinimalGameSessionTestHelper.CreateController(world, SegSize, segX, segY);

        var localX = 8.5f;
        var localY = 8.5f;
        var worldX = segX * SegSize + localX;
        var worldY = segY * SegSize + localY;

        var loc = BallisticDropLandingResolver.ResolveNear(controller, worldX, worldY, 0, 0, maxRadiusTiles: 1f);

        Assert.Multiple(() =>
        {
            Assert.That(loc.WorldX, Is.EqualTo(worldX).Within(1e-3f));
            Assert.That(loc.WorldY, Is.EqualTo(worldY).Within(1e-3f));
        });
    }

    [Test]
    public void SeveredLimbScatterRadius_IsSmallRoomScatter()
    {
        Assert.That(BallisticDropLandingResolver.SeveredLimbScatterRadiusTiles, Is.EqualTo(2f));
    }
}
