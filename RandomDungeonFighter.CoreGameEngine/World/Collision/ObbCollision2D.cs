using System;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Collision;

/// <summary>
/// Oriented boxes in 2D (top-down, same basis as <see cref="CreatureLimbRenderer"/>:
/// unrotated torso width = +X, depth = +Y, then both rotated by <paramref name="angleRad"/>).
/// </summary>
public static class ObbCollision2D
{
    /// <summary>1D margin for “touching” on an axis (aligns <see cref="Intersects"/> and <see cref="TryGetMtvToSeparateB"/>).</summary>
    private const float Epsilon = 1e-4f;

    /// <summary>Clamps MTV length to avoid a single large SAT step; tune with sim dt.</summary>
    private const float MaxMtvLength = 2.5f;

    /// <summary>Unit local X after rotation (torso "width" / layout +X).</summary>
    public static void GetBasis(float angleRad, out float xAxisX, out float xAxisY, out float yAxisX, out float yAxisY)
    {
        xAxisX = MathF.Cos(angleRad);
        xAxisY = MathF.Sin(angleRad);
        yAxisX = -MathF.Sin(angleRad);
        yAxisY = MathF.Cos(angleRad);
    }

    /// <summary>Half-length of the OBB projection onto a unit axis <paramref name="lx"/>,<paramref name="ly"/>.</summary>
    public static float ProjectRadius(float halfW, float halfD, float xAxisX, float xAxisY, float yAxisX, float yAxisY, float lx, float ly) =>
        halfW * MathF.Abs(lx * xAxisX + ly * xAxisY) + halfD * MathF.Abs(lx * yAxisX + ly * yAxisY);

    /// <summary>
    /// True if the two OBBs overlap. Uses SAT on the four face axes (2D OBB–OBB).
    /// </summary>
    public static bool Intersects(
        float ax, float ay, float ahw, float ahd, float aAng,
        float bx, float by, float bhw, float bhd, float bAng)
    {
        GetBasis(aAng, out var aXx, out var aXy, out var aYx, out var aYy);
        GetBasis(bAng, out var bXx, out var bXy, out var bYx, out var bYy);
        var dx = bx - ax;
        var dy = by - ay;

        if (!OverlapOnAxis(dx, dy, ahw, ahd, aXx, aXy, aYx, aYy, bhw, bhd, bXx, bXy, bYx, bYy, aXx, aXy)) return false;
        if (!OverlapOnAxis(dx, dy, ahw, ahd, aXx, aXy, aYx, aYy, bhw, bhd, bXx, bXy, bYx, bYy, aYx, aYy)) return false;
        if (!OverlapOnAxis(dx, dy, ahw, ahd, aXx, aXy, aYx, aYy, bhw, bhd, bXx, bXy, bYx, bYy, bXx, bXy)) return false;
        if (!OverlapOnAxis(dx, dy, ahw, ahd, aXx, aXy, aYx, aYy, bhw, bhd, bXx, bXy, bYx, bYy, bYx, bYy)) return false;
        return true;
    }

    private static bool OverlapOnAxis(
        float dx, float dy,
        float ahw, float ahd, float aXx, float aXy, float aYx, float aYy,
        float bhw, float bhd, float bXx, float bXy, float bYx, float bYy,
        float lx, float ly) =>
        GetOverlap1D(
            dx, dy,
            ahw, ahd, aXx, aXy, aYx, aYy,
            bhw, bhd, bXx, bXy, bYx, bYy,
            lx, ly, out _);

    /// <summary>
    /// 1D overlap o = (sum of half-extents on axis) - |t|, t = dot(B−A, L). o &gt; 0 ⇒ interval overlap; o &lt; 0 ⇒ separated on that axis.
    /// </summary>
    private static bool GetOverlap1D(
        float dx, float dy,
        float ahw, float ahd, float aXx, float aXy, float aYx, float aYy,
        float bhw, float bhd, float bXx, float bXy, float bYx, float bYy,
        float lx, float ly,
        out float overlap)
    {
        overlap = 0f;
        var len = MathF.Sqrt(lx * lx + ly * ly);
        if (len < 1e-6f)
        {
            overlap = 0f;
            return true;
        }

        lx /= len;
        ly /= len;
        var rA = ProjectRadius(ahw, ahd, aXx, aXy, aYx, aYy, lx, ly);
        var rB = ProjectRadius(bhw, bhd, bXx, bXy, bYx, bYy, lx, ly);
        var t = dx * lx + dy * ly;
        overlap = rA + rB - MathF.Abs(t);
        return overlap >= -Epsilon;
    }

    /// <summary>
    /// Shortest translation to move B (only) to clear penetration on the shallowest of the four face axes
    /// (common SAT heuristic: minimum overlap among A’s and B’s OBB face normals). Returns false if there
    /// is no positive overlap (separated, or numerically just touching on all axes in the Epsilon sense).
    /// </summary>
    public static bool TryGetMtvToSeparateB(
        float ax, float ay, float ahw, float ahd, float aAng,
        float bx, float by, float bhw, float bhd, float bAng,
        out float mtvX, out float mtvY)
    {
        mtvX = 0f;
        mtvY = 0f;

        if (!Intersects(ax, ay, ahw, ahd, aAng, bx, by, bhw, bhd, bAng))
            return false;

        GetBasis(aAng, out var aXx, out var aXy, out var aYx, out var aYy);
        GetBasis(bAng, out var bXx, out var bXy, out var bYx, out var bYy);

        var dx = bx - ax;
        var dy = by - ay;

        var minOverlap = float.MaxValue;
        var bestLx = 0f;
        var bestLy = 0f;
        var bestT = 0f;

        bool ConsiderAxis(float lx, float ly)
        {
            if (!GetOverlap1D(
                    dx, dy,
                    ahw, ahd, aXx, aXy, aYx, aYy,
                    bhw, bhd, bXx, bXy, bYx, bYy,
                    lx, ly,
                    out var o))
            {
                return false;
            }

            if (o < minOverlap)
            {
                minOverlap = o;
                var nlen = MathF.Sqrt(lx * lx + ly * ly);
                if (nlen < 1e-6f) return true;
                bestLx = lx / nlen;
                bestLy = ly / nlen;
                bestT = dx * bestLx + dy * bestLy;
            }

            return true;
        }

        if (!ConsiderAxis(aXx, aXy) || !ConsiderAxis(aYx, aYy)
            || !ConsiderAxis(bXx, bXy) || !ConsiderAxis(bYx, bYy))
        {
            return false;
        }

        if (minOverlap <= Epsilon)
            return false;

        if (float.IsNaN(minOverlap) || float.IsInfinity(minOverlap))
            return false;

        var sgn = bestT > 0f ? 1f : (bestT < 0f ? -1f : 1f);
        mtvX = sgn * bestLx * minOverlap;
        mtvY = sgn * bestLy * minOverlap;

        var mLen = MathF.Sqrt(mtvX * mtvX + mtvY * mtvY);
        if (mLen > MaxMtvLength && mLen > 1e-6f)
        {
            var s = MaxMtvLength / mLen;
            mtvX *= s;
            mtvY *= s;
        }

        return true;
    }

    /// <summary>Two movers: applies MTV split between A and B per <paramref name="moveShareA"/>; MTV points from the shallowest axis result above.</summary>
    public static void ResolveInterpenetrationMtv(
        ref float ax, ref float ay, float ahw, float ahd, float aAng,
        ref float bx, ref float by, float bhw, float bhd, float bAng,
        float moveShareA)
    {
        if (!TryGetMtvToSeparateB(ax, ay, ahw, ahd, aAng, bx, by, bhw, bhd, bAng, out var mx, out var my))
            return;
        ax -= mx * moveShareA;
        ay -= my * moveShareA;
        bx += mx * (1f - moveShareA);
        by += my * (1f - moveShareA);
    }

    /// <summary>Apply only a fraction of the MTV to B (A fixed) — e.g. monster vs immovable player.</summary>
    public static void ApplyMtvToBOnly(ref float bx, ref float by, float mx, float my, float scale)
    {
        bx += mx * scale;
        by += my * scale;
    }
}
