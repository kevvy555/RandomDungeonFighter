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

            var centerAbsX = (long)Math.Floor(sphere.CenterX * segSize);
            var centerAbsY = (long)Math.Floor(sphere.CenterY * segSize);

            // Distribute dungeon surface entries evenly across the sphere using a
            // Fibonacci sphere layout (golden-angle spiral). This guarantees even
            // spread from pole to pole and all around the planet.
            var effectiveSeed = config.DungeonSeed != 0 ? config.DungeonSeed : seed;
            var surfaceRng = new Random(unchecked((int)(di * 0x9E3779B9L ^ (long)effectiveSeed * 1000003L)));
            var goldenAngle = Math.PI * (3.0 - Math.Sqrt(5.0));
            var baseTheta = Math.Acos(1.0 - 2.0 * (di + 0.5) / dungeonCount);
            var basePhi = di * goldenAngle;
            // Small random jitter preserves variety without breaking even distribution
            var jitter = 0.25; // ~14° in radians
            var entryTheta = Math.Clamp(
                baseTheta + (surfaceRng.NextDouble() - 0.5) * 2.0 * jitter,
                0.01, Math.PI - 0.01);
            var entryPhi = basePhi + (surfaceRng.NextDouble() - 0.5) * 2.0 * jitter;
            var entryNx = Math.Sin(entryTheta) * Math.Cos(entryPhi);
            var entryNy = Math.Sin(entryTheta) * Math.Sin(entryPhi);
            var entryNz = Math.Cos(entryTheta);

            // Per-dungeon Z band: allocate levels near this dungeon's surface entry,
            // extending inward by a limited depth. This prevents all dungeons from
            // converging at the sphere center.
            var surfaceWorldZ = sphere.CenterZ + R * entryNz;
            var surfaceAbsZExact = (long)Math.Round(surfaceWorldZ * segSize);
            var maxDepthTiles = (long)Math.Max(BoundaryMargin * 2, R * segSize * 0.5);
            long allocMinZ, allocMaxZ;
            bool reverseLevels;
            if (surfaceWorldZ >= sphere.CenterZ)
            {
                // Upper hemisphere: surface is above center — levels descend from surface
                allocMaxZ = Math.Min(maxAbsZ, surfaceAbsZExact);
                allocMinZ = Math.Max(minAbsZ, surfaceAbsZExact - maxDepthTiles);
                reverseLevels = true;
            }
            else
            {
                // Lower hemisphere: surface is below center — levels ascend from surface
                allocMinZ = Math.Max(minAbsZ, surfaceAbsZExact);
                allocMaxZ = Math.Min(maxAbsZ, surfaceAbsZExact + maxDepthTiles);
                reverseLevels = false;
            }

            // Fallback to global range when there is only one dungeon (spreading is
            // meaningless), the entry is near-equatorial, or the band is too narrow.
            var centerAbsZEst = (long)Math.Round(sphere.CenterZ * segSize);
            if (dungeonCount <= 1
                || Math.Abs(surfaceAbsZExact - centerAbsZEst) < BoundaryMargin
                || allocMaxZ - allocMinZ < 2)
            {
                allocMinZ = minAbsZ;
                allocMaxZ = maxAbsZ;
                reverseLevels = false;
            }

            // Allocate levels for this dungeon within its Z band
            var levels = AllocateLevelsForDungeon(
                sphere, segSize, allocMinZ, allocMaxZ, dungeonLevelCount,
                Math.Max(1, config.MinLevelSpacing),
                Math.Max(config.MinLevelSpacing, config.MaxLevelSpacing),
                allocation, di);

            // For upper-hemisphere dungeons, reverse so the first level is nearest the surface
            if (reverseLevels && levels.Count > 1)
            {
                levels.Reverse();
                for (var i = 0; i < levels.Count; i++)
                    levels[i] = levels[i] with { Index = i };
            }

            if (levels.Count == 0)
                continue;

            layout.Levels.AddRange(levels);

            // Project surface normal onto XY plane to determine entrance direction
            var xyLen = Math.Sqrt(entryNx * entryNx + entryNy * entryNy);
            var nxNorm = xyLen > 1e-10 ? entryNx / xyLen : 1.0;
            var nyNorm = xyLen > 1e-10 ? entryNy / xyLen : 0.0;

            // Inward direction (toward sphere center) is opposite the surface normal
            var inwardDir = Math.Abs(nxNorm) >= Math.Abs(nyNorm)
                ? (nxNorm >= 0 ? CardinalDirection.West : CardinalDirection.East)
                : (nyNorm >= 0 ? CardinalDirection.North : CardinalDirection.South);

            // Surface point in world coords for line-sphere intersection
            var surfaceWorldX = sphere.CenterX + R * entryNx;
            var surfaceWorldY = sphere.CenterY + R * entryNy;
            var zDenom = sphere.CenterZ - surfaceWorldZ;

            var totalRooms = 0;
            long nextEntranceX = 0, nextEntranceY = 0;
            var nextEntranceDir = inwardDir;
            var hasNextEntrance = false;

            // Generate each level using queue-based algorithm
            for (var li = 0; li < levels.Count; li++)
            {
                var level = levels[li];
                var canGenerateStairs = li < levels.Count - 1;

                long entranceX, entranceY;
                CardinalDirection entranceDir;

                if (li == 0 || !hasNextEntrance)
                {
                    // For multiple dungeons, intersect the surface-to-center line with this
                    // level's Z-plane to spread XY positions based on the Fibonacci direction.
                    // For a single dungeon, use a simple edge-radius offset to preserve the
                    // original growth pattern.
                    var levelWorldZ = level.AbsZ / (double)segSize;
                    if (dungeonCount > 1 && Math.Abs(zDenom) > 1e-10)
                    {
                        var t = Math.Clamp((levelWorldZ - surfaceWorldZ) / zDenom, 0.0, 1.0);
                        var intX = surfaceWorldX + t * (sphere.CenterX - surfaceWorldX);
                        var intY = surfaceWorldY + t * (sphere.CenterY - surfaceWorldY);
                        entranceX = (long)Math.Round(intX * segSize);
                        entranceY = (long)Math.Round(intY * segSize);

                        // Clamp to stay within the cross-section minus boundary margin
                        var clampDx = entranceX - centerAbsX;
                        var clampDy = entranceY - centerAbsY;
                        var clampDist = Math.Sqrt((double)(clampDx * clampDx + clampDy * clampDy));
                        var maxDist = level.CrossSectionRadiusTiles - BoundaryMargin;
                        if (maxDist > 0 && clampDist > maxDist)
                        {
                            entranceX = centerAbsX + (long)Math.Round(clampDx / clampDist * maxDist);
                            entranceY = centerAbsY + (long)Math.Round(clampDy / clampDist * maxDist);
                        }
                    }
                    else
                    {
                        var edgeR = Math.Max(BoundaryMargin + 1, level.CrossSectionRadiusTiles * 0.5);
                        entranceX = centerAbsX + (long)Math.Round(edgeR * nxNorm);
                        entranceY = centerAbsY + (long)Math.Round(edgeR * nyNorm);
                    }

                    entranceDir = inwardDir;
                }
                else
                {
                    // Subsequent levels: start from where the previous level's staircase landed
                    entranceX = nextEntranceX;
                    entranceY = nextEntranceY;
                    entranceDir = nextEntranceDir;
                }

                var levelGen = new DungeonLevelGenerator(
                    sphere, config, segSize, rng, digState, layout, allocation,
                    level, di, canGenerateStairs);

                levelGen.Generate(entranceX, entranceY, entranceDir);

                // Carve staircases to next level and chain entrance for the next level
                hasNextEntrance = false;
                if (canGenerateStairs && li + 1 < levels.Count)
                {
                    var nextLevel = levels[li + 1];
                    var stairUpperZ = Math.Max(nextLevel.AbsZ, level.AbsZ);
                    var stairLowerZ = Math.Min(nextLevel.AbsZ, level.AbsZ);
                    foreach (var stairInfo in levelGen.StairsOut)
                    {
                        StairGenerator.CarveStaircase(
                            sphere, segSize, digState, allocation,
                            stairInfo.StartAbsX, stairInfo.StartAbsY,
                            stairUpperZ, stairLowerZ,
                            stairInfo.Width, stairInfo.Direction, stairInfo.Origin);
                    }

                    // Use first stair's position as entrance for the next level.
                    // Direction is flipped so the entrance junction's output corridor
                    // continues in the same direction as the descending staircase.
                    if (levelGen.StairsOut.Count > 0)
                    {
                        var firstStair = levelGen.StairsOut[0];
                        nextEntranceX = firstStair.StartAbsX;
                        nextEntranceY = firstStair.StartAbsY;
                        nextEntranceDir = PlacementGrid.Opposite(firstStair.Direction);
                        hasNextEntrance = true;
                    }
                    else
                    {
                        // No stairs generated — force one from entrance position
                        StairGenerator.CarveStaircase(
                            sphere, segSize, digState, allocation,
                            entranceX, entranceY,
                            stairUpperZ, stairLowerZ,
                            Math.Max(1, config.MinCorridorWidth),
                            inwardDir, JunctionType.DungeonEntranceStairs);
                        nextEntranceX = entranceX;
                        nextEntranceY = entranceY;
                        nextEntranceDir = PlacementGrid.Opposite(inwardDir);
                        hasNextEntrance = true;
                    }
                }

                totalRooms += layout.Rooms.Count(r => r.LevelIndex == level.Index && r.DungeonIndex == di);
            }

            // Surface entries (staircase from surface + surface grid overlay)
            CarveSurfaceEntries(
                sphere, config, segSize, rng, digState, levels, layout, allocation, di,
                entryPhi, entryTheta, entryNx, entryNy, entryNz);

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
        int minLevelSpacing, int maxLevelSpacing,
        SegmentAllocation allocation, int dungeonIndex)
    {
        var levels = new List<SphereDungeonLayout.LevelInfo>(levelCount);

        var availableRange = maxAbsZ - minAbsZ;
        if (availableRange < 1) return levels;

        // Use a locally-seeded RNG so the main generation RNG sequence is never disturbed.
        var spacingRng = new Random(unchecked((int)(minAbsZ * 1000003L ^ dungeonIndex * 0x9E3779B9)));

        var currentZ = minAbsZ;
        while (levels.Count < levelCount)
        {
            var spacing = maxLevelSpacing > minLevelSpacing
                ? spacingRng.Next(minLevelSpacing, maxLevelSpacing + 1)
                : minLevelSpacing;
            currentZ += spacing;

            if (currentZ >= maxAbsZ) break;

            var absZ = currentZ;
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
        SegmentAllocation allocation, int dungeonIndex,
        double entryPhi, double entryTheta,
        double entryNx, double entryNy, double entryNz)
    {
        if (levels.Count == 0) return;

        var R = sphere.Radius;
        var tileUnit = 1.0 / segSize;
        var angStep = tileUnit / R;

        // Surface point computed from the pre-selected entry direction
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

        var theta = entryTheta;
        var phi = entryPhi;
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
            digState.SetSurfaceEntry(gPhi, gTheta);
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
                entryWidth, entryDir, JunctionType.DungeonEntranceStairs);
        }

        layout.SurfaceEntries.Add(new SphereDungeonLayout.EntryInfo(
            (long)Math.Floor(surfaceX * segSize),
            (long)Math.Floor(surfaceY * segSize),
            (long)Math.Round(surfaceZ * segSize),
            dungeonIndex));

        digState.AddSurfaceEntryPosition(
            entryTheta, entryPhi,
            (long)Math.Floor(surfaceX * segSize),
            (long)Math.Floor(surfaceY * segSize),
            (long)Math.Round(surfaceZ * segSize),
            dungeonIndex);
    }
}
