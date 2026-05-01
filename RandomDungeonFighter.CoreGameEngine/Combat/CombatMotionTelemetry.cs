using System;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Lightweight counters for hybrid-to-full-authority migration. No I/O; safe for headless tests.
/// </summary>
public static class CombatMotionTelemetry
{
    public static int WeaponChannelHitboxSamplesApplied { get; set; }

    public static int WeaponChannelHitboxSamplesLegacyPath { get; set; }

    /// <summary>Last absolute delta between channel rotation and zero (reserved for render vs gameplay drift).</summary>
    public static float LastWeaponRotationDeltaRadians { get; set; }

    public static void RecordWeaponChannelSampleApplied(float rotationDeltaRadians)
    {
        WeaponChannelHitboxSamplesApplied++;
        LastWeaponRotationDeltaRadians = MathF.Abs(rotationDeltaRadians);
    }

    public static void RecordWeaponChannelLegacyPath()
    {
        WeaponChannelHitboxSamplesLegacyPath++;
    }
}

/// <summary>
/// Explicit criteria before promoting full Core body authority over all animation (see project specification doc).
/// </summary>
public static class CombatFullAuthorityMigrationCriteria
{
    public const int MinimumAttackFamiliesOnChannels = 3;

    public const float MaxAcceptableHitboxVisualRotationDriftRadians = 0.15f;

    public static bool ReplayDeterminismGatePassed { get; set; }

    public static bool AuthoringWorkflowStable { get; set; }

    public static bool ShouldEnableFullBodyAuthority() =>
        ReplayDeterminismGatePassed
        && AuthoringWorkflowStable;
}
