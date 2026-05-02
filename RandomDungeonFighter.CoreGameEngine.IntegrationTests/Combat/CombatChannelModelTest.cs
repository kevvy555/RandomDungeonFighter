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
        Assert.That(CombatMotionTimeline.GetImpactPhase01(MeleeSwingType.Whirl),
            Is.EqualTo(CombatMotionTimeline.WhirlImpactPhase01));
    }

    [Test]
    public void CombatPoseSampler_whirl_midSpin_hasLargeRotationVersusForward()
    {
        var wMid = CombatPoseSampler.SampleWeaponAssemblyRotationDeltaRadians(MeleeSwingType.Whirl, 0.55f);
        var fMid = CombatPoseSampler.SampleWeaponAssemblyRotationDeltaRadians(MeleeSwingType.Forward, 0.55f);
        Assert.That(MathF.Abs(wMid), Is.GreaterThan(2f));
        Assert.That(MathF.Abs(fMid), Is.LessThan(0.12f));
    }

    [Test]
    public void CombatPoseSampler_whirl_extendPhase_isNearZeroRotation()
    {
        var r = CombatPoseSampler.SampleWeaponAssemblyRotationDeltaRadians(MeleeSwingType.Whirl, 0.08f);
        Assert.That(r, Is.EqualTo(0f).Within(1e-3f));
    }

    [Test]
    public void MeleeSwingModel_SelectMonsterSwingType_canReturnAllKinds()
    {
        var rng = new System.Random(42);
        var gotForward = false;
        var gotSide = false;
        var gotWhirl = false;
        for (var i = 0; i < 800; i++)
        {
            var s = MeleeSwingModel.SelectMonsterSwingType(rng, MonsterSwingWeights.Default);
            gotForward |= s == MeleeSwingType.Forward;
            gotSide |= s == MeleeSwingType.Side;
            gotWhirl |= s == MeleeSwingType.Whirl;
        }

        Assert.That(gotForward, Is.True);
        Assert.That(gotSide, Is.True);
        Assert.That(gotWhirl, Is.True);
    }
}
