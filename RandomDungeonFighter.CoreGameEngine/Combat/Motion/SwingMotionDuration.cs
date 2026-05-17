using RandomDungeonFighter.CoreGameEngine.Animation;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Motion;

/// <summary>
/// Mirrors SwingClipFactory duration math so motion scripts and clips stay aligned.
/// Duplicated here so Core never references GraphicsEngine.
/// </summary>
public static class SwingMotionDuration
{
    private static readonly (float Duration, float ArcDeg, float WindupRatio) OneHandMedium = (0.25f, 90f, 0.30f);

    public const float ForwardDurationMultiplier = 1.45f;
    public const float SideDurationMultiplier = 1.32f;
    public const float WhirlDurationMultiplier = 2.05f;

    public const float MiningAngledDurationMultiplier = 3.00f;
    public const float MiningOverheadDurationMultiplier = 3.20f;

    /// <summary>Presentation-only scale for mining swing clip length (1 = authored speed).</summary>
    public const float MiningPresentationDurationScale = 2f;

    private const float MiningAngledDualWieldExtraPerHand = 0.38f;
    private const float MiningOverheadDualWieldExtraPerHand = 0.36f;

    /// <summary>Total swing clip length in seconds for the given attack and simplified grip profile (OneHandMedium baseline).</summary>
    public static float ComputeTotalSeconds(AttackId attackId, int participatingHandCount = 1, bool dualWieldExtraHands = false)
    {
        var profile = OneHandMedium;
        float baseDuration = attackId switch
        {
            AttackId.Forward => profile.Duration * ForwardDurationMultiplier,
            AttackId.Side => profile.Duration * SideDurationMultiplier,
            AttackId.Whirl => profile.Duration * WhirlDurationMultiplier,
            AttackId.MiningAngled => profile.Duration * MiningAngledDurationMultiplier * MiningPresentationDurationScale,
            AttackId.MiningOverhead => profile.Duration * MiningOverheadDurationMultiplier * MiningPresentationDurationScale,
            _ => profile.Duration * ForwardDurationMultiplier
        };

        float clipDuration = baseDuration;
        if (dualWieldExtraHands && participatingHandCount > 1)
        {
            float extraPerHand = attackId switch
            {
                AttackId.MiningAngled => MiningAngledDualWieldExtraPerHand,
                AttackId.MiningOverhead => MiningOverheadDualWieldExtraPerHand,
                _ => 0.45f
            };
            clipDuration = baseDuration + (participatingHandCount - 1) * profile.Duration * extraPerHand;
        }

        return clipDuration;
    }

    /// <summary>
    /// Mining presentation length in seconds for the given grip (matches SwingClipFactory mining clip build).
    /// </summary>
    public static float ComputeMiningPresentationSeconds(
        AttackId miningAttackId,
        GripStyle grip = GripStyle.OneHandMedium,
        int participatingHandCount = 1)
    {
        float profileDuration = GetProfileDuration(grip);
        float multiplier = miningAttackId == AttackId.MiningOverhead
            ? MiningOverheadDurationMultiplier
            : MiningAngledDurationMultiplier;
        float baseDuration = profileDuration * multiplier * MiningPresentationDurationScale;

        if (grip == GripStyle.DualWield && participatingHandCount > 1)
        {
            float extraPerHand = miningAttackId == AttackId.MiningOverhead
                ? MiningOverheadDualWieldExtraPerHand
                : MiningAngledDualWieldExtraPerHand;
            return baseDuration + (participatingHandCount - 1) * profileDuration * extraPerHand;
        }

        return baseDuration;
    }

    /// <summary>
    /// Seconds until the next mining dig is allowed: at least weapon interval and full presentation swing.
    /// </summary>
    public static float ComputeMiningDigCooldownSeconds(
        float weaponIntervalSeconds,
        AttackId miningAttackId,
        float attackSpeedScale,
        GripStyle grip = GripStyle.OneHandMedium,
        int participatingHandCount = 1)
    {
        float presentation = ComputeMiningPresentationSeconds(miningAttackId, grip, participatingHandCount)
            / MathF.Max(attackSpeedScale, 0.1f);
        return MathF.Max(weaponIntervalSeconds, presentation);
    }

    private static float GetProfileDuration(GripStyle grip) =>
        grip switch
        {
            GripStyle.OneHandLight => 0.20f,
            GripStyle.OneHandMedium => 0.25f,
            GripStyle.OneHandHeavy => 0.30f,
            GripStyle.TwoHandLight => 0.30f,
            GripStyle.TwoHandHeavy => 0.40f,
            GripStyle.DualWield => 0.25f,
            GripStyle.TripleWield => 0.25f,
            _ => OneHandMedium.Duration
        };
}
