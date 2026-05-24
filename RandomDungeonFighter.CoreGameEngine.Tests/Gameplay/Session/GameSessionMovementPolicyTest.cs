using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionMovementPolicyTest
{
    [Test]
    public void NormalizeFacingAngle_wraps_negative_and_overflow()
    {
        Assert.That(GameSessionMovementPolicy.NormalizeFacingAngle(-0.5f), Is.EqualTo(GameSessionMovementPolicy.TwoPi - 0.5f).Within(1e-5));
        Assert.That(GameSessionMovementPolicy.NormalizeFacingAngle(GameSessionMovementPolicy.TwoPi + 1f), Is.EqualTo(1f).Within(1e-5));
    }

    [Test]
    public void UpdateFacing_turn_left_decreases_angle()
    {
        var input = new InputState(false, false, false, false, TurnLeft: true, TurnRight: false);
        var next = GameSessionMovementPolicy.UpdateFacing(1f, input, 0.25f, turnSpeed: 4f);
        Assert.That(next, Is.EqualTo(0f).Within(1e-5));
    }

    [Test]
    public void GetFacingTile_at_zero_facing_points_up()
    {
        var (x, y) = GameSessionMovementPolicy.GetFacingTile(10.2f, 20.7f, 0f);
        Assert.That(x, Is.EqualTo(10));
        Assert.That(y, Is.EqualTo(19));
    }

    [Test]
    public void GetCardinalMovementDirection_normalizes_diagonal()
    {
        var (dx, dy) = GameSessionMovementPolicy.GetCardinalMovementDirection(
            new InputState(Up: true, Down: false, Left: false, Right: true));
        Assert.That(dx * dx + dy * dy, Is.EqualTo(1f).Within(1e-5));
    }

    [Test]
    public void ComputeMovementProbe_offsets_beyond_collision_radius()
    {
        var (_, _, tileX, tileY) = GameSessionMovementPolicy.ComputeMovementProbe(
            5.5f, 5.5f, collisionRadius: 0.35f, dirX: 1f, dirY: 0f);
        Assert.That(tileX, Is.GreaterThan(5));
    }

    [Test]
    public void HashTileGrid_is_deterministic()
    {
        Assert.That(GameSessionMovementPolicy.HashTileGrid(12, 34),
            Is.EqualTo(GameSessionMovementPolicy.HashTileGrid(12, 34)));
    }

    [Test]
    public void ComputeSurfaceFractionalOffsets_returns_fractional_parts()
    {
        var (fracPhi, fracTheta) = GameSessionMovementPolicy.ComputeSurfaceFractionalOffsets(1.25, 2.75, 0.5);
        Assert.That(fracPhi, Is.InRange(0f, 1f));
        Assert.That(fracTheta, Is.InRange(0f, 1f));
    }
}
