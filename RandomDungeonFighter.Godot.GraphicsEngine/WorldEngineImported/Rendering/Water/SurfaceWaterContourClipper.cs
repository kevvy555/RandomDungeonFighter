using global::Godot;

namespace MineIT.Godot.GraphicsEngine.Rendering.Water;

/// <summary>
/// Clips terrain polygons against an authoritative wet/dry membership boundary.
/// Input corners must be counter-clockwise when viewed from +Y.
/// </summary>
public static class SurfaceWaterContourClipper
{
    /// <summary>Depth over which shore alpha ramps from 0 to 1.</summary>
    public const float ShoreFadeMeters = 2f;

    /// <summary>Maximum numeric drift allowed for the canonical level of one water body.</summary>
    public const double WaterLevelMatchEpsilonMeters = 1e-6d;

    public readonly record struct ContourVertex(float X, float Y, float Z, float DepthMeters);

    /// <summary>
    /// Emits the wet polygon for one quad. Empty when no wet area.
    /// Corner order (CCW from +Y): SW, SE, NE, NW.
    /// The sign is authoritative membership (positive is wet); magnitude controls the
    /// interpolated boundary and shoreline fade.
    /// </summary>
    public static void ClipQuad(
        ReadOnlySpan<Vector3> cornerLocalPositions,
        ReadOnlySpan<float> signedDepthMeters,
        List<ContourVertex> output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (cornerLocalPositions.Length != 4 || signedDepthMeters.Length != 4)
            throw new ArgumentException("Quad clip requires exactly four corners.");

        ClipPolygon(cornerLocalPositions, signedDepthMeters, output);
    }

    /// <summary>
    /// Emits the wet polygon for one terrain triangle. The sign of each depth is authoritative
    /// membership; its magnitude controls physical shoreline interpolation and fade only.
    /// </summary>
    public static void ClipTriangle(
        ReadOnlySpan<Vector3> cornerLocalPositions,
        ReadOnlySpan<float> signedDepthMeters,
        List<ContourVertex> output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (cornerLocalPositions.Length != 3 || signedDepthMeters.Length != 3)
            throw new ArgumentException("Triangle clip requires exactly three corners.");

        ClipPolygon(cornerLocalPositions, signedDepthMeters, output);
    }

    private static void ClipPolygon(
        ReadOnlySpan<Vector3> cornerLocalPositions,
        ReadOnlySpan<float> signedDepthMeters,
        List<ContourVertex> output)
    {
        output.Clear();

        var anyWet = false;
        for (var i = 0; i < signedDepthMeters.Length; i++)
        {
            if (signedDepthMeters[i] > 0f)
            {
                anyWet = true;
                break;
            }
        }

        if (!anyWet)
            return;

        for (var a = 0; a < cornerLocalPositions.Length; a++)
        {
            var b = (a + 1) % cornerLocalPositions.Length;
            var depthA = signedDepthMeters[a];
            var depthB = signedDepthMeters[b];
            var wetA = depthA > 0f;
            var wetB = depthB > 0f;

            if (wetA)
            {
                var p = cornerLocalPositions[a];
                output.Add(new ContourVertex(p.X, p.Y, p.Z, depthA));
            }

            if (wetA != wetB)
                output.Add(InterpolateZeroCrossing(cornerLocalPositions[a], depthA, cornerLocalPositions[b], depthB));
        }

        if (output.Count < 3)
            output.Clear();
    }

    /// <summary>Fan-triangulate a CCW polygon into index triples referencing <paramref name="vertexBase"/>.</summary>
    public static void AppendFanTriangles(int vertexCount, int vertexBase, List<int> indices)
    {
        ArgumentNullException.ThrowIfNull(indices);
        if (vertexCount < 3)
            return;

        for (var i = 1; i < vertexCount - 1; i++)
        {
            indices.Add(vertexBase);
            indices.Add(vertexBase + i);
            indices.Add(vertexBase + i + 1);
        }
    }

    public static float ShoreFadeFromDepth(float depthMeters) =>
        Math.Clamp(depthMeters / ShoreFadeMeters, 0f, 1f);

    /// <summary>
    /// Returns true when the polygon winding is CCW in XZ (positive cross sum).
    /// </summary>
    public static bool IsCounterClockwise(IReadOnlyList<ContourVertex> polygon)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        if (polygon.Count < 3)
            return false;

        double area2 = 0d;
        for (var i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Count];
            area2 += ((double)a.X * b.Z) - ((double)b.X * a.Z);
        }

        return area2 > 0d;
    }

    private static ContourVertex InterpolateZeroCrossing(
        Vector3 p0,
        float d0,
        Vector3 p1,
        float d1)
    {
        var denom = d0 - d1;
        var t = Math.Abs(denom) < 1e-8f ? 0.5f : d0 / denom;
        t = Math.Clamp(t, 0f, 1f);
        var p = p0.Lerp(p1, t);
        return new ContourVertex(p.X, p.Y, p.Z, 0f);
    }
}
