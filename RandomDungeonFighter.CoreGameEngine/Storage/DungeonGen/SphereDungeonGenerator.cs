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
    public readonly record struct GenerationResult(CelestialBodyState DigState, SphereDungeonLayout Layout);

    private const int BoundaryMargin = 4;

    private readonly record struct SurfaceEntryNormal(double Theta, double Phi, double Nx, double Ny, double Nz);

    public static GenerationResult Generate(
        SphereRegionShape sphere,
        SessionConfig config,
        int segSize,
        int seed)
    {
        var rng = new Random(config.DungeonSeed != 0 ? config.DungeonSeed : seed);
        var digState = new CelestialBodyState();
        digState.MaterialProfile = BodyMaterialProfile.CreateDefault();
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
        digState.DungeonLayout = layout;
        return new GenerationResult(digState, layout);
    }

    // ──────────────────────────────────────────────────────────────
    //  Per-dungeon orchestration
    // ──────────────────────────────────────────────────────────────

    private static void GenerateSingleDungeon(
        SphereRegionShape sphere, SessionConfig config, int segSize,
        Random rng, CelestialBodyState digState, SphereDungeonLayout layout,
        SegmentAllocation allocation, int di, int dungeonCount,
        int dungeonLevelCount, long minAbsZ, long maxAbsZ, int effectiveSeed)
    {
        var normal = ComputeSurfaceEntryNormal(di, dungeonCount, effectiveSeed);
        var isolation=config.UseConnectedPhysicalStairs?new PhysicalDungeonIsolation(digState):null;
        if (TryGenerateDungeonAtNormal(sphere,config,segSize,rng,digState,layout,allocation,
            di,dungeonLevelCount,minAbsZ,maxAbsZ,normal,isolation)) return;
        if (!config.UseConnectedPhysicalStairs) return;

        // Keep the configured allocation budget. Try nearby allocated surface
        // directions instead of silently expanding it or publishing a dead entry.
        foreach (var alternative in AlternativeSurfaceNormals(sphere,segSize,allocation,normal))
            if (TryGenerateDungeonAtNormal(sphere,config,segSize,rng,digState,layout,allocation,
                di,dungeonLevelCount,minAbsZ,maxAbsZ,alternative,isolation)) return;
        RandomDungeonFighter.CoreGameEngine.Debugging.DebugLog.Log(
            $"[GEN] No connected physical entrance {di} fits the selected allocation.",
            RandomDungeonFighter.CoreGameEngine.Debugging.DebugLogSeverity.Warning);
    }

    private static bool TryGenerateDungeonAtNormal(
        SphereRegionShape sphere,SessionConfig config,int segSize,Random rng,
        CelestialBodyState digState,SphereDungeonLayout layout,SegmentAllocation allocation,
        int di,int dungeonLevelCount,long minAbsZ,long maxAbsZ,SurfaceEntryNormal normal,PhysicalDungeonIsolation? isolation)
    {
        // Carve surface voxel markers (the visible entry on the sphere surface)
        if (!config.UseConnectedPhysicalStairs)
            CarveSurfaceVoxels(sphere, segSize, digState, layout, di,
                normal.Phi, normal.Theta, normal.Nx, normal.Ny, normal.Nz);

        // Level 0 starts at or near the surface Z — generation starts right at
        // the entrance. If the cross-section at surfaceAbsZ is too narrow for
        // structures, step Z toward the sphere center until there's enough room.
        var surfaceWorldX = sphere.CenterX + sphere.Radius * normal.Nx;
        var surfaceWorldY = sphere.CenterY + sphere.Radius * normal.Ny;
        var surfaceWorldZ = sphere.CenterZ + sphere.Radius * normal.Nz;
        var surfaceAbsZ = (long)Math.Round(surfaceWorldZ * segSize);
        surfaceAbsZ = Math.Clamp(surfaceAbsZ, minAbsZ, maxAbsZ);

        var centerAbsZ = (long)Math.Round(sphere.CenterZ * segSize);
        var zStep = surfaceAbsZ < centerAbsZ ? 1L : -1L;
        var level0AbsZ = surfaceAbsZ;
        double xyRadiusTiles = 0;

        // Minimum cross-section needed: enough for the boundary margin plus
        // a corridor width on each side so structures can actually be placed.
        var minCrossSection = BoundaryMargin + Math.Max(4, config.MaxRoomSize + 2);
        for (var attempt = 0; attempt < 128; attempt++)
        {
            var wz = level0AbsZ / (double)segSize;
            var dzC = wz - sphere.CenterZ;
            var rSq = sphere.Radius * sphere.Radius - dzC * dzC;
            if (rSq > 0)
            {
                xyRadiusTiles = Math.Sqrt(rSq) * segSize;
                if (xyRadiusTiles >= minCrossSection) break;
            }
            level0AbsZ += zStep;
            if (level0AbsZ < minAbsZ || level0AbsZ > maxAbsZ) break;
        }

        if (xyRadiusTiles < BoundaryMargin + 4) return false;
        if (config.UseConnectedPhysicalStairs && (level0AbsZ < minAbsZ || level0AbsZ > maxAbsZ)) return false;

        var worldZ = level0AbsZ / (double)segSize;
        var level0 = new SphereDungeonLayout.LevelInfo(0, level0AbsZ, worldZ, xyRadiusTiles, di);
        layout.Levels.Add(level0);

        // Inward direction (toward sphere center) — the dungeon grows inward
        var xyLen = Math.Sqrt(normal.Nx * normal.Nx + normal.Ny * normal.Ny);
        var nxNorm = xyLen > 1e-10 ? normal.Nx / xyLen : 1.0;
        var nyNorm = xyLen > 1e-10 ? normal.Ny / xyLen : 0.0;
        var inwardDir = Math.Abs(nxNorm) >= Math.Abs(nyNorm)
            ? (nxNorm >= 0 ? CardinalDirection.West : CardinalDirection.East)
            : (nyNorm >= 0 ? CardinalDirection.North : CardinalDirection.South);

        // Entrance is right at the sphere surface. Structures that don't fit
        // at the edge will simply fail IsFootprintValid and the generator will
        // try another structure — the existing retry logic handles this naturally.
        var entranceAbsX = (long)Math.Round(surfaceWorldX * segSize);
        var entranceAbsY = (long)Math.Round(surfaceWorldY * segSize);

        // The entrance direction passed to Generate is the "incoming" direction —
        // where the player enters from (the surface, outward). The junction's
        // forward output will be opposite of incoming, i.e. inward toward the
        // sphere center, which is where the dungeon should grow.
        var outwardDir = PlacementGrid.Opposite(inwardDir);

        // Generate the entire dungeon starting right at the surface entry.
        // The first structure placed will be the dungeon entrance junction,
        // then corridors/rooms/stairs grow naturally from there.
        // Lock the Z direction for the entire dungeon: entrances above the
        // sphere center grow downward (-1), entrances below grow upward (+1).
        // This direction is passed through all child level generators so it
        // never reverses mid-dungeon, preventing level overlap/duplication.
        var zDirection = level0AbsZ < centerAbsZ ? 1 : -1;

        var remainingLevels = Math.Max(0, dungeonLevelCount - 1);
        var levelGen = new DungeonLevelGenerator(
            sphere, config, segSize, rng, digState, layout, allocation,
            level0, di, remainingLevels, minAbsZ, maxAbsZ, zDirection,isolation);

        if (config.UseConnectedPhysicalStairs)
        {
            var surface=VoxelAddress.FromAbsolute((long)Math.Floor(surfaceWorldX*segSize),
                (long)Math.Floor(surfaceWorldY*segSize),(long)Math.Round(surfaceWorldZ*segSize),segSize);
            IReadOnlyList<VoxelAddress> route=Array.Empty<VoxelAddress>();
            VoxelAddress exterior=default;
            levelGen.Generate(entranceAbsX,entranceAbsY,outwardDir,entrancePreflight:(x,y)=>
            {
                if(!PhysicalEntranceConnector.TryPlan(sphere,segSize,allocation,
                    VoxelAddress.FromAbsolute(x,y,level0AbsZ,segSize),surface,normal.Theta,normal.Phi,out route,out exterior))
                    return false;
                // Do not join an earlier dungeon's already carved entrance route.
                if(digState.SurfaceEntryPositions.Any(e=>
                    VoxelAddress.FromAbsolute(e.AbsX,e.AbsY,e.AbsZ,segSize)==exterior))return false;
                return !route.Any(cell=>
                {
                    var (cx,cy,cz)=cell.ToAbsolute(segSize);
                    return isolation?.IsReserved(cx,cy,cz)==true;
                });
            },entranceAccepted:()=>isolation?.ReserveEntrance(route,segSize,digState));
            if(digState.GetDungeonEntrance(di) is null)
            {
                layout.Levels.Remove(level0);
                return false;
            }
            if(route.Count==0)throw new InvalidOperationException("Missing validated physical entrance route.");
            PhysicalEntranceConnector.Carve(digState,route,segSize);
            PublishPhysicalEntrance(sphere,segSize,digState,layout,di,route[^1],exterior);
        }
        else levelGen.Generate(entranceAbsX, entranceAbsY, outwardDir);

        // Count final rooms and levels
        var totalRooms = layout.Rooms.Count(r => r.DungeonIndex == di);
        var totalLevels = layout.Levels.Count(l => l.DungeonIndex == di);

        layout.Dungeons.Add(new SphereDungeonLayout.DungeonInfo(di, totalLevels, totalRooms));
        return true;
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

    private static IEnumerable<SurfaceEntryNormal> AlternativeSurfaceNormals(SphereRegionShape sphere,int size,
        SegmentAllocation allocation,SurfaceEntryNormal preferred)
    {
        // Surface-facing samples are ranked by angular proximity to the
        // seeded intended position, with explicit deterministic tie breaks.
        // The exact route and footprint are still preflighted before carving.
        var candidates=new List<(SurfaceEntryNormal Normal,double Alignment,SegmentAddress Segment)>();
        foreach(var segment in allocation.AllocatedSegments)
        {
            var dx=segment.SegX+.5-sphere.CenterX;
            var dy=segment.SegY+.5-sphere.CenterY;
            var dz=segment.SegZ+.5-sphere.CenterZ;
            var length=Math.Sqrt(dx*dx+dy*dy+dz*dz);
            if(length<1e-9||Math.Abs(length-sphere.Radius)>Math.Sqrt(3))continue;
            dx/=length;dy/=length;dz/=length;
            var alignment=dx*preferred.Nx+dy*preferred.Ny+dz*preferred.Nz;
            if(alignment>1-1e-9)continue;
            var sample=SpatialCoordinateMath.FromSegmentUnits(
                sphere.CenterX+(sphere.Radius-.5/size)*dx,
                sphere.CenterY+(sphere.Radius-.5/size)*dy,
                sphere.CenterZ+(sphere.Radius-.5/size)*dz,size);
            if(!allocation.IsSegmentAllocated(sample.Segment))continue;
            candidates.Add((new SurfaceEntryNormal(Math.Acos(Math.Clamp(dz,-1,1)),Math.Atan2(dy,dx),dx,dy,dz),
                alignment,segment));
        }
        return candidates.OrderByDescending(c=>c.Alignment).ThenBy(c=>c.Segment.SegX)
            .ThenBy(c=>c.Segment.SegY).ThenBy(c=>c.Segment.SegZ).Take(32).Select(c=>c.Normal);
    }

    // ──────────────────────────────────────────────────────────────
    //  Surface voxel markers
    // ──────────────────────────────────────────────────────────────

    // Physical markers identify the actual exterior voxel touching the
    // carved tunnel, rather than an approximate spherical projection.
    private static void PublishPhysicalEntrance(SphereRegionShape sphere,int size,CelestialBodyState body,
        SphereDungeonLayout layout,int dungeonIndex,VoxelAddress mouth,VoxelAddress exterior)
    {
        var center=SpatialCoordinateMath.FromSegmentUnits(sphere.CenterX,sphere.CenterY,sphere.CenterZ,size);
        var (dx,dy,dz)=SpatialCoordinateMath.RelativeTo(exterior.Center,center,size);
        var length=Math.Sqrt(dx*dx+dy*dy+dz*dz);
        var theta=Math.Acos(Math.Clamp(dz/length,-1,1));
        var phi=Math.Atan2(dy,dx);
        var angStep=1.0/(size*sphere.Radius);
        var gridPhi=(long)Math.Floor(phi/angStep);
        var gridTheta=(long)Math.Floor(theta/angStep);
        var (mx,my,mz)=mouth.ToAbsolute(size);
        body.SetSurfaceDug(gridPhi,gridTheta,mx,my,mz);
        body.SetSurfaceEntry(gridPhi,gridTheta);
        var (x,y,z)=exterior.ToAbsolute(size);
        body.AddSurfaceEntryPosition(theta,phi,x,y,z,dungeonIndex);
        layout.SurfaceEntries.Add(new SphereDungeonLayout.EntryInfo(x,y,z,dungeonIndex));
    }

    private static void CarveSurfaceVoxels(
        SphereRegionShape sphere, int segSize,
        CelestialBodyState digState, SphereDungeonLayout layout, int dungeonIndex,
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
