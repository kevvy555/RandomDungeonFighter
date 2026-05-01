using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public sealed class CombatChannelModelTest
{
    [Test]
    public void CombatPoseSampler_forward_phaseMid_isNearZero()
    {
        var r = CombatPoseSampler.SampleWeaponAssemblyRotationDeltaRadians(MeleeSwingType.Forward, 0.5f);
        Assert.That(r, Is.EqualTo(0f).Within(1e-3f));
    }

    [Test]
    public void CombatPoseSampler_side_uses_distinct_curve_from_forward()
    {
        var fMid = CombatPoseSampler.SampleWeaponAssemblyRotationDeltaRadians(MeleeSwingType.Forward, 0.5f);
        var sMid = CombatPoseSampler.SampleWeaponAssemblyRotationDeltaRadians(MeleeSwingType.Side, 0.5f);
        Assert.That(fMid, Is.EqualTo(0f).Within(1e-3f));
        Assert.That(MathF.Abs(sMid), Is.GreaterThan(0.02f));
    }

    [Test]
    public void CombatMotionTimeline_impactPhase_isStable()
    {
        Assert.That(CombatMotionTimeline.GetImpactPhase01(MeleeSwingType.Forward), Is.EqualTo(0.52f));
        Assert.That(CombatMotionTimeline.GetImpactPhase01(MeleeSwingType.Side), Is.EqualTo(0.52f));
    }
}
