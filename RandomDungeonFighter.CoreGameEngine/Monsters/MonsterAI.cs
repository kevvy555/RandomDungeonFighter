using System;
using RandomDungeonFighter.CoreGameEngine.Pathfinding;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>
/// Per-tick AI brain for a single <see cref="MonsterInstance"/>.
/// Handles vision checks, behavior transitions, pathfinding requests,
/// movement along paths, and attack decision-making.
/// </summary>
public static class MonsterAI
{
    /// <summary>Seconds between path recalculations while chasing.</summary>
    private const float RepathInterval = 0.5f;

    /// <summary>Squared distance threshold to consider the monster "at" a waypoint.</summary>
    private const float WaypointReachedSq = 0.15f * 0.15f;

    /// <summary>Seconds the monster will investigate the last known position before going idle.</summary>
    private const float InvestigateTimeout = 4f;

    /// <summary>Seconds a dormant or idle monster waits between random wander decisions.</summary>
    private const float WanderInterval = 3f;

    /// <summary>
    /// Updates one monster for the current frame. Call once per active monster per tick.
    /// </summary>
    /// <param name="monster">The monster to update.</param>
    /// <param name="playerX">Player world X position.</param>
    /// <param name="playerY">Player world Y position.</param>
    /// <param name="playerDepthLevel">Player's current depth level.</param>
    /// <param name="deltaTime">Frame delta time in seconds.</param>
    /// <param name="geometry">Voxel geometry for pathfinding walkability.</param>
    /// <param name="absZ">Absolute Z coordinate of the monster's depth level.</param>
    /// <param name="repathTimer">Caller-managed repath cooldown (reset to 0 when path is refreshed).</param>
    /// <param name="wanderTimer">Caller-managed wander cooldown for idle behavior.</param>
    /// <param name="rng">Shared RNG for wander direction randomness.</param>
    /// <returns>True if the monster is in melee range and ready to attack this tick.</returns>
    public static bool Update(
        MonsterInstance monster,
        float playerX, float playerY, int playerDepthLevel,
        float deltaTime,
        VoxelGeometryState geometry, long absZ,
        ref float repathTimer, ref float wanderTimer,
        Random rng)
    {
        if (monster.State != MonsterState.Alive)
            return false;

        var config = monster.Config;
        if (config is null)
            return false;

        // ── Simulation tier gate ────────────────────────────────────
        if (monster.Tier == SimulationTier.Dormant)
        {
            // Dormant monsters do nothing except check if they should wake up
            return false;
        }

        // ── Cooldown ticking ────────────────────────────────────────
        if (monster.AttackCooldownRemaining > 0)
            monster.AttackCooldownRemaining -= deltaTime;

        // ── Health regen ────────────────────────────────────────────
        if (monster.HealthRegenPerSecond > 0 && monster.Health < monster.MaxHealth)
        {
            monster.Health = Math.Min(monster.MaxHealth,
                monster.Health + monster.HealthRegenPerSecond * deltaTime);
        }

        // ── Vision check ────────────────────────────────────────────
        var canSeePlayer = false;
        if (monster.DepthLevel == playerDepthLevel)
        {
            canSeePlayer = CanSee(monster, playerX, playerY, monster.VisionRange, monster.VisionArcDegrees,
                geometry, absZ);
        }

        // ── Behavior transitions ────────────────────────────────────
        switch (monster.Behavior)
        {
            case AiBehavior.Idle:
                if (canSeePlayer)
                {
                    monster.Behavior = AiBehavior.Aggressive;
                    monster.LastKnownTargetPos = (playerX, playerY);
                    repathTimer = 0; // Force immediate path
                }
                else
                {
                    // Wander randomly
                    wanderTimer -= deltaTime;
                    if (wanderTimer <= 0)
                    {
                        wanderTimer = WanderInterval + (float)(rng.NextDouble() * 2.0);
                        TryRandomWander(monster, geometry, absZ, rng);
                    }
                }
                break;

            case AiBehavior.Aggressive:
                if (canSeePlayer)
                {
                    monster.LastKnownTargetPos = (playerX, playerY);
                }
                else
                {
                    // Lost sight — switch to investigating last known position
                    monster.Behavior = AiBehavior.Investigating;
                    wanderTimer = InvestigateTimeout;
                }
                break;

            case AiBehavior.Investigating:
                if (canSeePlayer)
                {
                    monster.Behavior = AiBehavior.Aggressive;
                    monster.LastKnownTargetPos = (playerX, playerY);
                    repathTimer = 0;
                }
                else
                {
                    wanderTimer -= deltaTime;
                    if (wanderTimer <= 0)
                    {
                        monster.Behavior = AiBehavior.Idle;
                        monster.CurrentPath = null;
                    }
                }
                break;

            case AiBehavior.Fleeing:
                // Fleeing not implemented in Phase 1 — fall back to idle
                monster.Behavior = AiBehavior.Idle;
                break;
        }

        // ── Pathfinding (Aggressive / Investigating) ────────────────
            if (monster.Behavior is AiBehavior.Aggressive or AiBehavior.Investigating)
            {
                repathTimer -= deltaTime;
                if (repathTimer <= 0 && monster.LastKnownTargetPos is { } target)
                {
                    repathTimer = RepathInterval;
                    var path = AStarPathfinder.FindPath(
                        geometry,
                        (int)MathF.Round(monster.X), (int)MathF.Round(monster.Y),
                        (int)MathF.Round(target.X), (int)MathF.Round(target.Y),
                        absZ);
                    monster.CurrentPath = path;
                    // Skip the starting tile (the monster is already there) so
                    // the first move is directly toward the second waypoint.
                    monster.PathIndex = (path is not null && path.Length > 1) ? 1 : 0;
                }
            }

        // ── Movement along path ─────────────────────────────────────
        var wantsToAttack = false;
        if (monster.CurrentPath is { } activePath && monster.PathIndex < activePath.Length)
        {
            var wp = activePath[monster.PathIndex];
            var dx = wp.X - monster.X;
            var dy = wp.Y - monster.Y;
            var distSq = dx * dx + dy * dy;

            if (distSq < WaypointReachedSq)
            {
                monster.PathIndex++;
            }
            else
            {
                // Face the waypoint (0 = up, increases clockwise — matches CharacterBodyRenderer)
                monster.FacingAngle = MathF.Atan2(dx, -dy);

                // Move towards waypoint
                var speed = config.SpeedTilesPerSecond * deltaTime;

                // Reduced tier moves at half speed
                if (monster.Tier == SimulationTier.Reduced)
                    speed *= 0.5f;

                var dist = MathF.Sqrt(distSq);
                if (speed >= dist)
                {
                    monster.X = wp.X;
                    monster.Y = wp.Y;
                    monster.PathIndex++;
                }
                else
                {
                    monster.X += dx / dist * speed;
                    monster.Y += dy / dist * speed;
                }
            }
        }

        // ── Attack check (Aggressive only) ──────────────────────────
        if (monster.Behavior == AiBehavior.Aggressive && monster.DepthLevel == playerDepthLevel)
        {
            var adx = playerX - monster.X;
            var ady = playerY - monster.Y;
            var attackDistSq = adx * adx + ady * ady;

            if (attackDistSq <= config.AttackRange * config.AttackRange &&
                monster.AttackCooldownRemaining <= 0)
            {
                // Face the player for attack (0 = up, increases clockwise)
                monster.FacingAngle = MathF.Atan2(adx, -ady);
                monster.AttackCooldownRemaining = config.AttackCooldown;
                wantsToAttack = true;
            }
        }

        return wantsToAttack;
    }

    /// <summary>
    /// Checks if the monster can see the given world position, using distance,
    /// forward-arc cone check, and line-of-sight wall occlusion via the voxel geometry.
    /// </summary>
    private static bool CanSee(MonsterInstance monster, float targetX, float targetY, float range, float arcDegrees,
        VoxelGeometryState geometry, long absZ)
    {
        var dx = targetX - monster.X;
        var dy = targetY - monster.Y;
        var distSq = dx * dx + dy * dy;

        if (distSq > range * range)
            return false;

        // Cone check — angle between facing direction and direction to target (0 = up, CW)
        var angleToTarget = MathF.Atan2(dx, -dy);
        var angleDiff = MathF.Abs(NormalizeAngle(angleToTarget - monster.FacingAngle));
        var halfArc = arcDegrees * 0.5f * (MathF.PI / 180f);

        if (angleDiff > halfArc)
            return false;

        // Wall occlusion — Bresenham line from monster tile to target tile.
        // Every tile along the line must be dug (open); any solid tile blocks LOS.
        var x0 = (int)MathF.Round(monster.X);
        var y0 = (int)MathF.Round(monster.Y);
        var x1 = (int)MathF.Round(targetX);
        var y1 = (int)MathF.Round(targetY);

        var sdx = Math.Abs(x1 - x0);
        var sdy = Math.Abs(y1 - y0);
        var sx = x0 < x1 ? 1 : -1;
        var sy = y0 < y1 ? 1 : -1;
        var err = sdx - sdy;

        while (true)
        {
            // Skip the starting tile (monster stands there, always "visible")
            if (x0 == x1 && y0 == y1)
                break;

            // Advance one step
            var e2 = err * 2;
            if (e2 > -sdy) { err -= sdy; x0 += sx; }
            if (e2 < sdx) { err += sdx; y0 += sy; }

            // Reached the target — no wall blocked
            if (x0 == x1 && y0 == y1)
                break;

            // Check if this intermediate tile is a wall (not dug)
            if (!geometry.IsDug(x0, y0, absZ))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Normalizes an angle to the range [-π, π].
    /// </summary>
    private static float NormalizeAngle(float angle)
    {
        while (angle > MathF.PI) angle -= MathF.PI * 2;
        while (angle < -MathF.PI) angle += MathF.PI * 2;
        return angle;
    }

    /// <summary>
    /// Picks a random adjacent dug tile and sets a short 1-step path so the monster
    /// wanders a bit while idle.
    /// </summary>
    private static void TryRandomWander(MonsterInstance monster, VoxelGeometryState geometry, long absZ, Random rng)
    {
        var cx = (int)MathF.Round(monster.X);
        var cy = (int)MathF.Round(monster.Y);

        // Collect walkable neighbors
        Span<(int X, int Y)> candidates = stackalloc (int, int)[4];
        var count = 0;
        if (geometry.IsDug(cx + 1, cy, absZ)) candidates[count++] = (cx + 1, cy);
        if (geometry.IsDug(cx - 1, cy, absZ)) candidates[count++] = (cx - 1, cy);
        if (geometry.IsDug(cx, cy + 1, absZ)) candidates[count++] = (cx, cy + 1);
        if (geometry.IsDug(cx, cy - 1, absZ)) candidates[count++] = (cx, cy - 1);

        if (count == 0) return;

        var pick = candidates[rng.Next(count)];
        monster.CurrentPath = [(cx, cy), (pick.X, pick.Y)];
        monster.PathIndex = 1; // Skip starting tile — monster is already there
    }
}
