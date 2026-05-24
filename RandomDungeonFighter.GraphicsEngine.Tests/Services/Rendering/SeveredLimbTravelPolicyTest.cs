using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class SeveredLimbTravelPolicyTest
{
    [Test]
    public void ClampDeltaTimeStep_caps_large_steps()
    {
        Assert.That(SeveredLimbTravelPolicy.ClampDeltaTimeStep(0.2f), Is.EqualTo(SeveredLimbTravelPolicy.MaxDeltaTimeStep));
        Assert.That(SeveredLimbTravelPolicy.ClampDeltaTimeStep(0.01f), Is.EqualTo(0.01f).Within(1e-6));
    }

    [Test]
    public void InterpolateWorldPosition_at_halfway_is_midpoint()
    {
        var (x, y) = SeveredLimbTravelPolicy.InterpolateWorldPosition(0f, 0f, 10f, 20f, 0.5f);
        Assert.That(x, Is.EqualTo(5f).Within(1e-5));
        Assert.That(y, Is.EqualTo(10f).Within(1e-5));
    }

    [Test]
    public void HasReachedLanding_when_t_is_one()
    {
        Assert.That(SeveredLimbTravelPolicy.HasReachedLanding(1f), Is.True);
        Assert.That(SeveredLimbTravelPolicy.HasReachedLanding(0.5f), Is.False);
    }
}
