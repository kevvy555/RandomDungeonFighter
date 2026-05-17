using System;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

namespace RandomDungeonFighter.GraphicsEngine.Services.Mining;

/// <summary>
/// Mining swing wall-contact helpers shared by handler, animation, and tests.
/// </summary>
internal static class MiningSwingWallStop
{
    public static float GetImpactPhase(AttackId miningAttackId) =>
        miningAttackId == AttackId.MiningOverhead
            ? SwingClipFactory.MiningOverheadImpactPhase
            : SwingClipFactory.MiningAngledImpactPhase;

    /// <summary>
    /// Weapon OBB length scale for per-frame contact: grows with swing progress and never shrinks
    /// below live foreshortening so extended strikes still reach the wall.
    /// </summary>
    public static float ComputeWeaponLengthScaleForSwingContact(
        AttackId miningAttackId,
        float normalizedSwingTime01,
        float liveForeshorteningScale)
    {
        float impactArmPitch = miningAttackId == AttackId.MiningOverhead
            ? SwingClipFactory.MiningOverheadImpactArmPitchRad
            : SwingClipFactory.MiningAngledImpactArmPitchRad;
        float impactPoseScale = MathF.Max(MathF.Cos(MathF.Abs(impactArmPitch)), 0f);
        float impactPhase = MathF.Max(GetImpactPhase(miningAttackId), 0.1f);
        float progressReach = impactPoseScale * Math.Clamp(normalizedSwingTime01 / impactPhase, 0.25f, 1.1f);
        return Math.Clamp(Math.Max(liveForeshorteningScale, progressReach), 0.15f, 1.2f);
    }
}
