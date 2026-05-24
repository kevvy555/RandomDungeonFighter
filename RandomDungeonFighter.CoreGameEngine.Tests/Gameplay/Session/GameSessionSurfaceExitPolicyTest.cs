using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionSurfaceExitPolicyTest
{
    [Test]
    public void BuildExitState_recovers_angles_from_underground_position()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var seg = new SegmentAddress(0, 0, 0);
        var exit = GameSessionSurfaceExitPolicy.BuildExitState(
            sphere, seg, playerX: 32.5f, playerY: 32.5f, zSliceZ: 0,
            segmentSizeTiles: 64,
            digEntryTheta: 1.0, digEntryPhi: 0.5,
            digEntryUnwrappedPhi: 0.5, digEntryUnwrappedTheta: 1.0);

        Assert.That(exit.SphereTheta, Is.GreaterThan(0));
        Assert.That(exit.ZSliceZ, Is.EqualTo(sphere.CenterZ + sphere.Radius * Math.Cos(exit.SphereTheta)).Within(1e-3));
        Assert.That(exit.FracPhi, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
    }

    [Test]
    public void ComputeSurfaceAngularStep_scales_with_radius()
    {
        var step = GameSessionSurfaceExitPolicy.ComputeSurfaceAngularStep(64, sphereRadius: 10);
        Assert.That(step, Is.EqualTo(1.0 / 640).Within(1e-9));
    }
}
