using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using System;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;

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
    /// Carves a straight staircase between <paramref name="upperAbsZ"/> and
    /// <paramref name="lowerAbsZ"/> at the given (startX, startY) position.
    /// Each Z step gets a horizontal tread of tiles. The stair width matches
    /// the originating corridor.
    /// <para>
    /// When <paramref name="ascend"/> is <c>false</c> (default, descending): the entry
    /// landing is placed at <c>upperAbsZ</c> at <c>(startX, startY)</c> and the exit
    /// landing at <c>lowerAbsZ</c> at <c>(startX + dZ*dir, ...)</c>.  Use this when the
    /// current level is the upper level (dungeon grows downward).
    /// </para>
    /// <para>
    /// When <paramref name="ascend"/> is <c>true</c> (ascending): the entry landing is
    /// placed at <c>lowerAbsZ</c> at <c>(startX, startY)</c> — adjacent to the corridor
    /// on the lower level — and the exit landing at <c>upperAbsZ</c> at
    /// <c>(startX + dZ*dir, ...)</c>.  Use this when the current level is the lower
    /// level (dungeon grows upward).
    /// </para>
    /// Returns the absolute XY position of the far landing pad so the caller can
    /// spawn the next level's entrance at the correct location.
    /// </summary>
    public static (long BottomX, long BottomY) CarveStaircase(
        SphereRegionShape sphere, int segSize,
        CelestialBodyState digState, SegmentAllocation allocation,
        long startX, long startY,
        long upperAbsZ, long lowerAbsZ,
        int width, CardinalDirection direction,
        JunctionType origin = JunctionType.CorridorToStairsTop,
        bool ascend = false)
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

        if (!ascend)
        {
            // Descending layout (default): entry at upperAbsZ, exit at lowerAbsZ.
            // Top landing at (startX, startY, upperAbsZ); bottom landing dZ steps forward.
            CarveStairPad(sphere, segSize, digState, allocation,
                startX, startY, upperAbsZ, halfW, direction, JunctionType.CorridorToStairsTop);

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

            var bottomX = startX + (long)(dirX * dZ);
            var bottomY = startY + (long)(dirY * dZ);
            CarveStairPad(sphere, segSize, digState, allocation,
                bottomX, bottomY, lowerAbsZ, halfW, direction, JunctionType.CorridorToStairsBottom);

            return (bottomX, bottomY);
        }
        else
        {
            // Ascending layout: entry at lowerAbsZ at (startX, startY), adjacent to the
            // current level's corridor; exit at upperAbsZ dZ steps forward.
            // Used when the current dungeon level is the lower level (zDirection = +1).
            CarveStairPad(sphere, segSize, digState, allocation,
                startX, startY, lowerAbsZ, halfW, direction, JunctionType.CorridorToStairsBottom);

            for (var zStep = 1; zStep < dZ; zStep++)
            {
                var absZ = lowerAbsZ + zStep;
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

            var topX = startX + (long)(dirX * dZ);
            var topY = startY + (long)(dirY * dZ);
            CarveStairPad(sphere, segSize, digState, allocation,
                topX, topY, upperAbsZ, halfW, direction, JunctionType.CorridorToStairsTop);

            return (topX, topY);
        }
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
