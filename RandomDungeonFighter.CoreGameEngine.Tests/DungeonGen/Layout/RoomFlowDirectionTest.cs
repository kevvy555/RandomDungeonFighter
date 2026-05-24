using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;

namespace RandomDungeonFighter.CoreGameEngine.Tests.DungeonGen.Layout;

[TestFixture]
public sealed class RoomFlowDirectionTest
{
    [Test]
    public void Same_position_and_seed_gives_same_angle()
    {
        Assert.That(
            RoomFlowDirection.GetFlowAngle(10f, 20f, 42),
            Is.EqualTo(RoomFlowDirection.GetFlowAngle(10f, 20f, 42)));
    }

    [Test]
    public void Different_positions_give_different_angles()
    {
        Assert.That(
            RoomFlowDirection.GetFlowAngle(10f, 20f, 42),
            Is.Not.EqualTo(RoomFlowDirection.GetFlowAngle(15f, 25f, 42)));
    }

    [Test]
    public void Angle_is_within_zero_to_two_pi()
    {
        for (var x = 0; x < 5; x++)
        for (var y = 0; y < 5; y++)
        {
            var angle = RoomFlowDirection.GetFlowAngle(x, y, 12345);
            Assert.That(angle, Is.InRange(0f, 2f * MathF.PI + 0.01f));
        }
    }

    [Test]
    public void FlowVector_is_unit_length()
    {
        var (dx, dy) = RoomFlowDirection.GetFlowVector(10f, 20f, 42);
        var len = MathF.Sqrt(dx * dx + dy * dy);
        Assert.That(len, Is.EqualTo(1f).Within(1e-4f));
    }
}
