using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

/// <summary>
/// Duration and phase resolution for <see cref="SwingClipFactory"/>.
/// </summary>
public static class SwingClipFactoryPolicy
{
    public static float ResolveAttackDurationMultiplier(AttackId attackId) =>
        attackId switch
        {
            AttackId.Forward => SwingClipFactory.ForwardDurationMultiplier,
            AttackId.Side => SwingClipFactory.SideDurationMultiplier,
            AttackId.Whirl => SwingClipFactory.WhirlDurationMultiplier,
            AttackId.MiningAngled => SwingClipFactory.MiningAngledDurationMultiplier,
            AttackId.MiningOverhead => SwingClipFactory.MiningOverheadDurationMultiplier,
            _ => SwingClipFactory.ForwardDurationMultiplier
        };

    public static float ResolveImpactPhase(AttackId attackId) =>
        attackId switch
        {
            AttackId.Forward => SwingClipFactory.ForwardImpactPhase,
            AttackId.Side => SwingClipFactory.SideImpactPhase,
            AttackId.MiningAngled => SwingClipFactory.MiningAngledImpactPhase,
            AttackId.MiningOverhead => SwingClipFactory.MiningOverheadImpactPhase,
            AttackId.Whirl => SwingClipFactory.WhirlImpactPhase01,
            _ => SwingClipFactory.ForwardImpactPhase
        };

    public static float ComputeWhirlClipDuration(float baseDuration, GripStyle grip, int participatingHandCount, float profileDuration)
    {
        if (grip == GripStyle.DualWield && participatingHandCount > 1)
            return baseDuration + (participatingHandCount - 1) * profileDuration * 0.45f;
        return baseDuration;
    }

    public static float ComputeWhirlImpactTime(float clipDuration) =>
        clipDuration * SwingClipFactory.WhirlImpactPhase01;
}
