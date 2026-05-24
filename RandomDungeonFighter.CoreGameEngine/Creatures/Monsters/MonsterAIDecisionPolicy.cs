using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

/// <summary>
/// Pure, testable AI decision helpers extracted from <see cref="MonsterAI"/>.
/// Movement and attack execution remain in <see cref="MonsterAI.UpdateMovement"/>.
/// </summary>
public static class MonsterAIDecisionPolicy
{
    /// <summary>Stamina ratio (0-1) below which the monster enters CombatRecovery.</summary>
    public const float StaminaLowRatio = 0.10f;

    /// <summary>Stamina ratio (0-1) needed to re-engage after CombatRecovery.</summary>
    public const float StaminaRecoveryRatio = 0.60f;

    /// <summary>
    /// Returns true when current stamina is below the low threshold (10% of max).
    /// </summary>
    public static bool ShouldRetreatForStamina(double staminaCurrent, double staminaMax) =>
        staminaMax > 0 && staminaCurrent < staminaMax * StaminaLowRatio;

    /// <summary>
    /// Returns true when stamina has recovered enough to leave search/recovery (60% of max).
    /// </summary>
    public static bool HasRecoveredStamina(double staminaCurrent, double staminaMax) =>
        staminaMax > 0 && staminaCurrent >= staminaMax * StaminaRecoveryRatio;

    /// <summary>
    /// Returns true when squared distance to the target is within attack range squared.
    /// </summary>
    public static bool IsWithinAttackRange(float attackerX, float attackerY, float targetX, float targetY, float attackRange)
    {
        var dx = targetX - attackerX;
        var dy = targetY - attackerY;
        return dx * dx + dy * dy <= attackRange * attackRange;
    }

    /// <summary>
    /// Returns true when the target lies inside the monster's forward vision cone (before LOS).
    /// </summary>
    public static bool IsWithinVisionCone(
        float monsterX, float monsterY, float facingAngleRad,
        float targetX, float targetY, float range, float arcDegrees)
    {
        var dx = targetX - monsterX;
        var dy = targetY - monsterY;
        if (dx * dx + dy * dy > range * range)
            return false;

        var angleToTarget = MathF.Atan2(dx, -dy);
        var angleDiff = MathF.Abs(NormalizeAngle(angleToTarget - facingAngleRad));
        var halfArc = arcDegrees * 0.5f * (MathF.PI / 180f);
        return angleDiff <= halfArc;
    }

    /// <summary>
    /// Checks if the monster can see the given world position, using distance,
    /// forward-arc cone check, and line-of-sight wall occlusion via the voxel geometry.
    /// </summary>
    public static bool CanSee(MonsterInstance monster, float targetX, float targetY, float range, float arcDegrees,
        VoxelGeometryState geometry, long absZ,
        Func<int, int, bool>? isExtraBlocked = null,
        DoorManager? doors = null)
    {
        if (!IsWithinVisionCone(monster.X, monster.Y, monster.FacingAngle, targetX, targetY, range, arcDegrees))
            return false;

        return !IsLosBlocked(monster.X, monster.Y, targetX, targetY, geometry, absZ, isExtraBlocked, doors);
    }

    /// <summary>
    /// Bresenham LOS check. Returns true if any solid tile (wall), blocking corpse stack, or closed door blocks the line.
    /// </summary>
    public static bool IsLosBlocked(float fromX, float fromY, float toX, float toY,
        VoxelGeometryState geometry, long absZ,
        Func<int, int, bool>? isExtraBlocked = null,
        DoorManager? doors = null)
    {
        var x0 = (int)MathF.Round(fromX);
        var y0 = (int)MathF.Round(fromY);
        var x1 = (int)MathF.Round(toX);
        var y1 = (int)MathF.Round(toY);

        var sdx = Math.Abs(x1 - x0);
        var sdy = Math.Abs(y1 - y0);
        var sx = x0 < x1 ? 1 : -1;
        var sy = y0 < y1 ? 1 : -1;
        var err = sdx - sdy;

        while (true)
        {
            if (x0 == x1 && y0 == y1)
                break;

            var e2 = err * 2;
            var stepX = e2 > -sdy;
            var stepY = e2 < sdx;

            if (stepX && stepY)
            {
                if (IsTileBlocking(x0 + sx, y0, geometry, absZ, isExtraBlocked, doors) ||
                    IsTileBlocking(x0, y0 + sy, geometry, absZ, isExtraBlocked, doors))
                    return true;
            }

            if (stepX) { err -= sdy; x0 += sx; }
            if (stepY) { err += sdx; y0 += sy; }

            if (x0 == x1 && y0 == y1)
                break;

            if (IsTileBlocking(x0, y0, geometry, absZ, isExtraBlocked, doors))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Bresenham door-only LOS check for melee attacks.
    /// </summary>
    public static bool IsDoorBlockingAttack(float fromX, float fromY, float toX, float toY,
        DoorManager doors, long absZ)
    {
        var x0 = (int)MathF.Round(fromX);
        var y0 = (int)MathF.Round(fromY);
        var x1 = (int)MathF.Round(toX);
        var y1 = (int)MathF.Round(toY);

        var sdx = Math.Abs(x1 - x0);
        var sdy = Math.Abs(y1 - y0);
        var sx = x0 < x1 ? 1 : -1;
        var sy = y0 < y1 ? 1 : -1;
        var err = sdx - sdy;

        while (true)
        {
            if (x0 == x1 && y0 == y1) break;

            var e2 = err * 2;
            var stepX = e2 > -sdy;
            var stepY = e2 < sdx;

            if (stepX && stepY)
            {
                if (doors.IsDoorBlockingLos(x0 + sx, y0, absZ) ||
                    doors.IsDoorBlockingLos(x0, y0 + sy, absZ))
                    return true;
            }

            if (stepX) { err -= sdy; x0 += sx; }
            if (stepY) { err += sdx; y0 += sy; }

            if (x0 == x1 && y0 == y1) break;

            if (doors.IsDoorBlockingLos(x0, y0, absZ))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Checks if any ally monster is between this monster and the player (spec 2.15.3).
    /// </summary>
    public static bool IsAllyBlocking(MonsterInstance attacker, float playerX, float playerY,
        IReadOnlyList<MonsterInstance> allMonsters)
    {
        var dx = playerX - attacker.X;
        var dy = playerY - attacker.Y;
        var distToPlayer = MathF.Sqrt(dx * dx + dy * dy);
        if (distToPlayer < 0.01f) return false;

        var dirX = dx / distToPlayer;
        var dirY = dy / distToPlayer;

        for (var i = 0; i < allMonsters.Count; i++)
        {
            var other = allMonsters[i];
            if (ReferenceEquals(other, attacker)) continue;
            if (other.State != MonsterState.Alive) continue;
            if (other.DepthLevel != attacker.DepthLevel) continue;
            if (other.DungeonIndex != attacker.DungeonIndex) continue;

            var ox = other.X - attacker.X;
            var oy = other.Y - attacker.Y;
            var proj = ox * dirX + oy * dirY;

            if (proj < 0.3f || proj > distToPlayer - 0.3f) continue;

            var perpX = ox - proj * dirX;
            var perpY = oy - proj * dirY;
            if (perpX * perpX + perpY * perpY < 0.64f)
                return true;
        }

        return false;
    }

    /// <summary>Instantly faces the monster toward a target position.</summary>
    public static void FaceToward(MonsterInstance monster, float targetX, float targetY)
    {
        var dx = targetX - monster.X;
        var dy = targetY - monster.Y;
        if (dx * dx + dy * dy > 0.01f)
            monster.FacingAngle = MathF.Atan2(dx, -dy);
    }

    public static float NormalizeAngle(float angle)
    {
        while (angle > MathF.PI) angle -= MathF.PI * 2;
        while (angle < -MathF.PI) angle += MathF.PI * 2;
        return angle;
    }

    /// <summary>
    /// Smoothly interpolates the current angle toward a target using shortest-arc rotation.
    /// </summary>
    public static float LerpAngle(float current, float target, float maxDeltaRadians)
    {
        var diff = NormalizeAngle(target - current);
        if (MathF.Abs(diff) <= maxDeltaRadians)
            return target;
        return NormalizeAngle(current + MathF.Sign(diff) * maxDeltaRadians);
    }

    private static bool IsTileBlocking(int x, int y,
        VoxelGeometryState geometry, long absZ,
        Func<int, int, bool>? isExtraBlocked,
        DoorManager? doors)
    {
        if (!geometry.IsDug(x, y, absZ))
            return true;
        if (isExtraBlocked is not null && isExtraBlocked(x, y))
            return true;
        if (doors is not null && doors.IsDoorBlockingLos(x, y, absZ))
            return true;
        return false;
    }
}
