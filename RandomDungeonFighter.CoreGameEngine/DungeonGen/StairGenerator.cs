using RandomDungeonFighter.CoreGameEngine.Spatial;
using System;

namespace RandomDungeonFighter.Application.DungeonGen;

/// <summary>
/// Carves staircases that connect two dungeon levels vertically.
/// Stairs descend one Z-level per horizontal step along a single cardinal axis,
/// matching the corridor width they connect from.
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
        int width, CardinalDirection direction)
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

        for (var zStep = 0; zStep < dZ; zStep++)
        {
            var absZ = upperAbsZ - zStep;

            var worldZ = absZ / (double)segSize;
            var dzSphere = worldZ - sphere.CenterZ;
            var xyRadiusSq = R * R - dzSphere * dzSphere;
            if (xyRadiusSq <= 0) continue;

            // Each Z step gets one horizontal tile position along the direction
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
            }
        }
    }
}
