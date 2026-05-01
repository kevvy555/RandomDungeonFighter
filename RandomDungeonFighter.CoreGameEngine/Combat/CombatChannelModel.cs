using System;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Authoritative combat motion channels (gameplay rig). Graphics maps visual animation to these over time.
/// Forward-compatible with full-body authority: add channels without breaking existing callers.
/// </summary>
public enum CombatChannelId
{
    WeaponRoot = 0,
    HandPrimary = 1,
    HandOff = 2,
    FootPrimary = 3,
    FootOff = 4,
    Head = 5,
    Torso = 6,
    Pelvis = 7
}

/// <summary>
/// Normalized attack timeline in seconds. Impact is expressed as a fraction of active window for sync with clips.
/// </summary>
public readonly record struct AttackTimelineDef(
    float WindupSeconds,
    float ActiveSeconds,
    float RecoverySeconds,
    float ImpactPhaseInActive01)
{
    /// <summary>Total clip length (windup + active + recovery).</summary>
    public float TotalSeconds => MathF.Max(0f, WindupSeconds) + MathF.Max(0f, ActiveSeconds) + MathF.Max(0f, RecoverySeconds);

    /// <summary>Time from clip start to impact, in seconds.</summary>
    public float ImpactTimeSeconds
    {
        get
        {
            var p = ImpactPhaseInActive01;
            if (p < 0f) p = 0f;
            else if (p > 1f) p = 1f;
            return MathF.Max(0f, WindupSeconds) + p * MathF.Max(1e-6f, ActiveSeconds);
        }
    }
}

/// <summary>
/// Optional extra weapon assembly motion in world space for hitbox sampling (rotation around grip in XY).
/// </summary>
public readonly record struct CombatWeaponPoseSample(float AssemblyRotationDeltaRadians);

/// <summary>
/// Shared timeline constants aligned with Graphics swing clip impact phases (forward and side both 0.52 today).
/// </summary>
public static class CombatMotionTimeline
{
    /// <summary>Normalized time along the swing clip (0 = start, 1 = end) at impact.</summary>
    public static float GetImpactPhase01(MeleeSwingType swingType) =>
        swingType == MeleeSwingType.Side
            ? 0.52f
            : 0.52f;

    /// <summary>Authoring hint for default melee active window (seconds); gameplay uses live injury-scaled duration from Graphics.</summary>
    public static AttackTimelineDef GetAuthoringMeleeTimelineHint(MeleeSwingType swingType) =>
        new(WindupSeconds: 0f, ActiveSeconds: 0.25f, RecoverySeconds: 0f,
            ImpactPhaseInActive01: GetImpactPhase01(swingType));
}

/// <summary>
/// Feature flags and tuning for hybrid combat rig rollout.
/// </summary>
public static class CombatMotionSettings
{
    /// <summary>When true and <see cref="PlayerMeleeAttackRequest.SwingTimelinePhase01"/> is set, weapon OBBs use channel rotation around grip.</summary>
    public static bool UseCombatChannelForWeapon { get; set; } = true;
}

/// <summary>
/// Deterministic weapon assembly rotation sample for melee hitboxes, keyed by swing style and normalized clip time.
/// </summary>
public static class CombatPoseSampler
{
    /// <summary>Half of a 90-degree weapon swing arc in radians (matches default visual swing arc).</summary>
    public const float DefaultWeaponArcHalfRadians = (90f * (MathF.PI / 180f)) * 0.5f;

    /// <summary>
    /// Extra rotation (radians) applied around the weapon grip in the XY plane for assembled part OBBs.
    /// Forward uses a linear sweep; side uses a separate envelope aligned with the side swing clip.
    /// </summary>
    public static float SampleWeaponAssemblyRotationDeltaRadians(MeleeSwingType swingType, float phase01)
    {
        var t = phase01;
        if (t < 0f) t = 0f;
        else if (t > 1f) t = 1f;
        return swingType == MeleeSwingType.Forward
            ? SampleForwardWeaponRotationDeltaRadians(t)
            : SampleSideWeaponRotationDeltaRadians(t);
    }

    /// <summary>Linear -halfArc .. +halfArc over the clip (overhead cleave).</summary>
    private static float SampleForwardWeaponRotationDeltaRadians(float t)
    {
        var half = DefaultWeaponArcHalfRadians;
        return -half + 2f * half * t;
    }

    /// <summary>Side horizontal sweep envelope (peak near impact ~0.52).</summary>
    private static float SampleSideWeaponRotationDeltaRadians(float t)
    {
        var half = DefaultWeaponArcHalfRadians * 0.85f;
        if (t < 0.52f)
        {
            var u = t / 0.52f;
            return -half * 0.35f + (half * 0.92f - (-half * 0.35f)) * u;
        }

        {
            var u = (t - 0.52f) / 0.48f;
            return half * 0.92f + (half * 0.08f - half * 0.92f) * u;
        }
    }
}
