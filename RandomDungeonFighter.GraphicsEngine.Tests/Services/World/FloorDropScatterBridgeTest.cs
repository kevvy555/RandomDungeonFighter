using RandomDungeonFighter.GraphicsEngine.Services.World;
using RandomDungeonFighter.GraphicsEngine.Tests.TestSupport;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.World;

[TestFixture]
public sealed class FloorDropScatterBridgeTest
{
    [Test]
    public void Create_NullSession_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => FloorDropScatterBridge.Create(null!));
    }

    [Test]
    public void Create_Scatter_ReturnsWalkableOffsetNearOrigin()
    {
        var map = MinimalGameSessionTestHelper.CreateRoomMap(16, 16);
        var world = MinimalGameSessionTestHelper.CreateWorld(map, 8.5f, 8.5f);
        var controller = MinimalGameSessionTestHelper.CreateController(world, 16);
        var scatter = FloorDropScatterBridge.Create(controller);

        var (x, y) = scatter(8.5f, 8.5f, 0, 0);

        Assert.That(world.IsWalkable(x - world.Player.Position.Segment.SegX * 16, y - world.Player.Position.Segment.SegY * 16), Is.True);
    }
}
