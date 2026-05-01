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
    public void CombatPoseSampler_side_unified_matches_forward()
    {
        Assert.That(CombatMotionSettings.UnifySideSwingWeaponChannelWithForward, Is.True);
        for (var p = 0f; p <= 1f; p += 0.1f)
        {
            var f = CombatPoseSampler.SampleWeaponAssemblyRotationDeltaRadians(MeleeSwingType.Forward, p);
            var s = CombatPoseSampler.SampleWeaponAssemblyRotationDeltaRadians(MeleeSwingType.Side, p);
            Assert.That(s, Is.EqualTo(f).Within(1e-5f));
        }
    }

    [Test]
    public void CombatMotionTimeline_impactPhase_isStable()
    {
        Assert.That(CombatMotionTimeline.GetImpactPhase01(MeleeSwingType.Forward), Is.EqualTo(0.52f));
        Assert.That(CombatMotionTimeline.GetImpactPhase01(MeleeSwingType.Side), Is.EqualTo(0.52f));
    }
}
