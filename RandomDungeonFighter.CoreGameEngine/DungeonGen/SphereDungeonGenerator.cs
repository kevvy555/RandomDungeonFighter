using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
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

    private readonly record struct SurfaceEntryNormal(double Theta, double Phi, double Nx, double Ny, double Nz);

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

        var effectiveSeed = config.DungeonSeed != 0 ? config.DungeonSeed : seed;

        for (var di = 0; di < dungeonCount; di++)
        {
            var dungeonLevelCount = rng.Next(
                Math.Max(1, config.MinDungeonLevels),
                Math.Max(2, config.MaxDungeonLevels + 1));

            GenerateSingleDungeon(
                sphere, config, segSize, rng, digState, layout, allocation,
                di, dungeonCount, dungeonLevelCount, minAbsZ, maxAbsZ, effectiveSeed);
        }

        layout.TotalVoxelsDug = digState.DugCount;
        return new GenerationResult(digState, layout);
    }

    // ──────────────────────────────────────────────────────────────
    //  Per-dungeon orchestration
    // ──────────────────────────────────────────────────────────────

    private static void GenerateSingleDungeon(
        SphereRegionShape sphere, SessionConfig config, int segSize,
        Random rng, VoxelDigState digState, SphereDungeonLayout layout,
        SegmentAllocation allocation, int di, int dungeonCount,
        int dungeonLevelCount, long minAbsZ, long maxAbsZ, int effectiveSeed)
    {
        var normal = ComputeSurfaceEntryNormal(di, dungeonCount, effectiveSeed);

        // Carve surface voxel markers (the visible entry on the sphere surface)
        CarveSurfaceVoxels(sphere, segSize, digState, layout, di,
            normal.Phi, normal.Theta, normal.Nx, normal.Ny, normal.Nz);

        // Compute the first level Z at one spacing below/above the surface
        var surfaceWorldZ = sphere.CenterZ + sphere.Radius * normal.Nz;
        var surfaceAbsZ = (long)Math.Round(surfaceWorldZ * segSize);

        // Clamp the starting Z to the valid range so TryComputeNextLevel steps from a valid position
        var clampedStartZ = Math.Clamp(surfaceAbsZ, minAbsZ, maxAbsZ);

        var firstSpacing = config.MaxLevelSpacing > config.MinLevelSpacing
            ? rng.Next(Math.Max(1, config.MinLevelSpacing), config.MaxLevelSpacing + 1)
            : Math.Max(1, config.MinLevelSpacing);

        var firstLevel = DungeonLevelGenerator.TryComputeNextLevel(
            sphere, segSize, clampedStartZ, minAbsZ, maxAbsZ,
            firstSpacing, di, 0, allocation);

        if (firstLevel == null)
        {
            // Try placing the level directly at the clamped start Z
            var worldZ = clampedStartZ / (double)segSize;
            var dz = worldZ - sphere.CenterZ;
            var xyRadiusSq = sphere.Radius * sphere.Radius - dz * dz;
            if (xyRadiusSq <= 0) return;
            var xyRadiusTiles = Math.Sqrt(xyRadiusSq) * segSize;
            if (xyRadiusTiles < BoundaryMargin + 4) return;
            firstLevel = new SphereDungeonLayout.LevelInfo(0, clampedStartZ, worldZ, xyRadiusTiles, di);
        }

        var level0 = firstLevel.Value;
        layout.Levels.Add(level0);

        // Project surface normal onto XY plane to determine entrance direction
        var xyLen = Math.Sqrt(normal.Nx * normal.Nx + normal.Ny * normal.Ny);
        var nxNorm = xyLen > 1e-10 ? normal.Nx / xyLen : 1.0;
        var nyNorm = xyLen > 1e-10 ? normal.Ny / xyLen : 0.0;

        // Inward direction (toward sphere center) is opposite the surface normal
        var inwardDir = Math.Abs(nxNorm) >= Math.Abs(nyNorm)
            ? (nxNorm >= 0 ? CardinalDirection.West : CardinalDirection.East)
            : (nyNorm >= 0 ? CardinalDirection.North : CardinalDirection.South);

        // Entrance position: project surface XY into the level
        var surfaceWorldX = sphere.CenterX + sphere.Radius * normal.Nx;
        var surfaceWorldY = sphere.CenterY + sphere.Radius * normal.Ny;
        var centerAbsX = (long)Math.Floor(sphere.CenterX * segSize);
        var centerAbsY = (long)Math.Floor(sphere.CenterY * segSize);
        var entranceX = (long)Math.Round(surfaceWorldX * segSize);
        var entranceY = (long)Math.Round(surfaceWorldY * segSize);

        // Clamp entrance to stay well within the cross-section so structures
        // can be placed around the entrance junction (50% of radius leaves room
        // for the junction footprint and initial corridors).
        var clampDx = entranceX - centerAbsX;
        var clampDy = entranceY - centerAbsY;
        var clampDist = Math.Sqrt((double)(clampDx * clampDx + clampDy * clampDy));
        var maxDist = Math.Max(BoundaryMargin + 1, level0.CrossSectionRadiusTiles * 0.5);
        if (clampDist > maxDist)
        {
            entranceX = centerAbsX + (long)Math.Round(clampDx / clampDist * maxDist);
            entranceY = centerAbsY + (long)Math.Round(clampDy / clampDist * maxDist);
        }

        // Carve surface-to-first-level staircase if the first level isn't at the surface
        var surfaceAbsX = (long)Math.Floor(surfaceWorldX * segSize);
        var surfaceAbsY = (long)Math.Floor(surfaceWorldY * segSize);
        if (surfaceAbsZ != level0.AbsZ)
        {
            var upperZ = Math.Max(surfaceAbsZ, level0.AbsZ);
            var lowerZ = Math.Min(surfaceAbsZ, level0.AbsZ);
            var entryWidth = rng.Next(
                Math.Max(1, config.MinCorridorWidth),
                Math.Max(2, config.MaxCorridorWidth + 1));
            StairGenerator.CarveStaircase(
                sphere, segSize, digState, allocation,
                surfaceAbsZ >= level0.AbsZ ? surfaceAbsX : entranceX,
                surfaceAbsZ >= level0.AbsZ ? surfaceAbsY : entranceY,
                upperZ, lowerZ,
                entryWidth, inwardDir, JunctionType.DungeonEntranceStairs);
        }

        // Generate the entire dungeon recursively from level 0
        var remainingLevels = Math.Max(0, dungeonLevelCount - 1);
        var levelGen = new DungeonLevelGenerator(
            sphere, config, segSize, rng, digState, layout, allocation,
            level0, di, remainingLevels, minAbsZ, maxAbsZ);

        levelGen.Generate(entranceX, entranceY, inwardDir);

        // Count final rooms and levels
        var totalRooms = layout.Rooms.Count(r => r.DungeonIndex == di);
        var totalLevels = layout.Levels.Count(l => l.DungeonIndex == di);

        layout.Dungeons.Add(new SphereDungeonLayout.DungeonInfo(di, totalLevels, totalRooms));
    }

    // ──────────────────────────────────────────────────────────────
    //  Per-dungeon helpers
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Distributes dungeon surface entries evenly across the sphere using a
    /// Fibonacci sphere layout (golden-angle spiral) with a small random jitter.
    /// </summary>
    private static SurfaceEntryNormal ComputeSurfaceEntryNormal(int di, int dungeonCount, int effectiveSeed)
    {
        var surfaceRng = new Random(unchecked((int)(di * 0x9E3779B9L ^ (long)effectiveSeed * 1000003L)));
        var goldenAngle = Math.PI * (3.0 - Math.Sqrt(5.0));
        var baseTheta = Math.Acos(1.0 - 2.0 * (di + 0.5) / dungeonCount);
        var basePhi = di * goldenAngle;
        var jitter = 0.25; // ~14° in radians
        var theta = Math.Clamp(
            baseTheta + (surfaceRng.NextDouble() - 0.5) * 2.0 * jitter,
            0.01, Math.PI - 0.01);
        var phi = basePhi + (surfaceRng.NextDouble() - 0.5) * 2.0 * jitter;
        return new SurfaceEntryNormal(
            theta, phi,
            Math.Sin(theta) * Math.Cos(phi),
            Math.Sin(theta) * Math.Sin(phi),
            Math.Cos(theta));
    }

    // ──────────────────────────────────────────────────────────────
    //  Surface voxel markers
    // ──────────────────────────────────────────────────────────────

    private static void CarveSurfaceVoxels(
        SphereRegionShape sphere, int segSize,
        VoxelDigState digState, SphereDungeonLayout layout, int dungeonIndex,
        double entryPhi, double entryTheta,
        double entryNx, double entryNy, double entryNz)
    {
        var R = sphere.Radius;
        var tileUnit = 1.0 / segSize;
        var angStep = tileUnit / R;

        var surfaceX = sphere.CenterX + R * entryNx;
        var surfaceY = sphere.CenterY + R * entryNy;
        var surfaceZ = sphere.CenterZ + R * entryNz;

        var gridPhiCenter = (long)Math.Floor(entryPhi / angStep);
        var gridThetaCenter = (long)Math.Floor(entryTheta / angStep);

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
