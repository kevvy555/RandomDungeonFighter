using System;
using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Walk-cycle phase math extracted from <see cref="CharacterBodyRenderer.Update"/>.
/// </summary>
public static class CharacterWalkCyclePolicy
{
    public const float DefaultWalkCycleSpeed = 10f;

    public static float AdvanceWalkCyclePhase(
        float currentPhase,
        float deltaTime,
        bool isMoving,
        float walkCycleSpeed = DefaultWalkCycleSpeed)
    {
        if (isMoving)
        {
            var next = currentPhase + walkCycleSpeed * deltaTime;
            return next > MathHelper.TwoPi ? next - MathHelper.TwoPi : next;
        }

        if (currentPhase == 0f)
            return 0f;

        var returning = currentPhase + walkCycleSpeed * deltaTime;
        return returning > MathHelper.TwoPi ? 0f : returning;
    }

    public static float ComputeJumpBodyScale(float jumpProgress)
    {
        if (jumpProgress <= 0f || jumpProgress >= 1f)
            return 1f;
        return 1f + 0.3f * MathF.Sin(MathF.PI * jumpProgress);
    }

    public static Rectangle ComputeFallbackBodyRect(Vector2 centre, float bodySize) =>
        new(
            (int)(centre.X - bodySize * 0.5f),
            (int)(centre.Y - bodySize * 0.5f),
            (int)bodySize,
            (int)bodySize);
}
