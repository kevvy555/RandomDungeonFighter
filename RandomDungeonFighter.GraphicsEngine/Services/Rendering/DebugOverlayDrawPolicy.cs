using System;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Pure debug-overlay geometry and monster depth filtering extracted from
/// <see cref="DebugOverlayRenderer"/>.
/// </summary>
public static class DebugOverlayDrawPolicy
{
    public static bool TryResolveMonsterRenderDepth(
        CelestialBodyState? digState,
        bool isUndergroundMode,
        float zSlice,
        int segmentSizeTiles,
        out int depthLevel,
        out int renderDungeonIndex)
    {
        int? levelIndex = null;
        int? dungeonIndex = null;

        if (digState?.DungeonLayout is not null)
        {
            var playerAbsZ = (long)System.Math.Round(zSlice * segmentSizeTiles);
            var levelInfo = digState.DungeonLayout.ResolveLevelInfo(playerAbsZ);
            if (levelInfo is null)
            {
                depthLevel = 0;
                renderDungeonIndex = 0;
                return false;
            }

            levelIndex = levelInfo.Value.Index;
            dungeonIndex = levelInfo.Value.DungeonIndex;
        }

        if (DungeonTileDrawPolicy.TryResolveMonsterDrawDepth(
                digState?.DungeonLayout is not null,
                isUndergroundMode,
                levelIndex,
                dungeonIndex,
                out var filter))
        {
            depthLevel = filter.DepthLevel;
            renderDungeonIndex = filter.DungeonIndex;
            return true;
        }

        depthLevel = 0;
        renderDungeonIndex = 0;
        return false;
    }

    public static float ComputeTorsoOutlineFilletRadius(float halfWPx, float halfDPx)
    {
        var minHalf = MathF.Min(halfWPx, halfDPx);
        var maxR = minHalf * 0.45f;
        var r = minHalf * 0.1f;
        var lo = maxR < 1f ? 0f : 1f;
        return MathHelper.Clamp(r, lo, maxR);
    }

    public static Vector2 ComputeRotatedLocalOffset(
        Vector2 centerPx,
        float bodyAngleRad,
        float localX,
        float localY)
    {
        var c = MathF.Cos(bodyAngleRad);
        var s = MathF.Sin(bodyAngleRad);
        return new Vector2(
            centerPx.X + c * localX - s * localY,
            centerPx.Y + s * localX + c * localY);
    }

    public static void ComputeObbAxisAlignedBounds(
        Vector2 centerPx,
        float halfWPx,
        float halfDPx,
        float bodyAngleRad,
        out float minX,
        out float maxX,
        out float minY,
        out float maxY)
    {
        var c = MathF.Cos(bodyAngleRad);
        var s = MathF.Sin(bodyAngleRad);
        Vector2 Rw(float lx, float ly) => new(
            centerPx.X + c * lx - s * ly,
            centerPx.Y + s * lx + c * ly);

        var p0 = Rw(-halfWPx, -halfDPx);
        var p1 = Rw(halfWPx, -halfDPx);
        var p2 = Rw(halfWPx, halfDPx);
        var p3 = Rw(-halfWPx, halfDPx);
        minX = MathF.Min(MathF.Min(p0.X, p1.X), MathF.Min(p2.X, p3.X));
        maxX = MathF.Max(MathF.Max(p0.X, p1.X), MathF.Max(p2.X, p3.X));
        minY = MathF.Min(MathF.Min(p0.Y, p1.Y), MathF.Min(p2.Y, p3.Y));
        maxY = MathF.Max(MathF.Max(p0.Y, p1.Y), MathF.Max(p2.Y, p3.Y));
    }

    public static bool HasDrawableTorsoOutline(float halfWPx, float halfDPx) =>
        halfWPx >= 0.5f && halfDPx >= 0.5f;

    public static bool HasDrawableObbAxisAlignedBounds(float halfWPx, float halfDPx) =>
        HasDrawableTorsoOutline(halfWPx, halfDPx);
}
