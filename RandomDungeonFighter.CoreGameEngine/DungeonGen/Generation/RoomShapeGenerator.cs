using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;

/// <summary>
/// Generates tile footprints for rooms of various shapes (circle, square,
/// rectangle, polygon). Returns a list of (dx, dy) offsets relative to the
/// room centre that constitute the room interior.
/// </summary>
public static class RoomShapeGenerator
{
    private const int MaxPolygonVertices = 32;

    /// <summary>
    /// Generates the tile offsets for a room of the given shape.
    /// For polygon shapes, <paramref name="rng"/> is used to generate random vertices.
    /// </summary>
    public static List<(int DX, int DY)> Generate(
        DungeonRoomShape shape, int halfWidth, int halfHeight,
        int minVertices, int maxVertices, Random rng,
        out IReadOnlyList<(int DX, int DY)>? polygonVertices)
    {
        polygonVertices = null;
        return shape switch
        {
            DungeonRoomShape.Circle => GenerateCircle(Math.Min(halfWidth, halfHeight)),
            DungeonRoomShape.Square => GenerateRectangle(halfWidth, halfWidth),
            DungeonRoomShape.Rectangle => GenerateRectangle(halfWidth, halfHeight),
            DungeonRoomShape.Polygon => GeneratePolygon(halfWidth, halfHeight, minVertices, maxVertices, rng, out polygonVertices),
            _ => GenerateRectangle(halfWidth, halfHeight)
        };
    }

    private static List<(int DX, int DY)> GenerateCircle(int radius)
    {
        var tiles = new List<(int, int)>();
        var rSq = radius * radius;
        for (var dy = -radius; dy <= radius; dy++)
        for (var dx = -radius; dx <= radius; dx++)
        {
            if (dx * dx + dy * dy <= rSq)
                tiles.Add((dx, dy));
        }
        return tiles;
    }

    private static List<(int DX, int DY)> GenerateRectangle(int halfW, int halfH)
    {
        var tiles = new List<(int, int)>();
        for (var dy = -halfH; dy <= halfH; dy++)
        for (var dx = -halfW; dx <= halfW; dx++)
            tiles.Add((dx, dy));
        return tiles;
    }

    private static List<(int DX, int DY)> GeneratePolygon(
        int halfW, int halfH,
        int minVertices, int maxVertices, Random rng,
        out IReadOnlyList<(int DX, int DY)>? polygonVertices)
    {
        var vertexCount = rng.Next(
            Math.Max(3, Math.Min(minVertices, MaxPolygonVertices)),
            Math.Max(4, Math.Min(maxVertices, MaxPolygonVertices) + 1));

        // Generate vertices at random angles with random radii
        var angles = new double[vertexCount];
        for (var i = 0; i < vertexCount; i++)
            angles[i] = rng.NextDouble() * 2.0 * Math.PI;
        Array.Sort(angles);

        var verts = new List<(int DX, int DY)>(vertexCount);
        for (var i = 0; i < vertexCount; i++)
        {
            var r = 0.5 + rng.NextDouble() * 0.5; // 50-100% of max radius
            var vx = (int)Math.Round(Math.Cos(angles[i]) * halfW * r);
            var vy = (int)Math.Round(Math.Sin(angles[i]) * halfH * r);
            verts.Add((vx, vy));
        }

        polygonVertices = verts;

        // Rasterise: scanline fill of the polygon
        return ScanlineFill(verts, halfW, halfH);
    }

    /// <summary>
    /// Simple scanline polygon fill. Iterates each row and uses ray-casting
    /// (even-odd rule) to determine inside/outside.
    /// </summary>
    private static List<(int DX, int DY)> ScanlineFill(
        List<(int DX, int DY)> vertices, int halfW, int halfH)
    {
        var tiles = new List<(int, int)>();
        var n = vertices.Count;
        if (n < 3) return tiles;

        for (var dy = -halfH; dy <= halfH; dy++)
        for (var dx = -halfW; dx <= halfW; dx++)
        {
            if (IsPointInPolygon(dx, dy, vertices))
                tiles.Add((dx, dy));
        }

        return tiles;
    }

    private static bool IsPointInPolygon(int px, int py, List<(int DX, int DY)> vertices)
    {
        var inside = false;
        var n = vertices.Count;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            var (ix, iy) = vertices[i];
            var (jx, jy) = vertices[j];

            if ((iy > py) != (jy > py) &&
                px < (jx - ix) * (py - iy) / (double)(jy - iy) + ix)
            {
                inside = !inside;
            }
        }
        return inside;
    }

    /// <summary>
    /// Returns the wall tiles on the bounding edge of a room shape.
    /// Used for door placement — finds tiles that are 1 step outside the
    /// footprint in the given cardinal direction.
    /// </summary>
    public static List<(long AbsX, long AbsY)> GetWallTiles(
        long centerX, long centerY,
        IReadOnlyCollection<(int DX, int DY)> footprint,
        CardinalDirection face)
    {
        var interior = new HashSet<(int, int)>(footprint);
        var wallTiles = new List<(long, long)>();

        var (stepX, stepY) = DirectionOffset(face);

        foreach (var (dx, dy) in footprint)
        {
            // Check if the tile one step in the face direction is outside the room
            if (!interior.Contains((dx + stepX, dy + stepY)))
                wallTiles.Add((centerX + dx, centerY + dy));
        }

        return wallTiles;
    }

    /// <summary>
    /// Returns the (dx, dy) tile offset for moving one step in the given direction.
    /// </summary>
    public static (int DX, int DY) DirectionOffset(CardinalDirection dir)
    {
        return dir switch
        {
            CardinalDirection.North => (0, -1),
            CardinalDirection.South => (0, 1),
            CardinalDirection.East  => (1, 0),
            CardinalDirection.West  => (-1, 0),
            _ => (0, 0)
        };
    }
}
