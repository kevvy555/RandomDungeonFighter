using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionSpaceMovementPolicyTest
{
    [Test]
    public void ShouldTransitionToSpace_at_threshold()
    {
        Assert.That(GameSessionSpaceMovementPolicy.ShouldTransitionToSpace(10.0), Is.True);
        Assert.That(GameSessionSpaceMovementPolicy.ShouldTransitionToSpace(9.9), Is.False);
    }

    [Test]
    public void ComputeEscapeVelocity_points_outward()
    {
        var (vx, vy, vz) = GameSessionSpaceMovementPolicy.ComputeEscapeVelocity(3, 0, 0);
        Assert.That(vx, Is.GreaterThan(0));
        Assert.That(vy, Is.Zero);
        Assert.That(vz, Is.Zero);
    }

    [Test]
    public void ClampSpeed_limits_magnitude()
    {
        var vx = 10.0;
        var vy = 0.0;
        var vz = 0.0;
        GameSessionSpaceMovementPolicy.ClampSpeed(ref vx, ref vy, ref vz);
        Assert.That(vx, Is.EqualTo(GameSessionSpaceMovementPolicy.MaxSpeed).Within(1e-6));
    }

    [Test]
    public void ApplyGravityFromSphere_increases_velocity_toward_sphere()
    {
        var vx = 0.0;
        var vy = 0.0;
        var vz = 0.0;
        var sphere = new SphereRegionShape(0, 0, 0, 5);
        GameSessionSpaceMovementPolicy.ApplyGravityFromSphere(
            ref vx, ref vy, ref vz, positionX: 10, positionY: 0, positionZ: 0, sphere, deltaSeconds: 1f);
        Assert.That(vx, Is.LessThan(0));
    }

    [Test]
    public void SphericalAnglesFromOffset_north_pole_has_theta_zero()
    {
        var (theta, _) = GameSessionSpaceMovementPolicy.SphericalAnglesFromOffset(0, 0, 5, 5);
        Assert.That(theta, Is.EqualTo(0).Within(1e-6));
    }
}
