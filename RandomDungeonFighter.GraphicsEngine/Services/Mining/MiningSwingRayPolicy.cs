using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.GraphicsEngine.Services.Mining;

/// <summary>
/// Adaptive mining ray fan and voxel trace math extracted from <see cref="Scenes.MiningSwingHandler"/>.
/// </summary>
public static class MiningSwingRayPolicy
{
    public readonly record struct MiningRaySample(
        long AbsX,
        long AbsY,
        float ImpactX,
        float ImpactY,
        int HitCount,
        float Distance);

    private readonly record struct RayVoxelHit(long AbsX, long AbsY, float ImpactX, float ImpactY, float Distance);

    public static int ComputeAdaptiveRayCount(float reachTiles)
    {
        if (reachTiles < 1.4f) return 5;
        if (reachTiles < 2.4f) return 7;
        if (reachTiles < 3.4f) return 9;
        return 11;
    }

    public static float ComputeAdaptiveFanHalfAngleDeg(float reachTiles)
    {
        if (reachTiles < 1.4f) return 10f;
        if (reachTiles < 2.4f) return 14f;
        if (reachTiles < 3.4f) return 18f;
        return 22f;
    }

    public static float ComputeWeaponReachTiles(double totalPartHeightMetres)
    {
        if (totalPartHeightMetres <= 0)
            return 1.5f;

        var tiles = (float)(totalPartHeightMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile);
        return Math.Clamp(tiles, 1.0f, 6.0f);
    }

    public static List<MiningRaySample> SampleMiningContacts(
        float originX,
        float originY,
        Vector2 forward,
        float reachTiles,
        int? rayCountOverride,
        Func<long, long, bool> isBlocking) =>
        SampleMiningContacts(originX, originY, forward, reachTiles, rayCountOverride, isBlocking, rayTraceSink: null);

    public static List<MiningRaySample> SampleMiningContacts(
        float originX,
        float originY,
        Vector2 forward,
        float reachTiles,
        int? rayCountOverride,
        Func<long, long, bool> isBlocking,
        List<MiningRayTrace>? rayTraceSink)
    {
        rayTraceSink?.Clear();
        var dir = forward;
        if (dir.LengthSquared() < 1e-6f)
            dir = new Vector2(0f, -1f);
        else
            dir.Normalize();

        var rayCount = rayCountOverride.GetValueOrDefault(ComputeAdaptiveRayCount(reachTiles));
        rayCount = Math.Max(1, rayCount);
        var fanHalfAngleDeg = ComputeAdaptiveFanHalfAngleDeg(reachTiles);
        var maxDistance = Math.Max(1.0f, reachTiles);
        const float rayStep = 0.08f;
        const float minDistance = 0.28f;

        var byTile = new Dictionary<(long X, long Y), MiningRaySample>();
        for (var i = 0; i < rayCount; i++)
        {
            var t = rayCount == 1 ? 0.5f : i / (float)(rayCount - 1);
            var angleOffset = MathHelper.Lerp(-fanHalfAngleDeg, fanHalfAngleDeg, t) * (MathF.PI / 180f);
            var rayDir = Rotate(dir, angleOffset);
            if (rayDir.LengthSquared() < 1e-6f)
                continue;
            rayDir.Normalize();

            var hit = TraceFirstBlockingVoxel(originX, originY, rayDir, minDistance, maxDistance, rayStep, isBlocking);
            if (!hit.HasValue)
            {
                var missEnd = new Vector2(originX, originY) + rayDir * maxDistance;
                rayTraceSink?.Add(new MiningRayTrace(originX, originY, missEnd.X, missEnd.Y, false, 0, 0));
                continue;
            }

            var h = hit.Value;
            rayTraceSink?.Add(new MiningRayTrace(originX, originY, h.ImpactX, h.ImpactY, true, h.AbsX, h.AbsY));
            var key = (h.AbsX, h.AbsY);
            if (byTile.TryGetValue(key, out var existing))
            {
                byTile[key] = existing with { HitCount = existing.HitCount + 1 };
            }
            else
            {
                byTile[key] = new MiningRaySample(h.AbsX, h.AbsY, h.ImpactX, h.ImpactY, 1, h.Distance);
            }
        }

        var ordered = byTile.Values.ToList();
        ordered.Sort((a, b) =>
        {
            var countCmp = b.HitCount.CompareTo(a.HitCount);
            if (countCmp != 0) return countCmp;
            var distCmp = a.Distance.CompareTo(b.Distance);
            if (distCmp != 0) return distCmp;
            var xCmp = a.AbsX.CompareTo(b.AbsX);
            return xCmp != 0 ? xCmp : a.AbsY.CompareTo(b.AbsY);
        });
        return ordered;
    }

    public static RayVoxelHitResult? TraceFirstBlockingVoxel(
        float originX,
        float originY,
        Vector2 dir,
        float minDistance,
        float maxDistance,
        float rayStep,
        Func<long, long, bool> isBlocking)
    {
        var lastX = long.MinValue;
        var lastY = long.MinValue;
        for (var d = minDistance; d <= maxDistance; d += rayStep)
        {
            var px = originX + dir.X * d;
            var py = originY + dir.Y * d;
            var tileX = (long)Math.Floor(px);
            var tileY = (long)Math.Floor(py);
            if (tileX == lastX && tileY == lastY)
                continue;

            lastX = tileX;
            lastY = tileY;
            if (!isBlocking(tileX, tileY))
                continue;

            return new RayVoxelHitResult(tileX, tileY, px, py, d);
        }

        return null;
    }

    public static Vector2 Rotate(Vector2 v, float radians)
    {
        var c = MathF.Cos(radians);
        var s = MathF.Sin(radians);
        return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    public readonly record struct RayVoxelHitResult(long AbsX, long AbsY, float ImpactX, float ImpactY, float Distance);

    public readonly record struct MiningRayTrace(
        float StartX,
        float StartY,
        float EndX,
        float EndY,
        bool Hit,
        long HitTileX,
        long HitTileY);
}
