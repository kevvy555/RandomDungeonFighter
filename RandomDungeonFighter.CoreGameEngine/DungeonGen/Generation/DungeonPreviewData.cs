using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;

/// <summary>
/// Holds the generated preview data for all celestial bodies so the dungeon
/// generation screen can render Z-slice cross-sections without starting a game session.
/// </summary>
public sealed class DungeonPreviewData
{
    public readonly record struct PlanetPreview(
        string Name,
        SphereRegionShape Shape,
        CelestialBodyState DigState,
        SphereDungeonLayout Layout);

    public List<PlanetPreview> Planets { get; } = [];

    public int SegmentSize { get; init; }

    /// <summary>
    /// Computes the density values for a horizontal Z-slice cross-section of the given planet.
    /// Returns a flat array (row-major) of size <paramref name="resolution"/> × <paramref name="resolution"/>.
    /// Density conventions match <c>ApplyZSliceToMap</c>:
    ///   -7 = junction, -6 = door, -5 = corridor, -4 = room, -3 = stairs, -2 = shaft, -1 = dug floor, +1 = solid rock, +2 = void (outside sphere).
    /// Also outputs the world-space origin (minWorldX, minWorldY) and tile size for rendering.
    /// </summary>
    public float[] ComputeZSlice(
        int planetIndex, long absZ, int resolution,
        out double minWorldX, out double minWorldY, out double sliceTileSize)
    {
        var density = new float[resolution * resolution];
        minWorldX = 0;
        minWorldY = 0;
        sliceTileSize = 0;

        if (planetIndex < 0 || planetIndex >= Planets.Count)
        {
            Array.Fill(density, 2f);
            return density;
        }

        var planet = Planets[planetIndex];
        var sphere = planet.Shape;
        var digState = planet.DigState;
        var R = sphere.Radius;

        // The slice covers a square bounding the sphere's full XY extent
        var diameter = R * 2;
        sliceTileSize = diameter / resolution;
        minWorldX = sphere.CenterX - R;
        minWorldY = sphere.CenterY - R;

        var worldZ = absZ / (double)SegmentSize;
        var dz = worldZ - sphere.CenterZ;
        var xyRadiusSq = R * R - dz * dz;

        for (var y = 0; y < resolution; y++)
        for (var x = 0; x < resolution; x++)
        {
            var worldX = minWorldX + (x + 0.5) * sliceTileSize;
            var worldY = minWorldY + (y + 0.5) * sliceTileSize;
            var dx = worldX - sphere.CenterX;
            var dy = worldY - sphere.CenterY;
            var insideSphere = xyRadiusSq > 0 && (dx * dx + dy * dy) <= xyRadiusSq;

            if (!insideSphere)
            {
                density[y * resolution + x] = 2f;
            }
            else
            {
                var tileAbsX = (long)Math.Floor(worldX * SegmentSize);
                var tileAbsY = (long)Math.Floor(worldY * SegmentSize);

                if (digState.IsStairs(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -3f;
                else if (digState.IsShaft(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -2f;
                else if (digState.IsDoor(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -6f;
                else if (digState.IsCorridor(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -5f;
                else if (digState.IsRoom(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -4f;
                else if (digState.IsJunction(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -7f;
                else if (digState.IsDug(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -1f;
                else
                    density[y * resolution + x] = 1f;
            }
        }

        return density;
    }

    /// <summary>
    /// Computes a Z-slice over an arbitrary viewport defined by a world-space centre and visible diameter.
    /// Used by the preview panel when zoom / pan are active.
    /// Same density conventions as the primary overload.
    /// </summary>
    public float[] ComputeZSlice(
        int planetIndex, long absZ, int resolution,
        double viewCenterX, double viewCenterY, double viewDiameter)
    {
        var density = new float[resolution * resolution];

        if (planetIndex < 0 || planetIndex >= Planets.Count)
        {
            Array.Fill(density, 2f);
            return density;
        }

        var planet = Planets[planetIndex];
        var sphere = planet.Shape;
        var digState = planet.DigState;
        var R = sphere.Radius;

        var tileSize = viewDiameter / resolution;
        var minWorldX = viewCenterX - viewDiameter / 2;
        var minWorldY = viewCenterY - viewDiameter / 2;

        var worldZ = absZ / (double)SegmentSize;
        var dz = worldZ - sphere.CenterZ;
        var xyRadiusSq = R * R - dz * dz;

        for (var y = 0; y < resolution; y++)
        for (var x = 0; x < resolution; x++)
        {
            var worldX = minWorldX + (x + 0.5) * tileSize;
            var worldY = minWorldY + (y + 0.5) * tileSize;
            var dx = worldX - sphere.CenterX;
            var dy = worldY - sphere.CenterY;
            var insideSphere = xyRadiusSq > 0 && (dx * dx + dy * dy) <= xyRadiusSq;

            if (!insideSphere)
            {
                density[y * resolution + x] = 2f;
            }
            else
            {
                var tileAbsX = (long)Math.Floor(worldX * SegmentSize);
                var tileAbsY = (long)Math.Floor(worldY * SegmentSize);

                if (digState.IsStairs(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -3f;
                else if (digState.IsShaft(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -2f;
                else if (digState.IsDoor(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -6f;
                else if (digState.IsCorridor(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -5f;
                else if (digState.IsRoom(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -4f;
                else if (digState.IsJunction(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -7f;
                else if (digState.IsDug(tileAbsX, tileAbsY, absZ))
                    density[y * resolution + x] = -1f;
                else
                    density[y * resolution + x] = 1f;
            }
        }

        return density;
    }

    /// <summary>
    /// Computes the <see cref="VoxelTileType"/> for each pixel in a Z-slice viewport,
    /// with full junction subtype resolution.
    /// Use this instead of <c>ComputeZSlice</c> when game-accurate colors are needed.
    /// </summary>
    public VoxelTileType[] ComputeZSliceTileTypes(
        int planetIndex, long absZ, int resolution,
        double viewCenterX, double viewCenterY, double viewDiameter)
    {
        var types = new VoxelTileType[resolution * resolution];

        if (planetIndex < 0 || planetIndex >= Planets.Count)
        {
            Array.Fill(types, VoxelTileType.OutsideSphere);
            return types;
        }

        var planet = Planets[planetIndex];
        var sphere = planet.Shape;
        var digState = planet.DigState;
        var R = sphere.Radius;

        var tileSize = viewDiameter / resolution;
        var minWorldX = viewCenterX - viewDiameter / 2;
        var minWorldY = viewCenterY - viewDiameter / 2;

        var worldZ = absZ / (double)SegmentSize;
        var dz = worldZ - sphere.CenterZ;
        var xyRadiusSq = R * R - dz * dz;

        for (var y = 0; y < resolution; y++)
        for (var x = 0; x < resolution; x++)
        {
            var worldX = minWorldX + (x + 0.5) * tileSize;
            var worldY = minWorldY + (y + 0.5) * tileSize;
            var dx = worldX - sphere.CenterX;
            var dy = worldY - sphere.CenterY;
            var insideSphere = xyRadiusSq > 0 && (dx * dx + dy * dy) <= xyRadiusSq;

            if (!insideSphere)
            {
                types[y * resolution + x] = VoxelTileType.OutsideSphere;
                continue;
            }

            var tileAbsX = (long)Math.Floor(worldX * SegmentSize);
            var tileAbsY = (long)Math.Floor(worldY * SegmentSize);

            VoxelTileType tileType;
            if (digState.IsStairs(tileAbsX, tileAbsY, absZ))
                tileType = VoxelTileType.Stairs;
            else if (digState.IsShaft(tileAbsX, tileAbsY, absZ))
                tileType = VoxelTileType.Shaft;
            else if (digState.IsDoor(tileAbsX, tileAbsY, absZ))
                tileType = VoxelTileType.Door;
            else if (digState.IsCorridor(tileAbsX, tileAbsY, absZ))
                tileType = VoxelTileType.Corridor;
            else if (digState.IsRoom(tileAbsX, tileAbsY, absZ))
                tileType = VoxelTileType.Room;
            else if (digState.IsJunction(tileAbsX, tileAbsY, absZ))
                tileType = JunctionSubtypeToTileType(digState.GetJunctionSubtype(tileAbsX, tileAbsY, absZ));
            else if (digState.IsDug(tileAbsX, tileAbsY, absZ))
                tileType = VoxelTileType.Floor;
            else
                tileType = VoxelTileType.Rock;

            types[y * resolution + x] = tileType;
        }

        return types;
    }

    private static VoxelTileType JunctionSubtypeToTileType(byte subtype) => subtype switch
    {
        0 => VoxelTileType.JunctionCross,
        1 => VoxelTileType.JunctionT,
        2 => VoxelTileType.JunctionRight,
        3 => VoxelTileType.JunctionLeft,
        5 => VoxelTileType.JunctionDeadEnd,
        6 => VoxelTileType.JunctionEntrance,
        7 => VoxelTileType.JunctionRoomStairs,
        _ => VoxelTileType.JunctionStairs, // 4=CorridorToStairsTop, 8=CorridorToStairsBottom
    };

    /// <summary>
    /// Returns the minimum and maximum absolute Z values that contain any dug content
    /// for the given planet, based on the sphere bounds.
    /// </summary>
    public (long MinAbsZ, long MaxAbsZ) GetZRange(int planetIndex)
    {
        if (planetIndex < 0 || planetIndex >= Planets.Count)
            return (0, 0);

        var sphere = Planets[planetIndex].Shape;
        var minZ = (long)Math.Ceiling((sphere.CenterZ - sphere.Radius) * SegmentSize);
        var maxZ = (long)Math.Floor((sphere.CenterZ + sphere.Radius) * SegmentSize);
        return (minZ, maxZ);
    }

    /// <summary>
    /// Returns the absolute Z of the sphere centre for the given planet (a good starting view).
    /// </summary>
    public long GetCenterAbsZ(int planetIndex)
    {
        if (planetIndex < 0 || planetIndex >= Planets.Count)
            return 0;

        var sphere = Planets[planetIndex].Shape;
        return (long)Math.Round(sphere.CenterZ * SegmentSize);
    }
}
