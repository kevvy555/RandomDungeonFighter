namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Well-known animation event identifiers used across clip factories and gameplay consumers.
/// </summary>
public static class AnimationEventId
{
    /// <summary>The weapon makes contact with the target (damage point).</summary>
    public const string Impact = "impact";

    /// <summary>A foot touches the ground during locomotion.</summary>
    public const string Footstep = "footstep";

    /// <summary>The swing windup begins (anticipation phase start).</summary>
    public const string SwingStart = "swing_start";

    /// <summary>The swing follow-through completes (recovery phase end).</summary>
    public const string SwingEnd = "swing_end";

    /// <summary>A projectile is released (bows, thrown weapons).</summary>
    public const string ReleaseProjectile = "release_projectile";
}
