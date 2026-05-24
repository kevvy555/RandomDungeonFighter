using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionSurfaceInitPolicyTest
{
    [Test]
    public void ComputeInitialState_places_player_at_equator_segment()
    {
        var sphere = new SphereRegionShape(0, 0, 0, 10);
        var init = GameSessionSurfaceInitPolicy.ComputeInitialState(sphere, segmentSizeTiles: 64);

        Assert.That(init.SphereTheta, Is.EqualTo(GameSessionSurfaceInitPolicy.InitialEquatorTheta).Within(1e-6));
        Assert.That(init.SpherePhi, Is.Zero.Within(1e-6));
        Assert.That(init.CenterLocalX, Is.EqualTo(32f).Within(1e-3));
        Assert.That(init.WorldZ, Is.EqualTo(sphere.CenterZ).Within(1e-4));
    }
}
