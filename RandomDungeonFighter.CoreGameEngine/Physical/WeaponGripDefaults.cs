using System;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Default weapon grip orientation for creatures with hands.
/// Used by <see cref="CreatureEntity"/> when per-hand runtime values are unset or reset.
/// </summary>
public static class WeaponGripDefaults
{
    /// <summary>
    /// In-plane weapon yaw at the hand (radians), added to hand <c>AnimRotation</c>.
    /// Zero keeps the weapon aligned with facing at rest (texture permitting).
    /// </summary>
    public const float DefaultWeaponGripYawRadians = 0f;

    /// <summary>
    /// Hand palm pitch at rest (radians) for top-down foreshortening — palm faces outward from the torso.
    /// Applied to hand visuals only; weapon length foreshortening excludes this offset.
    /// </summary>
    public const float DefaultHandPalmPitchRadians = MathF.PI / 2f;

    /// <summary>
    /// Default in-hand roll/tilt (radians). Renderer and collision derive width scale via <c>cos(tilt)</c>.
    /// </summary>
    public const float DefaultGripTiltRadians = MathF.PI / 4f;

    private const float Epsilon = 1e-6f;

    /// <summary>
    /// Returns the default in-plane grip yaw for a hand side index.
    /// </summary>
    public static float GetSideSignedGripYaw(int handSideIndex) => DefaultWeaponGripYawRadians;

    /// <summary>
    /// True when <paramref name="valueRadians"/> is within epsilon of <paramref name="defaultRadians"/>.
    /// </summary>
    public static bool IsDefaultValue(float valueRadians, float defaultRadians)
        => Math.Abs(valueRadians - defaultRadians) <= Epsilon;
}
