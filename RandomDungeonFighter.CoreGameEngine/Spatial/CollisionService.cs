using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Result of resolving player-vs-entity collisions after a movement attempt.
/// </summary>
public readonly struct PlayerCollisionResult
{
    /// <summary>Adjusted player X after collision resolution.</summary>
    public float X { get; init; }

    /// <summary>Adjusted player Y after collision resolution.</summary>
    public float Y { get; init; }

    /// <summary>Speed multiplier to apply this frame (1.0 = normal, &lt;1 = slowed by corpse).</summary>
    public float SpeedMultiplier { get; init; }

    /// <summary>Visual scale multiplier for the player sprite (1.0 = normal, &gt;1 = stepping over corpse).</summary>
    public float ScaleMultiplier { get; init; }

    /// <summary>True if the movement was fully blocked (e.g. by a tall corpse stack).</summary>
    public bool Blocked { get; init; }
}

/// <summary>
/// Circle-vs-circle collision resolver for all entity pairs in the dungeon.
/// Handles player↔monster (strength-based push), monster↔monster, player↔corpse
/// (speed bump / blocking), and monster↔corpse interactions.
/// </summary>
public static class CollisionService
{
    /// <summary>Collision radius for corpses (tiles).</summary>
    private const float CorpseCollisionRadius = 0.35f;

    /// <summary>Speed reduction when the player walks over a single corpse (speed bump).</summary>
    private const float CorpseSpeedBump = 0.4f;

    /// <summary>Visual scale increase when the player is on top of a single corpse.</summary>
    private const float CorpsePlayerScaleBoost = 1.15f;

    /// <summary>
    /// Resolves player-vs-monster collisions using strength-based pushing.
    /// If the player is stronger, they push through slowly. If weaker, monsters push the player back.
    /// </summary>
    /// <param name="playerX">Player X position (will be adjusted).</param>
    /// <param name="playerY">Player Y position (will be adjusted).</param>
    /// <param name="playerRadius">Player collision radius.</param>
    /// <param name="playerStrength">Player's Strength stat.</param>
    /// <param name="monsters">Active monsters list.</param>
    /// <param name="playerDepthLevel">Current depth level.</param>
    public static void ResolvePlayerMonsterCollisions(
        ref float playerX, ref float playerY,
        float playerRadius, double playerStrength,
        IReadOnlyList<MonsterInstance> monsters, int playerDepthLevel)
    {
        for (var i = 0; i < monsters.Count; i++)
        {
            var m = monsters[i];
            if (m.State != MonsterState.Alive || m.DepthLevel != playerDepthLevel)
                continue;

            var dx = playerX - m.X;
            var dy = playerY - m.Y;
            var distSq = dx * dx + dy * dy;
            var minDist = playerRadius + m.CollisionRadius;

            if (distSq >= minDist * minDist || distSq < 0.0001f)
                continue;

            var dist = MathF.Sqrt(distSq);
            var overlap = minDist - dist;
            var nx = dx / dist;
            var ny = dy / dist;

            // Strength ratio determines who gets pushed more.
            // ratio > 0.5 = player is stronger (pushes through monster), < 0.5 = monster pushes player.
            var totalStrength = playerStrength + m.Strength;
            var playerRatio = (float)(playerStrength / Math.Max(totalStrength, 1.0));

            // Player push: player gets pushed (1 - ratio) of the overlap,
            // monster gets pushed ratio of the overlap
            var playerPush = overlap * (1f - playerRatio);
            var monsterPush = overlap * playerRatio;

            playerX += nx * playerPush;
            playerY += ny * playerPush;
            m.X -= nx * monsterPush;
            m.Y -= ny * monsterPush;
        }
    }

    /// <summary>
    /// Resolves player-vs-corpse collisions.
    /// Single corpse: speed bump (slowed, player visually scales up).
    /// 2+ stacked corpses: fully blocks player movement.
    /// </summary>
    /// <returns>Collision result with speed/scale multipliers and block status.</returns>
    public static PlayerCollisionResult ResolvePlayerCorpseCollisions(
        float playerX, float playerY, float prevPlayerX, float prevPlayerY,
        float playerRadius,
        IReadOnlyList<CorpseEntity> corpses, int playerDepthLevel,
        Func<int, int, int, int> getCorpseStackHeight)
    {
        var result = new PlayerCollisionResult
        {
            X = playerX,
            Y = playerY,
            SpeedMultiplier = 1f,
            ScaleMultiplier = 1f,
            Blocked = false
        };

        var adjustedX = playerX;
        var adjustedY = playerY;
        var onCorpse = false;

        // Check the player's tile for corpse stack height
        var playerTileX = (int)MathF.Round(playerX);
        var playerTileY = (int)MathF.Round(playerY);
        var stackHeight = getCorpseStackHeight(playerTileX, playerTileY, playerDepthLevel);

        if (stackHeight >= 2)
        {
            // 2+ stacked corpses fully block — revert to previous position
            return new PlayerCollisionResult
            {
                X = prevPlayerX,
                Y = prevPlayerY,
                SpeedMultiplier = 1f,
                ScaleMultiplier = 1f,
                Blocked = true
            };
        }

        // Check circle-vs-circle with individual corpses for single corpse speed bump
        for (var i = 0; i < corpses.Count; i++)
        {
            var c = corpses[i];
            if (!c.IsActive || c.DepthLevel != playerDepthLevel)
                continue;

            var dx = adjustedX - c.X;
            var dy = adjustedY - c.Y;
            var distSq = dx * dx + dy * dy;
            var minDist = playerRadius + c.CollisionRadius;

            if (distSq < minDist * minDist)
            {
                var cTileX = (int)MathF.Round(c.X);
                var cTileY = (int)MathF.Round(c.Y);
                var cStack = getCorpseStackHeight(cTileX, cTileY, playerDepthLevel);

                if (cStack >= 2)
                {
                    // Block: push player out of this corpse stack
                    if (distSq > 0.0001f)
                    {
                        var dist = MathF.Sqrt(distSq);
                        var overlap = minDist - dist;
                        adjustedX += dx / dist * overlap;
                        adjustedY += dy / dist * overlap;
                    }
                }
                else
                {
                    // Single corpse: speed bump — don't block, but slow and scale up
                    onCorpse = true;
                }
            }
        }

        return new PlayerCollisionResult
        {
            X = adjustedX,
            Y = adjustedY,
            SpeedMultiplier = onCorpse ? CorpseSpeedBump : 1f,
            ScaleMultiplier = onCorpse ? CorpsePlayerScaleBoost : 1f,
            Blocked = false
        };
    }

    /// <summary>
    /// Resolves monster-vs-monster collisions. Equal push separation.
    /// </summary>
    public static void ResolveMonsterMonsterCollisions(
        IReadOnlyList<MonsterInstance> monsters, int depthLevel)
    {
        for (var i = 0; i < monsters.Count; i++)
        {
            var a = monsters[i];
            if (a.State != MonsterState.Alive || a.DepthLevel != depthLevel)
                continue;

            for (var j = i + 1; j < monsters.Count; j++)
            {
                var b = monsters[j];
                if (b.State != MonsterState.Alive || b.DepthLevel != depthLevel)
                    continue;

                var dx = a.X - b.X;
                var dy = a.Y - b.Y;
                var distSq = dx * dx + dy * dy;
                var minDist = a.CollisionRadius + b.CollisionRadius;

                if (distSq >= minDist * minDist || distSq < 0.0001f)
                    continue;

                var dist = MathF.Sqrt(distSq);
                var overlap = minDist - dist;
                var nx = dx / dist;
                var ny = dy / dist;

                // Equal push
                var halfOverlap = overlap * 0.5f;
                a.X += nx * halfOverlap;
                a.Y += ny * halfOverlap;
                b.X -= nx * halfOverlap;
                b.Y -= ny * halfOverlap;
            }
        }
    }

    /// <summary>
    /// Resolves monster-vs-corpse collisions. Uses the same logic as player corpse collisions:
    /// single corpse = walk over (slowed), 2+ stacked corpses = block (push away).
    /// </summary>
    public static void ResolveMonsterCorpseCollisions(
        IReadOnlyList<MonsterInstance> monsters,
        IReadOnlyList<CorpseEntity> corpses, int depthLevel,
        Func<int, int, int, int>? getCorpseStackHeight = null)
    {
        for (var i = 0; i < monsters.Count; i++)
        {
            var m = monsters[i];
            if (m.State != MonsterState.Alive || m.DepthLevel != depthLevel)
                continue;

            for (var j = 0; j < corpses.Count; j++)
            {
                var c = corpses[j];
                if (!c.IsActive || c.DepthLevel != depthLevel)
                    continue;

                var dx = m.X - c.X;
                var dy = m.Y - c.Y;
                var distSq = dx * dx + dy * dy;
                var minDist = m.CollisionRadius + c.CollisionRadius;

                if (distSq >= minDist * minDist || distSq < 0.0001f)
                    continue;

                // Same logic as player: single corpse = allow passage, 2+ stack = block
                var cTileX = (int)MathF.Round(c.X);
                var cTileY = (int)MathF.Round(c.Y);
                var stackHeight = getCorpseStackHeight?.Invoke(cTileX, cTileY, depthLevel) ?? c.StackHeight;

                if (stackHeight < 2)
                    continue; // Single corpse: allow passage (walk over)

                var dist = MathF.Sqrt(distSq);
                var overlap = minDist - dist;
                var nx = dx / dist;
                var ny = dy / dist;

                // Push monster away from stacked corpse (corpse is immovable)
                m.X += nx * overlap;
                m.Y += ny * overlap;
            }
        }
    }

    /// <summary>
    /// Resolves monster-vs-player collisions by pushing monsters away from the player.
    /// Called every frame after monster movement to prevent monsters overlapping the player.
    /// Uses the same strength-based ratio as <see cref="ResolvePlayerMonsterCollisions"/>
    /// but only adjusts the monster position (the player is not moved here).
    /// </summary>
    public static void ResolveMonsterPlayerOverlap(
        IReadOnlyList<MonsterInstance> monsters,
        float playerX, float playerY, float playerRadius, double playerStrength,
        int playerDepthLevel)
    {
        for (var i = 0; i < monsters.Count; i++)
        {
            var m = monsters[i];
            if (m.State != MonsterState.Alive || m.DepthLevel != playerDepthLevel)
                continue;

            var dx = m.X - playerX;
            var dy = m.Y - playerY;
            var distSq = dx * dx + dy * dy;
            var minDist = playerRadius + m.CollisionRadius;

            if (distSq >= minDist * minDist || distSq < 0.0001f)
                continue;

            var dist = MathF.Sqrt(distSq);
            var overlap = minDist - dist;
            var nx = dx / dist;
            var ny = dy / dist;

            // Push the monster by its share of the overlap (mirroring the player push logic)
            var totalStrength = playerStrength + m.Strength;
            var playerRatio = (float)(playerStrength / Math.Max(totalStrength, 1.0));
            var monsterPush = overlap * playerRatio;

            m.X += nx * monsterPush;
            m.Y += ny * monsterPush;
        }
    }
}
