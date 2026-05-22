using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class SeveredLimbLaunchPhysicsTest
{
    [Test]
    public void PickScatterTarget_offsets_within_two_tiles()
    {
        var target = SeveredLimbLaunchPhysics.PickScatterTarget(40, 0.25, 0.5);
        var dist = MathF.Sqrt(target.OffsetWorldX * target.OffsetWorldX + target.OffsetWorldY * target.OffsetWorldY);
        Assert.That(dist, Is.LessThanOrEqualTo(SeveredLimbLaunchPhysics.MaxScatterRadiusTiles + 0.01f));
        Assert.That(target.TravelDurationSec, Is.InRange(
            SeveredLimbLaunchPhysics.MinTravelDurationSec,
            SeveredLimbLaunchPhysics.MaxTravelDurationSec));
    }

    [Test]
    public void ComputeIntensity_ClampsHighDamage()
    {
        var high = SeveredLimbLaunchPhysics.ComputeIntensity(500);
        Assert.That(high, Is.LessThanOrEqualTo(SeveredLimbLaunchPhysics.MaxIntensity));
    }
}
