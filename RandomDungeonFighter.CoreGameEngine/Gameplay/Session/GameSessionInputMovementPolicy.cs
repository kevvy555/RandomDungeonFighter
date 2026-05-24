using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

/// <summary>
/// Jump direction, duration, and movement speed helpers for <see cref="GameSessionController.Update"/>.
/// </summary>
public static class GameSessionInputMovementPolicy
{
    public static (float DirX, float DirY) ComputeJumpDirection(InputState input, float facingAngle)
    {
        var forwardX = MathF.Sin(facingAngle);
        var forwardY = -MathF.Cos(facingAngle);
        var rightX = MathF.Cos(facingAngle);
        var rightY = MathF.Sin(facingAngle);

        var dirX = 0f;
        var dirY = 0f;
        if (input.Up) { dirX += forwardX; dirY += forwardY; }
        if (input.Down) { dirX -= forwardX; dirY -= forwardY; }
        if (input.StrafeLeft) { dirX -= rightX; dirY -= rightY; }
        if (input.StrafeRight) { dirX += rightX; dirY += rightY; }

        var len = MathF.Sqrt(dirX * dirX + dirY * dirY);
        if (len <= 0f)
            return (0f, 0f);

        return (dirX / len, dirY / len);
    }

    public static float ComputeJumpDuration(
        double playerStrength,
        float jumpBaseDistance,
        float jumpStrengthScale,
        float speedTilesPerSecond,
        float jumpSpeedMultiplier)
    {
        var extraDistance = (float)(playerStrength - 10.0) * jumpStrengthScale;
        var totalDistance = jumpBaseDistance + Math.Max(0f, extraDistance);
        return totalDistance / (speedTilesPerSecond * jumpSpeedMultiplier);
    }

    public static float ComputeStridedSpeed(
        float speedTilesPerSecond,
        float speedMultiplier,
        float bloodSpeedMultiplier,
        float injurySpeedMultiplier,
        float strideSpeedMultiplier,
        bool isMoving)
    {
        var effective = speedTilesPerSecond * speedMultiplier * bloodSpeedMultiplier * injurySpeedMultiplier;
        return isMoving ? effective * strideSpeedMultiplier : 0f;
    }

    public static bool IsMovementInputActive(InputState input) =>
        input.Up || input.Down || input.StrafeLeft || input.StrafeRight;
}
