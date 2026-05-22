using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Navigation;

[TestFixture]
public sealed class AStarPathfinderTest
{
    [Test]
    public void FindPath_same_start_and_goal_returns_single_tile()
    {
        var geometry = new VoxelGeometryState();
        geometry.SetDug(3, 4, 0);

        var path = AStarPathfinder.FindPath(geometry, 3, 4, 3, 4, 0);

        Assert.That(path, Is.EqualTo(new[] { (3, 4) }));
    }

    [Test]
    public void FindPath_through_open_corridor()
    {
        var geometry = new VoxelGeometryState();
        for (var x = 0; x <= 4; x++)
            geometry.SetDug(x, 0, 0);

        var path = AStarPathfinder.FindPath(geometry, 0, 0, 4, 0, 0);

        Assert.That(path, Is.Not.Null);
        Assert.That(path!.Length, Is.EqualTo(5));
        Assert.That(path[0], Is.EqualTo((0, 0)));
        Assert.That(path[^1], Is.EqualTo((4, 0)));
    }

    [Test]
    public void FindPath_returns_null_when_goal_not_dug()
    {
        var geometry = new VoxelGeometryState();
        geometry.SetDug(0, 0, 0);

        var path = AStarPathfinder.FindPath(geometry, 0, 0, 5, 5, 0);

        Assert.That(path, Is.Null);
    }

    [Test]
    public void FindPath_respects_extra_blocked_callback()
    {
        var geometry = new VoxelGeometryState();
        for (var x = 0; x <= 3; x++)
            geometry.SetDug(x, 0, 0);

        var path = AStarPathfinder.FindPath(
            geometry, 0, 0, 3, 0, 0,
            isExtraBlocked: (x, y) => x == 2);

        Assert.That(path, Is.Null);
    }
}
