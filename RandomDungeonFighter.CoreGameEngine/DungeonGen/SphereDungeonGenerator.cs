using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.Application.DungeonGen;

/// <summary>
/// Generates dungeon structures inside celestial body spheres using a queue-based
/// growth algorithm. Pre-populates a <see cref="VoxelDigState"/> with rooms, corridors,
/// doors, junctions, staircases, and surface entries.
/// The underground rendering pipeline (<c>ApplyZSliceToMap</c>) then displays
/// these pre-carved structures automatically.
/// </summary>
public static class SphereDungeonGenerator
{
    public readonly record struct GenerationResult(VoxelDigState DigState, SphereDungeonLayout Layout);

    private const int BoundaryMargin = 4;
    private const int MinLevelSpacing = 6;

    public static GenerationResult Generate(
        SphereRegionShape sphere,
        SessionConfig config,
        int segSize,
        int seed)
    {
        var rng = new Random(config.DungeonSeed != 0 ? config.DungeonSeed : seed);
        var digState = new VoxelDigState();
        var layout = new SphereDungeonLayout();
        var R = sphere.Radius;

        // Segment allocation — determine which segments are eligible for dungeon content
        var allocation = SegmentAllocation.Compute(sphere, config, segSize, rng);
        foreach (var seg in allocation.AllocatedSegments)
            layout.AllocatedSegments.Add(seg);

        // Compute the allowed Z-slice range (absolute tile coordinates)
        var sphereMinAbsZ = (long)Math.Ceiling((sphere.CenterZ - R) * segSize);
        var sphereMaxAbsZ = (long)Math.Floor((sphere.CenterZ + R) * segSize);
        var minAbsZ = config.MinLevel != 0 ? Math.Max(config.MinLevel, sphereMinAbsZ) : sphereMinAbsZ;
        var maxAbsZ = config.MaxLevel != 0 ? Math.Min(config.MaxLevel, sphereMaxAbsZ) : sphereMaxAbsZ;

        if (maxAbsZ <= minAbsZ)
            return new GenerationResult(digState, layout);

        // Determine dungeon count
        var dungeonCount = rng.Next(
            Math.Max(1, config.MinDungeonCount),
            Math.Max(2, config.MaxDungeonCount + 1));

        for (var di = 0; di < dungeonCount; di++)
        {
            // Per-dungeon level count
            var dungeonLevelCount = rng.Next(
                Math.Max(1, config.MinDungeonLevels),
                Math.Max(2, config.MaxDungeonLevels + 1));

            // Allocate levels for this dungeon within the allowed Z range
            var levels = AllocateLevelsForDungeon(
                sphere, segSize, minAbsZ, maxAbsZ, dungeonLevelCount, allocation, di);

            if (levels.Count == 0)
                continue;

            layout.Levels.AddRange(levels);

            var centerAbsX = (long)Math.Floor(sphere.CenterX * segSize);
            var centerAbsY = (long)Math.Floor(sphere.CenterY * segSize);
            var totalRooms = 0;

            // Generate each level using queue-based algorithm
            for (var li = 0; li < levels.Count; li++)
            {
                var level = levels[li];
                var canGenerateStairs = li < levels.Count - 1;

                // Determine entrance position for this level
                long entranceX = centerAbsX, entranceY = centerAbsY;
                var entranceDir = CardinalDirection.South;

                var levelGen = new DungeonLevelGenerator(
                    sphere, config, segSize, rng, digState, layout, allocation,
                    level, di, canGenerateStairs);

                levelGen.Generate(entranceX, entranceY, entranceDir);

                // Carve staircases to next level
                if (canGenerateStairs && li + 1 < levels.Count)
                {
                    var nextLevel = levels[li + 1];
                    foreach (var stairInfo in levelGen.StairsOut)
                    {
                        StairGenerator.CarveStaircase(
                            sphere, segSize, digState, allocation,
                            stairInfo.StartAbsX, stairInfo.StartAbsY,
                            nextLevel.AbsZ, level.AbsZ,
                            stairInfo.Width, stairInfo.Direction);
                            }

                            // If no stairs were generated but there's a next level, force one
                            if (levelGen.StairsOut.Count == 0)
                            {
                                StairGenerator.CarveStaircase(
                                    sphere, segSize, digState, allocation,
                                    centerAbsX, centerAbsY,
                                    nextLevel.AbsZ, level.AbsZ,
                                    Math.Max(1, config.MinCorridorWidth),
                                    CardinalDirection.South);
                            }
                        }

                totalRooms += layout.Rooms.Count(r => r.LevelIndex == level.Index && r.DungeonIndex == di);
            }

            // Surface entries (staircase from surface + surface grid overlay)
            CarveSurfaceEntries(sphere, config, segSize, rng, digState, levels, layout, allocation, di);

            layout.Dungeons.Add(new SphereDungeonLayout.DungeonInfo(di, levels.Count, totalRooms));
        }

        layout.TotalVoxelsDug = digState.DugCount;
        return new GenerationResult(digState, layout);
    }

    // ──────────────────────────────────────────────────────────────
    //  Level allocation (per-dungeon) — preserved from original
    // ──────────────────────────────────────────────────────────────

    private static List<SphereDungeonLayout.LevelInfo> AllocateLevelsForDungeon(
        SphereRegionShape sphere, int segSize,
        long minAbsZ, long maxAbsZ, int levelCount,
        SegmentAllocation allocation, int dungeonIndex)
    {
        var levels = new List<SphereDungeonLayout.LevelInfo>(levelCount);

        var availableRange = maxAbsZ - minAbsZ;
        if (availableRange < 1) return levels;

        var effectiveLevelCount = Math.Min(levelCount, Math.Max(1, (int)(availableRange / MinLevelSpacing)));

        var spacing = availableRange / (double)(effectiveLevelCount + 1);

        for (var i = 0; i < effectiveLevelCount; i++)
        {
            var absZ = minAbsZ + (long)Math.Round(spacing * (i + 1));
            var worldZ = absZ / (double)segSize;
            var dz = worldZ - sphere.CenterZ;
            var xyRadiusSq = sphere.Radius * sphere.Radius - dz * dz;
            if (xyRadiusSq <= 0) continue;

            var xyRadiusTiles = Math.Sqrt(xyRadiusSq) * segSize;
            if (xyRadiusTiles < BoundaryMargin + 4) continue;

            // Verify that at least one allocated segment covers this Z
            var segZ = (long)Math.Floor(worldZ);
            var hasAllocatedSegment = false;
            var bbox = sphere.BoundingBox;
            for (var sy = bbox.Min.SegY; sy <= bbox.Max.SegY && !hasAllocatedSegment; sy++)
            for (var sx = bbox.Min.SegX; sx <= bbox.Max.SegX && !hasAllocatedSegment; sx++)
            {
                if (allocation.IsSegmentAllocated(new SegmentAddress(sx, sy, segZ)))
                    hasAllocatedSegment = true;
            }

            if (!hasAllocatedSegment) continue;

            levels.Add(new SphereDungeonLayout.LevelInfo(levels.Count, absZ, worldZ, xyRadiusTiles, dungeonIndex));
        }

        return levels;
    }

    // ──────────────────────────────────────────────────────────────
    //  Surface entries
    // ──────────────────────────────────────────────────────────────

    private static void CarveSurfaceEntries(
        SphereRegionShape sphere, SessionConfig config, int segSize,
        Random rng, VoxelDigState digState,
        List<SphereDungeonLayout.LevelInfo> levels,
        SphereDungeonLayout layout,
        SegmentAllocation allocation, int dungeonIndex)
    {
        if (levels.Count == 0) return;

        var R = sphere.Radius;
        var tileUnit = 1.0 / segSize;
        var angStep = tileUnit / R;

        const double entryNx = 1.0;
        const double entryNy = 0.0;
        const double entryNz = 0.0;
        var surfaceX = sphere.CenterX + R * entryNx;
        var surfaceY = sphere.CenterY + R * entryNy;
        var surfaceZ = sphere.CenterZ + R * entryNz;

        // Find the level closest to the surface point
        var closestLevelIdx = 0;
        var closestZDist = double.MaxValue;
        for (var li = 0; li < levels.Count; li++)
        {
            var zDist = Math.Abs(levels[li].WorldZ - surfaceZ);
            if (zDist < closestZDist)
            {
                closestZDist = zDist;
                closestLevelIdx = li;
            }
        }

        var bestLevel = levels[closestLevelIdx];

        // Find the room on that level closest to the surface direction
        var bestRoomCenterX = (long)Math.Floor(sphere.CenterX * segSize);
        var bestRoomCenterY = (long)Math.Floor(sphere.CenterY * segSize);
        var bestDot = double.MinValue;
        var found = false;

        foreach (var room in layout.Rooms)
        {
            if (room.LevelIndex != bestLevel.Index || room.DungeonIndex != dungeonIndex)
                continue;

            var wx = (room.CenterAbsX + 0.5) / segSize;
            var wy = (room.CenterAbsY + 0.5) / segSize;
            var dx = wx - sphere.CenterX;
            var dy = wy - sphere.CenterY;
            var dz = bestLevel.WorldZ - sphere.CenterZ;
            var dist = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (dist < 1e-10) continue;
            var dot = (dx * entryNx + dy * entryNy + dz * entryNz) / dist;
            if (dot > bestDot)
            {
                bestDot = dot;
                bestRoomCenterX = room.CenterAbsX;
                bestRoomCenterY = room.CenterAbsY;
                found = true;
            }
        }

        if (!found)
        {
            // No rooms found on this level — use sphere center
            bestRoomCenterX = (long)Math.Floor(sphere.CenterX * segSize);
            bestRoomCenterY = (long)Math.Floor(sphere.CenterY * segSize);
        }

        var theta = Math.PI / 2.0;
        var phi = 0.0;
        var gridPhiCenter = (long)Math.Floor(phi / angStep);
        var gridThetaCenter = (long)Math.Floor(theta / angStep);

        // Carve surface voxels
        for (var gdy = 0; gdy <= 1; gdy++)
        for (var gdx = 0; gdx <= 1; gdx++)
        {
            var gPhi = gridPhiCenter + gdx;
            var gTheta = gridThetaCenter + gdy;

            var tilePhi = (gPhi + 0.5) * angStep;
            var tileTheta = (gTheta + 0.5) * angStep;
            var sinTT = Math.Sin(tileTheta);
            var sx = sinTT * Math.Cos(tilePhi);
            var sy = sinTT * Math.Sin(tilePhi);
            var sz = Math.Cos(tileTheta);

            var voxWorldX = sphere.CenterX + R * sx - sx * tileUnit;
            var voxWorldY = sphere.CenterY + R * sy - sy * tileUnit;
            var voxWorldZ = sphere.CenterZ + R * sz - sz * tileUnit;

            var segX = (long)Math.Floor(voxWorldX);
            var segY = (long)Math.Floor(voxWorldY);
            var tileX = (int)((voxWorldX - segX) * segSize);
            var tileY = (int)((voxWorldY - segY) * segSize);
            var absX = segX * segSize + tileX;
            var absY = segY * segSize + tileY;
            var absZ = (long)Math.Round(voxWorldZ * segSize);

            digState.SetSurfaceDug(gPhi, gTheta, absX, absY, absZ);
        }

        // Carve staircase from surface to the nearest room on the closest level
        var surfaceAbsX = (long)Math.Floor(surfaceX * segSize);
        var surfaceAbsY = (long)Math.Floor(surfaceY * segSize);
        var surfaceAbsZ = (long)Math.Round(surfaceZ * segSize);
        var roomAbsZ = bestLevel.AbsZ;

        long entryUpperZ, entryLowerZ;
        long upperStartX, upperStartY;
        if (surfaceAbsZ >= roomAbsZ)
        {
            entryUpperZ = surfaceAbsZ;
            entryLowerZ = roomAbsZ;
            upperStartX = surfaceAbsX;
            upperStartY = surfaceAbsY;
        }
        else
        {
            entryUpperZ = roomAbsZ;
            entryLowerZ = surfaceAbsZ;
            upperStartX = bestRoomCenterX;
            upperStartY = bestRoomCenterY;
        }

        var entryDZ = entryUpperZ - entryLowerZ;
        if (entryDZ > 0)
        {
            var entryWidth = rng.Next(
                Math.Max(1, config.MinCorridorWidth),
                Math.Max(2, config.MaxCorridorWidth + 1));

            var eDeltaX = bestRoomCenterX - upperStartX;
            var eDeltaY = bestRoomCenterY - upperStartY;
            var entryDir = Math.Abs(eDeltaX) >= Math.Abs(eDeltaY)
                ? (eDeltaX >= 0 ? CardinalDirection.East : CardinalDirection.West)
                : (eDeltaY >= 0 ? CardinalDirection.South : CardinalDirection.North);

            StairGenerator.CarveStaircase(
                sphere, segSize, digState, allocation,
                upperStartX, upperStartY,
                entryUpperZ, entryLowerZ,
                entryWidth, entryDir);
        }

        layout.SurfaceEntries.Add(new SphereDungeonLayout.EntryInfo(
            (long)Math.Floor(surfaceX * segSize),
            (long)Math.Floor(surfaceY * segSize),
            (long)Math.Round(surfaceZ * segSize),
            dungeonIndex));
    }
}
