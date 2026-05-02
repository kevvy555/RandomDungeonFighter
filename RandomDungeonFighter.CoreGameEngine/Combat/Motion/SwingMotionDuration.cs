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

    /// <summary>Total swing clip length in seconds for the given attack and simplified grip profile (OneHandMedium baseline).</summary>
    public static float ComputeTotalSeconds(AttackId attackId, int participatingHandCount = 1, bool dualWieldExtraHands = false)
    {
        var profile = OneHandMedium;
        float baseDuration = attackId switch
        {
            AttackId.Forward => profile.Duration * ForwardDurationMultiplier,
            AttackId.Side => profile.Duration * SideDurationMultiplier,
            AttackId.Whirl => profile.Duration * WhirlDurationMultiplier,
            _ => profile.Duration * ForwardDurationMultiplier
        };

        float clipDuration = baseDuration;
        if (dualWieldExtraHands && participatingHandCount > 1)
            clipDuration = baseDuration + (participatingHandCount - 1) * profile.Duration * 0.45f;

        return clipDuration;
    }
}
