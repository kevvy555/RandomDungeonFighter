using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using System;

namespace RandomDungeonFighter.Application.DungeonGen;

/// <summary>
/// Carves staircases that connect two dungeon levels vertically.
/// Stairs descend one Z-level per horizontal step along a single cardinal axis,
/// matching the corridor width they connect from.
/// A <c>width × width</c> landing pad is carved at both the top and bottom Z
/// levels so the full junction footprint is covered with stair tiles.
/// </summary>
public static class StairGenerator
{
    /// <summary>
    /// Carves a straight staircase from <paramref name="upperAbsZ"/> down to
    /// <paramref name="lowerAbsZ"/> at the given (startX, startY) position.
    /// Each Z step gets a horizontal tread of tiles. The stair width matches
    /// the originating corridor.
    /// </summary>
    public static void CarveStaircase(
        SphereRegionShape sphere, int segSize,
        VoxelDigState digState, SegmentAllocation allocation,
        long startX, long startY,
        long upperAbsZ, long lowerAbsZ,
        int width, CardinalDirection direction,
        JunctionType origin = JunctionType.CorridorToStairs)
    {
        var R = sphere.Radius;
        var dZ = upperAbsZ - lowerAbsZ;
        if (dZ <= 0) return;

        var (dirX, dirY) = RoomShapeGenerator.DirectionOffset(direction);
        var halfW = width / 2;

        // Perpendicular offsets
        int perpX, perpY;
        if (dirX != 0) { perpX = 0; perpY = 1; }
        else { perpX = 1; perpY = 0; }

        // Top landing: width × width pad at upperAbsZ, covering the junction footprint
        CarveStairPad(sphere, segSize, digState, allocation,
            startX, startY, upperAbsZ, halfW, direction, origin);

        // Intermediate treads: 1 × width per Z step
        for (var zStep = 1; zStep < dZ; zStep++)
        {
            var absZ = upperAbsZ - zStep;

            var worldZ = absZ / (double)segSize;
            var dzSphere = worldZ - sphere.CenterZ;
            var xyRadiusSq = R * R - dzSphere * dzSphere;
            if (xyRadiusSq <= 0) continue;

            var treadX = startX + (long)(dirX * zStep);
            var treadY = startY + (long)(dirY * zStep);

            for (var w = -halfW; w <= halfW; w++)
            {
                var absX = treadX + perpX * w;
                var absY = treadY + perpY * w;

                var worldX = (absX + 0.5) / segSize;
                var worldY = (absY + 0.5) / segSize;
                var sdx = worldX - sphere.CenterX;
                var sdy = worldY - sphere.CenterY;
                if (sdx * sdx + sdy * sdy > xyRadiusSq) continue;
                if (!allocation.IsTileInAllocatedSegment(absX, absY, absZ, segSize)) continue;

                digState.SetStairs(absX, absY, absZ);
                digState.SetDirection(absX, absY, absZ, (byte)direction);
                digState.SetMarker(absX, absY, absZ, (byte)origin);
            }
        }

        // Bottom landing: width × width pad at lowerAbsZ, centred on the start
        // position so it aligns with the entrance junction on the next level.
        CarveStairPad(sphere, segSize, digState, allocation,
            startX, startY, lowerAbsZ, halfW, direction, origin);
    }

    /// <summary>
    /// Carves a <c>width × width</c> pad of stair tiles at a single Z level,
    /// used for staircase landings that overlap junction footprints.
    /// </summary>
    private static void CarveStairPad(
        SphereRegionShape sphere, int segSize,
        VoxelDigState digState, SegmentAllocation allocation,
        long centerX, long centerY, long absZ,
        int halfW, CardinalDirection direction, JunctionType origin)
    {
        var R = sphere.Radius;
        var worldZ = absZ / (double)segSize;
        var dzSphere = worldZ - sphere.CenterZ;
        var xyRadiusSq = R * R - dzSphere * dzSphere;
        if (xyRadiusSq <= 0) return;

        for (var dy = -halfW; dy <= halfW; dy++)
        for (var dx = -halfW; dx <= halfW; dx++)
        {
            var ax = centerX + dx;
            var ay = centerY + dy;

            var worldX = (ax + 0.5) / segSize;
            var worldY = (ay + 0.5) / segSize;
            var sdx = worldX - sphere.CenterX;
            var sdy = worldY - sphere.CenterY;
            if (sdx * sdx + sdy * sdy > xyRadiusSq) continue;
            if (!allocation.IsTileInAllocatedSegment(ax, ay, absZ, segSize)) continue;

            digState.SetStairs(ax, ay, absZ);
            digState.SetDirection(ax, ay, absZ, (byte)direction);
            digState.SetMarker(ax, ay, absZ, (byte)origin);
        }
    }
}
