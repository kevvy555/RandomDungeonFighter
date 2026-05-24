using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation.ClipFactories;

[TestFixture]
public sealed class SwingClipFactoryPolicyTest
{
    [Test]
    public void ResolveAttackDurationMultiplier_forward_is_default_for_unknown()
    {
        Assert.That(
            SwingClipFactoryPolicy.ResolveAttackDurationMultiplier(AttackId.Forward),
            Is.EqualTo(SwingClipFactoryPolicy.ResolveAttackDurationMultiplier((AttackId)999)));
    }

    [Test]
    public void ComputeWhirlClipDuration_dual_wield_adds_hand_stagger()
    {
        var baseDuration = 1f;
        var profile = 0.5f;
        var dual = SwingClipFactoryPolicy.ComputeWhirlClipDuration(baseDuration, GripStyle.DualWield, 2, profile);
        var single = SwingClipFactoryPolicy.ComputeWhirlClipDuration(baseDuration, GripStyle.OneHandMedium, 1, profile);
        Assert.That(dual, Is.GreaterThan(single));
    }

    [Test]
    public void ComputeWhirlImpactTime_scales_with_clip_duration()
    {
        var duration = 2f;
        var impact = SwingClipFactoryPolicy.ComputeWhirlImpactTime(duration);
        Assert.That(impact, Is.EqualTo(duration * SwingClipFactory.WhirlImpactPhase01).Within(1e-5));
    }
}
