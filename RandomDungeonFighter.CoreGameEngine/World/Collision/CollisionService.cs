using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Doors;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Collision;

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
/// Torso <b>oriented</b> box (OBB) in tile space for entity–entity (matches creature limb
/// layout + <see cref="ObbCollision2D"/>); conservative circle
/// <see cref="WorldEntity.CollisionRadius"/> is still used for world/door line probes.
/// </summary>
public static class CollisionService
{
    private static float GetCorpseTorsoAngle(MonsterInstance c) =>
        c.DeathState is not null
            ? c.DeathState.FacingAngleAtDeath
            : c.FacingAngle;

    /// <summary>When <paramref name="playerDungeonIndex"/> is &gt;= 0, only entities in that instanced dungeon match the player (mirrors draw filtering by depth + dungeon id).</summary>
    private static bool IsSameInstancedDungeon(int entityDungeonIndex, int playerDungeonIndex) =>
        playerDungeonIndex < 0 || entityDungeonIndex == playerDungeonIndex;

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
    /// <param name="playerHalfW">Player torso OBB half-width in tile space.</param>
    /// <param name="playerHalfD">Player torso OBB half-depth in tile space.</param>
    /// <param name="playerAngleRad">Player facing (radians), same as limb renderer / <c>FacingAngle</c>.</param>
    /// <param name="playerStrength">Player's Strength stat.</param>
    /// <param name="monsters">Active monsters list.</param>
    /// <param name="playerDepthLevel">Current depth level.</param>
    /// <param name="playerDungeonIndex">Instanced dungeon the player is in; when &lt; 0, do not filter by dungeon (surface / no layout).</param>
    public static void ResolvePlayerMonsterCollisions(
        ref float playerX, ref float playerY,
        float playerHalfW, float playerHalfD, float playerAngleRad, double playerStrength,
        IReadOnlyList<MonsterInstance> monsters, int playerDepthLevel, int playerDungeonIndex = -1)
    {
        // One pass over the list = Gauss–Seidel: fixing mob j moves the player, so the pair (player, k)
        // is resolved with a *stale* relative geometry until the next time k is visited. In a tight crowd
        // that order-dependent chain reads as jitter or “spokes”. Repeating a few full sweeps (same idea as
        // ResolveMonsterPlayerOverlap’s inner iterations) damps the oscillation and clears residual overlap.
        const int maxIterations = 3;
        for (var iter = 0; iter < maxIterations; iter++)
        {
            for (var i = 0; i < monsters.Count; i++)
            {
                var m = monsters[i];
                if (m.State != MonsterState.Alive || m.DepthLevel != playerDepthLevel
                    || !IsSameInstancedDungeon(m.DungeonIndex, playerDungeonIndex))
                    continue;

                var (mhw, mhd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(m);
                var totalStrength = playerStrength + m.Strength;
                var playerRatio = (float)(playerStrength / Math.Max(totalStrength, 1.0));
                // Player is A, monster is B: split MTV per strength (same intent as the legacy push).
                var moveShareA = 1f - playerRatio;
                var mx = m.X;
                var my = m.Y;
                ObbCollision2D.ResolveInterpenetrationMtv(
                    ref playerX, ref playerY, playerHalfW, playerHalfD, playerAngleRad,
                    ref mx, ref my, mhw, mhd, m.FacingAngle,
                    moveShareA);
                m.X = mx;
                m.Y = my;
            }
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
        float playerHalfW, float playerHalfD, float playerAngleRad,
        IReadOnlyList<MonsterInstance> deadMonsters, int playerDepthLevel,
        Func<int, int, int, int> getCorpseStackHeight,
        int playerDungeonIndex = -1)
    {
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

        for (var i = 0; i < deadMonsters.Count; i++)
        {
            var c = deadMonsters[i];
            if (!c.IsActive || c.DepthLevel != playerDepthLevel
                || !IsSameInstancedDungeon(c.DungeonIndex, playerDungeonIndex))
                continue;

            var (chw, chd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(c);
            var cAng = GetCorpseTorsoAngle(c);

            if (!ObbCollision2D.Intersects(
                    adjustedX, adjustedY, playerHalfW, playerHalfD, playerAngleRad,
                    c.X, c.Y, chw, chd, cAng))
                continue;

            var cTileX = (int)MathF.Round(c.X);
            var cTileY = (int)MathF.Round(c.Y);
            var cStack = getCorpseStackHeight(cTileX, cTileY, playerDepthLevel);

            if (cStack >= 2)
            {
                if (ObbCollision2D.TryGetMtvToSeparateB(
                        c.X, c.Y, chw, chd, cAng,
                        adjustedX, adjustedY, playerHalfW, playerHalfD, playerAngleRad,
                        out var mpx, out var mpy))
                {
                    adjustedX += mpx;
                    adjustedY += mpy;
                }
            }
            else
            {
                onCorpse = true;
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
        IReadOnlyList<MonsterInstance> monsters, int depthLevel, int playerDungeonIndex = -1)
    {
        for (var i = 0; i < monsters.Count; i++)
        {
            var a = monsters[i];
            if (a.State != MonsterState.Alive || a.DepthLevel != depthLevel
                || !IsSameInstancedDungeon(a.DungeonIndex, playerDungeonIndex))
                continue;

            for (var j = i + 1; j < monsters.Count; j++)
            {
                var b = monsters[j];
                if (b.State != MonsterState.Alive || b.DepthLevel != depthLevel
                    || !IsSameInstancedDungeon(b.DungeonIndex, playerDungeonIndex)
                    || a.DungeonIndex != b.DungeonIndex)
                    continue;

                var (ahw, ahd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(a);
                var (bhw, bhd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(b);
                var ax = a.X;
                var ay = a.Y;
                var bx = b.X;
                var by = b.Y;
                ObbCollision2D.ResolveInterpenetrationMtv(
                    ref ax, ref ay, ahw, ahd, a.FacingAngle,
                    ref bx, ref by, bhw, bhd, b.FacingAngle,
                    0.5f);
                a.X = ax;
                a.Y = ay;
                b.X = bx;
                b.Y = by;
            }
        }
    }

    /// <summary>
    /// Resolves monster-vs-corpse collisions. Uses the same logic as player corpse collisions:
    /// single corpse = walk over (slowed), 2+ stacked corpses = block (push away).
    /// </summary>
    public static void ResolveMonsterCorpseCollisions(
        IReadOnlyList<MonsterInstance> monsters,
        IReadOnlyList<MonsterInstance> deadMonsters, int depthLevel,
        Func<int, int, int, int>? getCorpseStackHeight = null,
        int playerDungeonIndex = -1)
    {
        for (var i = 0; i < monsters.Count; i++)
        {
            var m = monsters[i];
            if (m.State != MonsterState.Alive || m.DepthLevel != depthLevel
                || !IsSameInstancedDungeon(m.DungeonIndex, playerDungeonIndex))
                continue;

            for (var j = 0; j < deadMonsters.Count; j++)
            {
                var c = deadMonsters[j];
                if (!c.IsActive || c.DepthLevel != depthLevel
                    || c.DungeonIndex != m.DungeonIndex)
                    continue;

                // Same logic as player: single corpse = allow passage, 2+ stack = block
                var cTileX = (int)MathF.Round(c.X);
                var cTileY = (int)MathF.Round(c.Y);
                var stackHeight = getCorpseStackHeight?.Invoke(cTileX, cTileY, depthLevel)
                    ?? c.DeathState?.StackHeight ?? 1;

                if (stackHeight < 2)
                    continue; // Single corpse: allow passage (walk over)

                var (mhw, mhd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(m);
                var (chw, chd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(c);
                var cAng = GetCorpseTorsoAngle(c);
                if (!ObbCollision2D.Intersects(
                        m.X, m.Y, mhw, mhd, m.FacingAngle,
                        c.X, c.Y, chw, chd, cAng))
                    continue;

                if (ObbCollision2D.TryGetMtvToSeparateB(
                        c.X, c.Y, chw, chd, cAng,
                        m.X, m.Y, mhw, mhd, m.FacingAngle,
                        out var mvx, out var mvy))
                {
                    m.X += mvx;
                    m.Y += mvy;
                }
            }
        }
    }

    /// <summary>
    /// After monster AI movement, clears torso overlap by moving the <b>monster</b> only (player fixed).
    /// Uses the <b>full</b> MTV so overlap actually ends; strength-based splitting when
    /// <b>both</b> the player and monster can move is handled in
    /// <see cref="ResolvePlayerMonsterCollisions"/>. Scaling the MTV by strength here
    /// left the bodies intersecting every frame, which produced multi-frame “slides”
    /// and looked like a distant invisible shove. Optional extra iterations handle the
    /// per-step MTV clamp in <see cref="ObbCollision2D.TryGetMtvToSeparateB"/>.
    /// </summary>
    public static void ResolveMonsterPlayerOverlap(
        IReadOnlyList<MonsterInstance> monsters,
        float playerX, float playerY, float playerHalfW, float playerHalfD, float playerAngleRad,
        int playerDepthLevel,
        int playerDungeonIndex = -1)
    {
        for (var i = 0; i < monsters.Count; i++)
        {
            var m = monsters[i];
            if (m.State != MonsterState.Alive || m.DepthLevel != playerDepthLevel
                || !IsSameInstancedDungeon(m.DungeonIndex, playerDungeonIndex))
                continue;

            var (mhw, mhd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(m);
            for (var iter = 0; iter < 3; iter++)
            {
                if (!ObbCollision2D.Intersects(
                        playerX, playerY, playerHalfW, playerHalfD, playerAngleRad,
                        m.X, m.Y, mhw, mhd, m.FacingAngle))
                    break;
                if (!ObbCollision2D.TryGetMtvToSeparateB(
                        playerX, playerY, playerHalfW, playerHalfD, playerAngleRad,
                        m.X, m.Y, mhw, mhd, m.FacingAngle,
                        out var mvx, out var mvy))
                    break;
                var mx = m.X;
                var my = m.Y;
                ObbCollision2D.ApplyMtvToBOnly(ref mx, ref my, mvx, mvy, 1f);
                m.X = mx;
                m.Y = my;
            }
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Door panel collision (circle vs line-segment)
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Half-thickness of the door panel in tile units (25% of a tile = 0.125 each side).
    /// </summary>
    public const float DoorPanelHalfThickness = 0.125f;

    /// <summary>
    /// Resolves player-vs-door-panel collisions using circle-vs-line-segment tests.
    /// The door panel is modelled as a thin line segment from the hinge edge outward,
    /// centered on the doorway's depth axis, with a small half-thickness (25% of a tile).
    /// Adjusts <paramref name="playerX"/> and <paramref name="playerY"/> in place,
    /// pushing the player out of any overlapping door panels.
    /// </summary>
    public static void ResolvePlayerDoorPanelCollisions(
        ref float playerX, ref float playerY,
        float playerRadius,
        IReadOnlyCollection<DoorInstance> doors, long absZ)
    {
        // Effective collision distance = player radius + door panel half-thickness
        var effectiveRadius = playerRadius + DoorPanelHalfThickness;

        foreach (var door in doors)
        {
            if (!door.IsAlive || door.AbsZ != absZ)
                continue;
            if (door.State == DoorState.Destroyed)
                continue;

            ComputeDoorSegment(door, out var segAx, out var segAy, out var segBx, out var segBy);

            // Circle-vs-line-segment: find closest point on segment to player
            var ex = segBx - segAx;
            var ey = segBy - segAy;
            var fx = playerX - segAx;
            var fy = playerY - segAy;

            var segLenSq = ex * ex + ey * ey;
            if (segLenSq < 0.0001f)
                continue;

            var t = (fx * ex + fy * ey) / segLenSq;
            t = Math.Clamp(t, 0f, 1f);

            var closestX = segAx + t * ex;
            var closestY = segAy + t * ey;

            var dx = playerX - closestX;
            var dy = playerY - closestY;
            var distSq = dx * dx + dy * dy;

            if (distSq >= effectiveRadius * effectiveRadius || distSq < 0.0001f)
                continue;

            // Player is overlapping the door panel — push out
            var dist = MathF.Sqrt(distSq);
            var overlap = effectiveRadius - dist;
            var nx = dx / dist;
            var ny = dy / dist;

            playerX += nx * overlap;
            playerY += ny * overlap;
        }
    }

    /// <summary>
    /// Resolves monster-vs-door-panel collisions using circle-vs-line-segment tests.
    /// Pushes monsters out of overlapping door panels (same geometry as player collision).
    /// </summary>
    public static void ResolveMonsterDoorPanelCollisions(
        IReadOnlyList<MonsterInstance> monsters,
        IReadOnlyCollection<DoorInstance> doors,
        int depthLevel, long absZ)
    {
        foreach (var door in doors)
        {
            if (!door.IsAlive || door.AbsZ != absZ)
                continue;
            if (door.State == DoorState.Destroyed)
                continue;

            ComputeDoorSegment(door, out var segAx, out var segAy, out var segBx, out var segBy);

            var ex = segBx - segAx;
            var ey = segBy - segAy;
            var segLenSq = ex * ex + ey * ey;
            if (segLenSq < 0.0001f)
                continue;

            for (var i = 0; i < monsters.Count; i++)
            {
                var m = monsters[i];
                if (m.State != MonsterState.Alive || m.DepthLevel != depthLevel)
                    continue;

                var effectiveRadius = m.CollisionRadius + DoorPanelHalfThickness;

                var fx = m.X - segAx;
                var fy = m.Y - segAy;

                var t = (fx * ex + fy * ey) / segLenSq;
                t = Math.Clamp(t, 0f, 1f);

                var closestX = segAx + t * ex;
                var closestY = segAy + t * ey;

                var dx = m.X - closestX;
                var dy = m.Y - closestY;
                var distSq = dx * dx + dy * dy;

                if (distSq >= effectiveRadius * effectiveRadius || distSq < 0.0001f)
                    continue;

                var dist = MathF.Sqrt(distSq);
                var overlap = effectiveRadius - dist;
                var nx = dx / dist;
                var ny = dy / dist;

                m.X += nx * overlap;
                m.Y += ny * overlap;
            }
        }
    }

    /// <summary>
    /// Computes the door panel collision segment endpoints.
    /// The hinge starts at the tile EDGE along the panel axis (so a closed door
    /// covers the full doorway width) and is centered (+0.5) along the doorway
    /// depth axis. This matches how the visual sprite is drawn.
    /// </summary>
    private static void ComputeDoorSegment(
        DoorInstance door,
        out float segAx, out float segAy,
        out float segBx, out float segBy)
    {
        var (hx, hy) = DoorSwingCalculator.GetHingePosition(door);
        var rotation = DoorSwingCalculator.GetRenderRotationRadians(door);
        var dirX = MathF.Cos(rotation);
        var dirY = MathF.Sin(rotation);

        // GetHingePosition returns integer tile indices. We need two offsets:
        //  Depth axis (|fn|=1): (|fn|-fn)*0.5 places the hinge on the room-side edge.
        //  Span axis  (fn=0):  compensate for South/West where the closed panel extends
        //   in the negative direction — the hinge must be at the far tile edge.
        //   closedDir = (-fny, fnx), so spanOffset = (max(0,fny), max(0,-fnx)).
        var (fnx, fny) = DoorSwingCalculator.GetFaceNormal(door.FaceDirection);
        var afnx = MathF.Abs(fnx);
        var afny = MathF.Abs(fny);
        segAx = hx + (afnx - fnx) * 0.5f + MathF.Max(0, fny);
        segAy = hy + (afny - fny) * 0.5f + MathF.Max(0, -fnx);

        // Segment B = tip of door panel, Width tiles from A in the rotation direction
        segBx = segAx + dirX * door.Width;
        segBy = segAy + dirY * door.Width;
    }
}
