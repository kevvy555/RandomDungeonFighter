using System;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Height;

/// <summary>
/// Computes the attacker's vertical strike interval in metres for overlap against defender part extents.
/// </summary>
public static class AttackVerticalRangeCalculator
{
    /// <returns>(minMetres, maxMetres) attack band along vertical axis.</returns>
    public static (float MinMetres, float MaxMetres) ComputeAttackVerticalIntervalMetres(
        CreatureHeightProfile attackerProfile,
        float weaponReachMetres,
        AttackHeightAim aim,
        PostureModifier posture)
    {
        var heightMetres = MathF.Max(0.05f, attackerProfile.BodyMaxMetres - attackerProfile.BodyMinMetres);
        var center = attackerProfile.BodyMinMetres + heightMetres * (0.5f + 0.4f * aim.VerticalAimNormalized);
        var halfRange = MathF.Max(weaponReachMetres, heightMetres * 0.25f) * MathF.Max(0.1f, posture.HeightScale);
        center += posture.HeightLiftMetres;
        return (center - halfRange, center + halfRange);
    }

    public static bool IntervalsOverlap(float aMin, float aMax, float bMin, float bMax) =>
        MathF.Max(aMin, bMin) <= MathF.Min(aMax, bMax) + 1e-5f;
}
