using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.GraphicsEngine.Services.Rendering;

/// <summary>
/// Pure contour geometry helpers extracted from <see cref="ContourRenderer"/>.
/// </summary>
public static class ContourRendererPolicy
{
    public const float ExteriorAreaThresholdRatio = 0.5f;
    public const float ExteriorStencilOffsetTiles = 0.25f;
    public const float DrawContourMinThickness = 2f;
    public const int TriangulationGuardMax = 10000;

    public static int ResolveSmoothIterations(int pointCount) =>
        pointCount switch
        {
            <= 6 => 1,
            > 8 => 2,
            _ => 0
        };

    public static bool ShouldSkipContour(int pointCount) => pointCount < 3;

    public static bool ShouldAddExtractedContour(int pointCount) => pointCount > 2;

    /// <summary>Marching-squares case index (0-15) for a 2x2 cell sample.</summary>
    public static int GetCellCase(Func<int, int, float> sample, int x, int y)
    {
        var caseIndex = 0;
        if (sample(x, y) > 0) caseIndex |= 1;
        if (sample(x + 1, y) > 0) caseIndex |= 2;
        if (sample(x + 1, y + 1) > 0) caseIndex |= 4;
        if (sample(x, y + 1) > 0) caseIndex |= 8;
        return caseIndex;
    }

    public static bool IsSolidCellCase(int caseIndex) => caseIndex is 0 or 15;

    public static bool IsExteriorContour(float area, float largestArea) =>
        area > largestArea * ExteriorAreaThresholdRatio;

    public static float ResolveStencilOffsetTiles(bool isExterior, float tileSize) =>
        isExterior ? tileSize * ExteriorStencilOffsetTiles : -tileSize * ExteriorStencilOffsetTiles;

    public static float SignedArea(IReadOnlyList<Vector2> polygon)
    {
        float area = 0f;
        for (var i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Count];
            area += (a.X * b.Y) - (b.X * a.Y);
        }

        return area * 0.5f;
    }

    public static void EnsureCounterClockwise(List<Vector2> polygon)
    {
        if (polygon.Count < 3) return;
        if (SignedArea(polygon) < 0)
            polygon.Reverse();
    }

    public static List<Vector2> SmoothContour(IReadOnlyList<Vector2> contour, int iterations)
    {
        if (iterations <= 0 || contour.Count < 3)
            return new List<Vector2>(contour);

        var smoothed = new List<Vector2>(contour);
        for (var iter = 0; iter < iterations; iter++)
        {
            var temp = new List<Vector2>();
            for (var i = 0; i < smoothed.Count; i++)
            {
                var prev = smoothed[(i - 1 + smoothed.Count) % smoothed.Count];
                var curr = smoothed[i];
                var next = smoothed[(i + 1) % smoothed.Count];
                temp.Add((prev + curr + curr + next) * 0.25f);
            }

            smoothed = temp;
        }

        return smoothed;
    }

    public static List<Vector2> TriangulatePolygon(IReadOnlyList<Vector2> polygon)
    {
        var triangles = new List<Vector2>();
        if (polygon.Count < 3)
            return triangles;

        var remaining = new List<int>(polygon.Count);
        for (var i = 0; i < polygon.Count; i++)
            remaining.Add(i);

        var guard = 0;
        while (remaining.Count > 3 && guard < TriangulationGuardMax)
        {
            var earFound = false;
            for (var i = 0; i < remaining.Count; i++)
            {
                var prev = remaining[(i - 1 + remaining.Count) % remaining.Count];
                var curr = remaining[i];
                var next = remaining[(i + 1) % remaining.Count];

                if (!IsEar(polygon, remaining, prev, curr, next))
                    continue;

                triangles.Add(polygon[prev]);
                triangles.Add(polygon[curr]);
                triangles.Add(polygon[next]);
                remaining.RemoveAt(i);
                earFound = true;
                break;
            }

            if (!earFound)
                break;

            guard++;
        }

        if (remaining.Count == 3)
        {
            triangles.Add(polygon[remaining[0]]);
            triangles.Add(polygon[remaining[1]]);
            triangles.Add(polygon[remaining[2]]);
        }

        return triangles;
    }

    public static bool IsEar(
        IReadOnlyList<Vector2> polygon,
        IReadOnlyList<int> remaining,
        int prevIdx,
        int currIdx,
        int nextIdx)
    {
        var a = polygon[prevIdx];
        var b = polygon[currIdx];
        var c = polygon[nextIdx];

        if (Cross2D(b - a, c - b) <= 0)
            return false;

        for (var i = 0; i < remaining.Count; i++)
        {
            var idx = remaining[i];
            if (idx == prevIdx || idx == currIdx || idx == nextIdx)
                continue;

            if (IsPointInTriangle(polygon[idx], a, b, c))
                return false;
        }

        return true;
    }

    public static float Cross2D(Vector2 a, Vector2 b) => (a.X * b.Y) - (a.Y * b.X);

    public static bool IsPointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        var d1 = Cross2D(p - a, b - a);
        var d2 = Cross2D(p - b, c - b);
        var d3 = Cross2D(p - c, a - c);

        var hasNeg = d1 < 0 || d2 < 0 || d3 < 0;
        var hasPos = d1 > 0 || d2 > 0 || d3 > 0;

        return !(hasNeg && hasPos);
    }

    public static List<Vector2> OffsetContour(IReadOnlyList<Vector2> contour, float distance)
    {
        if (contour.Count < 3)
            return new List<Vector2>(contour);

        var offsetPoints = new List<Vector2>();
        for (var i = 0; i < contour.Count; i++)
        {
            var prev = contour[(i - 1 + contour.Count) % contour.Count];
            var curr = contour[i];
            var next = contour[(i + 1) % contour.Count];

            var edge1 = curr - prev;
            var edge2 = next - curr;
            var normal1 = new Vector2(-edge1.Y, edge1.X);
            var normal2 = new Vector2(-edge2.Y, edge2.X);

            if (normal1.Length() > 0.001f) normal1.Normalize();
            if (normal2.Length() > 0.001f) normal2.Normalize();

            var avgNormal = normal1 + normal2;
            if (avgNormal.Length() > 0.001f) avgNormal.Normalize();
            else avgNormal = normal1;

            offsetPoints.Add(curr + avgNormal * distance);
        }

        return offsetPoints;
    }
}
