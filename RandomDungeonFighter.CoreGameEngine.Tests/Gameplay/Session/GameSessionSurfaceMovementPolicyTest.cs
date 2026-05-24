using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionSurfaceMovementPolicyTest
{
    [Test]
    public void TryComputeScreenMovement_false_when_idle()
    {
        Assert.That(
            GameSessionSurfaceMovementPolicy.TryComputeScreenMovement(
                InputState.None, facingAngle: 0f, out _, out _),
            Is.False);
    }

    [Test]
    public void TryAdvance_moves_sphere_theta_when_walking_forward()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var theta0 = Math.PI / 2;
        var phi0 = 0.0;
        var result = GameSessionSurfaceMovementPolicy.TryAdvance(
            sphere, theta0, phi0, unwrappedPhi: phi0, unwrappedTheta: theta0,
            new InputState(Up: true, Down: false, Left: false, Right: false),
            facingAngle: 0f,
            speedTilesPerSecond: 4,
            segmentSizeTiles: 64,
            deltaSeconds: 0.25f);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.SphereTheta, Is.Not.EqualTo(theta0).Within(1e-6));
    }

    [Test]
    public void UnwrapSphericalDelta_avoids_branch_cut_jump()
    {
        var (uphi, utheta) = GameSessionSurfaceMovementPolicy.UnwrapSphericalDelta(
            sphereTheta: 0.1, spherePhi: 3.0, unwrappedPhi: 3.0, unwrappedTheta: 0.1,
            newTheta: 0.2, newPhi: 0.1);
        Assert.That(uphi, Is.LessThan(0.5));
    }
}
