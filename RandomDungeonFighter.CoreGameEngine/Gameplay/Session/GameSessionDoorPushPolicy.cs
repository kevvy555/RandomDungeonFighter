namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Distance-based door push-to-open math for underground mode.
/// </summary>
public static class GameSessionDoorPushPolicy
{
    public const float SmoothRatePerSecond = 8f;
    public const float RetreatAngleToleranceDegrees = 1f;
    public const float CloseAngleThresholdDegrees = 0.5f;
    public const float ResumeOpeningPushThreshold = 0.05f;

    /// <summary>
    /// Signed distance from player to door face plane (positive = pushing through the doorway).
    /// </summary>
    public static float ComputeSignedPushDistance(
        float playerAbsX,
        float playerAbsY,
        float doorCenterX,
        float doorCenterY,
        float faceNormalX,
        float faceNormalY)
    {
        var dx = playerAbsX - doorCenterX;
        var dy = playerAbsY - doorCenterY;
        return -((float)(dx * faceNormalX + dy * faceNormalY));
    }

    public static float ComputePushDistance(float signedDistance) => MathF.Max(0f, signedDistance);

    public static float SmoothPushAccumulator(float current, float target, float deltaSeconds)
    {
        var smoothRate = SmoothRatePerSecond * deltaSeconds;
        return current + (target - current) * MathF.Min(1f, smoothRate);
    }

    public static bool ShouldDriveDoorOpen(float targetAngle, float currentAngleDegrees)
        => targetAngle >= currentAngleDegrees - RetreatAngleToleranceDegrees;

    public static bool ShouldCloseOnRetreat(float targetAngle, float currentAngleDegrees)
        => !ShouldDriveDoorOpen(targetAngle, currentAngleDegrees)
           && currentAngleDegrees > CloseAngleThresholdDegrees;

    public static bool ShouldResumeOpeningFromClosing(float pushDistance)
        => pushDistance > ResumeOpeningPushThreshold;
}
