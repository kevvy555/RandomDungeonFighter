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
/// The top pad is marked <see cref="JunctionType.CorridorToStairsTop"/> and the
/// bottom pad is marked <see cref="JunctionType.CorridorToStairsBottom"/> so
/// the renderer and navigation code can distinguish them.
/// </summary>
public static class StairGenerator
{
    /// <summary>
    /// Carves a straight staircase from <paramref name="upperAbsZ"/> down to
    /// <paramref name="lowerAbsZ"/> at the given (startX, startY) position.
    /// Each Z step gets a horizontal tread of tiles. The stair width matches
    /// the originating corridor.
    /// Returns the absolute position of the bottom landing pad so the caller
    /// can spawn the next level's entrance at the correct location.
    /// </summary>
    public static (long BottomX, long BottomY) CarveStaircase(
        SphereRegionShape sphere, int segSize,
        CelestialBodyState digState, SegmentAllocation allocation,
        long startX, long startY,
        long upperAbsZ, long lowerAbsZ,
        int width, CardinalDirection direction,
        JunctionType origin = JunctionType.CorridorToStairsTop,
        bool connectPhysicalCells = false)
    {
        var R = sphere.Radius;
        var dZ = upperAbsZ - lowerAbsZ;
        if (dZ <= 0) return (startX, startY);

        var (dirX, dirY) = RoomShapeGenerator.DirectionOffset(direction);
        var halfW = width / 2;

        // Perpendicular offsets
        int perpX, perpY;
        if (dirX != 0) { perpX = 0; perpY = 1; }
        else { perpX = 1; perpY = 0; }

        // Top landing: width × width pad at upperAbsZ, marked as stair-top
        CarveStairPad(sphere, segSize, digState, allocation,
            startX, startY, upperAbsZ, halfW, direction, JunctionType.CorridorToStairsTop);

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
                AssignMaterial(digState, sphere, segSize, absX, absY, absZ);
            }
        }

        // Bottom landing: width × width pad at lowerAbsZ, positioned at the
        // end of the tread sequence so it is adjacent to the last intermediate
        // tread and allows the player to navigate back up the staircase.
        var bottomX = startX + (long)(dirX * dZ);
        var bottomY = startY + (long)(dirY * dZ);
        CarveStairPad(sphere, segSize, digState, allocation,
            bottomX, bottomY, lowerAbsZ, halfW, direction, JunctionType.CorridorToStairsBottom);

        if (connectPhysicalCells)
            ConnectTreads(sphere, segSize, digState, allocation, startX, startY,
                upperAbsZ, lowerAbsZ, halfW, direction, origin);

        return (bottomX, bottomY);
    }

    /// <summary>
    /// Carves a <c>width × width</c> pad of stair tiles at a single Z level,
    /// used for staircase landings that overlap junction footprints.
    /// </summary>
    private static void CarveStairPad(
        SphereRegionShape sphere, int segSize,
        CelestialBodyState digState, SegmentAllocation allocation,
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
            AssignMaterial(digState, sphere, segSize, ax, ay, absZ);
        }
    }

    // A diagonal step is not an opening for a solid 3D character. Carve the
    // cell directly above the next tread, joining both levels through faces.
    private static void ConnectTreads(
        SphereRegionShape sphere, int segSize, CelestialBodyState digState,
        SegmentAllocation allocation, long startX, long startY, long upperZ,
        long lowerZ, int halfWidth, CardinalDirection direction, JunctionType origin)
    {
        var (dx, dy) = RoomShapeGenerator.DirectionOffset(direction);
        for (long step = 1; step <= upperZ - lowerZ; step++)
        {
            var z = upperZ - step;
            for (var w = -halfWidth; w <= halfWidth; w++)
            {
                var x = startX + dx * step + (dx == 0 ? w : 0);
                var y = startY + dy * step + (dy == 0 ? w : 0);
                if (!digState.IsStairs(x, y, z) ||
                    !digState.IsStairs(x - dx, y - dy, z + 1))
                    continue;
                if (!allocation.IsTileInAllocatedSegment(x, y, z + 1, segSize))
                    continue;
                var sx = (x + .5) / segSize - sphere.CenterX;
                var sy = (y + .5) / segSize - sphere.CenterY;
                var sz = (z + 1.5) / segSize - sphere.CenterZ;
                if (sx * sx + sy * sy + sz * sz > sphere.Radius * sphere.Radius)
                    continue;
                // Existing landing annotations take precedence.
                if (digState.IsStairs(x, y, z + 1)) continue;
                digState.SetStairs(x, y, z + 1);
                digState.SetDirection(x, y, z + 1, (byte)direction);
                digState.SetMarker(x, y, z + 1, (byte)origin);
                AssignMaterial(digState, sphere, segSize, x, y, z + 1);
            }
        }
    }

    private static void AssignMaterial(
        CelestialBodyState digState, SphereRegionShape sphere, int segSize,
        long absX, long absY, long absZ)
    {
        var profile = digState.MaterialProfile;
        if (profile is null) return;
        var materialId = MaterialResolver.Resolve(profile, sphere, segSize, absX, absY, absZ);
        digState.SetMaterialId(absX, absY, absZ, materialId);
    }
}
