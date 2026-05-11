using System;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.Layout;

[TestFixture]
public class RoomFlowDirectionTest
{
    [Test]
    public void Same_position_and_seed_gives_same_angle()
    {
        var a1 = RoomFlowDirection.GetFlowAngle(10f, 20f, 42);
        var a2 = RoomFlowDirection.GetFlowAngle(10f, 20f, 42);

        Assert.That(a1, Is.EqualTo(a2));
    }

    [Test]
    public void Different_positions_give_different_angles()
    {
        var a1 = RoomFlowDirection.GetFlowAngle(10f, 20f, 42);
        var a2 = RoomFlowDirection.GetFlowAngle(15f, 25f, 42);

        Assert.That(a1, Is.Not.EqualTo(a2));
    }

    [Test]
    public void Different_seeds_give_different_angles()
    {
        var a1 = RoomFlowDirection.GetFlowAngle(10f, 20f, 42);
        var a2 = RoomFlowDirection.GetFlowAngle(10f, 20f, 99);

        Assert.That(a1, Is.Not.EqualTo(a2));
    }

    [Test]
    public void Angle_is_within_zero_to_two_pi()
    {
        for (var x = 0; x < 20; x++)
        for (var y = 0; y < 20; y++)
        {
            var angle = RoomFlowDirection.GetFlowAngle(x, y, 12345);
            Assert.That(angle, Is.GreaterThanOrEqualTo(0f));
            Assert.That(angle, Is.LessThan(2f * MathF.PI + 0.01f));
        }
    }

    [Test]
    public void FlowVector_is_unit_length()
    {
        var (dx, dy) = RoomFlowDirection.GetFlowVector(10f, 20f, 42);
        var len = MathF.Sqrt(dx * dx + dy * dy);

        Assert.That(len, Is.EqualTo(1f).Within(1e-4f));
    }

    [Test]
    public void Distribution_covers_multiple_quadrants()
    {
        var q1 = false;
        var q2 = false;
        var q3 = false;
        var q4 = false;

        for (var i = 0; i < 100; i++)
        {
            var (dx, dy) = RoomFlowDirection.GetFlowVector(i * 3.7f, i * 2.1f, 7);
            if (dx >= 0 && dy >= 0) q1 = true;
            if (dx < 0 && dy >= 0) q2 = true;
            if (dx < 0 && dy < 0) q3 = true;
            if (dx >= 0 && dy < 0) q4 = true;
        }

        Assert.That(q1 && q2 && q3 && q4, Is.True,
            "Flow directions should cover all four quadrants for a spread of positions");
    }
}
